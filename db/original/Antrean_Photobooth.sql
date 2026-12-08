USE [Antrean_Photobooth]
GO
/****** Object:  Table [dbo].[TBL_Queue]    Script Date: 12/10/2025 9:50:59 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[TBL_Queue](
	[ID] [int] IDENTITY(1,1) NOT NULL,
	[Name] [nvarchar](100) NULL,
	[Email] [nvarchar](50) NULL,
	[No_Telp] [nvarchar](50) NULL,
	[Queue] [int] NULL,
	[Date] [datetime] NULL,
	[Status] [int] NOT NULL,
	[PaymentType] [nvarchar](50) NULL,
 CONSTRAINT [PK_TBL_QueueSss] PRIMARY KEY CLUSTERED 
(
	[ID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
ALTER TABLE [dbo].[TBL_Queue] ADD  CONSTRAINT [DF_TBL_QueueSss_Date]  DEFAULT (getdate()) FOR [Date]
GO
ALTER TABLE [dbo].[TBL_Queue] ADD  DEFAULT ((0)) FOR [Status]
GO
/****** Object:  StoredProcedure [dbo].[sp_CallNext]    Script Date: 12/10/2025 9:50:59 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_CallNext]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CurrentActiveID INT;
    DECLARE @NextID INT;
    DECLARE @PrepID INT;

    -- 1. SELESAIKAN ANTRIAN LAMA (Jika ada yang statusnya 1, ubah jadi 2/Selesai)
    UPDATE TBL_Queue SET Status = 2 WHERE Status = 1;

    -- 2. CARI ORANG YANG AKAN DIPANGGIL (Status 0 paling awal)
    SELECT TOP 1 @NextID = ID 
    FROM TBL_Queue 
    WHERE Status = 0 
    ORDER BY ID ASC;

    -- JIKA ADA ORANG YANG BISA DIPANGGIL
    IF @NextID IS NOT NULL
    BEGIN
        -- A. Update Status dia jadi 1 (Sedang Dipanggil)
        UPDATE TBL_Queue SET Status = 1 WHERE ID = @NextID;

        -- B. CARI ORANG UNTUK REMINDER (Orang setelah @NextID)
        -- Kita cari ID terdekat yang Status 0 dan ID-nya lebih besar dari @NextID
        SELECT TOP 1 @PrepID = ID
        FROM TBL_Queue
        WHERE Status = 0 AND ID > @NextID
        ORDER BY ID ASC;

        -- 3. RETURN DATA GABUNGAN (OUTPUT UTAMA)
        SELECT 
            -- Data Orang yang Dipanggil (Main Call)
            t1.Queue AS Call_Queue,
            t1.Name AS Call_Name,
            t1.No_Telp AS Call_Telp,
            
            -- Data Orang Persiapan (Reminder) - Bisa NULL jika antrian habis
            t2.Queue AS Prep_Queue,
            t2.Name AS Prep_Name,
            t2.No_Telp AS Prep_Telp

        FROM TBL_Queue t1
        LEFT JOIN TBL_Queue t2 ON t2.ID = @PrepID
        WHERE t1.ID = @NextID;
    END
    ELSE
    BEGIN
        -- Jika tidak ada antrian sama sekali, return kosong
        SELECT NULL AS Call_Queue;
    END
END
GO
/****** Object:  StoredProcedure [dbo].[sp_GetAdminStats]    Script Date: 12/10/2025 9:50:59 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- 3. Update SP Dashboard Admin (Agar Admin melihat total keseluruhan acara)
CREATE   PROCEDURE [dbo].[sp_GetAdminStats]
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @TotalDaftar INT;
    DECLARE @SisaAntrian INT;
    DECLARE @NomorSekarang INT;

    -- Hitung Total SEMUA data di tabel
    SELECT @TotalDaftar = COUNT(*) FROM TBL_Queue;
    
    -- Hitung Sisa yang belum dipanggil (Status 0)
    SELECT @SisaAntrian = COUNT(*) FROM TBL_Queue WHERE Status = 0;

    -- Cari nomor terakhir yang dipanggil (Status 1)
    SELECT TOP 1 @NomorSekarang = Queue FROM TBL_Queue 
    WHERE Status = 1 
    ORDER BY ID DESC; -- Ambil yang paling baru diupdate jadi status 1

    SELECT 
        ISNULL(@TotalDaftar, 0) as TotalDaftar,
        ISNULL(@SisaAntrian, 0) as SisaAntrian,
        ISNULL(@NomorSekarang, 0) as NomorSekarang;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_GetQueueList]    Script Date: 12/10/2025 9:50:59 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_GetQueueList]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT ID, Name, No_Telp, Queue, Status, Date, PaymentType
    FROM TBL_Queue
    ORDER BY 
        -- Prioritas 1: Yang Sedang Foto (Status 1) Paling Atas
        CASE WHEN Status = 1 THEN 1 
             -- Prioritas 2: Yang Menunggu (Status 0)
             WHEN Status = 0 THEN 2 
             -- Prioritas 3: Yang Selesai (Status 2)
             ELSE 3 
        END ASC,
        
        -- Jika Status Menunggu (0), urutkan dari nomor antrian terkecil (Siapa cepat dia dapat)
        CASE WHEN Status = 0 THEN Queue END ASC,

        -- Jika Status Selesai (2), urutkan dari nomor terbesar (Yang barusan selesai di paling atas kelompok selesai)
        CASE WHEN Status = 2 THEN Queue END DESC;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_InsertAntrian]    Script Date: 12/10/2025 9:50:59 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_InsertAntrian]
    @Name NVARCHAR(100),
    @Email NVARCHAR(50),
    @No_Telp NVARCHAR(50),
    @PaymentType NVARCHAR(50) -- Parameter baru untuk jenis pembayaran
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @NewQueue INT;

    -- Ambil angka tertinggi (MAX) dari kolom Queue
    SELECT @NewQueue = ISNULL(MAX(Queue), 0) + 1 
    FROM TBL_Queue;

    -- Insert data baru termasuk PaymentType
    INSERT INTO TBL_Queue (Name, Email, No_Telp, Queue, PaymentType, Status, Date)
    VALUES (@Name, @Email, @No_Telp, @NewQueue, @PaymentType, 0, GETDATE());

    SELECT @NewQueue as QueueNumber;
END
GO
/****** Object:  StoredProcedure [dbo].[sp_UndoCall]    Script Date: 12/10/2025 9:50:59 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE PROCEDURE [dbo].[sp_UndoCall]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CurrentActiveID INT;
    DECLARE @PreviousDoneID INT;
    DECLARE @ResultQueue INT = 0;

    -- 1. IDENTIFIKASI: Siapa yang sedang dipanggil sekarang? (Status 1)
    SELECT TOP 1 @CurrentActiveID = ID 
    FROM TBL_Queue 
    WHERE Status = 1;

    -- 2. AKSI MUNDUR: Orang yang aktif sekarang, kembalikan jadi MENUNGGU (Status 0)
    IF @CurrentActiveID IS NOT NULL
    BEGIN
        UPDATE TBL_Queue SET Status = 0 WHERE ID = @CurrentActiveID;
    END

    -- 3. CARI MANTAN: Cari orang terakhir yang sudah SELESAI (Status 2)
    -- Kita urutkan ID DESC untuk dapat yang paling baru selesai
    SELECT TOP 1 @PreviousDoneID = ID 
    FROM TBL_Queue 
    WHERE Status = 2 
    ORDER BY ID DESC;

    -- 4. RESTORE: Hidupkan kembali orang Selesai tadi menjadi AKTIF (Status 1)
    IF @PreviousDoneID IS NOT NULL
    BEGIN
        UPDATE TBL_Queue SET Status = 1 WHERE ID = @PreviousDoneID;
        
        -- Ambil nomor antriannya untuk dikirim ke C#
        SELECT @ResultQueue = Queue FROM TBL_Queue WHERE ID = @PreviousDoneID;
    END
    ELSE
    BEGIN
        -- Jika tidak ada data sebelumnya (misal baru antrian pertama di-undo), maka kembali ke 0
        SET @ResultQueue = 0;
    END

    -- 5. RETURN HASIL
    SELECT @ResultQueue as CurrentNumber;
END
GO

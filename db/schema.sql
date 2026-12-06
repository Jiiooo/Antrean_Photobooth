/*
  Skema Antrean Photobooth.
  Direkonstruksi dari pemanggilan di Data/SqlQueueRepository.cs (nama tabel, kolom,
  parameter, dan nama procedure), BUKAN ekspor dari database produksi.
  Jangan dijalankan di atas database yang sudah berisi procedure asli: CREATE OR ALTER
  akan menimpanya.

  Status: 0 = menunggu, 1 = sedang foto, 2 = selesai.
*/
IF DB_ID('Antrean_Photobooth') IS NULL CREATE DATABASE Antrean_Photobooth;
GO
USE Antrean_Photobooth;
GO
IF OBJECT_ID('dbo.TBL_Queue') IS NULL
CREATE TABLE dbo.TBL_Queue (
    ID          INT IDENTITY(1,1) PRIMARY KEY,
    Queue       INT            NOT NULL UNIQUE,
    Name        NVARCHAR(100)  NOT NULL,
    Email       NVARCHAR(150)  NULL,
    No_Telp     VARCHAR(20)    NOT NULL,
    PaymentType VARCHAR(10)    NULL,
    Status      TINYINT        NOT NULL DEFAULT 0,
    [Date]      DATETIME       NOT NULL DEFAULT GETDATE()
);
GO
CREATE OR ALTER PROCEDURE dbo.sp_InsertAntrian
    @Name NVARCHAR(100), @Email NVARCHAR(150) = NULL, @No_Telp VARCHAR(20), @PaymentType VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @Next INT;
    -- Kunci rentang agar dua pendaftar bersamaan tidak mendapat nomor yang sama.
    SELECT @Next = ISNULL(MAX(Queue), 0) + 1 FROM dbo.TBL_Queue WITH (UPDLOCK, HOLDLOCK);
    INSERT dbo.TBL_Queue (Queue, Name, Email, No_Telp, PaymentType)
    VALUES (@Next, @Name, @Email, @No_Telp, @PaymentType);
    COMMIT;
    SELECT @Next;
END
GO
CREATE OR ALTER PROCEDURE dbo.sp_GetAdminStats AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS TotalDaftar,
           ISNULL(SUM(CASE WHEN Status = 0 THEN 1 ELSE 0 END), 0) AS SisaAntrian,
           ISNULL(MAX(CASE WHEN Status = 1 THEN Queue END), 0) AS NomorSekarang
    FROM dbo.TBL_Queue;
END
GO
CREATE OR ALTER PROCEDURE dbo.sp_GetQueueList AS
BEGIN
    SET NOCOUNT ON;
    SELECT ID, Queue, Name, No_Telp, PaymentType, Status, [Date]
    FROM dbo.TBL_Queue ORDER BY Queue;
END
GO
CREATE OR ALTER PROCEDURE dbo.sp_CallNext AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @CallId INT, @CallQueue INT;
    SELECT TOP 1 @CallId = ID, @CallQueue = Queue
    FROM dbo.TBL_Queue WITH (UPDLOCK, HOLDLOCK)
    WHERE Status = 0 ORDER BY Queue;

    IF @CallId IS NOT NULL
    BEGIN
        UPDATE dbo.TBL_Queue SET Status = 2 WHERE Status = 1;
        UPDATE dbo.TBL_Queue SET Status = 1 WHERE ID = @CallId;
    END
    COMMIT;

    SELECT c.Queue AS Call_Queue, c.Name AS Call_Name, c.No_Telp AS Call_Telp,
           p.Queue AS Prep_Queue, p.Name AS Prep_Name, p.No_Telp AS Prep_Telp
    FROM dbo.TBL_Queue c
    OUTER APPLY (SELECT TOP 1 Queue, Name, No_Telp FROM dbo.TBL_Queue
                 WHERE Status = 0 ORDER BY Queue) p
    WHERE c.ID = @CallId;
END
GO
CREATE OR ALTER PROCEDURE dbo.sp_UndoCall AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    UPDATE dbo.TBL_Queue SET Status = 0 WHERE Status = 1;
    UPDATE dbo.TBL_Queue SET Status = 1
    WHERE ID = (SELECT TOP 1 ID FROM dbo.TBL_Queue WHERE Status = 2 ORDER BY Queue DESC);
    COMMIT;
    SELECT ISNULL((SELECT TOP 1 Queue FROM dbo.TBL_Queue WHERE Status = 1), 0);
END
GO

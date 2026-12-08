/*
  Data contoh (PALSU) untuk Antrean Photobooth.

  Semua nama, nomor WhatsApp (08000000xx) dan email (@example.com) di bawah ini
  karangan, bukan data peserta asli. Dipakai untuk mencoba aplikasi dengan SQL Server.

  Jalankan SETELAH db/schema.sql (atau db/original/Antrean_Photobooth.sql).
  Script ini MENGHAPUS isi TBL_Queue terlebih dahulu: jangan dijalankan di database acara.

  Status: 0 = menunggu, 1 = sedang foto, 2 = selesai.
  PaymentType: 'Cash' (tunai di meja) atau 'QRIS'.
*/
USE Antrean_Photobooth;
GO

SET NOCOUNT ON;

DELETE FROM dbo.TBL_Queue;
DBCC CHECKIDENT ('dbo.TBL_Queue', RESEED, 0);
GO

DECLARE @start DATETIME = DATEADD(HOUR, 18, CAST(CAST(GETDATE() AS DATE) AS DATETIME));

INSERT INTO dbo.TBL_Queue (Queue, Name, Email, No_Telp, PaymentType, Status, [Date])
VALUES
    ( 1, N'Ruth Simanjuntak',   N'ruth@example.com',    '0800000001', 'QRIS', 2, DATEADD(MINUTE,  0, @start)),
    ( 2, N'Daniel Siregar',     NULL,                   '0800000002', 'Cash', 2, DATEADD(MINUTE,  4, @start)),
    ( 3, N'Grace Hutapea',      N'grace@example.com',   '0800000003', 'Cash', 2, DATEADD(MINUTE,  8, @start)),
    ( 4, N'Yosua Nainggolan',   NULL,                   '0800000004', 'QRIS', 2, DATEADD(MINUTE, 12, @start)),
    ( 5, N'Maria Tampubolon',   N'maria@example.com',   '0800000005', 'Cash', 2, DATEADD(MINUTE, 16, @start)),
    ( 6, N'Samuel Pardede',     NULL,                   '0800000006', 'Cash', 2, DATEADD(MINUTE, 20, @start)),
    ( 7, N'Debora Sihombing',   N'debora@example.com',  '0800000007', 'QRIS', 2, DATEADD(MINUTE, 24, @start)),
    ( 8, N'Andreas Manurung',   NULL,                   '0800000008', 'Cash', 1, DATEADD(MINUTE, 28, @start)),
    ( 9, N'Lestari Panjaitan',  N'lestari@example.com', '0800000009', 'Cash', 0, DATEADD(MINUTE, 32, @start)),
    (10, N'Yohanes Situmorang', NULL,                   '0800000010', 'QRIS', 0, DATEADD(MINUTE, 36, @start)),
    (11, N'Rina Lumbantobing',  N'rina@example.com',    '0800000011', 'Cash', 0, DATEADD(MINUTE, 40, @start)),
    (12, N'Petrus Silalahi',    NULL,                   '0800000012', 'Cash', 0, DATEADD(MINUTE, 44, @start)),
    (13, N'Elisabeth Nababan',  N'elis@example.com',    '0800000013', 'QRIS', 0, DATEADD(MINUTE, 48, @start)),
    (14, N'Markus Simatupang',  NULL,                   '0800000014', 'Cash', 0, DATEADD(MINUTE, 52, @start)),
    (15, N'Sarah Gultom',       N'sarah@example.com',   '0800000015', 'Cash', 0, DATEADD(MINUTE, 56, @start));
GO

-- Ringkasan: 7 selesai, 1 sedang foto (nomor 8), 7 menunggu.
SELECT Status, COUNT(*) AS Jumlah FROM dbo.TBL_Queue GROUP BY Status ORDER BY Status;
GO

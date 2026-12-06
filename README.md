# Antrean Photobooth

Sistem antrean photobooth untuk acara Natal NHKBP Tj. Piayu. Tamu mengambil nomor dari HP sendiri, operator memanggil giliran dari satu panel, dan notifikasi dikirim lewat WhatsApp.

![Halaman antrean di desktop](docs/screenshots/antrean-desktop.png)

| Antrean di HP | Daftar | Nomor tersimpan |
|---|---|---|
| ![Antrean di HP](docs/screenshots/antrean-mobile.png) | ![Form pendaftaran](docs/screenshots/daftar-mobile.png) | ![Tiket nomor antrean](docs/screenshots/tiket-mobile.png) |

![Panel operator](docs/screenshots/operator-desktop.png)

Screenshot diambil dari mode demo dengan data contoh.

## Fitur

**Tamu**
- Nomor yang sedang dipanggil dan jumlah yang menunggu, diperbarui tiap 3 detik.
- Daftar dengan nama, nomor WhatsApp, email (opsional), dan pilihan bayar tunai atau QRIS.
- Nomor sendiri disimpan di perangkat, lengkap dengan sisa antrean sebelum giliran.

**Operator** (`/Admins`, perlu login)
- Panggil nomor berikutnya atau batalkan panggilan terakhir.
- Daftar peserta beserta metode bayar dan status.
- WhatsApp otomatis ke tamu yang dipanggil dan ke giliran setelahnya.

**Keamanan**
- Query dan stored procedure berparameter.
- Login cookie untuk panel operator, token antiforgery di semua POST, pembatasan laju untuk login dan pendaftaran.
- Data peserta ditampilkan sebagai teks (tidak sebagai HTML), pesan error internal hanya masuk log.
- Tidak ada kata sandi di repo.

## Tech stack

- ASP.NET Core MVC (.NET 8), Razor Views
- SQL Server lewat `Microsoft.Data.SqlClient` (ADO.NET)
- HTML, CSS, dan JavaScript tanpa framework
- Bot WhatsApp Node.js terpisah (tidak termasuk di repo ini)
- Font [Bricolage Grotesque](https://fonts.google.com/specimen/Bricolage+Grotesque) dan [Figtree](https://fonts.google.com/specimen/Figtree) (SIL OFL)

## Menjalankan

Butuh [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

### Mode demo (tanpa database)

```bash
dotnet run --project Antrean_Photobooth --launch-profile demo
```

Buka <http://localhost:5080>. Panel operator di `/Admins`, pengguna `operator`, kata sandi `demo-only`. Data hanya ada di memori. Mode ini hanya aktif di environment Development.

### Dengan SQL Server

1. Jalankan [db/schema.sql](db/schema.sql) pada server baru.
2. Buat `Antrean_Photobooth/appsettings.Development.json` (sudah masuk `.gitignore`):
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=.;Initial Catalog=Antrean_Photobooth;User ID=...;Password=...;TrustServerCertificate=True"
     },
     "Admin": { "Username": "...", "Password": "..." }
   }
   ```
3. Jalankan:
   ```bash
   dotnet run --project Antrean_Photobooth --launch-profile http
   ```

Di produksi, isi nilai yang sama lewat environment variable (`ConnectionStrings__DefaultConnection`, `Admin__Username`, `Admin__Password`). Bila akun operator kosong, login ditolak.

## Konfigurasi

| Kunci | Isi |
|---|---|
| `Booth:*` | Nama acara, panitia, harga, durasi sesi, gambar dan nama penerima QRIS, URL publik |
| `WhatsApp:ApiUrl` | Endpoint bot; menerima POST `{ "nomor", "pesan" }`. Kosongkan untuk mematikan notifikasi |
| `Admin:Username`, `Admin:Password` | Akun operator |

## Skema database

Satu tabel, `TBL_Queue`:

| Kolom | Tipe | Keterangan |
|---|---|---|
| `ID` | int identity | Primary key |
| `Queue` | int, unik | Nomor antrean |
| `Name` | nvarchar(100) | Nama tamu |
| `Email` | nvarchar(150) | Boleh kosong |
| `No_Telp` | varchar(20) | Nomor WhatsApp |
| `PaymentType` | varchar(10) | `Cash` atau `QRIS` |
| `Status` | tinyint | 0 menunggu, 1 sedang foto, 2 selesai |
| `Date` | datetime | Waktu daftar |

Procedure: `sp_InsertAntrian`, `sp_CallNext`, `sp_UndoCall`, `sp_GetQueueList`, `sp_GetAdminStats`.

Skrip ini disusun ulang dari kode aplikasi, bukan diekspor dari database asli, dan belum diuji pada SQL Server.

## Struktur

```
Antrean_Photobooth/
  Controllers/   halaman tamu, panel operator, login
  Data/          akses SQL Server dan data demo
  Options/       kelas konfigurasi
  Service/       pengirim WhatsApp
  Views/ wwwroot/
db/schema.sql
```

## Lisensi

MIT, lihat [LICENSE](LICENSE).

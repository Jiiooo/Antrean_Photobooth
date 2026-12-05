# Antrean Photobooth

Aplikasi web sistem antrean photobooth berbasis ASP.NET Core MVC (.NET 8) dengan database SQL Server.

## Menjalankan

1. Buat file `Antrean_Photobooth/appsettings.Development.json` berisi connection string SQL Server kamu:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=.;Initial Catalog=Antrean_Photobooth;User ID=sa;Password=...;MultipleActiveResultSets=true"
     }
   }
   ```
2. Jalankan:
   ```bash
   dotnet run --project Antrean_Photobooth
   ```

## Lisensi

MIT — lihat [LICENSE](LICENSE).

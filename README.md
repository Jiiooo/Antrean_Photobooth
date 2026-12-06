# Antrean Photobooth

A queue system for the photobooth at the NHKBP Tj. Piayu Christmas event. Guests take a queue number from their own phone, an operator calls each turn from a single panel, and notifications are sent through WhatsApp. (*Antrean* is Indonesian for "queue".)

![Queue page on desktop](docs/screenshots/antrean-desktop.png)

| Queue on mobile | Sign up | Saved ticket |
|---|---|---|
| ![Queue on mobile](docs/screenshots/antrean-mobile.png) | ![Sign-up form](docs/screenshots/daftar-mobile.png) | ![Queue number ticket](docs/screenshots/tiket-mobile.png) |

![Operator panel](docs/screenshots/operator-desktop.png)

Screenshots were taken in demo mode with sample data.

## Features

**Guests**
- The number currently being called and how many are waiting, refreshed every 3 seconds.
- Sign up with a name, WhatsApp number, optional email, and a choice of cash or QRIS payment.
- Their own number is saved on the device, along with how many people are ahead of them.

**Operator** (`/Admins`, login required)
- Call the next number or undo the last call.
- A participant list with payment method and status.
- Automatic WhatsApp messages to the guest being called and to the one after them.

**Security**
- Parameterized queries and stored procedures.
- Cookie login for the operator panel, antiforgery tokens on every POST, and rate limiting on login and sign-up.
- Participant data is rendered as text (not HTML), and internal error messages go to the log only.
- No passwords in the repo.

## Tech stack

- ASP.NET Core MVC (.NET 8), Razor Views
- SQL Server through `Microsoft.Data.SqlClient` (ADO.NET)
- Plain HTML, CSS and JavaScript, no framework
- A separate Node.js WhatsApp bot (not included in this repo)
- [Bricolage Grotesque](https://fonts.google.com/specimen/Bricolage+Grotesque) and [Figtree](https://fonts.google.com/specimen/Figtree) fonts (SIL OFL)

## Running the app

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

### Demo mode (no database)

```bash
dotnet run --project Antrean_Photobooth --launch-profile demo
```

Open <http://localhost:5080>. The operator panel is at `/Admins`, with user `operator` and password `demo-only`. Data lives in memory only. This mode is only available in the Development environment.

### With SQL Server

1. Run [db/schema.sql](db/schema.sql) on a new server.
2. Create `Antrean_Photobooth/appsettings.Development.json` (already in `.gitignore`):
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=.;Initial Catalog=Antrean_Photobooth;User ID=...;Password=...;TrustServerCertificate=True"
     },
     "Admin": { "Username": "...", "Password": "..." }
   }
   ```
3. Run:
   ```bash
   dotnet run --project Antrean_Photobooth --launch-profile http
   ```

In production, set the same values through environment variables (`ConnectionStrings__DefaultConnection`, `Admin__Username`, `Admin__Password`). If the operator account is empty, login is rejected.

## Configuration

| Key | Purpose |
|---|---|
| `Booth:*` | Event name, organizers, price, session length, QRIS image and recipient name, public URL |
| `WhatsApp:ApiUrl` | Bot endpoint; accepts a POST of `{ "nomor", "pesan" }` (number, message). Leave empty to turn notifications off |
| `Admin:Username`, `Admin:Password` | Operator account |

## Database schema

A single table, `TBL_Queue`:

| Column | Type | Notes |
|---|---|---|
| `ID` | int identity | Primary key |
| `Queue` | int, unique | Queue number |
| `Name` | nvarchar(100) | Guest name |
| `Email` | nvarchar(150) | Optional |
| `No_Telp` | varchar(20) | WhatsApp number |
| `PaymentType` | varchar(10) | `Cash` or `QRIS` |
| `Status` | tinyint | 0 waiting, 1 in the booth, 2 done |
| `Date` | datetime | Sign-up time |

Procedures: `sp_InsertAntrian`, `sp_CallNext`, `sp_UndoCall`, `sp_GetQueueList`, `sp_GetAdminStats`.

This script was reconstructed from the application code rather than exported from the original database, and has not been tested on SQL Server.

## Structure

```
Antrean_Photobooth/
  Controllers/   guest pages, operator panel, login
  Data/          SQL Server access and demo data
  Options/       configuration classes
  Service/       WhatsApp sender
  Views/ wwwroot/
db/schema.sql
```

## License

MIT, see [LICENSE](LICENSE).

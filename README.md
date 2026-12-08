<a id="top"></a>

<div align="center">

<img src="Antrean_Photobooth/wwwroot/images/logo/nhkbp.png" alt="NHKBP Tj. Piayu logo" width="90">

# Antrean Photobooth

**A phone-friendly queue system for a photobooth: guests take a number, the operator calls each turn, WhatsApp does the pinging.**

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![Demo mode](https://img.shields.io/badge/demo%20mode-no%20database-brightgreen)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Last commit](https://img.shields.io/github/last-commit/Jiiooo/Antrean_Photobooth?logo=github)](https://github.com/Jiiooo/Antrean_Photobooth/commits/main)

[**🌐 Live demo**](#-live-demo) &nbsp;·&nbsp;
[**🎬 Demo GIF**](#-demo) &nbsp;·&nbsp;
[**🖼️ Screenshots**](#-screenshots) &nbsp;·&nbsp;
[**🚀 Getting started**](#-getting-started) &nbsp;·&nbsp;
[**🐞 Report a bug**](https://github.com/Jiiooo/Antrean_Photobooth/issues/new)

<br>

<img src="docs/demo.gif" alt="Demo: a guest takes a queue number, then the operator logs in, calls the next number twice and undoes the last call" width="720">

<sub>Guest signs up and gets a ticket → operator logs in → calls next → undoes a call (recorded in demo mode).</sub>

</div>

## 📑 Table of contents

- [About](#-about)
- [Live demo](#-live-demo)
- [Live demo (static)](#-live-demo-static)
- [Demo](#-demo)
- [Screenshots](#-screenshots)
- [Features](#-features)
- [How it works](#-how-it-works)
- [Tech stack](#-tech-stack)
- [Getting started](#-getting-started)
- [Configuration](#-configuration)
- [Deploy your own](#-deploy-your-own)
- [Database schema](#-database-schema)
- [Project structure](#-project-structure)
- [Roadmap and known limitations](#-roadmap-and-known-limitations)
- [FAQ and troubleshooting](#-faq-and-troubleshooting)
- [Credits](#-credits)
- [License](#-license)

## ✨ About

A queue system for the photobooth at the NHKBP Tj. Piayu Christmas event. Guests take a queue number from their own phone, an operator calls each turn from a single panel, and notifications are sent through WhatsApp. (*Antrean* is Indonesian for "queue".) The interface is in Indonesian; this README is in English.

> [!NOTE]
> You do not need SQL Server to try it. **Demo mode** runs the whole app with sample data held in memory. See [Getting started](#-getting-started).

## 🌐 Live demo

**<https://antrean-photobooth.onrender.com>** · operator panel at [`/Admins`](https://antrean-photobooth.onrender.com/Admins)

| Operator login (demo only) | |
|---|---|
| Username | `operator` |
| Password | `demo-only` |

> [!NOTE]
> This is a **public demo with fake data**. The queue lives in memory, resets on every restart and holds at most 500 entries. WhatsApp notifications are turned off. The `demo-only` password exists only for this demo (it is set as a Render environment variable) and is never used anywhere real.
>
> It runs on Render's free plan, which sleeps after 15 minutes without traffic, so the first visit can take **30–60 seconds** to wake up.

## ⚡ Live demo (static)

**<https://antrean-photobooth.vercel.app>** · operator panel at [`/operator`](https://antrean-photobooth.vercel.app/operator) (login `operator` / `demo-only`)

There are two demos:

| | Static demo (Vercel) | Full app (Render) |
|---|---|---|
| What runs | Plain HTML + vanilla JS in [`demo/`](demo/), no server | The real ASP.NET Core app in Docker |
| Data | Your browser's `localStorage`, seeded with the same fake data | Server memory, shared by all visitors |
| Live updates | Between tabs of the same browser (`BroadcastChannel`) | Between all devices (polling) |
| Login | Checked in the browser, demo only | Cookie auth on the server |
| Wake-up time | Instant | 30–60 s on the free plan |

The static demo recreates the same pages, styles and flow, but it is a mock: nothing is sent to a server, WhatsApp is not simulated, and the QR code is a fake placeholder (not a real QRIS). Open the queue page and the operator panel in two tabs to see calls appear live.

Run it locally (any static server works):

```bash
cd demo && python3 -m http.server 8000
```

Then open <http://localhost:8000> and <http://localhost:8000/operator.html>. See [`demo/README.md`](demo/README.md).

## 🎬 Demo

<div align="center">
<img src="docs/demo.gif" alt="Animated demo of the guest queue page and the operator panel" width="720">
</div>

<p align="right"><a href="#top">↑ back to top</a></p>

## 🖼️ Screenshots

*Taken in demo mode with sample data.*

| Queue (desktop) | Operator panel (desktop) |
|:---:|:---:|
| ![Queue page on desktop](docs/screenshots/antrean-desktop.png) | ![Operator panel](docs/screenshots/operator-desktop.png) |

| Queue (mobile) | Sign up (mobile) | Saved ticket (mobile) | Operator (mobile) |
|:---:|:---:|:---:|:---:|
| <img src="docs/screenshots/antrean-mobile.png" alt="Queue on mobile" width="150"> | <img src="docs/screenshots/daftar-mobile.png" alt="Sign-up form" width="150"> | <img src="docs/screenshots/tiket-mobile.png" alt="Queue number ticket" width="150"> | <img src="docs/screenshots/operator-mobile.png" alt="Operator panel on mobile" width="150"> |

<details>
<summary>Operator login</summary>

![Operator login](docs/screenshots/login.png)

</details>

<p align="right"><a href="#top">↑ back to top</a></p>

## 🧭 Features

| | Feature |
|:---:|---|
| 📱 | **Guests** take a number from their own phone and see the live queue |
| 🎛️ | **Operator** calls the next number or undoes the last call from one panel |
| 💬 | **WhatsApp** messages to the guest being called and the one after |
| 🔒 | **Security** basics: antiforgery, rate limiting, parameterized SQL |
| 🧪 | **Demo mode** that needs no database |

<details>
<summary><b>📱 Guests</b></summary>

- The number currently being called and how many are waiting, refreshed every 3 seconds.
- Sign up with a name, WhatsApp number, optional email, and a choice of cash or QRIS payment.
- Their own number is saved on the device, along with how many people are ahead of them. A "remove from this device" link clears it.

</details>

<details>
<summary><b>🎛️ Operator</b> (<code>/Admins</code>, login required)</summary>

- Call the next number or undo the last call (with a confirmation dialog).
- A participant list with payment method and status, refreshed every 5 seconds.
- Automatic WhatsApp messages to the guest being called and to the one after them (when `WhatsApp:ApiUrl` is set).

</details>

<details>
<summary><b>🔒 Security</b></summary>

- Parameterized queries and stored procedures.
- Cookie login for the operator panel (12-hour expiry, `SameSite=Strict`), antiforgery tokens on every POST, and rate limiting: 8 login attempts and 30 sign-ups per minute per IP. The sign-up limit is deliberately loose because many guests share the venue's Wi-Fi IP.
- Participant data is rendered as text (not HTML), and internal error messages go to the log only.
- No passwords in the repo. If the operator account is empty, login is rejected.

</details>

<p align="right"><a href="#top">↑ back to top</a></p>

## 🔀 How it works

### Architecture

```mermaid
flowchart LR
    G([Guest phone]) -->|"poll every 3 s / sign up"| H[HomeController]
    O([Operator]) -->|"login, call, undo"| A[AdminsController]
    O --> AC[AccountController]
    H --> R{{IQueueRepository}}
    A --> R
    R -->|normal mode| SQL[("SQL Server<br/>TBL_Queue + stored procedures")]
    R -->|"demo mode<br/>(Demo:Enabled)"| DEMO[("In-memory<br/>sample data")]
    A --> WA[WhatsAppService]
    H --> WA
    WA -->|"POST nomor, pesan"| BOT["Node.js WhatsApp bot<br/>(separate, not in this repo)"]
```

### User flow

```mermaid
sequenceDiagram
    actor Guest
    actor Operator
    participant App as Antrean app
    participant Bot as WhatsApp bot
    Guest->>App: Open queue page
    App-->>Guest: Current number and people waiting
    Guest->>App: Sign up (name, WhatsApp, payment)
    App-->>Guest: Queue number (saved on the device)
    Operator->>App: Log in at /Admins
    Operator->>App: Call next
    App->>Bot: Message the called guest and the next one
    App-->>Guest: Board shows the new number (next poll)
    Operator->>App: Undo last call (if needed)
```

<p align="right"><a href="#top">↑ back to top</a></p>

## 🧰 Tech stack

| Area | Technology |
|---|---|
| Framework | ![.NET](https://img.shields.io/badge/.NET_8-512BD4?logo=dotnet&logoColor=white) ASP.NET Core MVC with Razor Views |
| Database | ![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white) via `Microsoft.Data.SqlClient` (ADO.NET) |
| Front end | ![HTML5](https://img.shields.io/badge/HTML5-E34F26?logo=html5&logoColor=white) ![CSS3](https://img.shields.io/badge/CSS3-1572B6?logo=css3&logoColor=white) ![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?logo=javascript&logoColor=black) (no framework) |
| Notifications | A separate ![Node.js](https://img.shields.io/badge/Node.js-5FA04E?logo=nodedotjs&logoColor=white) WhatsApp bot (not included) |
| Fonts | [Bricolage Grotesque](https://fonts.google.com/specimen/Bricolage+Grotesque) and [Figtree](https://fonts.google.com/specimen/Figtree) (SIL OFL) |

## 🚀 Getting started

**Prerequisites:** the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). SQL Server is only needed outside demo mode.

```bash
git clone https://github.com/Jiiooo/Antrean_Photobooth.git
cd Antrean_Photobooth
```

<details open>
<summary><b>🧪 Demo mode (no database)</b></summary>

```bash
dotnet run --project Antrean_Photobooth --launch-profile demo
```

Open <http://localhost:5080>. The operator panel is at `/Admins`, with user `operator` and password `demo-only`. Data lives in memory only.

> [!WARNING]
> Demo mode must be turned on explicitly with `Demo:Enabled=true`. It then shows a banner on every page, and the `demo-only` password belongs to demo setups only. Never reuse it anywhere else.

</details>

<details>
<summary><b>🗄️ With SQL Server (development)</b></summary>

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

</details>

<details>
<summary><b>🚢 Production</b></summary>

Set the same values through environment variables:

```bash
export ConnectionStrings__DefaultConnection="..."
export Admin__Username="..."
export Admin__Password="..."
```

If the operator account is empty, login is rejected.

</details>

> [!TIP]
> To test WhatsApp notifications locally, point `WhatsApp__ApiUrl` at any endpoint that accepts a POST of `{ "nomor", "pesan" }`. Leave it empty to turn notifications off, as the demo profile does.

<p align="right"><a href="#top">↑ back to top</a></p>

## ⚙️ Configuration

Names only; set values in `appsettings.Development.json` or environment variables.

| Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection (not needed in demo mode) |
| `Admin:Username`, `Admin:Password` | Operator account |
| `WhatsApp:ApiUrl` | Bot endpoint; accepts a POST of `{ "nomor", "pesan" }` (number, message). Empty turns notifications off |
| `Booth:*` | Event name, organizer, price, session length, QRIS image and recipient name, public URL |
| `Demo:Enabled` | Use in-memory sample data instead of SQL Server. Explicit opt-in; logs a warning at startup, shows a banner on every page and the operator credentials on the login page |
| `PORT` | If set, listen on `http://0.0.0.0:$PORT` (set to `8080` in the Docker image) |

## ☁️ Deploy your own

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/Jiiooo/Antrean_Photobooth)

The button reads [`render.yaml`](render.yaml) and creates one free Docker web service from the [`Dockerfile`](Dockerfile), running in `Production` with demo mode on. Render asks for the values marked *dashboard* below.

| Env var | Value | Notes |
|---|---|---|
| `Demo__Enabled` | `true` | In-memory queue, no SQL Server needed |
| `Admin__Username` | `operator` | Operator login name |
| `Admin__Password` | *dashboard* | Pick your own; the public demo uses `demo-only` |
| `WhatsApp__ApiUrl` | *(empty)* | Notifications off. Demo mode always forces this off |
| `Booth__PublicUrl` | *dashboard* | Your `onrender.com` URL, can be left empty |

The container listens on port 8080 behind Render's proxy (it trusts `X-Forwarded-For`/`X-Forwarded-Proto`) and Render health-checks `/healthz`. To run against a real database instead, set `Demo__Enabled=false` and `ConnectionStrings__DefaultConnection`.

## 🗃️ Database schema

<details>
<summary>Table <code>TBL_Queue</code> and procedures</summary>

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

</details>

There are two scripts:

| Script | What it is |
|---|---|
| [`db/original/Antrean_Photobooth.sql`](db/original/Antrean_Photobooth.sql) | The **original schema** scripted from the production SQL Server database used at the event (December 2025): `TBL_Queue` plus `sp_CallNext`, `sp_GetQueueList`, `sp_InsertAntrian`, `sp_UndoCall`. Structure only — no guest data. |
| [`db/schema.sql`](db/schema.sql) | The schema the **current code** expects. It matches the original but adds `sp_GetAdminStats` (used by the redesigned operator panel), a unique `Queue` column and wider `Email` (150) / tighter `No_Telp` (20) types. Use this one for a new server. |

[`db/sample-data.sql`](db/sample-data.sql) adds 15 made-up guests (fake names, `08000000xx` numbers, `@example.com` emails) in all three states, so you can try the app against SQL Server. It empties `TBL_Queue` first.

> [!NOTE]
> On a database created from the original script, add `sp_GetAdminStats` from `db/schema.sql` before running the current app. Guest data from the event is not published.

## 🗂️ Project structure

<details>
<summary>Show the file tree</summary>

```text
Antrean_Photobooth/
├── Controllers/   # Guest pages, operator panel, login
├── Data/          # IQueueRepository, SQL Server and demo implementations
├── Models/        # View models
├── Options/       # Configuration classes
├── Service/       # WhatsApp sender
├── Views/         # Razor views
└── wwwroot/       # CSS, JS, fonts, images
db/
├── schema.sql     # Schema used by the current code
├── sample-data.sql # Fake guests for trying the app
└── original/      # Original schema scripted from the event database (2025)
Dockerfile         # Multi-stage image for Render or any container host
render.yaml        # Render Blueprint for the public demo
docs/
├── demo.gif       # Animated demo used in this README
└── screenshots/   # Images used in this README
```

</details>

<p align="right"><a href="#top">↑ back to top</a></p>

## 🗓️ Roadmap and known limitations

- [x] Guest queue page with live updates and a saved ticket
- [x] Operator panel with call next and undo
- [x] WhatsApp notifications through an external bot
- [x] Rate limiting, antiforgery and cookie login
- [x] Demo mode that works without SQL Server
- [x] Publish the original database schema (`db/original/`)
- [ ] Test `db/schema.sql` against a real SQL Server
- [ ] Include the WhatsApp bot in this repo (it is a separate Node.js service today)
- [ ] Automated tests (none yet)
- [x] A hosted demo on Render (free plan)

<p align="right"><a href="#top">↑ back to top</a></p>

## ❓ FAQ and troubleshooting

<details>
<summary>The operator login is always rejected.</summary>

`Admin:Username` and `Admin:Password` must both be set. In demo mode the `demo` launch profile sets them for you.

</details>

<details>
<summary>I get HTTP 429 (too many requests).</summary>

Login is limited to 8 attempts per minute and sign-up to 30 per minute for each IP address. Wait a minute and retry.

</details>

<details>
<summary>How do I turn demo mode on outside development?</summary>

Set `Demo__Enabled=true` in any environment (the Docker image and Render demo run in `Production`). It is never on by default, and when it is on the app logs a warning and every page shows a demo banner.

</details>

<details>
<summary>No WhatsApp messages arrive.</summary>

The bot is a separate service. Check that `WhatsApp:ApiUrl` is set, the bot is running, and it accepts a POST with `nomor` and `pesan`. In demo mode notifications are off.

</details>

<details>
<summary>Port 5080 is already in use.</summary>

Stop the other process, or change `applicationUrl` for the profile in `Antrean_Photobooth/Properties/launchSettings.json`.

</details>

## 🙌 Credits

- Built by [Jiiooo](https://github.com/Jiiooo) for the NHKBP Tj. Piayu Christmas event.
- Event logos in `wwwroot/images/logo/` belong to their respective owners.
- Fonts: Bricolage Grotesque and Figtree, under the SIL Open Font License.

## 📄 License

[MIT](LICENSE) © Jiiooo

<p align="right"><a href="#top">↑ back to top</a></p>

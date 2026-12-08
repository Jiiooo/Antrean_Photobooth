# Antrean Photobooth — static demo

A browser-only copy of the app's three screens (queue display, operator login, operator panel) for free static hosting on Vercel. It reuses the real app's `site.css`, fonts and logos; there is no framework and no build step.

- **Data** lives in `localStorage` (`js/store.js`), seeded with the same fake participants as `Data/DemoQueueRepository.cs`. Tabs stay in sync through `BroadcastChannel` and `storage` events. Use **Reset data demo** in the banner to start over.
- **Login** is `operator` / `demo-only`, checked in the browser. It is not a secret and protects nothing.
- **Not simulated:** WhatsApp messages and payments. The QR code is a generated fake labelled "CONTOH — bukan QRIS asli".

## Run locally

```bash
python3 -m http.server 8000
```

Run it from this folder, then open <http://localhost:8000>. Pages: `index.html`, `login.html`, `operator.html`.

## Deploy

Import the repo in Vercel and set **Root Directory** to `demo` (framework preset: Other, no build command). `vercel.json` turns on `cleanUrls`, so the pages are served at `/`, `/login` and `/operator`.

# FINORA Frontend

React 19 and Vite client for the **FINORA Financial ERP** ASP.NET Core Web API. This project lives in `frontend/` at the repository root alongside the .NET solution in `src/`.

## Prerequisites

- **Node.js** (v20+ recommended) and **npm**
- **.NET SDK** (to run the backend API at `http://localhost:5290`)

## Environment Configuration

The frontend reads configuration from Vite environment variables. Defaults are provided in `.env.example`:

- `VITE_API_URL` — Base URL used by Axios for API requests (default: `/api/v1`)
- `VITE_API_PROXY` — Target backend URL used by the Vite dev server proxy for `/api` requests (default: `http://localhost:5290`)

To customize these values locally without committing secrets or local overrides:

```powershell
cd frontend
Copy-Item .env.example .env.local
```

Then edit `frontend/.env.local` as needed.

## API Proxy Settings

In `vite.config.js`, the Vite dev server runs on `http://localhost:5173` and proxies `/api` and `/hubs` (WebSocket enabled for SignalR notifications) to `VITE_API_PROXY` (default `http://localhost:5290`) with `changeOrigin: true`. Because the browser communicates with the same origin (`http://localhost:5173`), no separate CORS configuration is required during local development.

## Brand Theme & Localization

- **Light & Dark Modes:** Toggle between Light (`#F4F7FB` / `#FFFFFF` / `#102D69` / `#2563EB` / `#22C1D6`) and Dark (`#0B1426` / `#12213C`) in the top bar; preference is stored in `localStorage` (`finora-theme`) and defaults to the OS color scheme on first visit.
- **Languages:** Switch between English (`LTR`) and Arabic (`RTL`) from the top bar (`finora-lang`).

## Run in Development

Start the ASP.NET Core backend API first (on `http://localhost:5290`), then in a separate PowerShell terminal run:

```powershell
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173` in your browser.

## Lint and Production Build

Run the linter (`oxlint`) and production Vite build from `frontend/`:

```powershell
cd frontend
npm run lint
npm run build
```

The production bundle is emitted to `frontend/dist/`. You can preview the built bundle locally with:

```powershell
cd frontend
npm run preview
```

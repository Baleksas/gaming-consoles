# Retro Consoles

A small full-stack app for managing retro gaming consoles and their manufacturers, with a
map of manufacturer headquarters.

- **Frontend:** Vue 3 + TypeScript + Vite (`frontend/`)
- **Backend:** ASP.NET Core 10 Web API + EF Core 10 (`backend/`)
- **Database:** SQL Server 2022 in Docker (`docker-compose.yml`)

## Prerequisites

| Tool | Version | Notes |
|---|---|---|
| Docker Desktop | recent | On Apple Silicon, enable *Settings → General → Use Rosetta for x86_64/amd64 emulation*; SQL Server has no arm64 image. |
| .NET SDK | 10.0.100+ | Pinned in `backend/global.json`. |
| Node.js | 24 LTS | `frontend/.nvmrc`; with nvm run `nvm use` in `frontend/`. |

## Run it

From the repository root, in three terminals:

```bash
# 1. Database (waits until SQL Server is healthy, ~20-30s on first start)
docker compose up -d --wait

# 2. API on http://localhost:5080 (applies migrations and seed data on startup)
dotnet run --project backend/src/RetroConsoles.Api

# 3. UI on http://localhost:5173 (proxies /api to the API)
cd frontend && npm install && npm run dev
```

Open http://localhost:5173. API reference (Scalar UI): http://localhost:5080/scalar.

> **Development credentials.** The SQL Server `sa` password in `docker-compose.yml` and
> `appsettings.Development.json` is a fixed, local-development-only value. It is
> committed deliberately so the app runs without setup; never reuse it anywhere else.

To stop and wipe the database: `docker compose down -v`.

## Tests

```bash
# API integration tests: start their own SQL Server container (Docker must be running;
# the dev database is not used)
dotnet test backend

# Frontend unit tests
cd frontend && npm run test:unit -- --run
```

## Decisions

See [CLAUDE.md](CLAUDE.md#decisions-and-rationale) for the design decisions and their
rationale.

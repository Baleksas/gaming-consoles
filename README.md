# Retro Consoles

A small full-stack app for managing retro gaming consoles and their manufacturers, with a
map of manufacturer headquarters.

- **Frontend:** Vue 3 + TypeScript + Vite (`frontend/`)
- **Backend:** ASP.NET Core 10 Web API + EF Core 10 (`backend/`)
- **Database:** SQL Server 2022 in Docker (`docker-compose.yml`)

## Features

- Manufacturers and consoles: list, create, edit, delete, with validation and business
  rules enforced by the API. Errors show next to the relevant form field, or above the
  form for conflicts such as a duplicate name.
- Server-side search and sorting on both lists, plus a manufacturer filter for consoles.
  The list state lives in the URL, so refresh, back and shared links keep it.
- A map of manufacturer headquarters (Leaflet + OpenStreetMap). Each popup shows the
  console count and links to that manufacturer's consoles.
- Seed data: Nintendo, Sega, Sony, Atari; NES, SNES, Mega Drive, Dreamcast, PlayStation,
  Atari 2600.

## Prerequisites

| Tool | Version | Notes |
|---|---|---|
| Docker Desktop | recent | On Apple Silicon, enable *Settings → General → Use Rosetta for x86_64/amd64 emulation*; SQL Server has no arm64 image. |
| .NET SDK | 10.0.100+ | Pinned in `global.json` at the repository root. |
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

# Frontend unit and component tests, lint and type-check
cd frontend && npm run test:unit -- --run && npm run lint && npm run type-check
```

## API

| Method | Path | Notes |
|---|---|---|
| GET | `/api/manufacturers` | `search` (name, country, city), `sort` (`name`, `country`, `headquartersCity`, `foundedYear`), `dir` (`asc`/`desc`) |
| GET, PUT, DELETE | `/api/manufacturers/{id}` | DELETE returns 409 while the manufacturer has consoles |
| POST | `/api/manufacturers` | 201 + `Location` |
| GET | `/api/consoles` | `search` (name), `manufacturerId`, `sort` (`name`, `manufacturerName`, `releaseYear`, `unitsSold`), `dir` |
| GET, PUT, DELETE | `/api/consoles/{id}` | PUT may move a console to another manufacturer |
| POST | `/api/consoles` | 201 + `Location` |
| GET | `/api/map/manufacturers` | HQ coordinates with console counts, from one SQL query |

Errors are ProblemDetails (`application/problem+json`): 400 with field-keyed errors, 404,
and 409 for conflicts with existing data.

## Assumptions and trade-offs

Full reasoning and the alternatives considered: [DECISIONS.md](DECISIONS.md).

**Assumptions**

- One user at a time and small data (a few dozen rows).
- A manufacturer that still has consoles can't be deleted (409); the user moves or
  deletes the consoles first.
- Names are unique regardless of case: "nintendo" conflicts with "Nintendo".
- Release year means the first release in any region, and can't be before the
  manufacturer was founded.
- Units sold is an exact count, not millions.

**Trade-offs**

- **Rules in layers:** DataAnnotations on request DTOs for required fields, lengths and
  ranges, the service layer for business rules, and database constraints (unique
  indexes, CHECKs, FK `Restrict`) as a backstop. If two requests slip past the service
  checks at the same time, the unique indexes and foreign keys still block bad data, and
  the API returns 409 instead of 500.
- **Search and sort on the server,** with a whitelist of sort keys; an unknown key is a
  400 rather than a silent fallback.
- **Real SQL Server in tests:** integration tests run over HTTP against a Testcontainers
  SQL Server, so constraint and error-code handling is tested for real.
- **Few dependencies:** controllers, EF Core, Vue Router and Leaflet used directly. No
  state library, UI kit, generated client or map wrapper.

**Limitations**

- The release-year vs founded-year rule spans two tables and is checked in the service,
  so a console write and a founded-year edit happening at the same moment can race.
- Edits are last-write-wins: there is no optimistic concurrency (`RowVersion`).
- Lists return every row: no pagination. The console form and filter also load every
  manufacturer for their dropdowns.

## Next steps

In rough priority order:

1. **Concurrency:** add `RowVersion` so stale edits get a 409, and serialise the
   cross-table year rule (a serializable transaction or an application lock per
   manufacturer).
2. **Authentication** for the write endpoints.
3. **Pagination** on both lists. Search and sort are already server-side, so this means
   adding `page`/`pageSize` and a total count. The manufacturer dropdowns become a
   searchable picker that returns a limited number of matches.
4. **CI:** run `dotnet test` (needs Docker on the runner) and the frontend lint,
   type-check and tests on every push.
5. **Full-stack containerisation:** API and built UI in `docker compose` for a
   one-command run.

## How I used AI

I used Claude Code as an architect and sounding board: to challenge assumptions, grill me
on trade-offs, and point out where a simple solution might become a bottleneck. I kept a
decision journal ([DECISIONS.md](DECISIONS.md)) as I went, both to reflect on my
choices and to revisit them as the code evolved.

I used GitHub Copilot CLI for coding questions and reviews—a patient senior dev after a
morning's coffee, whom I could ask the basic questions without worrying about looking
stupid. I also used a separate Claude model, without the earlier conversation, to review
the code and reduce anchoring; I checked its findings against the requirements and code.

I worked in small vertical slices, reviewing each before moving on. In larger projects,
those slices go on a feature branch for one feature PR: slice reviews catch local
mistakes, and the full PR is another chance to catch integration issues. AI tools change
quickly, so I keep learning how to use them while staying responsible for the judgment
and final code.

What I verified or changed myself:

- I reviewed every slice before committing it and ran the app end to end on my machine.
- Edit pages loaded data once on mount, so moving between records showed stale values.
  They now reload when the route ID changes, with a test.
- Saving a console while its manufacturer was being deleted returned 500. It now
  returns 409.
- Two silent failures on the console list: an invalid filter value showed the full list,
  and a failed filter load showed nothing. Both now show an error.
- Unknown URLs and wrong HTTP methods returned empty error bodies. They now return
  ProblemDetails like every other error.

[AI_LOG.md](AI_LOG.md) records the other corrections and how each slice was verified;
[DECISIONS.md](DECISIONS.md) captures the trade-offs.

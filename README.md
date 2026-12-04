# Retro Consoles

A small full-stack app for managing retro gaming consoles and their manufacturers, with a
map of manufacturer headquarters.

- **Frontend:** Vue 3 + TypeScript + Vite (`frontend/`)
- **Backend:** ASP.NET Core 10 Web API + EF Core 10 (`backend/`)
- **Database:** SQL Server 2022 in Docker (`docker-compose.yml`)

![Consoles list, sorted by units sold](docs/screenshots/consoles.jpg)

![Map of manufacturer headquarters with a popup open](docs/screenshots/map.jpg)

## Documents in this repo

- **README.md** (this file): what the app does, how to run it, trade-offs, AI usage.
- [DECISIONS.md](DECISIONS.md): why things are built the way they are, and the
  alternatives considered.
- [AI_LOG.md](AI_LOG.md): what AI did on each slice, and where I corrected it.
- [CLAUDE.md](CLAUDE.md): the working rules and conventions the AI followed.

## Features

- Manufacturers and consoles: list, create, edit, delete, with validation and business
  rules enforced by the API (see [Domain rules](#domain-rules)). Errors show next to the
  relevant form field, or above the form for conflicts such as a duplicate name. A short
  message confirms each save or delete.
- Server-side search and sorting on both lists, plus a manufacturer filter for consoles.
  Manufacturers link to their consoles. The list state lives in the URL, so refresh, back
  and shared links keep it.
- A map of manufacturer headquarters (Leaflet + OpenStreetMap). Each popup shows the
  console count and links to that manufacturer's consoles.
- Seed data: Nintendo, Sega, Sony, Atari; NES, SNES, Mega Drive, Dreamcast, PlayStation,
  Atari 2600.

## Domain rules

| Rule | Enforced in | Response |
|---|---|---|
| Manufacturer name unique (case-insensitive) | Service + unique index | 409 |
| Console name unique per manufacturer (case-insensitive) | Service + unique index | 409 |
| Units sold >= 0; lat/lng in range; years between 1850 and 2100 | Request DTO + DB CHECK | 400 |
| Founded / release year not in the future | Service | 400 |
| Console release year >= manufacturer's founded year | Service | 400 |
| Editing a founded year must not invalidate existing consoles | Service | 409 |
| Manufacturer must exist when saving a console | Service | 400 |
| Manufacturer with consoles cannot be deleted | Service + FK `Restrict` | 409 |

The delete rule is required by the brief. The rest go beyond its examples.

## Code tour

Where to start reading:

- **Backend** (`backend/src/RetroConsoles.Api/`): `Controllers/` (thin HTTP layer) →
  `Services/` (business rules, search and sort) → `Data/Configurations/` (constraints and
  indexes) and `Data/SeedData.cs` → `Errors/DomainExceptionHandler.cs` (exceptions to
  ProblemDetails). Request and response DTOs are in `Contracts/`.
- **Frontend** (`frontend/src/`): `pages/` (own API calls and loading/error state) →
  `composables/useListQuery.ts` and `useEditPage.ts` (list state in the URL; create/edit
  load and save) → `components/` (presentational forms and the map) → `api/http.ts`
  (maps API errors to form fields).
- **Tests:** `backend/tests/RetroConsoles.Api.Tests/` (HTTP integration tests against a
  real SQL Server) and `frontend/src/**/__tests__/`.

## Prerequisites

| Tool | Version | Notes |
|---|---|---|
| Docker Desktop | recent | Apple Silicon: SQL Server needs Rosetta emulation (on by default). |
| .NET SDK | 10.0.100+ | Pinned in `global.json` at the repository root. |
| Node.js | 24 LTS | `frontend/.nvmrc`; with nvm run `nvm use` in `frontend/`. |

Tested on macOS; should also work on Windows (Docker Desktop with WSL 2) and Linux.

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

The short version is below. [DECISIONS.md](DECISIONS.md) has the full reasoning and the
alternatives I considered.

### Assumptions

- One person uses the app at a time, and there are only a few dozen rows.
- Names are unique regardless of case, so "nintendo" clashes with "Nintendo".
- A console's release year is its first release anywhere in the world. It can't be
  earlier than the year its manufacturer was founded.
- Units sold is an exact number (61,910,000), not "61.9 million".

### Trade-offs

- **Rules live in both the API and the database.** That's more code to keep in sync,
  but the API gives clear, per-field errors and the database blocks bad data even when
  requests race.
- **Search and sorting happen on the server.** Each search or sort calls the API
  instead of filtering in the browser, but pagination can be added later without
  rewriting either.
- **Tests use a real SQL Server.** They're slower and need Docker, but constraint
  errors are tested for real, not against an in-memory fake.
- **Few dependencies.** Some things are written by hand, such as the API types, but
  there's less to learn and maintain.

### Known limitations

- The "release year can't be before founding" rule spans two tables, so code checks
  it, not the database. Two edits at exactly the same moment could slip past it.
- If two people edit the same record, the last save wins. Nothing detects the conflict.
- Lists return every row (no pagination), and the console form loads every manufacturer
  into its dropdown.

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
6. **Nice to have (UI):** pick HQ coordinates by clicking the map instead of typing them;
   cluster nearby map markers (Sega and Sony overlap at world zoom); an in-app delete
   dialog instead of the browser's `confirm`; a close button on the success message.

## How I used AI

Claude Code planned and wrote most of the code, tests and docs, in small slices that I
reviewed before each commit. I also used it as an architect and sounding board: to
challenge assumptions, grill me on trade-offs, and point out where a simple solution
might become a bottleneck. I kept a decision journal ([DECISIONS.md](DECISIONS.md)) as I
went, both to reflect on my choices and to revisit them as the code evolved.

I used GitHub Copilot CLI for coding questions and for reviews, where I asked it to
challenge the code rather than confirm it. I also used a separate Claude session, without
the earlier conversation, to review the code and reduce anchoring; I checked its findings
against the requirements and code.

In that session I also had Claude quiz me on the codebase. It found the parts of the code
that carry the key decisions, and I had to explain each one and why it was made. This
checked that I understood the code I was submitting and that it still matched what I
had agreed to.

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

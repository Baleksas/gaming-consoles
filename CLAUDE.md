# Retro Consoles: take-home exercise

A small full-stack app for managing retro gaming consoles and manufacturers, with a map
of manufacturer HQs. Timebox: ~4-5 hours. Priorities: sound decisions, clean and
pragmatic code, and a repo someone can run in minutes. Not polish or completeness.

The reasoning behind the most significant rules below is in [DECISIONS.md](DECISIONS.md).

## Stack (required by the brief)

- Frontend: Vue 3 (`<script setup>`, TypeScript, Vite, Vue Router)
- Backend: .NET 10 (LTS) Web API with controllers (not minimal APIs), EF Core code-first
  migrations
- Database: SQL Server, run locally via docker-compose
- Map: Leaflet 1.9 with OpenStreetMap tiles, used directly (no Vue wrapper)

## Domain rules

| Rule | Enforced in | Response |
|---|---|---|
| Manufacturer name unique (case-insensitive) | Service + unique index | 409 |
| Console name unique per manufacturer (case-insensitive) | Service + unique index on `(ManufacturerId, Name)` | 409 |
| Units sold >= 0; lat/lng in range; years within `YearLimits` (1850-2100) | DTO `[Range]` + DB CHECK | 400 |
| Founded / release year not in the future | Service | 400 |
| Console release year >= manufacturer's founded year | Service only (a CHECK can't reference another table) | 400 |
| Editing founded year must not invalidate existing consoles | Service | 409 |
| Manufacturer must exist when saving a console | Service | 400, field error (404 is for the URL resource) |
| Manufacturer with consoles cannot be deleted | Service + FK `Restrict` | 409 |

Release year means the first release in any region. Units sold is an exact count
(`bigint`). A console may move to another manufacturer via PUT; all rules are re-checked.

Unique-index and FK violations that slip past service checks are mapped to 409. Rules in
both a DTO and the DB are deliberate defence in depth; don't remove one.

## API rules

- DTOs for every request and response; never expose entities. One `*Request` DTO serves
  POST and PUT (full replace).
- Status codes: 201 + Location on create, 204 on update/delete, 400 validation,
  404 not found, 409 conflict.
- Every error is ProblemDetails (`application/problem+json`). Services throw
  `NotFoundException`, `ConflictException` or `DomainValidationException`;
  `DomainExceptionHandler` maps them. Don't add `[Produces("application/json")]`: it
  changes the content type of automatic 400s.
- Service-level 400s use the same field-keyed `ValidationProblemDetails` shape as
  DataAnnotations errors. Keys are camelCase JSON names; services pass C# names via
  `nameof`.
- Search and sort are server-side via query params (`search`, `sort`, `dir`, plus
  filters such as `manufacturerId`). Sort keys are DTO JSON names, whitelisted in a
  per-service dictionary; an unknown `sort` or `dir` returns a field-keyed 400. Query DTO
  properties use `[FromQuery(Name = "camelCase")]` so error keys match body errors.
- The map has its own endpoint (`GET /api/map/manufacturers`) and DTO, with console
  counts from one SQL query (no N+1): a `Consoles.Count()` projection. The UI never
  hardcodes map data.
- Build response DTOs inside the query (an `Expression` passed to `Select`) only when
  the query needs another table, a calculated value such as a count, or a few columns of
  a wide table. Otherwise load the entity and map it with a `From` method.

## Entity configuration and validation

1. **EF Core: Fluent API only.** One `IEntityTypeConfiguration<T>` per entity, applied via
   `ApplyConfigurationsFromAssembly`. Required, lengths, column types, relationships,
   indexes, delete behaviour and CHECK constraints live there. No mapping attributes on
   entities.
2. **Request validation: DataAnnotations on DTOs** (`[Required]`, `[StringLength]`,
   `[Range]`) with `[ApiController]` automatic 400s. Max lengths are constants on the
   entity (e.g. `Manufacturer.NameMaxLength`) used by both EF config and DTOs.
   Value-type fields are nullable with `[Required]`, so a missing field is a 400, not 0.
3. **Business rules: service layer.** Text inputs are trimmed before uniqueness checks
   and saving. Services read the current date from the injected `TimeProvider`, never
   `DateTime.UtcNow`, so tests can fix the date.
4. **Seed data** via `HasData` with fixed IDs: real manufacturers and consoles (NES,
   SNES, Mega Drive, Atari 2600, PlayStation, Dreamcast).
5. **Migrations** are named after the change (e.g. `AddManufacturerDetails`), never
   generic. Never edit a committed migration; add a new one.

## Frontend conventions

- Pages own API calls and loading/error state; forms are presentational
  (`initialValues` + `fieldErrors` props, `submit` event). One page and one form serve
  both create and edit.
- Pages that load from a route param use `watch(…, { immediate: true })`, not
  `onMounted`, because Vue Router reuses the component. They ignore stale responses with
  `onCleanup`. Forms that copy `initialValues` once get `:key` set to the id. Don't key
  `<RouterView>` on the full path: it would remount lists on every query-string change.
- `toFormErrors` (`api/http.ts`) splits API errors into per-field messages and one
  general message.
- List pages use `useListQuery`: the URL query is the list state (`router.replace`,
  defaults omitted), search is debounced, older responses are ignored.
- Create/edit pages use `useEditPage` (`composables/`) for the route-id watch, load, save
  and error state; the page supplies `empty`, `load` (DTO → request mapping) and the API
  calls.
- Success messages go through `useNotice`, shown once in `App.vue`. The router clears the
  notice when a navigation starts, so show it after navigating, not before.
- Browser validation uses HTML attributes only, mirroring the API's static limits.
  Business rules are not duplicated in TypeScript.
- Hand-written DTO types in `types/api.ts`; no client generation, Pinia or UI library.
- Map: import Leaflet marker icon assets explicitly (default paths break under Vite) and
  show OSM attribution. Popup content is built from DOM nodes with `textContent`, never
  HTML strings.

## Testing

- Backend: integration tests through HTTP with `WebApplicationFactory` and a
  Testcontainers SQL Server (Docker required). One container per run (`ApiFactory`
  collection fixture); each test creates uniquely named data and asserts only on it,
  never on seed data or row counts.
- Frontend: Vitest unit tests for logic, plus a component test per form (emitted
  payload, server errors shown).

## Out of scope

Authentication, pagination, optimistic concurrency (RowVersion), CI/CD, full-stack
containerisation, i18n, geocoding. The main ones are listed as next steps in the README.

## Working agreements for AI assistance

- Work in small vertical slices and stop after each for my review; I commit each slice.
- Don't change the rules above without flagging it and explaining why.
- For new architectural or contract decisions, present 2-3 options with trade-offs and a
  recommendation. Don't choose for me.
- Prefer boring, idiomatic code over clever abstractions. No speculative features.
- Briefly explain non-obvious trade-offs when you make them.
- For asynchronous or read-check-write flows, consider realistic races and stale results.
  Raise relevant cases and their scope before coding; don't add concurrency machinery
  speculatively.
- Anything AI-generated is reviewed by me before commit. Notable corrections are logged
  in `AI_LOG.md`.
- Commit messages: Conventional Commits, `type(scope): imperative summary` (types `feat`,
  `fix`, `docs`, `test`, `refactor`, `chore`; scopes such as `api`, `ui`, `db`, `infra`,
  left out when a change spans several areas).
  The body explains why, not what. One commit per slice. Add a `Co-Authored-By` trailer
  when AI wrote code.

## Definition of done (per slice)

Builds cleanly, behaves as described, validation and error paths handled, relevant tests
pass, docs updated, and the change is ready for my review and commit.

## Commands

Run from the repository root unless noted. Node: `nvm use` in `frontend/` (Node 24).

```bash
docker compose up -d --wait                          # SQL Server (healthy before returning)
dotnet run --project backend/src/RetroConsoles.Api   # API on :5080, migrates + seeds in Development
cd frontend && npm run dev                           # UI on :5173, proxies /api to :5080

dotnet build backend                                 # build API
dotnet tool restore --tool-manifest backend/dotnet-tools.json   # once: local dotnet-ef
cd backend && dotnet ef migrations add <Name> -p src/RetroConsoles.Api -o Data/Migrations

dotnet test backend                                  # API integration tests (needs Docker running)
cd frontend && npm run test:unit -- --run            # frontend unit tests
cd frontend && npm run lint && npm run type-check    # frontend checks
docker compose down -v                               # stop and wipe the database
```

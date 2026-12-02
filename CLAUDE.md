# Retro Consoles: take-home exercise

A small full-stack app for managing retro gaming Consoles and Manufacturers, with a map
of manufacturer HQs. Timebox: ~4-5 hours. Priorities: sound decisions, clean and
pragmatic code, and a repo someone can run in minutes. Not polish or completeness.

## Stack (required by the brief)

- Frontend: Vue 3 (`<script setup>`, TypeScript, Vite, Vue Router)
- Backend: .NET 10 (LTS) Web API with controllers, EF Core code-first migrations
- Database: SQL Server, run locally via docker-compose
- Map: Leaflet 1.9 with OpenStreetMap tiles, used directly (no Vue wrapper)

## Decisions and rationale

- **Deleting a manufacturer that still has consoles is blocked** (FK Restrict, API returns
  409 ProblemDetails). Silent cascades destroy data; the user should resolve the
  dependency explicitly.
- **Domain rules**: console name unique per manufacturer; units sold >= 0; release year
  >= manufacturer's founded year.
  - Unique name and units sold are enforced in the DB (unique index on
    `(ManufacturerId, Name)`, CHECK constraint) as a last line of defence, and in the
    service layer for clear error messages. A unique-index violation that slips past the
    service check (race) is caught and mapped to 409.
  - Release year >= founded year is enforced **in the service layer only**. A SQL Server
    CHECK constraint cannot reference another table; a trigger or UDF-based CHECK would
    be fragile and hard to test. The service checks it on console create/update and when
    a manufacturer's founded year is edited.
- **DTOs for every request and response.** Entities are never exposed, so the schema can
  evolve without breaking the API contract.
- **Server-side search and sort** via query params; the sort column is checked against a
  whitelist (unknown column returns 400). Scales better than client-side filtering and
  avoids unsafe dynamic sorting.
- **Dedicated map endpoint and DTO** with console counts computed in one grouped query
  (no N+1). Map data comes from the API, never hardcoded in the UI.
- **Status codes**: 201 + Location on create, 204 on update/delete, 400 validation,
  404 not found, 409 conflict; one global ProblemDetails error handler.
- **Seed data**: a handful of real consoles and manufacturers (NES, SNES, Mega Drive,
  Atari 2600, PlayStation, Dreamcast) so the app is usable immediately.
- **Map: Leaflet used directly, OSM tiles.** No API keys or billing for the reviewer;
  a single ~30-line component (`onMounted`/`onUnmounted`) avoids depending on a Vue
  wrapper with uncertain maintenance. Pin Leaflet 1.9.x. Import marker icon assets
  explicitly (default icon paths break under Vite). Show OSM attribution.
- **Controllers, not minimal APIs.** `[ApiController]` gives automatic 400
  ValidationProblemDetails from DataAnnotations and `CreatedAtAction`; the most boring,
  widely recognised option for reviewers.

### Entity configuration and validation

Applies to both Manufacturer and Console.

1. **EF Core configuration: Fluent API only.** One `IEntityTypeConfiguration<T>` class per
   entity, applied via `modelBuilder.ApplyConfigurationsFromAssembly(...)`. Required
   properties, max lengths, column types, relationships, FKs, indexes, delete behaviour
   and CHECK constraints are configured there. No mapping attributes on domain entities.
   Keeps persistence concerns out of the domain model and in one place per entity.
2. **Request validation: DataAnnotations on DTOs** (`[Required]`, `[StringLength]`,
   `[Range]`), relying on `[ApiController]` automatic 400 responses. DTOs carry input
   rules, not EF mapping. Max lengths are shared constants on the entity (e.g.
   `Manufacturer.NameMaxLength`) referenced by both the EF configuration and the DTO
   attributes, so the two cannot drift.
3. **Business validation: service layer.** Cross-entity and domain rules live here:
   - console release year cannot precede the manufacturer's founded year (400);
   - manufacturer cannot be deleted while consoles reference it (409);
   - editing a manufacturer's founded year must not invalidate existing consoles (409:
     the request is valid on its own but conflicts with existing data, consistent with
     the blocked delete);
   - manufacturer must exist when creating or updating a console (400 with a field
     error; 404 is reserved for the resource in the URL).
   Errors are raised as typed exceptions (`NotFoundException`, `ConflictException`,
   `DomainValidationException`) and mapped to ProblemDetails by `DomainExceptionHandler`.
   Service-level 400s use the same field-keyed `ValidationProblemDetails` shape as
   DataAnnotations errors, so clients handle one format. Keys are the camelCase JSON
   property names (`SystemTextJsonValidationMetadataProvider`; the handler converts
   `nameof(...)` with the configured naming policy), so the UI maps them to inputs
   directly. Don't add `[Produces("application/json")]`: it turns automatic 400s into
   `application/json` instead of `application/problem+json`.
   - Text inputs are trimmed in the service before uniqueness checks and saving;
     whitespace-only values fail `[Required]`.
   - Years: static sanity range `YearLimits` (1850-2100) in DTO `[Range]` and DB CHECK;
     "not in the future" is a service rule (400) because it depends on the current date.
   - Value-type request fields are nullable with `[Required]`, so a missing field is a 400
     instead of silently defaulting to 0.
4. **Database integrity where practical**: unique indexes, FKs and CHECK constraints, so
   persisted data does not rely on API validation alone. Some rules (units sold >= 0,
   coordinate ranges) therefore exist both as a DTO `[Range]` and a DB CHECK; that is
   deliberate defence in depth, not accidental duplication.

### Frontend conventions

- Pages own API calls and loading/error state; form components are presentational
  (`initialValues` + `fieldErrors` props, `submit` event). One page and one form serve
  both create and edit.
- Pages that load data from a route param `watch` the param with `{ immediate: true }`
  (and ignore stale responses via `onCleanup`), not `onMounted`: Vue Router reuses the
  component when only the param changes. Forms that copy `initialValues` once get
  `:key` set to the id so they remount. Don't key `<RouterView>` on the full path
  instead: slice 6 syncs search/sort to the query string and would remount the list.
- `toFormErrors` in `api/http.ts` splits API errors into per-field messages and one
  general message (conflicts, not found, network errors, unknown fields).
- Browser validation uses HTML attributes only (`required`, `maxlength`, `min`, `max`)
  mirroring the API's static limits. Business rules (future year, uniqueness) are not
  duplicated in TypeScript; the API's field errors are shown under the inputs.
- Tests: unit tests for logic, plus a component test per form (emitted payload, server
  errors shown).

### Testing

Integration tests through HTTP with `WebApplicationFactory` and Testcontainers SQL
Server. EF InMemory enforces no constraints and SQLite raises different error codes, so
only a real SQL Server exercises the unique-index → 409 mapping. Docker is already a
prerequisite. Scope: a handful of tests on the domain rules and error contract.
One container per test run (`ApiFactory` collection fixture); tests stay independent by
creating uniquely named data and asserting only on it, never on seed data or row counts.

## Out of scope (deliberate; listed as "next steps" in the README)

Authentication, pagination, optimistic concurrency (RowVersion), CI/CD, full-stack
containerisation, i18n, geocoding (HQ coordinates are entered manually).

## Working agreements for AI assistance

- Work in small vertical slices and stop after each for my review; I commit each slice.
- Don't change the decisions above without flagging it and explaining why.
- For open decisions, present 2-3 options with trade-offs and a recommendation. Don't
  choose for me.
- Prefer boring, idiomatic code over clever abstractions. No speculative features.
- Briefly explain non-obvious trade-offs when you make them.
- Anything AI-generated is reviewed by me before commit. Notable corrections are logged
  in `AI_LOG.md` for the README.
- Commit messages: Conventional Commits, `type(scope): imperative summary` (types `feat`,
  `fix`, `docs`, `test`, `refactor`, `chore`; scopes such as `api`, `ui`, `db`, `infra`).
  The body explains why, not what. One commit per slice. Add a `Co-Authored-By` trailer
  when AI wrote code.
- Migration names describe the change (e.g. `AddManufacturerDetails`), never generic.

## Definition of done (per slice)

Builds cleanly, behaves as described, validation and error paths handled, relevant tests
pass, and the change is committed with a meaningful message.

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

Local note: on this machine `/usr/local/bin/dotnet` is an old x64 install; use
`/usr/local/share/dotnet/dotnet` (arm64, has SDK 10) or fix the symlink.

# AI log

How AI was used on this project, what it contributed, where it was corrected, and how its
output was verified.

## Tools

- **Claude Code** (Claude Opus 5.5) in the Claude desktop app: planning, code generation,
  running builds and checks, browser verification of the UI.

## Working agreement

The AI works in small vertical slices and stops after each one. It presents options with
a recommendation for open decisions and does not choose for the developer. Everything it
produces is reviewed by the developer before commit (see [CLAUDE.md](CLAUDE.md)).

## Contributions

| Area | AI contribution | Developer role |
|---|---|---|
| Planning | Implementation plan: repo structure, data model, API contract, slices, testing approach, risks | Reviewed and approved the plan |
| Open decisions | Options and trade-offs for map library, controllers vs minimal APIs, validation, environment and tooling | Made every choice (see [DECISIONS.md](DECISIONS.md)) |
| Slice 0 | CLAUDE.md updates recording the resolved decisions | Wrote the entity configuration and validation conventions |
| Slice 1 | Scaffold: docker-compose, .NET API, EF model, migration, seed, Vue app, README | Reviewed and committed (`cc250c8`) |
| Slice 2 | Manufacturer model, CRUD API, ProblemDetails handling, integration tests; interviewed the developer on open data-model, error-shape and test-isolation questions | Made each of those choices; review pending |

## Corrections and redirections

| What the AI proposed | What happened | Outcome |
|---|---|---|
| Validation: "DataAnnotations on DTOs + service rules" | Developer replaced it with a fuller convention covering Fluent API-only EF configuration, DTO annotations, service rules and DB integrity | Adopted. The AI suggested two refinements (shared max-length constants; 409 for founded-year conflicts), which are recorded for review |
| Frontend tooling: ESLint + Prettier only | Developer chose to add Vitest | Adopted |
| AI was going to pick environment defaults on its own | Developer asked to be interviewed until we agreed | Docker Desktop, Node 24, SQL Server 2022, dev credentials and Scalar were each decided by the developer |
| First EF migration named with the generic `InitialCreate` | Developer flagged that migration names should describe the change | Reverted and re-generated as `AddManufacturers` (same schema and seed) before the first commit; verified that a fresh API run applies it |

## Issues the AI caught

- The original CLAUDE.md implied the "release year >= founded year" rule could be a DB
  CHECK constraint; SQL Server cannot do this across tables. Moved to service-layer only.
- `CLAUDE.MD` filename casing (would not load on case-sensitive file systems) and a
  Markdown formatting glitch.
- `global.json` placed in `backend/` would be ignored by commands run from the repo
  root; moved to the root.

## AI mistakes caught by tooling or verification

- A Vitest mock without type parameters failed oxlint; fixed.
- The first SQL Server image pull happened with the disk almost full; the container then
  failed with "sqlservr.sfp is invalid". The image was deleted and re-pulled.
- A `[Produces("application/json")]` attribute on the controller made automatic
  validation 400s return `application/json` instead of `application/problem+json`. Caught
  by an integration test; attribute removed and the rule added to CLAUDE.md.
- Used the parameterless `MsSqlBuilder` constructor, which is obsolete in Testcontainers
  4.17; caught by a compiler warning and replaced.

## Verification

| Slice | Verified by AI | Verified by developer |
|---|---|---|
| 1 | API build (0 warnings); frontend lint, type-check, build, 3 unit tests; `GET /api/manufacturers` direct and via proxy; page rendered in browser; error state with API stopped | Reviewed and committed |
| 2 | Build (0 warnings); 8 API integration tests pass with the dev database stopped (proves they use their own container); migration applied to the existing dev database; manual curl checks of 400 / 409 / 404 / malformed JSON; frontend type-check and tests | Pending review |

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
| Slice 2 | Manufacturer model, CRUD API, ProblemDetails handling, integration tests; interviewed the developer on open data-model, error-shape and test-isolation questions | Made each of those choices; reviewed and committed (`66a0337`) |
| Slice 3 | Manufacturer UI (list, create/edit form, delete), error mapping, camelCase error keys in the API, frontend tests; interviewed the developer on error keys, browser validation, test scope and styling | Made each of those choices; asked about Orval; fixed route-param reloading; committed (`65b617b`) |
| Slice 4 | Console model, CRUD API, cross-entity rules (delete blocked, founded-year edit, release year vs founded year, moving consoles), seed consoles, 13 new integration tests; interviewed the developer on units sold, fields, release-year meaning and moving consoles | Made each of those choices; found the FK race; committed (`8b7f050`) |
| Slice 5 | Console UI (list, form with manufacturer dropdown, delete); `useEditPage` composable with the manufacturer page moved onto it; table scrolling on narrow screens; 10 new frontend tests; interviewed the developer on shared page logic, units-sold input and dropdown labels | Made each of those choices; committed (`99e331c`) |
| Slice 6 | Server-side search, filter and whitelisted sort on both lists; URL-synced search box, manufacturer filter and sortable headers; 12 API and 11 frontend tests; interviewed the developer on search scope, manufacturer filter, where the whitelist lives and UI behaviour | Made each of those choices; found two silent failures on the console list (invalid filter value, failed filter load); committed (`b664bbc`) |
| Slice 7 | Map endpoint with console counts, Leaflet map page with fitted view, popups linking to the filtered console list, 2 API and 4 frontend tests; interviewed the developer on the count query, popup content, initial view and test scope | Asked why the projection count was recommended before choosing it; review pending |

## Corrections and redirections

| What the AI proposed | What happened | Outcome |
|---|---|---|
| Validation: "DataAnnotations on DTOs + service rules" | Developer replaced it with a fuller convention covering Fluent API-only EF configuration, DTO annotations, service rules and DB integrity | Adopted. The AI suggested two refinements (shared max-length constants; 409 for founded-year conflicts), which are recorded for review |
| Frontend tooling: ESLint + Prettier only | Developer chose to add Vitest | Adopted |
| AI was going to pick environment defaults on its own | Developer asked to be interviewed until we agreed | Docker Desktop, Node 24, SQL Server 2022, dev credentials and Scalar were each decided by the developer |
| Error keys: fix casing in the API or the frontend | Developer asked whether Orval would solve it | AI explained Orval cannot change runtime error keys; developer chose the API fix and deferred Orval to next steps |
| Edit page loaded data in `onMounted` | Developer review found stale values when the route ID changes | Watcher, stale-response guard and keyed form added; regression-tested |
| Console list parsed `manufacturerId` and dropped invalid values | Developer review found `?manufacturerId=abc` showed the unfiltered list instead of the API's 400 | Value now passed through raw like `sort`/`dir`, so the 400 is shown; page test added |
| Manufacturer filter options failed silently | Developer review found a failed load left only "All manufacturers" with no explanation | Non-blocking "Filter unavailable" message linked to the select; page test added |
| Map counts: AI recommended a projection `Count()` against the documented "one grouped query" | Developer asked for the reasoning | AI explained both run one SQL statement (no N+1) and the projection needs less code; developer chose it, CLAUDE.md/DECISIONS reworded to "one query (no N+1)", SQL confirmed in the log |
| Console save had an FK race | Developer review found the race could return 500 | FK violations map to 409; cross-table year-rule race accepted for this scope |
| First EF migration named with the generic `InitialCreate` | Developer flagged that migration names should describe the change | Reverted and re-generated as `AddManufacturers` (same schema and seed) before the first commit; verified that a fresh API run applies it |

## Issues the AI caught

- Validation error keys were PascalCase while request bodies are camelCase; raised as a
  slice 3 decision and fixed in the API.
- The developer's own API process predated the error-key change; flagged before browser
  verification instead of testing against the stale contract.

- The original CLAUDE.md implied the "release year >= founded year" rule could be a DB
  CHECK constraint; SQL Server cannot do this across tables. Moved to service-layer only.
- `CLAUDE.MD` filename casing (would not load on case-sensitive file systems) and a
  Markdown formatting glitch.
- `global.json` placed in `backend/` would be ignored by commands run from the repo
  root; moved to the root.

## AI mistakes caught by tooling or verification

- Wrote a test asserting on seed data, which the agreed testing rule forbids; caught on
  self-review before running and removed (seed data checked manually instead).

- A Vitest mock without type parameters failed oxlint; fixed.
- The first SQL Server image pull happened with the disk almost full; the container then
  failed with "sqlservr.sfp is invalid". The image was deleted and re-pulled.
- A `[Produces("application/json")]` attribute on the controller made automatic
  validation 400s return `application/json` instead of `application/problem+json`. Caught
  by an integration test; attribute removed and the rule added to CLAUDE.md.
- Bound the dropdown placeholder with `:value="null"`; Vue then omits the `value`
  attribute, so the option's value is its label and `required` would not block an empty
  choice. Caught by a component test; changed to `value=""` with a native-validity test.
- Assumed query-string validation keys would be camelCase like body keys; they came back
  as `Search` / `ManufacturerId`. Caught by an integration test; fixed with explicit
  `[FromQuery(Name = …)]` names.
- Added a route-path guard to the list composable against a reload while navigating
  away. A mutation check (test still green without it) showed Vue unmounts the page
  first, so the guard was removed and the test kept.
- Used the parameterless `MsSqlBuilder` constructor, which is obsolete in Testcontainers
  4.17; caught by a compiler warning and replaced.

## Verification

| Slice | Verified by AI | Verified by developer |
|---|---|---|
| 1 | API build (0 warnings); frontend lint, type-check, build, 3 unit tests; `GET /api/manufacturers` direct and via proxy; page rendered in browser; error state with API stopped | Reviewed and committed |
| 2 | Build (0 warnings); 8 API integration tests pass with the dev database stopped (proves they use their own container); migration applied to the existing dev database; manual curl checks of 400 / 409 / 404 / malformed JSON; frontend type-check and tests | Reviewed and committed |
| 3 | 8 API tests (camelCase keys); 12 frontend tests, lint, type-check, build; in the browser: list, create, server field error (future year), 409 general message, edit, delete with confirm, edit of unknown id | Reviewed and committed |
| 4 | 21 API integration tests; `AddConsoles` applied to the dev database; manual checks on seed data: console list, delete Nintendo → 409, Sega founded 1990 → 409 naming Mega Drive, NES release 1850 → 400 `releaseYear`, unknown manufacturer → 400 `manufacturerId` | Reviewed and committed |
| 5 | 24 frontend tests (manufacturer page test unchanged after the refactor), lint, type-check, build; in the browser: console list with formatted units, empty manufacturer blocked natively, release year before founded year → field error, create, move to another manufacturer, delete; delete Nintendo → 409 message; no horizontal page scroll at phone width | Reviewed and committed |
| 6 | 33 API tests (search trims and ignores case, `_` matched literally, filter + sort order, unknown `sort`/`dir`/bad `manufacturerId`/long search → field-keyed 400); 35 frontend tests, lint, type-check, build; in the browser: header sort toggling with URL, debounced search, manufacturer filter and empty state, reload keeps state, back restores search, `?sort=bogus` shows the API message, phone width; after review fixes, 37 frontend tests, with both new page tests checked to fail against the previous behaviour | Reviewed and committed |
| 7 | 35 API tests (counts incl. zero, count follows a moved console); 41 frontend tests, lint, type-check, build (marker images inlined); SQL log shows one statement with a COUNT subquery; in the browser: four markers with icons, tiles and OSM attribution, popup text, console link routes in-app to the filtered list, map re-renders after nav/back, phone width | Pending review |

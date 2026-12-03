# AI log

How AI was used on this project, what it contributed, where it was corrected, and how its
output was verified.

## Summary

Claude Code helped draft the plan and implement most of the code, tests and docs. I used
it as an architecture sounding board: to challenge assumptions, compare trade-offs and
surface possible bottlenecks. I recorded key decisions in [DECISIONS.md](DECISIONS.md)
and revisited them as implementation exposed new constraints. For most planning decisions
I accepted the recommended option after weighing the trade-offs, and asked for the
reasoning where I wasn't convinced. Most of my pushback came in reviewing the code, where
I found the failure paths listed under corrections below.

Builds, lint, integration tests against SQL Server, frontend tests and browser checks
were used across the slices. The log distinguishes checks run by AI from developer
review and records selected corrections rather than every interaction.

## Tools

- **Claude Code:** planning, trade-off exploration, code and test generation, and checks.
- **GitHub Copilot CLI:** coding questions, code review and follow-up fixes, prompted by
  me. In reviews I asked it to challenge the code, not to confirm it: to look for failure
  paths, races and stale state. I then checked each finding against the code myself.
  Where this log says "developer review", it means this review: mine, done with Copilot
  CLI as a challenger.
- **Claude in a separate fresh-context session:** a second code review without the
  earlier conversation.

## Working agreement

The AI works in small vertical slices and stops after each one. It presents options with
a recommendation for open decisions and does not choose for the developer. Everything it
produces is reviewed before commit (see [CLAUDE.md](CLAUDE.md)). The slices are also
meant to be considered together in a feature PR, adding an integration-level review.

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
| Slice 7 | Map endpoint with console counts, Leaflet map page with fitted view, popups linking to the filtered console list, 2 API and 4 frontend tests; interviewed the developer on the count query, popup content, initial view and test scope | Asked why the projection count was recommended before choosing it; committed (`d6ebcfc`) |
| Slice 8 | README features, API table, key decisions, known limitations and prioritised next steps; this summary; fresh-clone run-through against an empty database | Chose the README depth, next-steps format, run-through method and summary style; asked for the decision-patterns review and the note on accepted recommendations; reviewed and committed (`2cc1db5`) |
| Final review | Reviewed the code against SOLID and scalability; a fresh-context session walked me through the code | Ran a final review of all slices before submitting; chose which findings to fix and which to document (the last five rows of the corrections table); committed (`e59680a`) |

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
| Routing errors (unmatched route 404, wrong method 405) returned empty bodies, breaking "every error is ProblemDetails" | Found in my final review of all slices, during the fresh-context walkthrough | `UseStatusCodePages` added; 3 integration tests, checked to fail before the fix |
| The UI showed a blank page for an address no route matches (e.g. `/consoles/abc`) | Found while I checked the 404 fix by hand in the browser | Catch-all route with a "Page not found" page; router test added |
| Manufacturers were loaded as entities and mapped in memory, while consoles were projected in SQL | Raised in my final review of all slices; the AI first made manufacturers project too, and I asked whether that made the code harder to read | Reverted: both approaches send the same SQL for manufacturers, so `From` stays. Agreed a rule (project only when a query needs another table, a calculated value or a few columns) and added it to CLAUDE.md and DECISIONS.md |
| Services read `DateTime.UtcNow` directly for the future-year rule | Found in my final review of all slices | `TimeProvider` injected; no behaviour change |
| No service interfaces; exceptions for business errors; dropdowns load every manufacturer | Raised in my final review of all slices | Kept, with the reasoning and trade-offs added to DECISIONS.md and the README limitations |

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
| 7 | 35 API tests (counts incl. zero, count follows a moved console); 41 frontend tests, lint, type-check, build (marker images inlined); SQL log shows one statement with a COUNT subquery; in the browser: four markers with icons, tiles and OSM attribution, popup text, console link routes in-app to the filtered list, map re-renders after nav/back, phone width | Reviewed and committed |
| 8 | Fresh clone of `d6ebcfc` into an empty folder, new empty DB volume, README steps only: SQL healthy in ~20 s, all migrations and seed applied, UI lists seed data, search and map work, Scalar lists the map endpoint, README test commands pass (35 API, 41 frontend, lint, type-check). Only deviation: Vite took port 5174 because the developer's own Vite held 5173 | Ran the app on my own machine and tested it manually end to end; reviewed the docs |
| Final review | 38 API tests (3 new for routing 404/405 ProblemDetails, failing before the fix); 45 frontend tests (4 new for the not-found route), lint, type-check; `/consoles/abc` shows "Page not found" in the browser | Reviewed and committed |

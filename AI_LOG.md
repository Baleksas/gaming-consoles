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

The AI worked in small vertical slices and stopped after each one for my review; the
working rules are in [CLAUDE.md](CLAUDE.md). This log records selected corrections, not
every interaction.

## Tools

- **Claude Code:** planning, trade-off exploration, code and test generation, and checks.
- **GitHub Copilot CLI:** coding questions, code review and follow-up fixes, prompted by
  me. In reviews I asked it to challenge the code, not to confirm it: to look for failure
  paths, races and stale state. I then checked each finding against the code myself.
  Where this log says "developer review", it means this review: mine, done with Copilot
  CLI as a challenger.
- **Claude in a separate fresh-context session:** a second code review without the
  earlier conversation, and a quiz on the code: it picked the places that carry the key
  decisions, and I was prompted to explain each one and why it was made.

## Contributions

| Area | AI contribution | Developer role |
|---|---|---|
| Planning | Implementation plan: repo structure, data model, API contract, slices, testing approach, risks | Reviewed and approved the plan |
| Open decisions | Options and trade-offs for map library, controllers vs minimal APIs, validation, environment and tooling | Made every choice (see [DECISIONS.md](DECISIONS.md)) |
| Before coding | CLAUDE.md updates recording the resolved decisions | Wrote the entity configuration and validation conventions |
| Slice 1 | Scaffold: docker-compose, .NET API, EF model, migration, seed, Vue app | Reviewed and committed (`cc250c8`) |
| Slice 2 | Manufacturer CRUD API, ProblemDetails errors, integration tests | Reviewed and committed (`66a0337`) |
| Slice 3 | Manufacturer UI, error mapping, frontend tests | Fixed route-param reloading; committed (`65b617b`) |
| Slice 4 | Console CRUD API with cross-entity rules, seed consoles | Found the FK race; committed (`8b7f050`) |
| Slice 5 | Console UI, shared `useEditPage` composable | Reviewed and committed (`99e331c`) |
| Slice 6 | Server-side search, filter and sort on both lists, synced to the URL | Found two silent failures on the console list; committed (`b664bbc`) |
| Slice 7 | Map endpoint with console counts, Leaflet map page | Asked why the projection count was recommended before choosing it; committed (`d6ebcfc`) |
| Slice 8 | README, fresh-clone run-through against an empty database | Reviewed and committed (`2cc1db5`) |
| Final review | Reviewed the code against SOLID and scalability; a fresh-context session walked the developer through the code | Chose which findings to fix and which to document (the rows marked "final review" below); committed (`e59680a`) |
| Last touch | Reviewed the submission against the brief; proposed options for success messages; a short UX review | Prioritised presentation (README screenshots, code tour), chose the shared-notice option, kept two of six UX ideas and moved the rest to next steps; committed (`9152977` and the `feat(ui)` commit after it) |

## Corrections and redirections

| What the AI did | What happened | Outcome |
|---|---|---|
| Validation: "DataAnnotations on DTOs + service rules" | Developer replaced it with a fuller convention covering Fluent API-only EF configuration, DTO annotations, service rules and DB integrity | Adopted. The AI suggested two refinements (shared max-length constants; 409 for founded-year conflicts), both adopted (see CLAUDE.md) |
| AI was going to pick environment defaults on its own | Developer asked to be interviewed until we agreed | Docker Desktop, Node 24, SQL Server 2022, dev credentials and Scalar were each decided by the developer |
| Error keys: fix casing in the API or the frontend | Developer asked whether Orval would solve it | AI explained Orval cannot change runtime error keys; developer chose the API fix and deferred Orval to next steps |
| Edit page loaded data in `onMounted` | Developer review found stale values when the route ID changes | Watcher, stale-response guard and keyed form added; regression-tested |
| Console list parsed `manufacturerId` and dropped invalid values | Developer review found `?manufacturerId=abc` showed the unfiltered list instead of the API's 400 | Value now passed through raw like `sort`/`dir`, so the 400 is shown; page test added |
| Manufacturer filter options failed silently | Developer review found a failed load left only "All manufacturers" with no explanation | Non-blocking "Filter unavailable" message linked to the select; page test added |
| Map counts: AI recommended a projection `Count()` against the documented "one grouped query" | Developer asked for the reasoning | AI explained both run one SQL statement (no N+1) and the projection needs less code; developer chose it, CLAUDE.md/DECISIONS reworded to "one query (no N+1)", SQL confirmed in the log |
| Console save had an FK race | Developer review found the race could return 500 | FK violations map to 409; cross-table year-rule race accepted for this scope |
| First EF migration named with the generic `InitialCreate` | Developer flagged that migration names should describe the change | Reverted and re-generated as `AddManufacturers` (same schema and seed) before the first commit; verified that a fresh API run applies it |
| Routing errors (unmatched route 404, wrong method 405) returned empty bodies, breaking "every error is ProblemDetails" | Found in the developer's final review of all slices, during the fresh-context walkthrough | `UseStatusCodePages` added; 3 integration tests, checked to fail before the fix |
| The UI showed a blank page for an address no route matches (e.g. `/consoles/abc`) | Found in the final review, while the developer checked the 404 fix by hand in the browser | Catch-all route with a "Page not found" page; router test added |
| Manufacturers were loaded as entities and mapped in memory, while consoles were projected in SQL | Raised in the developer's final review of all slices; the AI first made manufacturers project too, and the developer asked whether that made the code harder to read | Reverted: both approaches send the same SQL for manufacturers, so `From` stays. Agreed a rule (project only when a query needs another table, a calculated value or a few columns) and added it to CLAUDE.md |
| Services read `DateTime.UtcNow` directly for the future-year rule | Found in the developer's final review of all slices | `TimeProvider` injected; no behaviour change |

## Issues the AI caught

- Validation error keys were PascalCase while request bodies are camelCase; raised as a
  decision and fixed in the API.
- The original CLAUDE.md implied the "release year >= founded year" rule could be a DB
  CHECK constraint; SQL Server cannot do this across tables. Moved to service-layer only.

## AI mistakes caught by tooling or verification

- Wrote a test asserting on seed data, which the agreed testing rule forbids; caught by
  the AI reviewing its own code before running it, and removed.
- A `[Produces("application/json")]` attribute on the controller made automatic
  validation 400s return `application/json` instead of `application/problem+json`. Caught
  by an integration test; attribute removed and the rule added to CLAUDE.md.
- Bound the dropdown placeholder with `:value="null"`; Vue then omits the `value`
  attribute, so the option's value is its label and `required` would not block an empty
  choice. Caught by a component test; changed to `value=""` with a native-validity test.
- Assumed query-string validation keys would be camelCase like body keys; they came back
  as `Search` / `ManufacturerId`. Caught by an integration test; fixed with explicit
  `[FromQuery(Name = …)]` names.

## Verification

- **Every slice:** the AI ran the build, lint, type-check and tests, and checked the
  changed behaviour in the browser or with curl; I reviewed the code and the behaviour
  before committing.
- **Fresh clone:** before submitting, the AI cloned the repo into an empty folder with an
  empty database and followed only the README steps; everything ran and all tests passed.
  I then ran the app on my machine and tested it end to end.
- **Final state:** 38 API integration tests and 49 frontend tests pass, plus lint and
  type-check. The tests added for the filter and routing fixes were checked to fail before
  the fix.

# Decisions

Technical and architectural decisions, the alternatives considered, and why. Coding
conventions that follow from these live in [CLAUDE.md](CLAUDE.md).

## Patterns and assumptions

Looking back over the tables below, a few patterns recur:

- **Make failures explicit.** Deleting a manufacturer with consoles returns 409 instead
  of cascading. An unknown sort key returns 400 instead of silently using a default. A
  foreign-key race returns 409 instead of 500. The two bugs found in the Slice 6 review
  were also silent failures.
- **Scope automatic changes.** Migrations run automatically only in Development.
- **Small data, one client.** "At this size" justifies no pagination, `LIKE` search,
  free-text country and hand-written API types. The README's next steps cover what changes
  when that stops being true.
- **One user at a time.** The FK race is handled, but the cross-table year-rule race and
  lost updates (no `RowVersion`) are accepted. Concurrency is the first next step.
- **Few dependencies.** Each library was left out because the app doesn't need what it
  is for:
  - FluentValidation: request checks are simple (required fields, lengths, ranges), and
    ASP.NET Core's built-in DataAnnotations handle them.
  - Pinia: no data is shared between pages. Each page loads its own, and list filters live
    in the URL.
  - Respawn: tests never need the database reset, because each test creates its own
    uniquely named data.
  - A Vue wrapper for Leaflet: the map is one small component, and a wrapper would be one
    more dependency to keep up to date.

  These become worth adding when the need appears: complex or conditional validation
  rules, data shared between pages, or a much larger map UI.
- **Duplicate rules only where drift is prevented.** Limits live in both DTOs and the
  database. String lengths and year limits share constants; the lat/lng ranges and
  units sold >= 0 are short literals repeated in the DTO and the CHECK. Business rules
  are not copied into TypeScript. The exception: HTML limits that mirror the API are
  copied by hand.

What I'd do differently: my reviews found stale route data, races and silent errors after
implementation. Next time, I'd ask where asynchronous work or read-then-write checks can
realistically race, and decide up front how stale results and failed dependencies should
behave. Relevant cases can become acceptance criteria without treating every operation as
a concurrency problem.
[AI_LOG.md](AI_LOG.md) records where I changed course.

## Domain and data

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Deleting a manufacturer with consoles is blocked (FK `Restrict`, 409) | Cascade delete; set FK to null | Silent cascades destroy data; the user resolves the dependency explicitly. |
| Console name unique per manufacturer: service pre-check + unique index on `(ManufacturerId, Name)`; index violations mapped to 409 | Service check only | The index is the last line of defence and catches races the pre-check misses. |
| Units sold >= 0 and lat/lng ranges: DTO `[Range]` + DB CHECK | One of the two | Deliberate defence in depth: clear 400 messages plus protected persisted data. |
| Release year >= manufacturer's founded year: service layer only | Trigger; UDF-based CHECK | SQL Server CHECK constraints cannot reference another table; triggers/UDF checks are fragile and hard to test. Also checked when a manufacturer's founded year is edited. **Concurrency limitation:** simultaneous console writes and founded-year edits can race; accepted for this scope. |
| FK races map to 409 | Generic 500 | The request was valid when checked but lost a race. |
| HQ latitude/longitude required on every manufacturer | Optional coordinates | Every manufacturer appears on the map; no nullable handling in the API, UI or map endpoint. Coordinates are entered manually. |
| Years: static range 1850–2100 (DTO + CHECK); no future years (service) | Static range only; CHECK using `GETDATE()` | A CHECK with `GETDATE()` is non-deterministic and only evaluated on write. The same rules apply to console release year. |
| Country stored as free text | ISO 3166 code | Display only; nothing filters or groups by country. |
| Text inputs trimmed in the service; whitespace-only rejected; name uniqueness ignores case (SQL Server's default collation) | Store as sent | Stops `" Sega"`, `"Sega"` and `"sega"` becoming different manufacturers. |
| Console fields: name, manufacturer, release year, units sold only | Adding a type (home/handheld) | Covers every rule in the brief; more is speculative. |
| Units sold: exact count (`bigint`), required, >= 0 | Optional (unknown); millions as decimal | Plain integer sorting and maths. Seed figures are rounded published numbers. |
| Release year = first release in any region | North American release | One unambiguous rule; consistent with mixed regional names (NES, Mega Drive). |
| A console can move to another manufacturer via PUT; rules are re-checked | Reject a changed `manufacturerId` | PUT stays a true full replace; no special case. |
| Seed data via EF `HasData` with fixed IDs | Runtime seeder | Deterministic, lives in migrations, no extra code. |
| Migrations applied on startup in Development only | Manual `dotnet ef database update` | The app runs with one command locally; production schema changes stay an explicit step. |

## API

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Controllers | Minimal APIs (route groups, `TypedResults`) | `[ApiController]` gives automatic 400 ValidationProblemDetails and `CreatedAtAction`; most widely recognised. |
| DTOs for every request and response; one `*Request` DTO shared by POST and PUT | Exposing entities; separate create/update DTOs | Schema can evolve without breaking the contract; PUT is a full replace, so two identical classes would be noise. |
| EF configuration with Fluent API only (`IEntityTypeConfiguration<T>`) | Mapping attributes on entities | Keeps persistence concerns in one place per entity, out of the domain model. |
| Input validation with DataAnnotations on DTOs; domain rules in services | FluentValidation | No extra dependency; integrates with `[ApiController]`; DB-dependent rules belong in services either way. Max lengths are shared entity constants so DTO and EF config cannot drift. |
| Services report rule failures by throwing our own exceptions (not found, conflict, validation); one global handler turns them into ProblemDetails | Returning a result object (success or error) from each service method; services returning HTTP results directly | One handler gives every error the same shape, and no controller can forget to handle an error. The downsides: you can't see from a method's signature which errors it can throw, and throwing is slow. Speed would only matter at thousands of errors a second, which won't happen here. |
| Service-level 400s use field-keyed `ValidationProblemDetails` | Plain ProblemDetails | Same shape as DataAnnotations errors: the UI has one code path and can show messages next to fields. |
| Status codes: 201 + Location, 204 update/delete, 400 validation, 404, 409 conflict | – | Standard REST semantics. Unknown `manufacturerId` in a console body is 400 (404 is for the URL resource). A founded-year edit that would invalidate consoles is 409 (valid alone, conflicts with existing data). |
| Server-side search and sort; sort column whitelisted; unknown column returns 400 | Client-side filtering; silent fallback to default sort | Scales better, avoids unsafe dynamic sorting; a silent fallback hides client bugs. |
| List query contract: `search`, `sort`, `dir` (`asc`/`desc`), plus `manufacturerId` on consoles; sort keys are the DTO JSON names; default `name` asc with `id` as tiebreak | `sort=-name`; free-form column names | Plain, self-describing params; JSON names mean the client sorts by the fields it already sees; the tiebreak makes order stable. |
| Console search matches the name only, with a separate `manufacturerId` filter; manufacturer search matches name, country or HQ city | One box over console and manufacturer name; both | The filter is exact and lets the map link to a manufacturer's consoles; text columns are cheap to search at this size. |
| Sort whitelist as a per-service dictionary of key → ordering expression; unknown `sort`/`dir` throws `DomainValidationException` | `[AllowedValues]` on a query DTO | One source of truth for allowed keys and how they sort; attribute arguments must be literals, so the list would be duplicated. Same field-keyed 400 shape either way. |
| Query DTO properties named with `[FromQuery(Name = "…")]` | Rely on default binding names | The JSON metadata provider only camelCases body keys; explicit names keep query error keys (`search`, `manufacturerId`) consistent with body errors. |
| Dedicated map endpoint with console counts in one query | Reusing list endpoints | No N+1; map data always comes from the API. |
| Map counts via a `m.Consoles.Count()` projection | Explicit LEFT JOIN + GROUP BY in LINQ; two queries joined in memory | One SQL statement with a correlated COUNT (checked in the SQL log), which SQL Server plans like a join + aggregate. Zero counts need no null handling; GROUP BY in LINQ is more code for the same plan, and two queries add a round trip. Earlier wording said "grouped query"; the intent was no N+1. |
| OpenAPI document + Scalar UI, Development only | `.http` file only; Swashbuckle | Browsable API for reviewers with one small package; Swashbuckle is no longer in the templates. |
| One API project with folders; services use `DbContext` directly | Clean Architecture projects; repository/unit of work | Layers and repositories over EF are ceremony at this size. |
| No interfaces for services: controllers get `ConsoleService` itself through dependency injection, not an `IConsoleService` | An interface for every service (the dependency inversion principle from SOLID) | An interface is useful when you need to swap the real class for another one: a fake in unit tests, or a second implementation. Neither happens here. Tests run the real API against a real database, and each service has one implementation. Interfaces wouldn't make the app faster or let it handle more data; they would only add a file per service. If a swap is ever needed, adding the interface then is quick, and the IDE does most of it. |
| Build DTOs inside the database query (a projection with `Select`) only when the query needs it: data from another table, a calculated value such as a count, or a few columns of a wide table. Otherwise load the row and convert it with `From` | Project every query, for consistency | Consoles project because they need the manufacturer's name from another table, and the map projects because it needs a count. A manufacturer DTO is its whole row from one table, so both approaches send the same SQL and `From` is easier to read. I tried projecting manufacturers too in the final review, then went back to `From`: the extra code bought consistency but nothing else. The rule is in CLAUDE.md. |
| Services get the current year from an injected clock (`TimeProvider`) | Calling `DateTime.UtcNow` directly | This is the standard .NET approach since .NET 8. A test can swap in a fixed date (for example New Year's Eve) without changing the services. |
| A URL that doesn't exist (404) or the wrong HTTP method (405) also returns ProblemDetails, via `UseStatusCodePages` | Leave those responses with an empty body | These errors happen before any controller runs, so our error handler never sees them. Without this, the API would break its own rule that every error has the same shape. |

## Frontend

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Map: Leaflet 1.9 used directly with OpenStreetMap tiles | `@vue-leaflet/vue-leaflet`; MapLibre GL; Mapbox / Google Maps | No API keys or billing; one small component avoids depending on a wrapper with uncertain maintenance. Mapbox/Google need keys. |
| Vite dev proxy for `/api` | CORS on the API | Same-origin in development; no CORS configuration. |
| Tooling: TypeScript, Vue Router, ESLint, Prettier, Vitest | No Vitest; no lint tooling | Chosen by the developer to allow unit tests of frontend logic. |
| No Pinia, no UI component library, hand-written DTO types | Pinia; component kit; OpenAPI client generation (e.g. Orval) | Not needed at this size: about seven types and a dozen functions. Orval was reconsidered in slice 3 and deferred to next steps: it would not fix error-key casing (runtime data), adds a generation step, and .NET 10's OpenAPI describes numbers as integer-or-string, which needs extra configuration. |
| Validation error keys are camelCase JSON names, fixed in the API | Normalise keys in the frontend | The contract is consistent for any client, not just this UI. |
| Browser validation via HTML attributes only; API is the source of truth | Server only; full TypeScript re-implementation | Instant feedback for shape errors without duplicating business rules that could drift. |
| Hand-written CSS | Pico.css (classless) | No dependency; a plain look is enough for the brief. |
| Create/edit page logic (route-id watch, stale-response guard, save, error mapping) in a `useEditPage` composable | Copy the logic per page; generic page component | Introduced when the second edit page arrived; the subtle route-reuse logic lives in one tested place while pages keep their own template and mapping. |
| List state (search, filters, sort) lives in the URL via `router.replace`, in a `useListQuery` composable | Component state only; `router.push` per change | Refresh, back and shared links keep the view; replace avoids one history entry per keystroke. |
| Live search (300 ms debounce) and sorting by clicking column headers with `aria-sort` | Search button; sort selects | Fewest controls; the debounce limits requests and the stale-response guard keeps results in order. |
| Map popup: name, location, founded year and a console-count link to `/consoles?manufacturerId=…`, built from DOM nodes | HTML string popup; details only; list of console names | Links the map to the filtered list; `textContent` means data can't inject markup; console names would bloat the DTO. |
| Initial map view fits all markers (padding, max zoom 6); world view when empty | Fixed world view | Adapts to the data; the cap stops one manufacturer zooming to street level. |
| Map tests: popup builder unit tests; Leaflet rendering checked in the browser | Mounting real Leaflet in jsdom | jsdom has no layout, so a mounted-map test would be brittle for little gain. |
| Units sold: exact integer input, thousands separators in the list only | Formatted input; input in millions | The API stores an exact count; a plain number input keeps native validation and avoids parsing locale-formatted text. |
| Manufacturer dropdown shows "Name (founded YYYY)" | Name only | Makes the release-year rule visible before submitting without duplicating it in TypeScript. |
| An address that matches no page (e.g. `/consoles/abc`) shows a "Page not found" page | Leave Vue Router's blank page | A blank page looks broken; the page links back to the lists. |
| Frontend tests: logic unit tests + one component test per form, plus page and router tests for bugs found in review | Logic only; none | Covers the error mapping and the form contract (payload, error display) cheaply; each fixed bug keeps a test. |

## Environment and tooling

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| .NET 10 LTS, pinned by `global.json` at the repo root | Newer STS SDK | LTS; root placement so commands run from the root use the pinned SDK. |
| Node 24 LTS (`.nvmrc`) | Node 22 LTS | Current LTS. |
| SQL Server `2022-latest` image | `2025-latest` | Most proven with EF Core; no 2025 features needed. Runs under Rosetta on Apple Silicon. |
| Docker Desktop | OrbStack; Colima | What most reviewers have. |
| Fixed, documented dev-only SA password committed | `.env` + user-secrets | Zero setup for the reviewer; never reused elsewhere. |
| Exact NuGet versions; npm versions locked by `package-lock.json`; `dotnet-ef` as a repo-local tool | Floating versions; global tool | Reproducible restores and tooling. |
| API on plain HTTP locally (port 5080) | HTTPS dev certificate | Simpler proxy setup; local only. |

## Testing

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Backend integration tests via `WebApplicationFactory` + Testcontainers SQL Server | EF InMemory; SQLite in-memory | InMemory enforces no constraints; SQLite raises different error codes, so the unique-index → 409 mapping would go untested. Docker is already required. |
| One container per test run; each test creates uniquely named data | Respawn reset between tests; database per test class | Fast, no extra package, and tests never depend on seed data. |

## Workflow

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Conventional Commits with a "why" body; one commit per slice; `Co-Authored-By` trailer when AI wrote code | Plain imperative messages; no AI trailer | Scannable history; AI involvement visible per commit as well as in AI_LOG.md. |

## Out of scope

Authentication, pagination, optimistic concurrency, CI/CD, full-stack containerisation,
i18n, geocoding (HQ coordinates entered manually). Listed as next steps.

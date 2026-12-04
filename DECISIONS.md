# Decisions

Technical and architectural decisions, the alternatives considered, and why. Coding
conventions that follow from these live in [CLAUDE.md](CLAUDE.md).

## Patterns and assumptions

Looking back over the tables below, a few patterns recur:

- **Make failures explicit.** Deleting a manufacturer with consoles returns 409 instead
  of cascading. An unknown sort key returns 400 instead of silently using a default. A
  foreign-key race returns 409 instead of 500. Two bugs I found in review were silent
  failures too: a bad filter value showed the full list, and a failed filter load showed
  nothing.
- **Nothing automatic in production.** Migrations run on startup only in Development.
- **Small data, one client.** The app assumes a few dozen rows and one UI. That's why
  there's no pagination, search uses `LIKE`, country is free text and API types are
  hand-written. The README's next steps cover what changes when that stops being true.
- **One user at a time.** The FK race is handled, but the cross-table year-rule race and
  lost updates (no `RowVersion`) are accepted. Concurrency is the first next step.
- **Few dependencies.** FluentValidation, Pinia, Respawn and a Vue wrapper for Leaflet
  were left out because the app doesn't need what they are for. They become worth adding
  when the need appears: complex or conditional validation rules, data shared between
  pages, or a much larger map UI.
- **Duplicate rules only where drift is prevented.** Limits live in both DTOs and the
  database. String lengths and year limits share constants; the lat/lng ranges and
  units sold >= 0 are short literals repeated in the DTO and the CHECK. Business rules
  are not copied into TypeScript. The exception: HTML limits that mirror the API are
  copied by hand.

## Looking back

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
| Release year >= manufacturer's founded year: service layer only | Trigger; UDF-based CHECK | SQL Server CHECKs can't read another table, and triggers are hard to test. Also checked when a founded year is edited. Concurrent edits can race (see the README's limitations). |
| A console saved while its manufacturer is being deleted gets 409 | Generic 500 | The request was valid when checked; it lost a race, so it's a conflict, not a server error. |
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
| DTOs for every request and response; one `*Request` DTO shared by POST and PUT | Exposing entities; separate create/update DTOs | The database can change without changing the API; PUT is a full replace, so two identical classes would be noise. |
| Input validation with DataAnnotations on DTOs; domain rules in services | FluentValidation | No extra dependency; integrates with `[ApiController]`; DB-dependent rules belong in services either way. Max lengths are shared entity constants so DTO and EF config cannot drift. |
| Services report rule failures by throwing our own exceptions (not found, conflict, validation); one global handler turns them into ProblemDetails | Returning a result object (success or error) from each service method; services returning HTTP results directly | One handler gives every error the same shape, and no controller can forget to handle an error. The downsides: you can't see from a method's signature which errors it can throw, and throwing is slow. Speed would only matter at thousands of errors a second, which won't happen here. |
| Service-level 400s use field-keyed `ValidationProblemDetails` | Plain ProblemDetails | Same shape as DataAnnotations errors: the UI has one code path and can show messages next to fields. |
| Status codes: 201 + Location, 204 update/delete, 400 validation, 404, 409 conflict | – | Standard REST semantics. Unknown `manufacturerId` in a console body is 400 (404 is for the URL resource). A founded-year edit that would invalidate consoles is 409 (valid alone, conflicts with existing data). |
| Server-side search and sort; sort column whitelisted; unknown column returns 400 | Client-side filtering; silent fallback to default sort | Scales better; the client can only sort by listed fields, never by an arbitrary column or expression; a silent fallback hides client bugs. |
| List query contract: `search`, `sort`, `dir` (`asc`/`desc`), plus `manufacturerId` on consoles; sort keys are the DTO JSON names; default `name` asc with `id` as tiebreak | A minus prefix for descending (`sort=-name`); free-form column names | Plain, self-describing params; JSON names mean the client sorts by the fields it already sees; the tiebreak makes order stable. |
| Console search matches the name only, with a separate `manufacturerId` filter; manufacturer search matches name, country or HQ city | One box over console and manufacturer name; both | The filter is exact and lets the map link to a manufacturer's consoles; text columns are cheap to search at this size. |
| Dedicated map endpoint; console counts from a `Consoles.Count()` projection in the same query | Reusing list endpoints; GROUP BY in LINQ; two queries joined in memory | No N+1: one SQL statement (checked in the SQL log). GROUP BY is more code for the same plan, and two queries add a round trip. Map data always comes from the API. |
| OpenAPI document + Scalar UI, Development only | `.http` file only; Swashbuckle | Browsable API for reviewers with one small package; Swashbuckle is no longer in the templates. |
| One API project with folders; services use `DbContext` directly | Clean Architecture projects; repository/unit of work | Layers and repositories over EF are ceremony at this size. |
| No interfaces for services: controllers get `ConsoleService` itself through dependency injection, not an `IConsoleService` | An interface for every service (the dependency inversion principle from SOLID) | An interface is useful when you need to swap the real class for another one: a fake in unit tests, or a second implementation. Neither happens here. Tests run the real API against a real database, and each service has one implementation. Interfaces would only add a file per service. If a swap is ever needed, adding the interface then is quick, and the IDE does most of it. |

## Frontend

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Map: Leaflet 1.9 used directly with OpenStreetMap tiles | `@vue-leaflet/vue-leaflet`; MapLibre GL; Mapbox / Google Maps | No API keys or billing; one small component avoids depending on a wrapper with uncertain maintenance. |
| Tooling: TypeScript, Vue Router, ESLint, Prettier, Vitest | No Vitest; no lint tooling | Vitest lets composables and error mapping be tested without a browser. |
| No Pinia, no UI component library, hand-written DTO types | Pinia; component kit; OpenAPI client generation (e.g. Orval) | Not needed at this size: about seven types and a dozen functions. Orval was deferred: it only generates types, so it couldn't fix the casing of error keys the API sends at runtime. It also adds a build step, and .NET 10's OpenAPI types numbers as integer-or-string, which needs extra setup. |
| Browser validation via HTML attributes only; API is the source of truth | Server only; full TypeScript re-implementation | Instant feedback for shape errors without duplicating business rules that could drift. |
| Create/edit page logic (route-id watch, stale-response guard, save, error mapping) in a `useEditPage` composable | Copy the logic per page; generic page component | Introduced when the second edit page arrived; the subtle route-reuse logic lives in one tested place while pages keep their own template and mapping. |
| List state (search, filters, sort) lives in the URL via `router.replace`, in a `useListQuery` composable | Component state only; `router.push` per change | Refresh, back and shared links keep the view; replace avoids one history entry per keystroke. |
| Success messages: one app-wide notice (`useNotice`) shown in `App.vue`, cleared when the next navigation starts | Router history state; staying on the edit page after saving | One mechanism for save (which navigates) and delete (which doesn't); nothing in the URL, and no message coming back on refresh. |
| Map popup: name, location, founded year and a console-count link to `/consoles?manufacturerId=…`, built from DOM nodes | HTML string popup; details only; list of console names | Links the map to the filtered list; `textContent` means data can't inject markup; console names would bloat the DTO. |
| Manufacturer dropdown shows "Name (founded YYYY)" | Name only | Makes the release-year rule visible before submitting without duplicating it in TypeScript. |
| Frontend tests: logic unit tests + one component test per form, plus page and router tests for bugs found in review | Logic only; none | Covers the error mapping and the form contract (payload, error display) cheaply; each fixed bug keeps a test. |

## Environment and tooling

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| .NET 10 LTS, pinned by `global.json` at the repo root | Newer STS SDK | LTS; root placement so commands run from the root use the pinned SDK. |
| Fixed, documented dev-only SA password committed | `.env` + user-secrets | Zero setup for the reviewer; never reused elsewhere. |

## Testing

| Decision | Alternatives considered | Reasoning |
|---|---|---|
| Backend integration tests via `WebApplicationFactory` + Testcontainers SQL Server | EF InMemory; SQLite in-memory | InMemory enforces no constraints; SQLite raises different error codes, so the unique-index → 409 mapping would go untested. Docker is already required. |
| One container per test run; each test creates uniquely named data | Respawn reset between tests; database per test class | Fast, no extra package, and tests never depend on seed data. |

## Out of scope

See the README's [next steps](README.md#next-steps).

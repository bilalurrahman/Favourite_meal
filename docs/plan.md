# Favorite Meals: technical plan

Approved 2026-12-07. `docs/tasks.md` is built from this file.

## Context

This plan covers the build of spec v1.1 (US01 search, US02 add favorite, US03 view/remove
favorites) on the stack fixed in `CLAUDE.md`: ASP.NET Core controllers on .NET 10, SQLite + Dapper,
xUnit + `WebApplicationFactory`, and React + TS + Vite with Vitest + React Testing Library.

### Findings from calling TheMealDB (2026-12-06)

- Field names are confirmed: `idMeal` (always a string), `strMeal`, `strCategory`, `strArea`,
  `strMealThumb`. Search and lookup return the same full object, plus about 50 fields we ignore.
- No match returns HTTP 200 with `{"meals":null}` from both search and lookup, as the spec says.
- **Not in spec:** lookup with a blank or non-numeric id returns `{"meals":"Invalid ID"}`, a string.
- **Not in spec:** `lookup.php?i=052772` returns `idMeal: "52772"`. Store the id from the response.
- `strArea` is `null` for some real meals. Search returns at most 25 meals. The query must be URL-encoded.

### Decisions confirmed by the spec owner

1. The `POST /api/favorites` 201 body uses the **favorite shape** (`addedAtUtc`, no `isFavorite`).
2. Two new error codes: **400 `INVALID_REQUEST`** (missing or malformed body, or a blank or
   non-numeric `mealId`) and **500 `INTERNAL_ERROR`** (unhandled exception).
3. POST **checks the local DB first**. An existing favorite returns 409 without calling TheMealDB.
4. **No router library.** The two views switch on the URL hash (`#/`, `#/favorites`).
5. **Length limits:** a `q` over 100 characters (after trimming) or a `mealId` over 10 digits
   returns 400 `INVALID_REQUEST`.

**Spec edits done in spec v1.1:** decisions 1 to 3 and 5 are in section 4 under "Additional
rules", and the `"Invalid ID"` and leading-zero behavior is in section 3.

### Defaults (approved with this plan)

- A missing `q` returns 400 `QUERY_TOO_SHORT`. The backend trims, validates, then sends the trimmed
  text upstream. `{query}` in the no-results message is the trimmed query.
- "Upstream fails" means a 5 s timeout, a network error, a non-2xx status or unreadable JSON, and
  all of these return 502. A canceled browser request is not a 502. `"Invalid ID"` from lookup
  counts as not found.
- UI text that isn't in the spec:
  - Add fails with 502: "Could not add this meal. Please try again."
  - Add returns 409: the card just shows as saved.
  - Add returns 404: "This meal is no longer available."
  - Remove fails: "Could not remove this meal. Please try again."
  - Remove returns 404: the card is removed.
  - Favorites fail to load: "Could not load your favorites. Please try again."
- A missing category or area line is left off the card. `AddedAtUtc` is written as
  `yyyy-MM-ddTHH:mm:ss.fffZ` (invariant culture), so sorting the text sorts by time.
- `/health` uses the built-in ASP.NET health checks, outside `/api` and with no new package.
- Backend on `http://localhost:5080`. Vite proxies `/api` to it, so no CORS setup is needed.

## Packages (approved)

- **Backend:** `Dapper`, `Microsoft.Data.Sqlite`. Tests add `Microsoft.AspNetCore.Mvc.Testing` on
  top of the `dotnet new xunit` template packages. No Polly or resilience package, since there are
  no retries.
- **Frontend:** what the Vite `react-ts` template installs (React, Vite, TS, its ESLint setup).
  Dev-only test packages: `vitest`, `jsdom`, `@testing-library/react`,
  `@testing-library/user-event`, `@testing-library/jest-dom`. No MSW: tests mock the `api` module.

## Project layout

```
backend/
  FavoriteMeals.slnx
  src/FavoriteMeals.Api/
    Program.cs                 DI, typed HttpClient (5 s timeout), exception handler, DB init, /health
    appsettings.json           ConnectionStrings:Favorites = "Data Source=App_Data/favorites.db";
                               TheMealDb:BaseUrl = https://www.themealdb.com/api/json/v1/1/
    Controllers/               MealsController, FavoritesController
    Contracts/                 MealResponse, FavoriteResponse, AddFavoriteRequest, ErrorResponse, ErrorCodes
    Domain/                    MealSummary (id, name, category, area, thumb), Favorite (+ AddedAtUtc)
    MealDb/                    IMealDbClient, MealDbClient, MealDbUnavailableException, private JSON DTOs
    Data/                      SqliteConnectionFactory, DatabaseInitializer, IFavoritesRepository, FavoritesRepository
    Services/                  MealSearchService, FavoritesService (+ AddFavoriteResult)
    Errors/                    ApiExceptionHandler (IExceptionHandler)
  tests/FavoriteMeals.Api.Tests/
    Infrastructure/            ApiFactory, FakeMealDbClient, FixedTimeProvider, StubHttpMessageHandler, JsonShape,
                               TestDatabase (test-only seed/read helper, parameterized SQL)
    Fixtures/                  trimmed real JSON captured 2026-12-06: search hit, meals null, "Invalid ID", lookup hit
    MealDb/MealDbClientTests.cs
    Api/SearchMealsTests.cs (US01), AddFavoriteTests.cs (US02), ViewRemoveFavoritesTests.cs (US03), SetupTests.cs
frontend/
  vite.config.ts               /api proxy to :5080; test: jsdom + setup file
  src/main.tsx, App.tsx, index.css
  src/api/api.ts, types.ts     the only place that calls fetch
  src/api/api.test.ts          api module tests with a mocked fetch
  src/hooks/useHashRoute.ts
  src/pages/SearchPage.tsx, FavoritesPage.tsx
  src/components/MealCard.tsx + MealCard.module.css
```

## Backend classes and responsibilities

- **Controllers (thin):** validate, call a service, map the result.
  - `MealsController.Search(q, ct)` trims `q`. Under 2 characters it returns 400
    `QUERY_TOO_SHORT`, and over 100 it returns 400 `INVALID_REQUEST`. Otherwise it calls
    `MealSearchService` and returns 200.
  - `FavoritesController`:
    - `GET` returns 200 with the list.
    - `POST` checks that `mealId` is 1 to 10 digits (else 400 `INVALID_REQUEST`), then maps
      `AddFavoriteResult` to 201 (body only, no single-item GET so no `Location`), 409 or 404.
    - `DELETE {mealId}` returns 204, or 404 `FAVORITE_NOT_FOUND`.
  - `[ApiController]`'s automatic 400 is changed (`InvalidModelStateResponseFactory`) to return
    `{ code: "INVALID_REQUEST", message }`. MVC's `UnsupportedContentTypeFilter` is removed, so a
    body that isn't JSON also gets this 400 instead of a 415 (review fix, 2026-12-08).
- **`IMealDbClient` / `MealDbClient`** is a typed `HttpClient`, `Timeout = 5 s`, with no retries.
  - `SearchByNameAsync(text, ct)` returns `IReadOnlyList<MealSummary>`. `null` meals gives an empty list.
  - `LookupByIdAsync(id, ct)` returns `MealSummary?`. `null` meals or `"Invalid ID"` gives `null`.
  - It reads the JSON with `JsonDocument`, because `meals` can be an array, `null` or a string.
    Blank category, area or thumbnail values become `null`.
  - A timeout, network error, non-2xx status or bad JSON throws `MealDbUnavailableException`.
    It uses `catch (TaskCanceledException) when (!ct.IsCancellationRequested)` so a browser
    cancel isn't treated as a timeout.
- **`MealSearchService`** calls the client, then `repo.GetFavoriteIdsAsync(ids)` (`WHERE MealId IN
  @Ids`), and sets `isFavorite`. It keeps TheMealDB's result order.
- **`FavoritesService`:**
  - `AddAsync`:
    1. If `repo.ExistsAsync(id)`, return `AlreadyFavorite`.
    2. Call `client.LookupByIdAsync`. `null` returns `MealNotFound`.
    3. Build a `Favorite` from the **lookup data and canonical `idMeal`**, with the time from
       `TimeProvider`.
    4. Call `repo.TryAddAsync`, which runs `INSERT … ON CONFLICT(MealId) DO NOTHING`. 0 rows
       means `AlreadyFavorite`, which covers `052772`. Otherwise return `Added(favorite)`.
  - `ListAsync` and `RemoveAsync` (which returns bool) only use the repository. They never touch
    TheMealDB (US03-5).
- **`FavoritesRepository` (Dapper, parameters only):** `GetAllAsync` (`ORDER BY AddedAtUtc DESC,
  rowid DESC`), `GetFavoriteIdsAsync`, `ExistsAsync`, `TryAddAsync`, `DeleteAsync`. It opens a new
  `SqliteConnection` per call through `SqliteConnectionFactory`.
- **`ApiExceptionHandler`:** `MealDbUnavailableException` returns 502 `UPSTREAM_UNAVAILABLE`.
  Any other exception returns 500 `INTERNAL_ERROR`. If the request was aborted, nothing is written.
- **`TimeProvider`** is registered as `TimeProvider.System`, and tests replace it with
  `FixedTimeProvider`.

## Database setup

- At startup, `DatabaseInitializer` resolves the relative `Data Source` against `ContentRootPath`,
  creates `App_Data/`, and runs `CREATE TABLE IF NOT EXISTS Favorites (MealId TEXT NOT NULL PRIMARY
  KEY, Name TEXT NOT NULL, Category TEXT NULL, Area TEXT NULL, ThumbnailUrl TEXT NULL, AddedAtUtc
  TEXT NOT NULL)`. There's no migration tool, since there's one table.
- `MealId` states `NOT NULL` because SQLite lets a primary key that isn't `INTEGER` hold NULL.
  Added in US02, the first story that writes rows (approved 2026-12-07). A `favorites.db` created
  before then keeps the old table, so delete it once; it is recreated at startup.
- `.gitignore` covers `App_Data/`, `bin/`, `obj/`, `node_modules/` and `dist/`, so no DB or
  secrets get committed.
- Tests: `ApiFactory` points the connection string at a unique temp file for each factory. It
  calls `SqliteConnection.ClearAllPools()` before deleting the file, because Windows keeps the
  file locked otherwise.

## Frontend organization

- **`api/api.ts`:** `searchMeals(q, signal)`, `getFavorites()`, `addFavorite(mealId)`,
  `removeFavorite(mealId)`. These use relative `/api/...` URLs with `encodeURIComponent`.
  - A non-2xx response throws `ApiError { status, code, message }` using the body's `code`.
    If the body isn't `{ code, message }`, it uses `code: "UNEXPECTED_RESPONSE"`.
  - A network failure throws `ApiError` with status 0 and `code: "NETWORK_ERROR"`.
  - These two codes exist only in the frontend, not in the API contract.
- **`App.tsx`:** a nav with "Search" and "My favorites" links. `useHashRoute()` picks the
  page. The nav and favorites route arrive with US03; until then App renders only SearchPage.
- **`SearchPage`:**
  - A labeled input with `maxLength={100}`, so the UI can't send a query the backend rejects,
    and a Search button, disabled when the trimmed text is under 2 characters. Submit,
    including Enter, is guarded the same way.
  - A loading indicator (`role="status"`) while the search runs, which aborts the previous
    search.
  - It shows the no-results text, the unavailable text on any search error, or a list of
    `MealCard`s.
  - Each card's action is "Add to favorites" or a disabled "Saved". Pending state and errors are
    kept per card, keyed by `mealId`.
- **`FavoritesPage`:** loads on mount and shows a loading indicator, the empty text, or cards
  with "Remove". A removed card leaves local state on 204 or 404, and other failures show the
  error on that card.
- **`MealCard`:** shows an `<img alt={name}>`, the name, and the category and area (each only if
  present), plus slots for the actions and the error.
- **CSS modules:** one centered column (`max-width` about 640px), and images at `width: 100%`.
  This is phone-safe by default.

## Testing approach per acceptance criterion

Test names include the criterion ID: C# `US01_1_…`, Vitest `it("US01-1 …")`. Backend API tests use
`ApiFactory` with `FakeMealDbClient`. `MealDbClient` is tested with `StubHttpMessageHandler` and the
saved fixtures. No test calls the real TheMealDB.

**Raw JSON checks (backend API tests).** Every endpoint test reads the response with
`JsonDocument`, not by deserializing into a C# type. The `JsonShape` helper then checks:
- **Meal:** the properties are exactly `mealId, name, category, area, thumbnailUrl, isFavorite`,
  in camelCase. `mealId` is a JSON string.
- **Favorite** (GET items and the POST 201 body): exactly
  `mealId, name, category, area, thumbnailUrl, addedAtUtc`, with no `isFavorite`. `addedAtUtc`
  matches `^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$`.
- **Error:** exactly `code, message`, both non-empty strings, `code` equal to the expected value,
  and `Content-Type: application/json`. This runs for every error each endpoint can return:
  - search: 400 `QUERY_TOO_SHORT`, 400 `INVALID_REQUEST`, 502
  - POST: 400 `INVALID_REQUEST`, 404, 409, 502
  - DELETE: 404
  - any endpoint: 500 `INTERNAL_ERROR`
- **DELETE 204:** the body is empty.

**Timeout test without waiting.** `StubHttpMessageHandler` throws `TaskCanceledException` at once,
while the caller's token is still live. `HttpClient` reports this exactly as it reports a real
timeout: a `TaskCanceledException` wrapping a `TimeoutException`. The test checks that
`MealDbClient` throws `MealDbUnavailableException`, and it runs in milliseconds with no
`Task.Delay`. Two more tests:
- If the caller's token is already canceled, `OperationCanceledException` passes through. It is
  not turned into a 502.
- The configured timeout is read from DI with
  `IHttpClientFactory.CreateClient(nameof(IMealDbClient)).Timeout == 5 s`, so the value is checked
  without waiting either.

**`api.ts` tests** (`api.test.ts`, using `vi.stubGlobal("fetch", vi.fn())`):
- `searchMeals("mac & cheese")` requests `/api/meals/search?q=mac%20%26%20cheese`.
- `addFavorite` sends a POST with a JSON body `{ mealId }` and `Content-Type: application/json`.
- `removeFavorite` sends a DELETE to `/api/favorites/{encoded id}` and resolves on 204 without
  reading a body.
- A 2xx response resolves with the parsed JSON.
- A non-2xx response with an `{ code, message }` body (for example 409 `ALREADY_FAVORITE`) rejects
  with `ApiError` carrying that status, code and message.
- A non-2xx response with a non-JSON body rejects with `UNEXPECTED_RESPONSE`.
- When `fetch` rejects (a `TypeError`), the call rejects with `ApiError` status 0,
  `NETWORK_ERROR`.

These tests support the criteria rather than covering one each, so their names use
`api: …` instead of a criterion ID.

| AC | Backend test | Frontend test |
|---|---|---|
| US01-1 | Client maps the fixture's fields. Search returns 200 with mapped meals (`isFavorite: false`) | A card per result with img, name, category, area |
| US01-2 | Theory: missing q, `""`, `" "`, `"a"`, `" a "` → 400 `QUERY_TOO_SHORT`, client not called | Button disabled under 2 trimmed chars, enabled at 2. Input caps at 100 chars |
| Limit q | 101 chars after trim → 400 `INVALID_REQUEST`, client not called. Exactly 100 → 200. 100 plus surrounding spaces → 200 | n/a |
| US01-3 | Client: `meals:null` → empty. API → 200 `[]` | Shows `No meals found for 'xyz'` |
| US01-4 | Client throws on 500, simulated timeout (no real wait), network error, bad JSON. API → 502 `UPSTREAM_UNAVAILABLE` | Shows the unavailable message |
| US01-5 | Seed a row, search → only that meal has `isFavorite: true` | Favorite result renders as saved |
| US01-6 | n/a | Indicator visible while the api promise is pending, gone after it resolves |
| US02-1 | 201 with favorite-shaped body. Row stored (read through `TestDatabase`, since GET arrives in US03). Name and picture come from the lookup, not the request | Card switches to saved after a click, no reload |
| US02-2 | Seeded meal → 409, one row, client not called. `052772` after `52772` → 409 | api throws 409 → card shows saved |
| US02-3 | Fake returns null → 404 `MEAL_NOT_FOUND`, zero rows. Client: `"Invalid ID"` → null | Shows "no longer available" on the card |
| US02-4 | Fake throws → 502, zero rows | Error message on that card only |
| US02-5 | Add through factory A, dispose it, factory B on the same DB file still has the row (read through `TestDatabase`) | n/a |
| US03-1 | Three adds with `FixedTimeProvider` stepping forward → GET returns newest first | Renders the list in API order with img, name, category, area |
| US03-2 | GET on an empty DB → 200 `[]` | Shows "No favorites yet. Search for a meal to add one." |
| US03-3 | DELETE → 204, row gone | Card disappears after Remove |
| US03-4 | DELETE an unknown id → 404 `FAVORITE_NOT_FOUND` | n/a |
| US03-5 | Fake throws on every call → GET 200 with data, client never called | n/a |
| New codes | Blank, non-numeric or missing body → 400 `INVALID_REQUEST`. Fake throws generic → 500 `INTERNAL_ERROR` | n/a |
| Limit mealId | 11 digits → 400 `INVALID_REQUEST`, client not called, zero rows. 10 digits → passes to lookup | n/a |
| NFR alt | n/a | `MealCard` img alt equals the meal name |
| Setup | `/health` → 200. The table exists after startup | App renders |

These are checked by hand, not by automated tests: phone-width layout (browser devtools at 375px)
and "two commands to run".

## Story slicing (input for `docs/tasks.md`)

- **Setup:** solution and projects, test project and `ApiFactory`, Vite app and Vitest config,
  `.gitignore`, `DatabaseInitializer` and table, `/health`, Vite proxy. Check every command in
  the `CLAUDE.md` table and fix any that differ.
- **US01:**
  - Backend: error contract, `JsonShape`, `ApiExceptionHandler`, `MealDbClient.Search` (with
    the timeout tests), `GetFavoriteIdsAsync`, `MealSearchService`, `MealsController` (with the
    100-char `q` limit).
  - Frontend: `ApiError` mapping and `searchMeals` with their `api.test.ts` cases, `SearchPage`,
    `MealCard` with the saved badge.
- **US02:**
  - Backend: `MealDbClient.Lookup`, `ExistsAsync` and `TryAddAsync`,
    `FavoritesService.AddAsync`, POST and `INVALID_REQUEST` handling (with the 10-digit limit).
  - Frontend: `addFavorite` and its `api.test.ts` case, the card's add button and error states.
- **US03:**
  - Backend: `GetAllAsync` and `DeleteAsync`, GET and DELETE.
  - Frontend: `getFavorites` and `removeFavorite` with their `api.test.ts` cases,
    `FavoritesPage`, nav and `useHashRoute`.

## Verification (each story)

```
dotnet build backend
dotnet test backend
npm test --prefix frontend -- --run
npm run build --prefix frontend
```

Then run `dotnet run --project backend/src/FavoriteMeals.Api` and `npm run dev --prefix frontend`.
In the browser, try:

- a one-letter query
- `zzqqxx` (no results)
- a normal search and adding a favorite
- the favorites page, then removing a favorite
- restarting the backend, then checking the favorites are still there
- searching with the network off (502 message), and checking the favorites page still loads

Also confirm `favorites.db` lands in `backend/src/FavoriteMeals.Api/App_Data/` and that git ignores it.

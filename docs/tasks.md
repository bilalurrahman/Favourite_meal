# Favorite Meals: tasks

Built from `docs/plan.md` (approved 2026-12-07) and `docs/spec.md` v1.1.

How to use this list:

- Each task is done test-first. Write the failing test or tests first, with the tag in the test
  name, then write the code. Tick the box only when those tests pass and the build is clean.
- The tag in brackets says what the task satisfies:
  - `US0X-N` is an acceptance criterion.
  - `§4` is a rule from the spec's section 4, "Additional rules".
  - `NFR` is a requirement from section 7.
  - `Setup` is scaffolding.
  - `Plan` is a default or a supporting test from `docs/plan.md`.
- Each group ends with a verification task. Don't tick it without the command output.

## Setup (branch `feature/setup`)

Scaffolding only. No story behavior.

- [x] [Setup] Add a root `.gitignore` for `bin/`, `obj/`, `App_Data/`, `node_modules/` and `dist/`.
- [x] [Setup] Create `backend/FavoriteMeals.slnx` and `backend/src/FavoriteMeals.Api`, a Web API
  using controllers on .NET 10 with nullable enabled. Give it one `http` profile on
  `http://localhost:5080`, and add `Dapper` and `Microsoft.Data.Sqlite`.
  Check: `dotnet build backend` passes with no warnings.
- [x] [Setup] Create `backend/tests/FavoriteMeals.Api.Tests` (xUnit), reference the API project,
  add `Microsoft.AspNetCore.Mvc.Testing`, and add `public partial class Program` to the API.
  Check: `dotnet test backend` runs.
- [x] [Setup] Add `appsettings.json` with `ConnectionStrings:Favorites`
  (`Data Source=App_Data/favorites.db`) and `TheMealDb:BaseUrl`. Register
  `TimeProvider.System`.
- [x] [Setup] Add `SqliteConnectionFactory` and `DatabaseInitializer`. At startup, the
  initializer resolves the data source against `ContentRootPath`, creates `App_Data/`, and
  runs `CREATE TABLE IF NOT EXISTS Favorites (…)` using the columns from spec section 5.
- [x] [Setup] Add `ApiFactory` in `Infrastructure/`. It points each factory at its own temp DB
  file and calls `SqliteConnection.ClearAllPools()` before deleting the file on dispose. Also
  add `TestDatabase`, a test-only helper with parameterized SQL to insert and read `Favorites`
  rows.
  Test: `Setup_Database_CreatesFavoritesTable`.
- [x] [Setup] Add `/health` with the built-in `AddHealthChecks()` and `MapHealthChecks("/health")`.
  Test: `Setup_Health_Returns200`.
- [x] [Setup] Create `frontend/` from the Vite `react-ts` template.
  - Add the dev packages `vitest`, `jsdom`, `@testing-library/react`,
    `@testing-library/user-event` and `@testing-library/jest-dom`.
  - Set the `test` script to `vitest`.
  - Configure Vitest in `vite.config.ts` with `environment: "jsdom"` and a setup file that
    loads `jest-dom`.
  - Test: `Setup: App renders`.
- [x] [Setup] Add a Vite dev-server proxy that sends `/api` to `http://localhost:5080`.
- [x] [Setup] Verify:
  - Run every command in the `CLAUDE.md` table and fix the table if any of them differ.
  - Start the backend and confirm `favorites.db` is created in
    `backend/src/FavoriteMeals.Api/App_Data/` and that `git status` doesn't show it.

## US01: Search meals (branch `feature/US01-search-meals`)

### Backend

- [x] [US01-1, US01-3] Add the client's first search behavior:
  - Save trimmed copies of the real TheMealDB responses (search hit, `meals: null`) under
    `Fixtures/`, and add `StubHttpMessageHandler`.
  - Implement `IMealDbClient.SearchByNameAsync`. It maps `idMeal`, `strMeal`, `strCategory`,
    `strArea` and `strMealThumb`, turns blank values into `null`, returns an empty list when
    `meals` is `null`, and URL-encodes the query.
  - Register it as a typed `HttpClient` with `BaseUrl` and a 5 s timeout.
- [x] [US01-4] Handle `MealDbClient` failures, tested with `StubHttpMessageHandler`:
  - These throw `MealDbUnavailableException`: a non-2xx status, a network error, unreadable
    JSON, and a timeout. For the timeout, the stub throws `TaskCanceledException` immediately,
    with no real wait.
  - A token the caller has already canceled throws `OperationCanceledException`.
  - The configured timeout, read from `IHttpClientFactory`, is 5 s.
- [x] [US01-1] Add `ErrorResponse`, `ErrorCodes` (all seven codes), the `JsonShape` test
  helper, `FakeMealDbClient`, and the `IMealDbClient` swap in `ApiFactory`. Then add
  `MealSearchService` and `GET /api/meals/search`.
  Test: returns 200 with meals whose properties are exactly the six meal properties,
  `mealId` is a string, `isFavorite` is `false`, and TheMealDB's order is kept.
- [x] [US01-2] If `q` is missing, `""`, `" "`, `"a"` or `" a "`, the API returns 400
  `QUERY_TOO_SHORT` in the error shape, and the client isn't called.
- [x] [§4] A `q` of 101 characters after trimming returns 400 `INVALID_REQUEST` and the client
  isn't called. Exactly 100 returns 200, including when surrounded by spaces. The client
  receives the trimmed text.
- [x] [US01-3] When the fake returns no meals, the API returns 200 with `[]`.
- [x] [US01-4, §4] Add `ApiExceptionHandler`:
  - `MealDbUnavailableException` returns 502 `UPSTREAM_UNAVAILABLE`.
  - Any other exception returns 500 `INTERNAL_ERROR`.
  - Both use the error shape. If the request was aborted, nothing is written.
- [x] [US01-5] Add `FavoritesRepository.GetFavoriteIdsAsync` (`WHERE MealId IN @Ids`), and have
  `MealSearchService` set `isFavorite`.
  Test: seed one row with `TestDatabase`. Only that meal has `isFavorite: true`.

### Frontend

- [x] [Plan] Add `api/types.ts`, `ApiError` and `searchMeals(q, signal)`. Tests in
  `api.test.ts`:
  - `mac & cheese` is sent as `q=mac%20%26%20cheese`.
  - A 2xx response is parsed.
  - A non-2xx `{code, message}` response becomes `ApiError` with that status, code and message.
  - A non-JSON error body becomes `UNEXPECTED_RESPONSE`.
  - A rejected `fetch` becomes status 0, `NETWORK_ERROR`.
- [x] [US01-1, NFR] Add `MealCard`. It shows `<img alt={name}>`, the name, and the category and
  area (each only if present), plus slots for the actions and the error. Style it with
  `MealCard.module.css`.
- [x] [US01-2] Add the `SearchPage` form:
  - A labeled input with `maxLength={100}`.
  - The Search button is disabled under 2 trimmed characters and enabled at 2.
  - Pressing Enter is blocked the same way.
- [x] [US01-6] Show a loading indicator (`role="status"`) while the search is pending, and
  remove it when the search ends. A new search aborts the previous one.
- [x] [US01-1] Show one `MealCard` per result.
- [x] [US01-3] With no results, show `No meals found for '{query}'` using the trimmed query.
- [x] [US01-4] When a search fails, show "Meal search is unavailable right now. Please try again."
- [x] [US01-5] A result with `isFavorite: true` shows a disabled "Saved".
- [x] [NFR] `App` renders `SearchPage`. `index.css` gives a single centered column (`max-width`
  about 640px), with images at `width: 100%`.
- [x] [US01] Verify:
  - Run the four build and test commands.
  - Check by hand: a one-letter query, `zzqqxx`, a normal search, the network turned off,
    and a 375px-wide window.
  - Tick the tasks above.

## US02: Add a meal to favorites (branch `feature/US02-add-favorite`)

### Backend

- [x] [Plan] Make `Favorites.MealId` `NOT NULL` (`MealId TEXT NOT NULL PRIMARY KEY`).
  Test: `Setup_Database_CreatesFavoritesTable` expects `MealId` to be not null.
- [x] [US02-3] Save fixtures for a lookup hit and `"Invalid ID"`. Implement
  `MealDbClient.LookupByIdAsync`:
  - A hit returns `MealSummary` with the canonical `idMeal`.
  - `meals: null` returns `null`.
  - The `"Invalid ID"` string returns `null`.
  - A failure throws `MealDbUnavailableException`.
- [x] [US02-1] Add `FixedTimeProvider`, `FavoritesRepository.ExistsAsync` and `TryAddAsync`
  (`INSERT … ON CONFLICT(MealId) DO NOTHING`), `FavoritesService.AddAsync`, and
  `POST /api/favorites`. Tests:
  - It returns 201 with exactly the six favorite properties, and `addedAtUtc` matches
    `yyyy-MM-ddTHH:mm:ss.fffZ`.
  - The row is stored (read through `TestDatabase`).
- [x] [US02-1] The stored name and picture come from the lookup, even when the request body
  also sends `name` or `thumbnailUrl`.
- [x] [US02-2] Posting a meal that's already a favorite returns 409 `ALREADY_FAVORITE` in the
  error shape. There's still one row, and the client isn't called.
- [x] [US02-2] Posting `052772` after `52772` returns 409, and there's still one row. The
  `ON CONFLICT` path catches this case.
- [x] [US02-3] When the fake lookup returns `null`, the API returns 404 `MEAL_NOT_FOUND` and no
  rows are stored.
- [x] [US02-4] When the fake throws `MealDbUnavailableException`, the API returns 502
  `UPSTREAM_UNAVAILABLE` and no rows are stored.
- [x] [§4] A missing body, malformed JSON, or a blank or non-numeric `mealId` returns 400
  `INVALID_REQUEST` in the error shape. This uses `InvalidModelStateResponseFactory` plus the
  check in the controller.
- [x] [§4] An 11-digit `mealId` returns 400 `INVALID_REQUEST`, the client isn't called, and no
  rows are stored. A 10-digit `mealId` reaches the lookup.
- [x] [US02-5] Add a meal through factory A and dispose it. Factory B, on the same DB file,
  still has the row.

### Frontend

- [x] [US02-1] Add `addFavorite(mealId)`. Test in `api.test.ts`: it sends a POST with a JSON
  body `{ mealId }` and `Content-Type: application/json`.
- [x] [US02-1] Add an "Add to favorites" button to search cards. It's disabled while the
  request is pending, and on 201 the card switches to "Saved" without a reload.
- [x] [US02-2] If the API returns 409, the card shows "Saved".
- [x] [US02-3] If the API returns 404, that card shows "This meal is no longer available."
- [x] [US02-4] If the API returns 502 or any other failure, only that card shows "Could not add
  this meal. Please try again."
- [x] [US02] Verify:
  - Run the four build and test commands.
  - Check by hand: add a favorite, add it again in a second tab, restart the backend, then
    search again and confirm the meal shows "Saved".
  - Tick the tasks above.

### Review fixes (branch `feature/US02-review-fixes`)

Found by an independent review of US01 and US02 on 2026-12-08.

- [x] [§4] A body sent with a non-JSON `Content-Type` (`text/plain`, form, XML) returns 400
  `INVALID_REQUEST` in the error shape, not MVC's 415 ProblemDetails.
- [x] [US02-1, US02-4] A new search keeps adds that are still running: that card's button stays
  disabled, and the result (saved or error) lands on the card when the add ends.

## US03: View and remove favorites (branch `feature/US03-view-and-remove-favorites`)

### Backend

- [x] [US03-1] Add `FavoritesRepository.GetAllAsync` (`ORDER BY AddedAtUtc DESC, rowid DESC`),
  `FavoritesService.ListAsync`, and `GET /api/favorites`. Test: three adds with
  `FixedTimeProvider` moving forward come back newest first, each with exactly the six
  favorite properties.
- [x] [US03-2] An empty DB returns 200 with `[]`.
- [x] [US03-3] Add `FavoritesRepository.DeleteAsync` and `DELETE /api/favorites/{mealId}`. It
  returns 204 with an empty body, and the row is gone.
- [x] [US03-4] Deleting a meal that isn't a favorite returns 404 `FAVORITE_NOT_FOUND` in the
  error shape.
- [x] [US03-5] With seeded rows and a fake that throws on every call, `GET /api/favorites`
  returns 200 with the data, and the client is never called.

### Frontend

- [x] [US03-1, US03-3] Add `getFavorites()` and `removeFavorite(mealId)`. Tests in
  `api.test.ts`:
  - `getFavorites` parses the list.
  - `removeFavorite` sends a DELETE to `/api/favorites/{encoded id}` and resolves on 204
    without reading a body.
- [x] [US03-1] Add `useHashRoute` and a nav with "Search" (`#/`) and "My favorites"
  (`#/favorites`). `App` switches pages by the hash.
- [x] [US03-1] `FavoritesPage` loads on mount with a loading indicator, then shows cards in API
  order with picture, name, category and area.
- [x] [US03-2] With no favorites, show "No favorites yet. Search for a meal to add one."
- [x] [US03-3] On "Remove", the card disappears without a reload when the API returns 204, and
  also when it returns 404.
- [x] [Plan] If removing fails any other way, that card shows "Could not remove this meal.
  Please try again."
- [x] [Plan] If the list fails to load, the page shows "Could not load your favorites. Please try
  again."
- [x] [US03] Verify:
  - Run the four build and test commands.
  - Check by hand: view the list, remove a favorite, an empty list, the favorites page with
    the network turned off, and a 375px-wide window.
  - Tick the tasks above.

### Review fixes (branch `feature/US03-review-fixes`)

Found by an independent review of US01, US02 and US03 on 2026-12-08.

- [x] [US02-1] An add that ends while a new search is loading still shows its card as saved,
  even when the new results say `isFavorite: false`. The page keeps the ids it saved.
- [x] [Plan] When the caller has gone away, the exception handler still logs a real error (not a
  cancellation), and still writes no response.
- [x] [US01-6] The test for an aborted search now flushes the old result with `act`, so it fails
  if the abort check is removed.
- [x] [DoD] Three test names that pointed at the wrong criterion now use the `Plan` tag.
- [x] [§4] Decided by the spec owner: the "1 to 10 digits" rule applies to the POST body only.
  `DELETE /api/favorites/{mealId}` keeps returning 404 `FAVORITE_NOT_FOUND` for any id it doesn't
  hold, including one that is not digits. No code change.

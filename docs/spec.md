# Favorite Meals: Specification

Version 1.1. This file is the source of truth for what the application does.
If the code and this file disagree, one of them must be fixed in the same PR.

## 1. Goal

A single-user web app where I can search for meals on the internet and keep a
personal list of favorites.

## 2. Scope

In scope (version 1):

- Search meals by name using a public recipe API.
- Save a meal as a favorite.
- View and remove favorites.

Out of scope (do not build):

- Login, accounts, or multiple users.
- Recipe detail page, ingredients, or cooking instructions.
- Editing meal data, notes, ratings, or tags.
- Pagination, sorting options, or filters.
- Deployment, Docker, or CI configuration.

## 3. External dependency

Meal data comes from TheMealDB public API (free, test key `1`, no sign-up).

| Purpose        | Request                                                             |
|----------------|---------------------------------------------------------------------|
| Search by name | `GET https://www.themealdb.com/api/json/v1/1/search.php?s={text}`   |
| Lookup by ID   | `GET https://www.themealdb.com/api/json/v1/1/lookup.php?i={mealId}` |

Expected response shape: `{ "meals": [ { "idMeal", "strMeal", "strCategory",
"strArea", "strMealThumb", ... } ] }`. When nothing matches, `meals` is `null`.

**To confirm during the explore stage:** call each endpoint once and verify the
field names and the no-result behavior before planning.

Rules:

- Only the backend calls TheMealDB. The frontend never calls it directly.
- Upstream timeout is 5 seconds. No retries in version 1.
- Lookup with a blank or non-numeric ID returns {"meals":"Invalid ID"}
  (a string). Treat it as not found.
- Lookup ignores leading zeros (052772 returns idMeal 52772). Always
  store the idMeal from the response.

## 4. Backend API contract

Base path: `/api`. All responses are JSON.

### Meal object

```json
{
  "mealId": "52772",
  "name": "Teriyaki Chicken Casserole",
  "category": "Chicken",
  "area": "Japanese",
  "thumbnailUrl": "https://www.themealdb.com/images/media/meals/abc.jpg",
  "isFavorite": false
}
```

Favorites returned by `GET /api/favorites` also include `addedAtUtc`
(ISO 8601) and omit `isFavorite`.

### Error object

```json
{ "code": "ALREADY_FAVORITE", "message": "This meal is already in your favorites." }
```

### Endpoints

| Method | Path                       | Success                  | Errors                                                                 |
|--------|----------------------------|--------------------------|------------------------------------------------------------------------|
| GET    | `/api/meals/search?q=text` | 200, array of meals      | 400 `QUERY_TOO_SHORT`, 502 `UPSTREAM_UNAVAILABLE`                      |
| GET    | `/api/favorites`           | 200, array of favorites  | none                                                                   |
| POST   | `/api/favorites`           | 201, the saved favorite  | 404 `MEAL_NOT_FOUND`, 409 `ALREADY_FAVORITE`, 502 `UPSTREAM_UNAVAILABLE` |
| DELETE | `/api/favorites/{mealId}`  | 204, no body             | 404 `FAVORITE_NOT_FOUND`                                               |

`POST /api/favorites` body: `{ "mealId": "52772" }`. The backend looks the meal
up by ID in TheMealDB and stores what it finds. It never trusts a name or
picture sent by the client.

Additional rules:
- POST /api/favorites returns the favorite shape (with addedAtUtc,
  without isFavorite).
- POST checks the local database first. An existing favorite returns
  409 without calling TheMealDB.
- 400 INVALID_REQUEST: missing or malformed body, mealId that is not
  1 to 10 digits, or q longer than 100 characters after trimming.
- 400 QUERY_TOO_SHORT also applies when q is missing.
- 500 INTERNAL_ERROR: any unhandled error.

## 5. Data model

One table, `Favorites`:

| Column       | Type | Notes                          |
|--------------|------|--------------------------------|
| MealId       | TEXT | Primary key (TheMealDB `idMeal`) |
| Name         | TEXT | Not null                       |
| Category     | TEXT | Nullable                       |
| Area         | TEXT | Nullable                       |
| ThumbnailUrl | TEXT | Nullable                       |
| AddedAtUtc   | TEXT | Not null, ISO 8601 UTC         |

## 6. User stories

### US01: Search meals

As a user, I want to search meals by name so that I can find meals I like.

Acceptance criteria:

1. Given I enter a query of 2 or more characters and submit, when the backend
   responds, then I see a result card for each meal with its picture, name,
   category and area.
2. Given a query shorter than 2 characters (after trimming spaces), then the
   search button is disabled, and calling the API directly returns 400
   `QUERY_TOO_SHORT`.
3. Given no meal matches, then the API returns 200 with an empty array and the
   page shows "No meals found for '{query}'".
4. Given TheMealDB fails or times out, then the API returns 502
   `UPSTREAM_UNAVAILABLE` and the page shows "Meal search is unavailable right
   now. Please try again."
5. Given a result is already in my favorites, then its `isFavorite` is `true`
   and the card shows it as saved.
6. While a search is running, the page shows a loading indicator.

### US02: Add a meal to favorites

As a user, I want to save a meal from the search results so that I can find it
again later.

Acceptance criteria:

1. Given a search result that is not a favorite, when I click "Add to
   favorites", then the API returns 201, the meal is stored, and the card
   switches to the saved state without a page reload.
2. Given the meal is already a favorite, then `POST /api/favorites` returns 409
   `ALREADY_FAVORITE` and no duplicate row is created.
3. Given a `mealId` that TheMealDB does not know, then the API returns 404
   `MEAL_NOT_FOUND` and nothing is stored.
4. Given TheMealDB fails during the lookup, then the API returns 502
   `UPSTREAM_UNAVAILABLE`, nothing is stored, and the page shows an error
   message on that card.
5. Favorites survive a restart of the backend.

### US03: View and remove favorites

As a user, I want to see my favorites and remove one so that my list stays
current.

Acceptance criteria:

1. Given I open the "My favorites" page, then I see all saved meals, newest
   first, each with picture, name, category and area.
2. Given I have no favorites, then the page shows "No favorites yet. Search
   for a meal to add one."
3. Given I click "Remove" on a favorite, then the API returns 204 and the meal
   disappears from the list without a page reload.
4. Given a `mealId` that is not a favorite, then `DELETE` returns 404
   `FAVORITE_NOT_FOUND`.
5. The favorites page works when TheMealDB is unavailable, because it reads
   only from the local database.

## 7. Non-functional requirements

- Runs locally with two commands: one for the backend, one for the frontend.
- Layout is usable on a phone-width screen (single column of cards).
- Every image has alt text equal to the meal name.
- No secrets in the repository.

## 8. Definition of done (every story)

- Every acceptance criterion is covered by at least one automated test, and
  the test name says which criterion it covers.
- Backend and frontend tests pass, and both builds succeed without warnings
  that were introduced by the change.
- The PR description lists each criterion with the test that proves it, and
  includes the test command output.
- No change outside the story's scope.

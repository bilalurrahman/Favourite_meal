# Recipe with the meal

Status: Draft

Change `Status` to `Ready` once you have read this and agree with it.

## Goal

As a user, I want to see the ingredients and instructions of a meal, and have
them saved with my favorites, so that I can cook from my list.

## Scope

In scope: a recipe view for any meal, and storing the recipe with a favorite.

Out of scope: editing recipes, scaling quantities, embedded video, printing,
shopping lists.

This story lifts "Recipe detail page, ingredients, or cooking instructions"
from the out-of-scope list in `docs/spec.md`.

## Behavior

### API

- New: `GET /api/meals/{mealId}` returns the meal object plus `instructions`
  (string) and `ingredients` (array of `{ name, measure }`).
  Errors: 400 `INVALID_REQUEST`, 404 `MEAL_NOT_FOUND`,
  502 `UPSTREAM_UNAVAILABLE`.
- If the meal is a favorite with a stored recipe, the endpoint answers from
  the database and does not call TheMealDB.
- `POST /api/favorites` also stores the recipe, taken from the same lookup it
  already makes.
- `GET /api/favorites` is unchanged and does not include the recipe.

### Data

`Favorites` gains two nullable columns: `Instructions` (TEXT) and
`IngredientsJson` (TEXT). An existing `favorites.db` must be upgraded at
startup without losing rows.

### To confirm in the plan stage

Call the TheMealDB lookup endpoint once and confirm the recipe fields: the
instructions text, and the numbered ingredient and measure slots.

## Acceptance criteria

1. Given a search result, when I click "View recipe", then I see the picture,
   name, category, area, the ingredients with their measures, and the
   instructions with their paragraph breaks.
2. Given a favorite saved after this change, then its recipe opens while
   TheMealDB is unavailable.
3. Given a favorite saved before this change, when I first open its recipe,
   then it is fetched from TheMealDB and stored, and later views work while
   TheMealDB is unavailable.
4. Given TheMealDB returns blank ingredient slots, then they are left out.
5. Given the meal is not a stored favorite and TheMealDB is unavailable, then
   the API returns 502 and the page shows "This recipe is unavailable right
   now. Please try again."
6. Given an unknown `mealId`, then the API returns 404 and the page shows
   "This meal is no longer available."
7. Given I go back from a recipe, then I return to the same list on the same
   page.
8. Recipe text is always shown as plain text, never interpreted as HTML.

## Constraints

- Follow the existing backend patterns: thin controllers, Dapper with
  parameters, the typed TheMealDB client behind its interface.
- No new packages.
- Tests never call the real TheMealDB.
- Raw JSON property names are asserted in the API tests, as in version 1.

## Done when

- Each criterion has a test with its ID in the name, for example `US06-1`.
- A test proves an old database is upgraded and keeps its rows.
- All existing tests still pass, and both builds succeed.

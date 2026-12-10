# Paginated results

Status: Draft

Change `Status` to `Ready` once you have read this and agree with it.

## Goal

As a user, I want long lists split into pages, so that they are easier to
scan.

## Scope

In scope: the search results list and the favorites list.

Out of scope: any backend or API change, a page-size selector, infinite
scroll, sorting, filters.

This story lifts "Pagination" from the out-of-scope list in `docs/spec.md`.

## Behavior

TheMealDB returns at most 25 meals for a search and has no paging of its own,
so pagination happens in the browser over the results already loaded. A page
holds 8 cards.

## Acceptance criteria

1. Given more than 8 search results, then I see the first 8 with Previous and
   Next controls and the text "Page 1 of N".
2. Given I click Next or Previous, then the page changes without a new API
   call. Previous is disabled on the first page and Next on the last.
3. Given I run a new search, then the list returns to page 1.
4. Given 8 or fewer results, then no page controls are shown.
5. Given I change page, then the view moves to the top of the list, and the
   controls are reachable and usable by keyboard.
6. Given I save a meal, change page and come back, then the card still shows
   as saved.
7. The favorites page uses the same pagination. Given I remove the only meal
   on the last page, then the previous page is shown.

## Constraints

- Frontend only. No new packages.
- One shared pagination component for both lists.
- Page controls are buttons with accessible names.

## Done when

- Each criterion has a test with its ID in the name, for example `US05-1`.
- All existing tests still pass, and the frontend build succeeds.

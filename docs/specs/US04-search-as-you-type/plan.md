# US04 Search as you type: plan

Approved 2026-12-10. The task list is in `tasks.md`.

## Context

`spec.md` (Status: Ready) asks for the search to run by itself 400 ms after the user stops
typing. The Search button and the Enter key keep working and run the search at once. Today the
search page only searches on submit, and clearing the box leaves the last results on screen.

This is a frontend-only change, with no new packages. There are no backend, API or data-model
changes, so `docs/spec.md` sections 2 to 5 stay as they are.

## Decisions (spec owner, 2026-12-10)

1. **Pause rule.** Only a change to the trimmed text restarts the 400 ms timer, so typing a
   trailing space does nothing. Every pause sends one request, even when it repeats the last
   query (for example, typing "x" and then Backspace).
2. **Below 2 characters (US04-5).** The page goes back to how it looks on first load. It
   cancels the timer, aborts a running search, and shows no cards, no "No meals found", no
   unavailable message and no "Searching…". Add requests that are still running stay pending,
   the same as on a new search.
3. **Fake timers.** Only the new US04 tests use them, in their own `describe` block. The
   existing tests stay on real timers. They submit straight after typing, which cancels the
   timer (US04-4), or they end before 400 ms. Only one existing test changes (see below).
4. **Branch.** `feature/US04-search-as-you-type`, created from `feature/dashboard-tool`,
   because `docs/specs/` exists only there. The US04 PR also carries the dashboard commits
   unless that branch is merged first.

How US04-3 is read: an older response is aborted when a newer search *starts*. A response that
arrives while the user is still typing, before the next pause starts a search, may still show.

## Files to change

| File | Change |
|---|---|
| `frontend/src/pages/SearchPage.tsx` | Add the debounce timer, take the shared search logic out of the submit handler, and reset when the text drops below 2. |
| `frontend/src/pages/SearchPage.test.tsx` | Add a `describe` block for US04 with fake timers. Change one US01-6 test. |

Nothing else changes: not `api.ts`, the CSS, `MealCard`, `FavoritesPage`, the backend or
`docs/spec.md`.

## Design (`SearchPage.tsx`)

Everything runs from event handlers, so no effect calls `setState`.

- `const SEARCH_DELAY_MS = 400` and a ref `pendingSearch` that holds the timer id.
- `runSearch(query)` is today's `handleSubmit` body after the guard: abort the old search, make
  a new `AbortController`, set loading, keep only pending adds, then show the result unless the
  search was aborted. Both the timer and submit call it, so the abort rule (US04-3), loading,
  no-results, unavailable and saved states stay the same for both paths.
- `handleTextChange(value)` (input `onChange`):
  1. Call `setText(value)`.
  2. If the trimmed value equals the current `query`, return. A space doesn't restart the timer.
  3. Otherwise clear the pending timer.
  4. If the new trimmed value has fewer than 2 characters, call `resetSearch()`.
  5. Otherwise start the timer: `setTimeout(() => void runSearch(next), SEARCH_DELAY_MS)`.
- `handleSubmit` keeps the under-2 guard, clears the pending timer (US04-4), then calls
  `runSearch(query)`.
- `resetSearch()` aborts the running search, sets `runningSearch.current = null`, sets
  `search` to `idle` and keeps only pending adds. `runSearch` already keeps only pending adds,
  so both call one small helper for it.
- The unmount effect also clears the pending timer, so a timer can't fire after the page is gone
  or leak into the next test.

## Test for each acceptance criterion

All the new tests sit in `describe('SearchPage search as you type')`:

- `beforeEach` calls `vi.useFakeTimers()` and `afterEach` calls `vi.useRealTimers()`.
- `userEvent.setup({ advanceTimers: (ms) => { vi.advanceTimersByTime(ms) } })`, so user-event's
  own short waits run on the fake clock.
- A `pause(ms = 400)` helper runs `act(() => vi.advanceTimersByTimeAsync(ms))`.
- Responses use the existing `deferred` helper and are resolved inside `act`.
- Assertions use `getBy`/`queryBy`, not `findBy`/`waitFor`. Those poll with timers and can hang
  under fake timers. No test waits in real time.

| AC | Test name | Checks |
|---|---|---|
| US04-1 | `US04-1 after a 400 ms pause the search runs without the button` | Type `'  teriyaki '`. At 399 ms there is no call. At 400 ms there is one call with `'teriyaki'`, and "Searching…" shows. Resolve with a normal meal and an `isFavorite: true` one: the cards show, the second as "Saved". |
| US04-1 | `US04-1 a search run by a pause shows the %s message` (each: no results, unavailable) | The US01-3 and US01-4 messages also appear on the timer path. |
| US04-2 | `US04-2 typing keeps postponing the search, and each pause sends one request` | Type, wait 300 ms, type, wait 300 ms, type. After 399 ms there are no calls, then one call with the full text. After 2 s there is still one call. Type more and pause: a second call with the new text. |
| US04-2 | `US04-2 a trailing space does not restart the timer or send another request` | Type `'teriyaki'`, wait 300 ms, then type spaces. The search runs at 100 ms more, and still only once after 1 s. |
| US04-2 | `US04-2 a pause on the same text as the last search sends it again` | After a search, type `x{Backspace}` and pause. There is a second call with `'teriyaki'`. This pins down decision 1. |
| US04-3 | `US04-3 an older response that arrives %s the newer one is never shown` (each: before, after) | Pause search A (deferred), type more, pause search B. A's signal is aborted. Resolve A and B in both orders. A's meal never shows: while B loads, "Searching…" stays, and B's cards show at the end. |
| US04-4 | `US04-4 %s searches at once and cancels the pending timer` (each: Enter, the Search button) | Type and submit straight away. There is one call with no time passed, and still one call 1 s later. |
| US04-5 | `US04-5 a pause with fewer than 2 trimmed characters sends no request` | Type `' a '` and wait 1 s. There are no calls. |
| US04-5 | `US04-5 dropping below 2 characters cancels the pending timer` | Type, wait 300 ms, clear and type `'a'`, wait 1 s. There are no calls. |
| US04-5 | `US04-5 dropping below 2 characters clears the %s` (each: results, no-results message, unavailable message) | After a finished search, clear the box. There are no cards, no messages and no "Searching…", and no new call. |
| US04-5 | `US04-5 dropping below 2 characters aborts a running search, and its response is never shown` | The signal is aborted, "Searching…" goes away, and resolving the response shows nothing. |
| Plan | `Plan a timer still waiting when the page closes never runs the search` | Type, unmount, wait 1 s. There are no calls. |

## Existing tests that must change

- **`US01-6 a new search aborts the previous one, and only the newest result is shown`.** It
  calls `user.clear(input)` between the two searches. Under US04-5 that clear aborts the first
  search on its own, so the test would pass without proving that a *new search* aborts the old
  one. Change it to `user.type(input, ' bowl')` so the text stays at 2 or more characters. The
  assertions stay as they are.
- **Every other existing test stays the same.** `US01-2 the Search button is disabled…` and
  `Plan the input accepts at most 100 characters` type without submitting and leave a timer
  running. The unmount cleanup clears it.

## Verification

- `npm test --prefix frontend '--' --run`: every test passes, the old ones and the new US04 ones.
- `npm run build --prefix frontend`: no new warnings.
- `dotnet build backend` and `dotnet test backend`: unchanged and still passing (shown per
  CLAUDE.md).
- By hand, with both apps running:
  - Type "chick", stop, and results appear without pressing Search.
  - Keep typing and no search runs until you stop.
  - Press Enter right after typing and only one search request appears in the dev tools Network
    tab.
  - Clear the box and the results go away.
- `node tools/dashboard.mjs`.

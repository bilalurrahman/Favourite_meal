# US04 Search as you type: tasks

Built from `plan.md` (approved 2026-12-10) and `spec.md`.
Branch: `feature/US04-search-as-you-type`.

Write the failing tests first, with the tag in the test name, then the code. Tick a box only
when its tests pass. `Plan` marks a supporting test or change from `plan.md`.

## US04 Search as you type

- [x] [Plan] Change `US01-6 a new search aborts the previous one…` to type more text instead
  of clearing the box. Check: the SearchPage tests still pass.
- [x] [Plan] Add the `describe('SearchPage search as you type')` block: fake timers,
  `userEvent.setup({ advanceTimers })` and a `pause` helper. Added while building: a `jest`
  stub (`vi.stubGlobal`), because Testing Library only moves fake timers when it finds Jest.
- [x] [US04-1] Tests: a 400 ms pause runs the search (loading, cards, saved state), and the
  no-results and unavailable messages on the timer path. Code: take `runSearch` out of
  `handleSubmit`, and start a 400 ms timer in `handleTextChange` when the trimmed text changes.
- [x] [US04-2] Tests: typing postpones the search, and each pause sends one request; a trailing
  space doesn't restart the timer; a pause on the same text sends again.
- [x] [US04-4] Tests: Enter and the Search button search at once and cancel the timer. Code:
  `handleSubmit` clears the pending timer.
- [x] [US04-3] Tests: an older response is never shown, whether it arrives before or after the
  newer one. The `AbortController` in `runSearch` already does this, so these tests make sure
  it stays true.
- [x] [US04-5] Tests: a pause under 2 characters sends nothing; dropping below 2 cancels the
  timer, clears results and messages, and aborts a running search. Code: `resetSearch()`.
- [x] [Plan] Test: a timer still waiting when the page closes never runs. Code: the unmount
  effect clears the timer.
- [x] Verify: frontend tests and build, backend build and tests. Paste the output, check by hand
  in the browser, and run `node tools/dashboard.mjs`.

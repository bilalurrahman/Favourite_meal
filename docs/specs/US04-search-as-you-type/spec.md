# Search as you type

Status: Ready

Change `Status` to `Ready` once you have read this and agree with it.

## Goal

As a user, I want results to appear when I pause typing, so that I do not have
to press Search each time.

## Scope

In scope: the search box on the search page.

Out of scope: any backend or API change, search history, suggestions,
highlighting the matched text.

## Behavior

The search runs automatically after the user stops typing for 400 ms. This is
called debouncing. The Search button and the Enter key keep working and run
the search immediately.

## Acceptance criteria

1. Given the trimmed text has 2 or more characters, when I stop typing for
   400 ms, then the search runs without pressing the button.
2. Given I keep typing, then no request is sent until I pause, and each pause
   sends one request.
3. Given a newer search has started, then the response of an older search is
   never shown.
4. Given I press Enter or click Search, then the search runs immediately and
   the pending timer is cancelled, so the search does not run twice.
5. Given the trimmed text drops below 2 characters, then no request is sent
   and the previous results are cleared.

## Constraints

- Frontend only. No new packages.
- Everything from version 1 of the search story (US01) keeps working:
  loading indicator, no-results message, unavailable message, saved state.
- Tests use fake timers. No test waits in real time.

## Done when

- Each criterion has a test with its ID in the name, for example `US04-1`.
- All existing tests still pass, and the frontend build succeeds.

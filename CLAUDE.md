# Favorite Meals: project rules

Read `docs/spec.md` before any work. It describes the app as it is today.
New work is specified one feature at a time in `docs/specs/`. See "Features"
below.

## Stack

- Backend: ASP.NET Core Web API on .NET 10 (LTS) or later, C#, controllers.
- Data: SQLite with Dapper. No Entity Framework.
- Backend tests: xUnit. Integration tests use `WebApplicationFactory`.
- Frontend: React with TypeScript, built with Vite.
- Frontend tests: Vitest with React Testing Library.

Do not add other frameworks or packages without asking first.

## Structure

```
/CLAUDE.md
/docs/spec.md        the app as it is today: scope, API contract, data model
/docs/plan.md        plan for version 1 (US01 to US03), kept as history
/docs/tasks.md       tasks for version 1, kept as history
/docs/specs/         one folder per feature, see "Features"
/tools/dashboard.mjs builds dashboard.html, the progress board
/backend/src/FavoriteMeals.Api/
/backend/tests/FavoriteMeals.Api.Tests/
/frontend/
```

## Commands

| Purpose            | Command                                      |
|--------------------|----------------------------------------------|
| Backend build      | `dotnet build backend`                       |
| Backend tests      | `dotnet test backend`                        |
| Backend run        | `dotnet run --project backend/src/FavoriteMeals.Api` |
| Frontend install   | `npm ci --prefix frontend`                   |
| Frontend tests     | `npm test --prefix frontend '--' --run`      |
| Frontend build     | `npm run build --prefix frontend`            |
| Frontend run       | `npm run dev --prefix frontend`              |

Notes for Windows (npm 10):

- A bare `npm install --prefix frontend` fails on Windows: npm treats it like
  `npm i -g` and looks for a `package.json` in the current folder. `npm ci`
  installs from the lockfile instead. To add a package, name it:
  `npm install --prefix frontend <package>`.
- Keep the quotes around `'--'`. Windows PowerShell removes a bare `--`, so
  `--run` would not reach Vitest and it would start in watch mode. The quoted
  form works the same in PowerShell and Bash.

If a command changes during scaffolding, update this table in the same commit.

## Backend rules

- Controllers stay thin: validate input, call a service, map the result.
- TheMealDB access goes through one typed `HttpClient` class behind an
  interface, so tests can replace it. Tests never call the real API.
- All SQL lives in repository classes and uses parameters. No string
  concatenation in SQL.
- Errors use the `{ code, message }` shape and the codes listed in the spec.
- Use async methods end to end. Pass `CancellationToken` through.

## Frontend rules

- Function components and hooks only.
- All HTTP calls go through one `api` module. Components do not call `fetch`.
- The frontend calls only the backend, never TheMealDB.
- Plain CSS or CSS modules. No UI component library.

## Features

Every new feature or change gets its own folder:

```
docs/specs/<ID>-<short-name>/
  spec.md     what and why (human-owned)
  plan.md     how (agent drafts, human approves)
  tasks.md    checkbox task list (agent keeps it current)
```

- IDs continue the sequence: US04, US05, and so on. Never reuse an ID.
- `spec.md` has a `Status:` line near the top: `Draft`, `Ready` or `Done`.
  Only the human changes it.
- Do not plan a feature whose status is `Draft`. Do not write code before its
  plan is approved.
- A change to a finished feature is a new feature with a new ID. Do not edit
  the spec of a feature whose status is `Done`.
- Do not add new stories to `docs/spec.md`. When a feature changes the scope,
  API contract or data model, update sections 2 to 5 of `docs/spec.md` in the
  same pull request, so that file always describes the current app.

When asked to add a new feature:

1. Create the next folder under `docs/specs/`.
2. Copy `docs/specs/_TEMPLATE/spec.md` into it and fill it in from the
   description given. Mark every assumption `[confirm]` and list the open
   questions. Set `Status: Draft`.
3. Run `node tools/dashboard.mjs`, then stop and wait for the human.

The prompts for planning, implementing and reviewing a feature are in
`docs/specs/README.md`.

## Working rules

- Work on one feature at a time, on a branch named
  `feature/<ID>-<short-name>`.
- Write the failing tests first, then the code.
- Stay inside the story's scope. If something outside it looks wrong, report
  it instead of changing it.
- If the spec is unclear or seems wrong, stop and ask. Do not guess.
- Before saying work is done, run the build and test commands and show the
  output.
- Tick tasks in the feature's `tasks.md` as they are completed.
- Commit messages start with the story ID, for example
  `US01: add meal search endpoint`.
- After finishing any stage or ticking tasks, run: node tools/dashboard.mjs

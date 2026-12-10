# Favorite Meals: project rules

Read `docs/spec.md` before any work. It is the source of truth.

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
/docs/spec.md        requirements (human-owned)
/docs/plan.md        technical plan (agent drafts, human approves)
/docs/tasks.md       task list with status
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

## Working rules

- Work on one story at a time, on a branch named `feature/US0X-short-name`.
- Write the failing tests first, then the code.
- Stay inside the story's scope. If something outside it looks wrong, report
  it instead of changing it.
- If the spec is unclear or seems wrong, stop and ask. Do not guess.
- Before saying work is done, run the build and test commands and show the
  output.
- Update `docs/tasks.md` as tasks are completed.
- Commit messages start with the story ID, for example
  `US01: add meal search endpoint`.
- After finishing any stage or ticking tasks, run: node tools/dashboard.mjs

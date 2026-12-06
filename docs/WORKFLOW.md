# Favorite Meals: spec-driven workflow

How to build the app with Claude Code, one stage at a time. Each stage has a
prompt to paste, what you should get back, and what you check before moving on.

Legend: **You** = a human decision. **Agent** = Claude Code does the work.

## Before you start

Install: Git, the .NET SDK (10 or later), Node.js (current LTS), Claude Code.
Optional: a GitHub repository and the `gh` CLI, if you want real pull requests.
Without them, stop each story at "commit on the branch" and merge locally.

Set up the folder:

```
mkdir favorite-meals
cd favorite-meals
git init -b main
mkdir docs
```

Copy `CLAUDE.md` to the folder root, and `spec.md` and `WORKFLOW.md` into
`docs/`. Then:

```
git add .
git commit -m "Add spec and project rules"
claude
```

---

## Stage 1: Requirement (You)

Already done: `docs/spec.md`. Read it once from top to bottom. Change anything
you disagree with now, because every later stage builds on it.

**Check:** you could explain each acceptance criterion to someone else.

---

## Stage 2: Explore and plan (Agent, plan mode)

Switch Claude Code to plan mode (press Shift+Tab until the mode indicator
shows plan mode). In plan mode the agent can read and research but not edit.

Prompt:

```
Read CLAUDE.md and docs/spec.md.

1. Call both TheMealDB endpoints in section 3 of the spec once and confirm
   the field names and what is returned when nothing matches.
2. List anything in the spec that is ambiguous, contradictory or missing.
   Ask me your questions before planning.
3. Then propose a technical plan: project layout, classes and their
   responsibilities, database setup, how the frontend is organized, and the
   testing approach for each acceptance criterion.

Do not write any code.
```

**What you get:** findings about the real API, a short list of questions, and
a plan.

**Check:** answer the questions. If an answer changes the requirement, update
`docs/spec.md` yourself first.

---

## Stage 3: Plan approval (You)

Review the plan against this list:

- Does it cover all three stories and nothing more?
- Does it follow the stack and rules in `CLAUDE.md`?
- Is every acceptance criterion matched to a test?
- Is anything more complicated than this small app needs?

Ask for changes until you are satisfied. Then leave plan mode and prompt:

```
The plan is approved. Save it as docs/plan.md.
```

---

## Stage 4: Task breakdown (Agent)

Prompt:

```
Create docs/tasks.md from docs/plan.md.

Group tasks as: Setup, US01, US02, US03.
Each task is small enough to finish and verify by itself, and names the
acceptance criterion it satisfies (for example "US01-3").
Use checkboxes so status can be tracked. Do not start implementing.
```

**Check:** the Setup group contains only scaffolding (projects, test projects,
database creation, a health check). Commit `plan.md` and `tasks.md`.

---

## Stage 5: Implement (Agent)

Do Setup first, then one story at a time. Start each story with a clean
context: type `/clear` before the prompt.

Setup prompt:

```
Implement the Setup tasks in docs/tasks.md on a branch named feature/setup.
Verify that every command in the CLAUDE.md table works, and fix the table if
a command differs. Show me the output of the build and test commands.
```

Story prompt (change the story ID each time):

```
Implement US01 from docs/spec.md, following docs/plan.md and the US01 tasks
in docs/tasks.md.

- Create branch feature/US01-search-meals.
- Write the failing tests first, one or more per acceptance criterion, with
  the criterion ID in the test name.
- Then write the code to make them pass.
- Stay inside US01. Do not start US02 or US03.
- Tick off tasks in docs/tasks.md as you complete them.
```

---

## Stage 6: Verify (Agent)

The agent normally does this as part of stage 5. If it did not show proof,
prompt:

```
Run the backend build and tests and the frontend build and tests. Paste the
full summary output. If anything fails, fix it and run again until all pass.
Then start both apps and tell me how to try US01 in the browser.
```

**Check:** try the story yourself in the browser. Try the unhappy paths too:
a one-letter query, a query with no results, and searching with your
internet connection off.

---

## Stage 7: Self-review (Agent)

Prompt:

```
Use a subagent that has not seen this conversation to review the diff of this
branch against main. It should check:
- every US01 acceptance criterion in docs/spec.md is implemented and tested
- the rules in CLAUDE.md are followed
- nothing outside US01 was changed
- error handling, input validation and SQL parameters are correct
Report the findings as a list. Then fix the valid ones and rerun the tests.
```

---

## Stage 8: Open the pull request (Agent)

Prompt:

```
Commit the work and open a pull request to main. In the description include:
- a short summary of what changed
- a table of each US01 acceptance criterion and the test that proves it
- the test command output
- anything I should look at closely, and anything left open
```

Without GitHub, use: `Commit the work on this branch and write the same
description into docs/pr-US01.md.`

---

## Stage 9: Human review and merge (You)

You are checking intent, not syntax:

- Does the behavior match the spec when you use the app?
- Does the criterion-to-test table hold up? Open two or three of the tests.
- Is there code you do not understand? Ask the agent to explain it.
- Is anything out of scope?

Leave comments on the PR, ask the agent to address them, then merge.

Repeat stages 5 to 9 for US02 (`feature/US02-add-favorite`) and US03
(`feature/US03-my-favorites`).

---

## What to watch for while you do this

- **How many questions stage 2 raises.** Each one is a gap that would have
  become a wrong guess in the code.
- **How much you correct at stage 3 versus stage 9.** Corrections at the plan
  are cheap. Corrections at the PR mean the spec or plan was thin.
- **Whether the agent stays in scope.** If it drifts, tighten the "out of
  scope" list in the spec or the working rules in `CLAUDE.md`.
- **Rules you repeat.** Anything you tell the agent twice belongs in
  `CLAUDE.md`.

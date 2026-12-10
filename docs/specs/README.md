# Feature specs

One folder per feature: `<ID>-<short-name>/` holding `spec.md`, then
`plan.md` and `tasks.md` as the feature moves forward. `docs/spec.md`
describes the app as first built (version 1).

Build one feature at a time. Suggested order: US04, US05, US06.

## Prompts for Claude Code

Replace `US04-search-as-you-type` with the folder you are working on.
Type `/clear` before starting each feature.

### 1. Plan (in plan mode: Shift+Tab until the indicator shows plan mode)

```
Read CLAUDE.md and docs/specs/US04-search-as-you-type/spec.md, then the
existing code and tests this feature touches.

List anything ambiguous, and anything that conflicts with existing behavior
or existing tests. Ask me before planning.

Then propose a plan for this feature only: files to change, the test for each
acceptance criterion, and which existing tests must change and why.

Do not write code. When I approve, save the plan as plan.md and a task list
with checkboxes as tasks.md in the same folder, commit both, then stop and
wait for me.
```

### 2. Implement

```
Implement docs/specs/US04-search-as-you-type following its plan.md and
tasks.md.

- Create branch feature/US04-search-as-you-type.
- Write the failing tests first, with the criterion ID in each test name.
- Tick tasks in tasks.md as you complete them.
- Stay inside this feature.
- Run all backend and frontend tests and both builds, and show the output.
- Run: node tools/dashboard.mjs
```

### 3. Review

```
Use a subagent that has not seen this conversation to review the diff of this
branch against main: every acceptance criterion in the spec is implemented
and tested, CLAUDE.md is followed, nothing outside the feature changed.
Report findings as a list. Then fix the valid ones and rerun the tests.
```

### 4. Pull request

```
Commit the work and open a pull request to main. Include a summary, a table
of each acceptance criterion and the test that proves it, and the test
output.
```

### 5. After you merge

Set `Status: Done` near the top of the feature's `spec.md`, commit, and run
`node tools/dashboard.mjs`.

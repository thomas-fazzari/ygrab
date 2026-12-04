---
name: git-workflow
description: Use before you create a branch, write a commit message, title a pull request or split a change into stacked pull requests. Covers branch names, gh stack and the Conventional Commits type to pick.
---

# Git workflow

## Branches

Branch from `master` by default. Name the branch after the type of its main commit and a short subject.

## Stacked pull requests

Split a change that has several reviewable steps into a stack with `gh stack`, such as a migration, then the handlers, then the endpoints. Each branch targets the branch below it. Run `gh stack --help` for the commands.

## Commits

Put the description in the PR. Pick the first type that applies to the main change. Tests, docs or formatting that come with a change of code do not count:

| Order | Question                                                  | Type       |
| ----- | --------------------------------------------------------- | ---------- |
| 1     | Does it fix a bug?                                        | `fix`      |
| 2     | Does it change functionality or the output a client sees? | `feat`     |
| 3     | Does it add or change tests?                              | `test`     |
| 4     | Does it change code style or formatting?                  | `style`    |
| 5     | Does it change documentation?                             | `docs`     |
| 6     | Does it change the build or the deployment?               | `build`    |
| 7     | Does it change infrastructure, DevOps or backups?         | `ops`      |
| 8     | Is it a maintenance or other non-code task?               | `chore`    |
| 9     | Does it restructure code specifically for performance?    | `perf`     |
| 10    | Does it restructure code without changing behavior?       | `refactor` |

---
name: openspec-update-change
description: Revise an existing OpenSpec proposal, design, spec delta or task list.
---

Identify the active change with `npm run --silent spec -- list --json`.
Read the current artifacts, implementation and accepted specs. Reconcile
dependencies in the order returned by
`npm run --silent spec -- status --change <id> --json`. Preserve completed
work, flag tasks that need rechecking and add concrete acceptance scenarios.
Run `npm run --silent spec -- validate <id> --strict` and summarize changes.

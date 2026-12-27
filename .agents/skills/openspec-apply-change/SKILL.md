---
name: openspec-apply-change
description: Implement an authorized OpenSpec change and verify each task.
---

Select the active change with `npm run --silent spec -- list --json`.
Run `npm run --silent spec -- instructions apply --change <id> --json`.
Read the listed context files. Resolve missing prerequisites before coding.
Work through incomplete tasks within scope. Check off each task only once
verified. If implementation reveals a spec mismatch, reconcile the affected
artifacts first. Follow AGENTS.md for review and verification. Report tests,
remaining tasks and any blockers.

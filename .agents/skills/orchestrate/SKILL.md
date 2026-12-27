---
name: orchestrate
description: Coordinate large features, refactors, migrations, audits and broad research. Use when the user asks to orchestrate or parallelize a large task or requests /orchestrate.
---

# Orchestrate

Read the repository's [AGENTS.md](../../../AGENTS.md) for roles, effort, delegation fallbacks,
security, review rules and the OpenSpec lifecycle. The lead owns integration and Git operations.
Use the user's request as the brief. Keep research and planning tasks read-only unless the
requested deliverable includes files. Never advance a proposal to implementation without the
owner's request.

1. **Scope.** Identify relevant specs, conventions, code and tests. Ask only about unresolved
   decisions that would change the outcome.
2. **Design.** For independent design questions, assign one researcher per area. Read the
   evidence, resolve conflicts and share a short plan of reviewable milestones. Proceed within
   the approved scope.
3. **Implement.** Record the starting commit with `git rev-parse HEAD` (or the empty tree for an unborn branch) and inspect `git status`
   before each milestone. Track prior edits separately. Assign disjoint work by role, specifying
   file ownership, expected checks and a no-commit instruction. Integrate the results.
4. **Review and fix.** Apply the repository review cycle to each completed milestone. Give the
   reviewer the original brief, base commit and scope. Inspect `git diff <base>` and
   `git status --porcelain`, including the contents of new files. Record severity, file and line,
   failing scenario and proposed fix for each issue. Track each response through resolution and
   re-review. Report unavailable or failed reviews explicitly.
5. **Verify.** Have a scout run the relevant checks and builds, then `./dev.ps1 check` last for
   implementation work. Report the outcome, fixes, checks run, actual failures and remaining gaps.

---
name: openspec-propose
description: Plan a behavior or architecture change with the repository’s spec-driven schema.
---

Inspect the applicable code, tests and existing specs. Check that the root from
`npm run --silent spec -- context --json` is this checkout. Inspect active
changes before choosing a unique kebab-case name. From the repository root,
run `npm run --silent spec -- new change <id>`, then
`npm run --silent spec -- status --change <id> --json`.

For each required artifact in dependency order, read its prerequisites and use
`npm run --silent spec -- instructions <artifact> --change <id> --json`.
Follow the template and project rules in the response. Add concrete scenarios,
test tasks and scope exclusions. Write deltas under the change directory.
Run `npm run --silent spec -- validate <id> --strict`. Summarize the proposal
for review. Leave code untouched during planning.

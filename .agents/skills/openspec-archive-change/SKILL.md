---
name: openspec-archive-change
description: Archive a completed OpenSpec change and verify the resulting specifications.
---

Read `npm run --silent spec -- instructions archive --change <id> --json`.
Confirm the tasks, implementation, review and checks are complete. Compare
deltas with current requirements. Run
`npm run --silent spec -- validate <id> --strict`, then
`npm run --silent spec -- archive <id> --yes` for an authorized archive.
Only add `--skip-specs` if every delta has already been merged and verified.
Inspect the resulting diff and run `npm run check`. Report the archive path
and changed capabilities.

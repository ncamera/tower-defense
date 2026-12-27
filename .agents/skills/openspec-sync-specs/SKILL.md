---
name: openspec-sync-specs
description: Merge verified requirement deltas into current specs while leaving a change active.
---

Use this only when a separate sync is requested. The normal archive step merges
deltas automatically. Inspect `npm run --silent spec -- show <id> --json` and
read all delta and current spec files. Compare each requirement with its tested
implementation. Merge verified additions, complete modifications, removals and
renames by heading. Preserve unrelated content and avoid duplicate scenarios.
Stop on conflicts. Run `npm run check` and report which deltas were merged.

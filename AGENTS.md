# Tower defense development

Use English in all project materials, including code, specs and agent briefs.
Only Spanish localization values in `game/*.es.json` may use Spanish.
Answer the user in their language. Keep credentials and private local settings
outside version control. Inspect staged changes before committing.

## Engineering

- Use headless Godot for automated checks. For captures or GPU measurements
  verify the secondary screen index first and pass `-Screen` to the development
  script or `--screen` to Godot. Keep the primary monitor free during QA.

- Follow [interface localization](docs/localization.md) for every player-facing
  change. Add stable keys to both catalogs, including contextual feedback and
  accessibility text. Keep player data independent of translated strings.
  Run `npm run check:i18n` and inspect both languages with larger text.
  Review control prompts, meaning without sound or color, overflow, reading
  order, performance and changed assets. Never silence a check to ship copy.
- Use the [quality dictionary](docs/quality-dictionary.md) to choose relevant
  experiments. Record the player benefit and workload for each trade-off.

- Target a readable, elevated 3D view on PC. Keep rules in `sim/` free of
  engine calls. Use `game/` for Godot 4.8 .NET presentation and input.
- Add regression cases in `tests/` for rule changes. For performance claims,
  record hardware, build, workload, sample window and frame or tick percentiles.
- Use `./dev.ps1 setup` to prepare the checkout. Run `./dev.ps1 check` for full
  verification, `./dev.ps1 play` for interactive tests and `./dev.ps1 bench`
  for measurement. Run `npm run check` for the harness alone.

## Agent workflow

In Codex and ChatGPT inherit the selected OpenAI model. In Claude use Opus 5.5
with high effort for the main thread and the corresponding 5.5 aliases below.
Never use Fable or other model families.

| Role | Scope | Effort | Claude |
| --- | --- | --- | --- |
| researcher | Design, diagnosis and comparisons | high | opus |
| implementer | Large or delicate changes and review fixes | medium | opus |
| reviewer | Independent milestone review | medium, high for critical work | opus |
| worker | Bounded scripts, docs, tests and routine refactors | high | sonnet |
| scout | Locate, inspect, run checks and perform mechanical edits | high | haiku |

Delegate independent work in parallel. Use the lower tier only when errors are
cheap and visible. Escalate ambiguous, dubious or twice-failed scout or worker
results one tier. Verify critical claims against diffs and tests.
Use [orchestrate](.agents/skills/orchestrate/SKILL.md) for large work. For
multi-phase or fan-out work, use one Workflow per phase with the appropriate
`agentType`, reading results before advancing. Fall back to native sub-agents.
Give researchers and reviewers the goal and scope without a proposed answer.
Use disjoint file ownership or separate worktrees for parallel edits.

Review completed milestones, features, code before commit or PR, critical
changes and unreviewed changes exceeding about 300 lines or five logic files.
Use high review effort for security, auth, money, data loss, concurrency,
irreversible migrations and public APIs. Skip trivial and exploratory reviews.
An independent reviewer checks the full diff including new files against the
original brief. Send all findings back to the implementer to fix or justify.
Re-review major and blocking fixes. Ask the owner about unresolved major or
blocking findings after two rounds.

## OpenSpec

Use `npm run --silent spec -- <arguments>` from the repository root for the
locked CLI. This disables telemetry. The lock uses a patched `cross-spawn`
override for Windows. Recheck it when upgrading OpenSpec.

Read `openspec/config.yaml` and relevant current requirements in `openspec/specs/`.
Use `openspec/changes/<change-id>/` for behavior and architecture changes.
Documentation, formatting and fixes that restore specified behavior can skip
proposals. Keep changes in sync with implementation. Archive completed changes
to update current requirements and retain the history in `openspec/changes/archive/`.

Read the matching `SKILL.md` under [shared skills](.agents/skills/) for
`openspec-explore`, `openspec-propose`, `openspec-update-change`,
`openspec-apply-change`, `openspec-sync-specs` or `openspec-archive-change`.
Use these files directly if the host does not discover them automatically.
Treat proposal-only requests as planning. Implement only within the owner's
authorized scope.

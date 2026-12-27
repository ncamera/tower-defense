# Design

## Context

Cinderwatch uses a fixed-step simulation and a Godot canvas over a batched 3D board. The existing save uses three ranks and a sibling writer lease.

## Goals / Non-Goals

Preserve deterministic aim, opening-layout retry, readable masses and the original executable entry points. Avoid a rendering dependency in combat, a forced difficulty increase or a new account system.

## Decisions

- Use four diamonds of permanent plates, with one inexpensive root, two specialties and a combination finisher each. A shared catalog owns prices, text and dependencies to prevent UI drift. Temporary dawn choices keep a first attempt interesting before a permanent purchase.
- Keep hit effects as transient simulation events. This makes secondary attacks and skill procs visible at the right positions without collision checks in the renderer. Cap chain reactions and streak refunds so a single blast cannot refund itself.
- Use screen-printed cobalt and vermilion on pale stock. Carve new silhouettes in batched geometry and stamp matching symbols onto the canvas. Keep contrast on the road while reserving hatching for the margins. Shape procedural one-shots around the physical tool.
- Store a versioned node mask and highest cleared edition. Convert prior ranks into their exact cumulative cost because the new effects have different prerequisites.

## Risks / Trade-offs

- Dense impacts can hide survivors. Limit transient lists and mixer voices and offer reduced motion.
- The first crossfire may trivialize later runs. Test a clean clear and separately exercise tougher editions with stronger defenses.
- Profile corruption or another writer can discard progress. Retain atomic replacement, a writer lease and session-only fallback. Test against disposable paths.

## Migration Plan

Read the old file in place and convert it in memory. Preserve an original backup before the first migrated write. For rollback, close the game and restore that backup before running the previous build. Progress made in the new version belongs to the new format.

# Design

## Context

The fixed-step siege already owns three nights, a permanent plate mask, per-source kills and an exclusive workshop writer. Its 50-tick streak expiry outlasts a typical gap between groups. Even unattended crossfire can generate a single chain across the entire final night.

## Goals / Non-Goals

Preserve old saves, the classic benchmark and the living-print identity. Keep combat independent of presentation settings. Target an English and Spanish main game with a separate translation catalog. The classic debug sandbox remains unchanged.

## Decisions

- Use one profile per slot and save only committed preparation state. Whole-night replay avoids a fragile snapshot of every transient animation, cooldown and combat object. Keep rewards and checkpoint invalidation in a single atomic replacement.
- Keep device preferences separate. Preview risky display changes with timeout before persistence. Use a logical canvas for interface sharpness independent of 3D scale.
- Present one main action per view with visible secondary affordances and stable navigation. Use an illustrated cover and quieter board margins, contrast, shadows and animation to separate layers. Prefer optional visual feedback over an always-growing counter.
- Reward only heavy units caught by a manual Seal. Count the first two, double the rebate with Royalty. Show near-gate damage before the player loses integrity.

## Risks / Trade-offs

- Display failure or focus loss can strand a player. Revert unconfirmed changes and default to pausing on focus loss.
- Translated strings can clip. Check real rendered screens and keep text out of gameplay rules.
- Driver caches, frame caps and idle menus distort comparisons. Measure equivalent combat workloads in fresh exported processes and record noise and counter definitions.

## Migration Plan

Keep the first file in the original location. Recognize earlier versions, preserve a backup before conversion and reject malformed or future data. Use separate paths for additional slots and an isolated profile for quick play, captures and tests.

# Design

## Context

An orthographic fixed board mixes a 3D print and hand-drawn overlays. Hitscan trajectories do not always end at the struck enemy. The playfield and menus currently read absolute OS positions.

## Goals / Non-Goals

Give each weapon a short, readable response. Keep gameplay deterministic, bound optional effects and retain settings compatibility. Do not change system-wide speed, balance, or save identities.

## Decisions

- Collect bounded transient contact records at actual damage sites. Keep traces and contact marks separate. Reserve motion and particle budgets for important events. Reproject world-anchored impacts during camera impulses.
- Use the existing stylized shader, warm local pools, rim accents and differentiated mechanical animation. A full-screen postpass would also brighten the paper and interface.
- Keep native input by default. An opt-in captured cursor consumes unscaled relative motion into fractional board coordinates. Scaling absolute positions would misalign clicks. Restore native input when leaving play.
- Split controls by purpose, combine quick presets with explicit overrides and show dependency states. Persist new fields with defaults. Keep both catalogs and automated replays in sync.

## Risks / Trade-offs

- Capture and focus transitions can generate unintended input. Test state changes and guard the activation click.
- Light and particle emissions may saturate the page. Limit simultaneous effects, honor accessibility controls and compare fixed workload metrics.
- The headless display uses a dummy renderer. Run real graphics checks on a verified secondary screen.

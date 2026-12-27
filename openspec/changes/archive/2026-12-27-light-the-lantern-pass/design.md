# Design

## Context

The board and menus share a logical 1280 by 720 canvas. A separate fixed tick simulation drives the horde. Hand-drawn controls require consistent input geometry, navigation and redraws.

## Goals / Non-Goals

Keep input intent stable across temporary UI states. Unify an original woodblock illustration and the 3D field around a lantern bearer crossing a tidal pass. Preserve the rules, screen projection and serialized player data. Exclude classic mode and save repair.

## Decisions

- Keep temporary aim and menu pointer state distinct from the player's selected tool and saved controls. Use shared bounds for visible overlays and hit tests. Convert cooldown ticks with the configured speed at presentation time.
- Track effective renderer state to avoid unnecessary resets during sound and input adjustments. Keep display confirmation controls alive across countdown updates. Show reasons for unavailable rows with localized strings.
- Follow the quality dictionary's value hierarchy, silhouette readability, motivated lighting and leading lines. Use petrol shadows, jade mist, warm stock, copper moon and lantern gold. Replace oversized page symbols with a physical pass, low sockets and a gatehouse. Keep terrain decorations outside the lane. Draw localized labels at runtime.
- Use bounded geometry, restrained ambient motion and explicit focus marks. Reuse existing resource imports and rendering quality tiers.
- Temporarily uncover the frozen 3D scene while the graphics preview is held. Refresh the world with zero elapsed time so lighting reflects the chosen options without changing combat or requiring a second viewport.

## Risks / Trade-offs

Decorative props can mask sites and a dark interface can obscure text. Review real captures at 720p and high contrast, check silhouettes on crowded nights, run isolated replays and test the exported build. Maintain focus recovery and timed display rollback.

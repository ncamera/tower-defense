# Design

## Context

The existing independent fixed-step library is a useful test bed. Keep the current battle, scene and benchmark for comparison.

## Goals / Non-Goals

Support immediate play, short retries and a readable view of hundreds of units. The prototype uses one pass, with no requirement for individual rigid bodies, general navigation, commercial art or online saves.

## Decisions

- Route through a new Godot entry scene. Preserve the original scene for classic and benchmark requests to avoid invalidating the earlier measurements.
- Model a broad, narrowing pass and crowd pressure in plain C# at 60 Hz. Fire down a direction or an oscillating arc. Use batched meshes for presentation. Avoid rigid-body costs and random nearest-target weapon choices.
- Separate run gold from workshop currency. Award once per terminal transition, store a small validated local profile under user data and keep automation separate. Daytime refunds allow planning without charging for mistakes.
- Render world-space fire cues independently of the simulation. Synthesize original short effects locally and bound concurrent sounds. Pair them with visible state so muted play remains viable.

## Risks / Trade-offs

- Dense fire obscures geometry. Use compact effects, explicit aim guides and motion controls.
- Repeated grinding can eclipse skill. Test a fresh-profile win with deliberate placement and an unprotected loss.
- Art and balance remain provisional. Check a Windows export on the development GPU and avoid extrapolating the classic benchmark.

## Migration Plan

No existing save conversion. Switching the entry scene back to Outpost restores the old default.

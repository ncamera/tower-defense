# Design

## Context

Volleys identify firing intent, contacts identify direct hits and deaths can include ongoing burn. The manual Seal produces contacts between simulation steps. The renderer already batches light and armored enemies and synthesizes sound effects locally.

## Goals / Non-Goals

Use a short contact pose, recovery and a readable silhouette for each weapon. Keep the mix legible at high speed. Preserve simulation timing and targeting. No camera escalation, new cues on the HUD or per-enemy player nodes.

## Decisions

- Use the actual shot direction for the mechanism. A predictive windup would imply targets that may have moved. Drive response from elapsed time and use distinct settling curves for metal, wood and wax.
- Use vertex motion and existing instance data for the crowd. Individual character rigs would multiply work per enemy. Keep feet and crests local to each silhouette.
- Reserve strong marks for fresh direct contacts. Merge nearby debris and bursts, keep the Seal boundary intact and make a fatal blow read as a split or collapse. Larger sprays would compete with the reticle.
- Synthesize material accents at startup. Select one per batch with a shared cooldown and prioritize armor. Reserve voices for alerts. Trigger the manual stamp immediately and process echo hits once with the step. Expose the first indirect death position per step so isolated burn deaths retain feedback. Inferring the cause by comparing position lists would misclassify victims beyond the direct contact budget.

## Risks / Trade-offs

Rapid fire can restart a pose before rest. Check the fastest speed and retain an immediate contact frame. Low motion and zero particles can remove secondary information. Check static shape cues in both languages. Verify audible timing in a recording because headless replays cannot assess the mix.

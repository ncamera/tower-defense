# Proposal

## Why

Players currently land on a noisy battlefield with no way to resume, configure their device or learn the controls before combat. Constant kills make the streak uninformative.

## What Changes

- Start on an illustrated title screen. Offer three independent saves, explicit checkpoints, pause, help, return and exit. Keep an isolated fast development route.
- Add bilingual interface resources, keyboard menu navigation, accessibility, gameplay, audio and display options with safe recovery.
- Separate actions from telemetry, improve depth and movement, and replace the automatic streak with a tactical Seal bonus and gate threat forecast.
- Measure real graphics configurations on the same siege in an exported build. Exclude cloud storage, mid-combat snapshots, full controller support and changes to the legacy classic experiment.

## Capabilities

### New Capabilities
- `player-session` covers entry, save files, checkpoints, configuration and language.

### Modified Capabilities
- `siege-defense` revises combat feedback, targeting and visual hierarchy.

## Impact

Affects Godot menus, presentation, saves and startup, fixed-step simulation, verification, performance tooling and player documentation. Legacy profiles need safe migration.

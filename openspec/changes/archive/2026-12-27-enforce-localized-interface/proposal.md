# Proposal

## Why

The bilingual interface can silently fall back to English or display the wrong units, grammar or keys. Players need readable, consistent instructions as new features land.

## What Changes

- Pair English and Spanish resources with stable identifiers and enforce translation checks.
- Format player values and control prompts in context. Improve typography with a bundled variable face and test the result on screen.
- Document localization review and preserve a searchable game quality reference.

## Capabilities

### New Capabilities

### Modified Capabilities

- `player-session` covers localized presentation and typography.
- `development-harness` covers new interface copy and catalog integrity checks.

## Impact

Godot presentation, embedded catalogs, build checks, font distribution and contribution instructions change. Existing profiles, rules and saved preferences remain compatible. Additional languages, full bidirectional layout support and implementing every reference technique are outside this change.

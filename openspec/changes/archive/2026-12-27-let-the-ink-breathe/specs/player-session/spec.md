# Spec Delta

## ADDED Requirements

### Requirement: Quiet menu motion
Menus SHALL keep primary actions and focus visually distinct while using concise labels and contextual instructions. Page and focus transitions SHALL preserve stable hit targets and respect reduced motion.

#### Scenario: Navigate without waiting
- **WHEN** the player opens settings, changes tabs immediately and drags a slider
- **THEN** the selected control responds before the transition finishes and adjusting the value does not restart page entry

#### Scenario: Skip the animation
- **WHEN** reduced motion and large text are enabled in either language
- **THEN** the final focus mark and selected category appear immediately and save warnings and confirmation choices remain readable

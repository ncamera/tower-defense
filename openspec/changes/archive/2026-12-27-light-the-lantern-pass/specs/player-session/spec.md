# Spec Delta

## ADDED Requirements

### Requirement: Predictable settings
The player SHALL see which settings are constrained, retain the desired values behind those constraints, and be able to adjust options without a stray label click changing a value or a display timeout stealing focus.

#### Scenario: Inspect a constraint
- **WHEN** reduced motion is enabled and the player inspects recoil in English or Spanish
- **THEN** the row explains the constraint and restoring motion restores the chosen recoil

#### Scenario: Resume a precise aim
- **WHEN** the player pauses with an adjustable pen over a site, changes volume and returns with the menu cursor elsewhere
- **THEN** aim resumes at the original board position and changing volume does not reconfigure graphics

#### Scenario: Consider a display change
- **WHEN** the player hovers over a confirmation button for two countdown updates
- **THEN** its visible hover remains and the original timeout still applies

#### Scenario: Inspect board lighting
- **WHEN** the player changes brightness and holds the preview control in graphics settings
- **THEN** the board shows the current rendering settings without advancing the battle
- **AND** releasing the control restores the same settings page

### Requirement: Illustrated front door
The title and menu hierarchy SHALL use a common lantern and ink landscape with localized text drawn separately from illustration.

#### Scenario: Read the jacket
- **WHEN** the player visits the cover and options in either language with enlarged text and reduced motion
- **THEN** the primary action, current option and focus remain readable on stationary backgrounds

# Siege defense specification

## Purpose

Test deliberate firing angles and the appeal of a persistent, three-night defense on a single elevated PC battlefield.

## ADDED Requirements

### Requirement: Daylight deployment

The player SHALL be able to spend a limited daytime budget on distinct directional guns or income buildings, preview their choices and change aim or sell during preparation.

#### Scenario: Crossfire
- **WHEN** a player picks a free site and aims a weapon before starting a night
- **THEN** a preview shows its line or sweep, the confirmed cost is deducted once and its shots follow the set direction rather than tracking the nearest unit
- **AND** cancelling an unconfirmed action costs nothing

#### Scenario: Investment
- **WHEN** an income building survives a night and another day begins
- **THEN** the new budget includes its bonus and the occupied site remains unavailable for a gun until sold

### Requirement: Horde and intervention

The game SHALL alternate preparation with three escalating attacks by a crowd that bunches in a narrow pass. The player can move an automatically attacking rider and trigger a cooldown-limited area strike.

#### Scenario: Protect the keep
- **WHEN** a night is running and an area strike is ordered
- **THEN** nearby enemies take damage, a cooldown becomes visible and immediate repeat use is blocked
- **AND** enemies reaching the keep reduce integrity

#### Scenario: Resolve the siege
- **WHEN** the third attack is cleared with integrity remaining
- **THEN** victory is shown, distinguishing a flawless defense
- **AND** reaching zero integrity on any night instead ends the attempt in defeat

#### Scenario: Take a break
- **WHEN** the player pauses a running attack
- **THEN** combat and cooldowns freeze until resumed

### Requirement: Lasting progress

Completed wins and defeats SHALL grant workshop currency based on kills. The player can buy permanent improvements and retry without paying twice for the same result.

#### Scenario: Return stronger
- **WHEN** a player buys an affordable improvement after a loss and restarts the application
- **THEN** the new rank and remaining funds are restored and the upgrade affects subsequent attempts

### Requirement: Combat feel and accessibility

The player SHALL receive short, distinct audiovisual signals for construction, attacks, kills, damage and results, including a visible escalating streak, with independently adjustable muting and reduced motion.

#### Scenario: Burst of kills
- **WHEN** several enemies fall in rapid succession
- **THEN** a shared streak rises, impacts remain legible and simultaneous sounds are bounded
- **AND** muting preserves gameplay and visual information, while reduced motion suppresses camera impulses

### Requirement: Classic access

The original prototype SHALL remain available separately.

#### Scenario: Launch classic mode
- **WHEN** the game is started with the classic scenario option
- **THEN** the original single wave opens with its six pads and starting resources

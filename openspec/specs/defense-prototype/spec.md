# Defense prototype Specification

## Purpose

Capture the current experimental single-wave game and its repeatable simulation
test. These scenarios cover ordinary play and exclude benchmark and capture modes.

## Requirements

### Requirement: Tower placement

The player SHALL be able to buy one tower per empty pad for 50 coins before
or during the wave, including while paused.

#### Scenario: Spend the starting budget

- **WHEN** the player left-clicks two different pads before starting the wave
- **THEN** two towers appear and the balance falls from 100 to zero
- **AND** clicking an occupied pad or an unaffordable third pad changes nothing

### Requirement: Wave resolution

Towers SHALL fire automatically at the most advanced enemy within range.
Each kill awards eight coins and each escape costs one life. The player wins
when all 40 enemies have been resolved with at least one life remaining.

#### Scenario: Unprotected route

- **WHEN** the player starts the wave and leaves all six pads empty
- **THEN** the fifth escape ends the game in defeat with zero lives

#### Scenario: Reproducible winning simulation

- **WHEN** the simulation starts with towers on zero-based pads 1 and 3
- **AND** before each tick it attempts to buy the next pad in order 0, 4, 2, 5 until all are built
- **THEN** each run ends in victory on tick 2216 with 40 kills, five lives and 120 coins

### Requirement: Pause and restart

The game SHALL begin paused, toggle wave progress with Space and restart with R.

#### Scenario: Pause a running wave

- **WHEN** the player presses Space during combat
- **THEN** enemy progress and firing stop until the player resumes with Space or resets

#### Scenario: Start over

- **WHEN** the player presses R during play or after victory or defeat
- **THEN** the game returns to a paused board with six empty pads, no enemies, five lives and 100 coins

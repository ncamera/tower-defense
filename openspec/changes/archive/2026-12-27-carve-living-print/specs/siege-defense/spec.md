## ADDED Requirements

### Requirement: Living print combat
The siege SHALL depict a carved print in elevated 3D with ink creatures, a paper lane, matching workshop motifs and distinct audiovisual weapon impacts tied to actual attacks.

#### Scenario: Overprint
- **WHEN** a wax shot ignites a surviving enemy and a piercing cut hits it before the burn ends
- **THEN** it triggers an additional visible damaging burst nearby
- **AND** the rapid weapon can ricochet to another enemy in range

#### Scenario: Stamp
- **WHEN** the player uses a ready area strike
- **THEN** a seal marks the impact footprint and a distinct hit sounds if audio is enabled
- **AND** streak milestones can shorten the active cooldown by a bounded amount

### Requirement: Editions and temporary choices
The player SHALL be able to specialize during the siege and unlock optional harder editions for subsequent attempts.

#### Scenario: Fresh ink
- **WHEN** the player clears night one and chooses a temporary modifier
- **THEN** the next night reflects that choice and a new attempt starts without it

#### Scenario: Next edition
- **WHEN** the player completes the first edition and starts the next unlocked edition
- **THEN** the horde is tougher and clearing it pays more
- **AND** the first edition remains selectable

## MODIFIED Requirements

### Requirement: Lasting progress

Completed wins and defeats SHALL grant workshop currency based on kills. The player can buy permanent improvements from four connected branches and retry without paying twice for the same result.

#### Scenario: Return stronger
- **WHEN** a player buys an affordable improvement after a loss and restarts the application
- **THEN** the purchased node and remaining funds are restored and the upgrade affects subsequent attempts

#### Scenario: Follow the branches
- **WHEN** the player inspects a final node before buying both of its specialties
- **THEN** its effect, price and prerequisites are visible and purchase is blocked
- **AND** buying both opens the final node for a single purchase if affordable

#### Scenario: Transfer old progress
- **WHEN** a player with 10 unspent embers and legacy ranks 1, 2 and 3 opens the new workshop
- **THEN** the balance is 40 with all settings retained, including after saving and reopening
- **AND** a malformed or unsupported save is left untouched

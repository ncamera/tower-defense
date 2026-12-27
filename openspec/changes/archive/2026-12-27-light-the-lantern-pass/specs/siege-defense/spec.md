# Spec Delta

## ADDED Requirements

### Requirement: Intentional field commands
Editing a weapon SHALL preserve the player's next build selection. Interface overlays SHALL protect the board from unintended actions. Seal timing SHALL reflect combat speed.

#### Scenario: Change a gun
- **WHEN** the player picks Wax, edits a Type gun, moves over a control and cancels
- **THEN** the last field angle stays stable over the control and Wax is still selected after cancellation

#### Scenario: Reconsider a proof
- **WHEN** the player selects the same proof a second time before night
- **THEN** the choice clears and the player can make another selection

#### Scenario: Read a proof at half speed
- **WHEN** the player clicks the active proof banner during combat
- **THEN** no Seal is spent and a later 60-tick cooldown displays two seconds at half speed

### Requirement: Lantern pass composition
The board SHALL present a winding paper route between a dark breach and a lit stronghold. Scenery, controls and feedback SHALL keep the playable route distinct at rest and in combat.

#### Scenario: Read the way through
- **WHEN** preparing by day and fighting a crowded night in English or Spanish
- **THEN** available sockets, selected tools, the rider and the fortified destination remain distinct from passive scenery
- **AND** the current primary action and gate warning are legible even with motion reduced

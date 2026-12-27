# siege-defense Specification

## Purpose
Test deliberate firing angles and the appeal of a persistent, three-night defense on a single elevated PC battlefield.

## Requirements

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

### Requirement: Combat feel and accessibility

The player SHALL receive distinct audiovisual signals for construction, attacks, kills, damage and results, independently adjustable muting and reduced motion, and a forecast of incoming gate damage. The interface SHALL distinguish the primary action, other controls and passive statistics.

#### Scenario: Burst of kills
- **WHEN** several enemies fall in rapid succession
- **THEN** impacts remain legible and simultaneous sounds are bounded, without an automatic streak counter
- **AND** muting preserves gameplay and visual information, while reduced motion suppresses camera impulses

#### Scenario: Imminent breach
- **WHEN** two light enemies and a heavy enter the final stretch
- **THEN** the display warns of five potential damage and drops as threats are eliminated

### Requirement: Classic access

The original prototype SHALL remain available separately.

#### Scenario: Launch classic mode
- **WHEN** the game is started with the classic scenario option
- **THEN** the original single wave opens with its six pads and starting resources

### Requirement: Living print combat
The siege SHALL depict a carved print in elevated 3D with ink creatures, a paper lane, matching workshop motifs and distinct audiovisual weapon impacts tied to actual attacks.

#### Scenario: Overprint
- **WHEN** a wax shot ignites a surviving enemy and a piercing cut hits it before the burn ends
- **THEN** it triggers an additional visible damaging burst nearby
- **AND** the rapid weapon can ricochet to another enemy in range

#### Scenario: Stamp
- **WHEN** the player uses a ready area strike
- **THEN** a seal marks the impact footprint and a distinct hit sounds if audio is enabled
- **AND** directly hitting heavy enemies shortens the active cooldown by up to two seconds, while automatic kills and echoes grant no bonus

### Requirement: Editions and temporary choices
The player SHALL be able to specialize during the siege and unlock optional harder editions for subsequent attempts.

#### Scenario: Fresh ink
- **WHEN** the player clears night one and chooses a temporary modifier
- **THEN** the next night reflects that choice and a new attempt starts without it

#### Scenario: Next edition
- **WHEN** the player completes the first edition and starts the next unlocked edition
- **THEN** the horde is tougher and clearing it pays more
- **AND** the first edition remains selectable

### Requirement: Weapon signatures
Direct weapon contacts SHALL produce distinct marks on struck targets separate from the firing path. Movement, lighting and particles SHALL support those signals without changing combat or obscuring gate danger.

#### Scenario: Cut through a crowd
- **WHEN** Type, Shears and Wax hit enemies on a crowded night
- **THEN** their marks differ in shape and the weapons recoil and settle differently
- **AND** a repeated cut through empty space produces no hit mark

#### Scenario: Stamp at night
- **WHEN** the Seal lands with full effects
- **THEN** the impact illuminates the board locally and settles into an impression while nearby threats remain visible

#### Scenario: Quiet presentation
- **WHEN** motion, flashes and particles are reduced and the same input replay runs
- **THEN** contacts remain identifiable without camera movement, particle spray or bright pulses
- **AND** the kill count, damage, rewards and cooldowns match the normal replay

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

### Requirement: Illustrated field controls
The siege SHALL prioritize the current phase using pictorial controls, prices, localized contextual details and feedback tied to gameplay events. Settled screens SHALL omit redundant coaching and inactive alerts.

#### Scenario: From day to night
- **WHEN** the player selects a weapon, builds and starts a night
- **THEN** selection and price are clear during preparation and the night shows remaining enemies, gate health and Seal readiness without inactive shopping controls
- **AND** the gate warning appears with projected damage only while enemies threaten the gate

#### Scenario: Read a print
- **WHEN** the player inspects a locked, available or purchased plate by mouse or keyboard
- **THEN** the state is recognizable by shape, the chosen plate explains its effect and purchase conditions, and inspection costs no Ink

#### Scenario: Quiet effects
- **WHEN** playing in English or Spanish with high contrast, larger text and reduced motion
- **THEN** readiness, costs and selection remain clear without movement or color alone and clicking a visible interface panel cannot spend a Seal

### Requirement: Expressive combat responses
The siege SHALL distinguish weapon gestures, enemy weight and material impacts in a crowded wave without altering the timing of the attack or obscuring the road.

#### Scenario: Machines and creatures
- **WHEN** Type, Shears and Wax fire into a mixed wave
- **THEN** the mechanisms strike and recover differently, light enemies scurry and armored enemies move with a heavier step
- **AND** each weapon's firing sound is recognizable independently of the impact

#### Scenario: Hit or miss
- **WHEN** a cut hits armor and a later repeat crosses empty paper
- **THEN** the actual contact receives a material response while the empty repeat produces only the firing gesture and sound
- **AND** a burst of simultaneous victims produces bounded local accents and leaves the gate warning legible and breach audio available

#### Scenario: Lingering damage
- **WHEN** a single enemy dies of an earlier ignition after leaving range
- **THEN** a brief death impression and an available material sound report the loss without another shot
- **AND** cleaning up the victims of a previous manual Seal does not replay its impact

#### Scenario: Read the same wave quietly
- **WHEN** the same attack is replayed in either language with larger text, reduced motion, low flashes, no particles and muted audio
- **THEN** contact shapes, armor and the Seal footprint remain readable without motion or sound
- **AND** kills, gate damage and rewards match the original attack

### Requirement: Living Bell Orchard
The stage SHALL frame a luminous playable route with a distant gorge, modeled crossing and independently moving atmospheric details. Input and targeting SHALL remain aligned through lighting changes.

#### Scenario: Descend into night
- **WHEN** the player builds and defends through three nights
- **THEN** depth and lighting distinguish the night stages while the sockets, enemies, hero and gate remain readable
- **AND** pausing holds decorative movement and reduced motion shows stable scenery

#### Scenario: Discover a secret
- **WHEN** a player activates the hidden daytime interaction
- **THEN** the scene acknowledges it without spending gold, placing a weapon or consuming a Seal
- **AND** the secret and the temporary bonus controls leave the full upper edge of each built tool available for selection or sale

#### Scenario: Preview construction
- **WHEN** the player hovers an empty site with an affordable, permitted weapon selected
- **THEN** the site previews the weapon and highlights where its central shot crosses the paper
- **AND** leaving the site without confirming changes neither the building nor the balance

### Requirement: Understandable progression
The game SHALL separate temporary bonuses, permanent upgrades and difficulty. Inspection SHALL expose the effect, cost and missing prerequisites before spending Ink.

#### Scenario: Plan a permanent route
- **WHEN** a player opens the workshop or completes a first attempt
- **THEN** they can see how Ink is earned and retained, how both specialties lead to a final plate, and what changes on the next attempt
- **AND** selecting a branch or inspection by keyboard or pointer spends nothing until an explicit purchase

#### Scenario: Account for a victory
- **WHEN** the player inspects a victory and changes the difficulty for the next run
- **THEN** the Ink breakdown still shows the kill reward, victory bonus and completed edition bonus for the run just played

#### Scenario: Choose a temporary effect
- **WHEN** a player prepares night two or three
- **THEN** all three free temporary effects and the duration are visible before selection

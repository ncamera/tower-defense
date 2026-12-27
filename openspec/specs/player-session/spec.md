# player-session Specification

## Purpose
Let players enter, configure, interrupt and resume a local PC siege safely in their chosen language.

## Requirements

### Requirement: Front door and pause
A normal launch SHALL offer play, saves, settings, instructions and exit. Menus SHALL support keyboard and mouse with visible focus. The development shortcut SHALL bypass the menu without writing player files.

#### Scenario: Take control
- **WHEN** a player starts from the title and opens the menu during combat
- **THEN** combat freezes and the player can change options, resume, return to title or quit

#### Scenario: Fast iteration
- **WHEN** a developer launches quick play
- **THEN** the interactive board opens with a temporary profile

### Requirement: Checkpoints
Each of three independent local files SHALL retain permanent progress and a preparation checkpoint. The game SHALL save at dawn and before each attack, explain what is resumed, allow manual saves of confirmed daytime choices and warn before replacing an active run.

#### Scenario: Return after leaving night two
- **WHEN** a player prepares the second night, launches it, exits mid-attack and reloads the file
- **THEN** preparation for night two resumes with the committed layout, funds, integrity, edition and proof
- **AND** other files are unaffected

#### Scenario: Result integrity
- **WHEN** a siege ends and the file is reopened
- **THEN** the payout is present once and the previous checkpoint cannot award it again
- **AND** invalid or unsupported profiles are protected from overwrite

### Requirement: Preferences
The game SHALL persist device preferences separately from progression and provide English and Spanish menus, instructions, HUD, workshop and feedback, including motion and contrast options, independent volume groups and gameplay assistance.

#### Scenario: Change language
- **WHEN** Spanish is selected and settings are saved
- **THEN** the interface changes immediately and retains the selection after restart
- **AND** switching back to English leaves progress intact

### Requirement: Graphics controls
The game SHALL offer real window size, fullscreen, synchronization, frame limit and quality controls with a timed fallback for unconfirmed display changes.

#### Scenario: Recover display
- **WHEN** a player changes window mode or resolution and does not confirm before timeout
- **THEN** the previous display configuration returns

#### Scenario: Reduce load
- **WHEN** the player selects the lowest graphics preset
- **THEN** the scene renders at a lower internal resolution with fewer expensive effects while the interface retains its logical size and the siege rules remain identical

### Requirement: Localized presentation
Player-facing siege screens SHALL format timestamps, counted nouns and units for the selected language, use layout-aware physical movement prompts when available and provide distinctive, legible display and reading typefaces in both languages.

#### Scenario: Inspect a save and a timed prompt
- **WHEN** a player switches between English and Spanish, opens a saved slot and waits for the display confirmation to reach one second
- **THEN** the local timestamp uses the selected culture, singular counts read correctly and the saved instant does not change

#### Scenario: Read the interface
- **WHEN** a player uses large text at 1280 by 720 in either language
- **THEN** title, menu actions, movement help and workshop labels retain their glyphs and remain readable
- **AND** the movement prompt follows the physical binding labels where the platform provides them

### Requirement: Adjustable board pointer
The player SHALL be able to select native or adjustable board input, set horizontal and vertical gain and pointer size, slow the pointer for precision and restore system behavior. Preview, hover and action SHALL share the same location.

#### Scenario: Fine adjustment
- **WHEN** custom gain is 50 percent and a motion event reports 100 physical pixels along an axis away from the board edge
- **THEN** the pointer moves 50 logical pixels on that axis regardless of frame time
- **AND** holding the precision modifier reduces subsequent travel

#### Scenario: Release on interruption
- **WHEN** the player pauses, switches windows or quits while the custom cursor is active
- **THEN** the native pointer is released and returning focus cannot spend a Seal or place a weapon inadvertently

### Requirement: Detailed device controls
Players SHALL be able to tune rendering, weapon feedback, motion and audio independently, persist their choices across launches and keep the existing preference files usable.

#### Scenario: Adjust for a slower device
- **WHEN** a player lowers 3D scale and disables shadows and impact lighting
- **THEN** these controls change the renderer while panel dimensions and combat remain unchanged

#### Scenario: Adjust for comfort
- **WHEN** the player selects reduced motion or low flashes in English or Spanish with larger text
- **THEN** incompatible effects are suppressed and the menu communicates the override
- **AND** settings remain accessible with keyboard and mouse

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

### Requirement: Quiet menu motion
Menus SHALL keep primary actions and focus visually distinct while using concise labels and contextual instructions. Page and focus transitions SHALL preserve stable hit targets and respect reduced motion.

#### Scenario: Navigate without waiting
- **WHEN** the player opens settings, changes tabs immediately and drags a slider
- **THEN** the selected control responds before the transition finishes and adjusting the value does not restart page entry

#### Scenario: Skip the animation
- **WHEN** reduced motion and large text are enabled in either language
- **THEN** the final focus mark and selected category appear immediately and save warnings and confirmation choices remain readable

### Requirement: Illustrated play and progression
The main menus, playfield and workshop SHALL share the orchard's visual motifs while distinguishing actionable controls, passive information and selected items.

#### Scenario: Read and navigate the orchard
- **WHEN** the player moves from the cover to preparation and upgrades in English or Spanish with enlarged text
- **THEN** the selected action and focus remain readable and usable throughout transitions, including in high contrast and reduced motion

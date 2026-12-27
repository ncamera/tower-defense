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

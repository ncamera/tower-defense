## ADDED Requirements

### Requirement: Localized presentation
Player-facing siege screens SHALL format timestamps, counted nouns and units for the selected language, use layout-aware physical movement prompts when available and provide distinctive, legible display and reading typefaces in both languages.

#### Scenario: Inspect a save and a timed prompt
- **WHEN** a player switches between English and Spanish, opens a saved slot and waits for the display confirmation to reach one second
- **THEN** the local timestamp uses the selected culture, singular counts read correctly and the saved instant does not change

#### Scenario: Read the interface
- **WHEN** a player uses large text at 1280 by 720 in either language
- **THEN** title, menu actions, movement help and workshop labels retain their glyphs and remain readable
- **AND** the movement prompt follows the physical binding labels where the platform provides them

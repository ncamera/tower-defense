## ADDED Requirements

### Requirement: Bilingual interface checks
The project SHALL reject missing, duplicate, empty or mismatched English and Spanish messages, invalid format contracts and uncatalogued player copy introduced directly into UI drawing calls.

#### Scenario: Edit a translation
- **WHEN** a translation removes a required placeholder or repeats a key
- **THEN** the check identifies the invalid catalog entry and exits unsuccessfully

#### Scenario: Add a screen
- **WHEN** a new game screen draws a raw text label without localization
- **THEN** the check fails with the offending file location

# Development harness Specification

## Purpose

Keep design decisions and validation reproducible across PC development checkouts.

## Requirements

### Requirement: Project-local specification tooling

The harness SHALL run the locked OpenSpec CLI with telemetry disabled.

#### Scenario: A different CLI is installed globally

- **WHEN** a contributor runs `npm run spec -- --version` after `npm ci`
- **THEN** the reported version matches the exact dependency in `package.json`

### Requirement: Harness validation

The harness SHALL check agent roles, workflow skills, the baseline specification
and all active specifications and changes without starting the game editor.

#### Scenario: Prepared checkout

- **WHEN** a contributor runs `npm run check` with valid roles, skills and specifications
- **THEN** the command reports successful strict OpenSpec validation and exits with code zero

#### Scenario: Missing role or malformed requirement

- **WHEN** a role file is missing or a requirement lacks an acceptance scenario
- **THEN** the command identifies the offending file or specification and returns a nonzero exit code

### Requirement: Bilingual interface checks
The project SHALL reject missing, duplicate, empty or mismatched English and Spanish messages, invalid format contracts and uncatalogued player copy introduced directly into UI drawing calls.

#### Scenario: Edit a translation
- **WHEN** a translation removes a required placeholder or repeats a key
- **THEN** the check identifies the invalid catalog entry and exits unsuccessfully

#### Scenario: Add a screen
- **WHEN** a new game screen draws a raw text label without localization
- **THEN** the check fails with the offending file location

## ADDED Requirements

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

# Star Citizen Profile Structure

## Workspaces

The profile uses 4 workspaces for different game contexts:

| Workspace | Description |
|-----------|-------------|
| **HOME** | Main menu / base workspace |
| **FLIGHT** | Flight controls and instruments |
| **ON-FOOT** | Ground-based movement and interactions |
| **SALVAGE** | Salvage operations controls |

## Touch Pages

Each workspace has multiple touch pages that can be swiped between.

### FLIGHT Workspace Pages
- Touch Page (1) - Main flight controls
- On-Foot - Quick access to ground controls

### ON-FOOT Workspace Pages
- On Foot - General
- On Foot - Page 2

### SALVAGE Workspace Pages
- Touch Page (1) - Salvage controls

## Action Groups

Actions are organized by Star Citizen function:

### SC General
- Accept/Deny prompts
- 3rd Person View
- Respawn
- Stand up

### SC Flight
- Mastermode toggle
- Light controls
- Ping
- Various flight controls

### SC On-Foot
- Movement controls
- Rescue
- Interaction controls
- Move speed adjustment

### SC Salvage
- Salvage Toggle Fire Left/Right
- Salvage Toggle Fracture
- Salvage Toggle both
- Salvage Head Focus all
- Salvage Gimbal / Gimbal Reset
- Tractor Beam Range adjustment

## Hardware Button Assignments

Per the original README:

| Button | Function |
|--------|----------|
| Lower left | Switch between wheel configurations |
| Lower right | Switch between screens for this workplace |
| Upper right | Return to HOME screen |
| Middle right | USE key |

## Encoder/Dial Functions

Dials are used for:
- Mouse wheel emulation (zoom/scroll)
- Movement speed adjustment
- Tractor beam range
- Various adjustments

## Keyboard Shortcuts Used

The profile maps to Star Citizen's default keyboard bindings. Examples from ProfileInfo.json:

| Action | Key |
|--------|-----|
| Accept | Ü (German keyboard layout) |
| Deny | + |
| Light | L |
| Mastermode | B |
| Ping | Tab |
| Rescue | Backspace |
| Stand up | Z |
| Salvage Toggle Fire Left | Alt+A |
| Salvage Toggle Fire Right | Alt+D |
| Salvage Toggle Fracture | Alt+W |
| Salvage Toggle both | Alt+S |

**Note**: Some keybindings use German keyboard layout (creator's locale).

## Profile Statistics

- Total touch button definitions: ~118 across all pages
- Total encoder definitions: ~42 across 6 encoder pages
- Total wheel page definitions: 4
- Custom action images: 57 PNG files
- Action metadata files: 59 JSON files

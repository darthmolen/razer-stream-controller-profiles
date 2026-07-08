# Loupedeck .lp5 Profile Format

## Overview

The `.lp5` file format is a **ZIP archive** containing JSON configuration files and PNG image assets. You can rename `.lp5` to `.zip` to extract and inspect contents.

## File Structure

```
profile.lp5 (ZIP archive)
├── ApplicationInfo.json          # App metadata & device type
├── ProfileInfo.json              # Main profile configuration (largest file)
├── ActionColors/
│   └── ActionColors.json         # Button color definitions
├── ActionImages/
│   └── *.png                     # Button icon images (90x90 pixels)
├── ActionMetadata/
│   └── icon-editor-v1/
│       └── *.json                # Fabric.js icon editor metadata
└── metadata/
    ├── LoupedeckPackage.yaml     # Package manifest
    ├── AdvancedInfo.json         # Advanced settings
    └── ProfilePreview.json       # Preview data
```

## Key Files

### ApplicationInfo.json

Defines the application this profile is for:

```json
{
  "$type": "Loupedeck.Service.SupportedApplicationInfo, LoupedeckService",
  "name": "starcitizen",
  "displayName": "Star Citizen",
  "deviceType": "Loupedeck50",
  "processOrBundleName": "starcitizen",
  "modes": [
    {
      "name": "main",
      "displayName": "Main"
    }
  ],
  "defaultProfileName": "C7176DEFE35149E2AC5CD2631A050D65",
  "isEnabled": true
}
```

**Important fields:**
- `deviceType`: Must match target device (e.g., `Loupedeck50`, `Loupedeck40`, `LoupedeckLive`)
- `name`: Application identifier (used for folder name)
- `processOrBundleName`: Executable name for auto-switching
- `defaultProfileName`: UUID of the default profile

### ProfileInfo.json

The main configuration file containing:

1. **Profile Metadata**
   - Profile name, display name, version
   - Device type (must match ApplicationInfo.json)
   - Last modified timestamp

2. **Layout Definition**
   - `touchPages`: Array of touch button pages (15 buttons for Live S, 12 for Live)
   - `encoderPages`: Array of dial/encoder pages (6 encoders per page)
   - `wheelPages`: Analog control configurations
   - `workspaces`: Named contexts (e.g., FLIGHT, ON-FOOT, SALVAGE)

3. **Action Definitions**
   - `ProfileAction`: Direct keyboard shortcuts
   - `MacroCommand`: Multi-key sequences
   - `MacroAdjustment`: Parameter adjustments
   - `ChangeWorkspace`: Switch between workspaces
   - `ChangeTouchPage`: Switch displayed pages

### Action Reference Format

Actions are referenced by unique identifiers:
```
$@Generic___@ProfileAction___<UUID>
$@Generic___@Macro___<UUID>
$@Generic___@ChangeWorkspace___<mode>|<workspace_uuid>
$@Generic___@ChangeTouchPage___<page_reference>
$@Generic___@MouseWheel
$@Generic___@MouseClick
```

## Button Layout Differences

### Loupedeck Live S (15 buttons per page)
```
Grid: 3 rows x 5 columns
 0  1  2  3  4
 5  6  7  8  9
10 11 12 13 14
```

### Loupedeck Live / Razer Stream Controller (12 buttons per page)
```
Grid: 3 rows x 4 columns
 0  1  2  3
 4  5  6  7
 8  9 10 11
```

## Converting Between Devices

To convert a profile from Live S to Live/Razer:

1. **Change deviceType** in:
   - `ApplicationInfo.json`
   - `ProfileInfo.json` (3 locations: root, layout, layoutModes)

2. **Adjust button counts**:
   - Remove buttons 4, 9, 14 from each 15-button page
   - Or keep first 4 buttons of each row: indices [0,1,2,3, 5,6,7,8, 10,11,12,13]

3. **Encoder pages**: Already 6 slots per page (works for both devices)

## Import Process

When importing a `.lp5` file:

1. The Loupedeck software reads `ApplicationInfo.json` to determine:
   - Target device type
   - Application name

2. Creates folder structure:
   ```
   Applications/<DeviceType>/<appname>/
   ├── ApplicationInfo.json (optional - may be auto-generated)
   └── Profiles/<ProfileUUID>/
       └── ProfileInfo.json
   ```

3. **Important**: The application must already exist in Loupedeck, or you must create it manually before importing the profile.

## Minimal Working Profile

A profile can work with just `ProfileInfo.json` - the ActionImages and ActionMetadata folders are optional (for custom icons).

SaltEMike's profile example shows a working import with only:
```
Profiles/<UUID>/
└── ProfileInfo.json
```

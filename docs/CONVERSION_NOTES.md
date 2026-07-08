# Profile Conversion Notes

## Goal

Convert the Star Citizen profile from Loupedeck Live S to work on:
- Loupedeck Live (`LoupedeckLive`)
- Razer Stream Controller (`Loupedeck40`)

## Work Done

### 1. Initial Conversion Attempt

Created `loupedeck_live/` folder with converted profile:
- Changed `deviceType` from `Loupedeck50` to `LoupedeckLive`
- Converted touch pages from 15 buttons to 12 buttons
- Encoder pages already had 6 slots (compatible)

**Files created:**
- `loupedeck_live/star_citizen_loupedeck_live.lp5`
- `loupedeck_live/star_citizen_razer_stream_controller.lp5`

### 2. Discovery: Razer Stream Controller Uses Different Device Type

Through testing, discovered:
- Razer Stream Controller is NOT `LoupedeckLive`
- It's `Loupedeck40` (different from marketing claims of "identical to Live")
- Profile import was failing silently until we used correct device type

### 3. Successful Import Method

For Razer Stream Controller:

1. **Create the application first** in Loupedeck software:
   - Add new app named "starcitizen"
   - Set to detect "starcitizen" process

2. **Copy ProfileInfo.json directly** to:
   ```
   %LocalAppData%\Logi\LogiPluginService\Applications\Loupedeck40\starcitizen\Profiles\<UUID>\ProfileInfo.json
   ```

3. **Restart Loupedeck software**

### 4. Button Layout Conversion

Original Live S layout (15 buttons, 3x5):
```
 0  1  2  3  4
 5  6  7  8  9
10 11 12 13 14
```

Converted Live layout (12 buttons, 4x3):
```
 0  1  2  3
 4  5  6  7
 8  9 10 11
```

**Mapping strategy**: Keep first 4 buttons of each row:
- Row 1: 0,1,2,3 (drop 4)
- Row 2: 5,6,7,8 (drop 9)
- Row 3: 10,11,12,13 (drop 14)

## Current Status

- Profile imports successfully on Loupedeck Live S (`Loupedeck50`)
- Profile partially working on Razer Stream Controller (`Loupedeck40`)
- Workspaces (FLIGHT, ON-FOOT, SALVAGE, HOME) are functional
- Button icons may not display (ActionImages not being loaded)

## Next Steps

1. Test if ActionImages folder is needed for icons
2. Verify all keyboard shortcuts work on Razer Stream Controller
3. Consider creating device-specific profiles with optimized layouts
4. Document the full conversion process for community use

## Files Reference

### Original (Live S)
```
loupedeck_live_s/
├── star_citizen_loupedeck_live_s.lp5
├── extracted/                    # Unzipped contents
│   ├── ApplicationInfo.json
│   ├── ProfileInfo.json
│   ├── ActionColors/
│   ├── ActionImages/
│   ├── ActionMetadata/
│   └── metadata/
└── README.md
```

### Converted (Live / Razer)
```
loupedeck_live/
├── star_citizen_loupedeck_live.lp5
├── star_citizen_razer_stream_controller.lp5
├── extracted/                    # Working files
└── README.md
```

## Python Conversion Script

A Python script was created to convert button layouts:

```python
# Convert 15-button page to 12-button page
def convert_button_page(controls):
    if len(controls) != 15:
        return controls[:12]

    new_controls = []
    for row in range(3):
        for col in range(4):
            old_idx = row * 5 + col
            new_controls.append(controls[old_idx])
    return new_controls
```

Location: `loupedeck_live/convert_profile.py` (may have been cleaned up)

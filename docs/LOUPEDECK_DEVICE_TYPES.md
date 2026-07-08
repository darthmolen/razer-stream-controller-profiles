# Loupedeck Device Types Reference

## Device Type Identifiers

The Loupedeck software uses internal device type identifiers that differ from marketing names.

| Marketing Name | Device Type ID | Data Folder |
|----------------|----------------|-------------|
| Loupedeck Live S | `Loupedeck50` | `Applications/Loupedeck50/` |
| Loupedeck Live | `LoupedeckLive` | `Applications/Loupedeck30/` |
| Razer Stream Controller | `Loupedeck40` | `Applications/Loupedeck40/` |
| Loupedeck CT | `LoupedeckCt` | `Applications/Loupedeck20/` |
| Loupedeck Original | - | `Applications/Loupedeck10/` |
| Loupedeck+ | - | `Applications/Loupedeck15/` |

## Hardware Comparison

### Loupedeck Live S (`Loupedeck50`)
- **Touch buttons**: 15 (3x5 grid)
- **Rotary dials**: 2
- **Tactile buttons**: 4
- **Touch strips**: None
- **Dial display strip**: None

### Loupedeck Live / Razer Stream Controller (`LoupedeckLive` / `Loupedeck40`)
- **Touch buttons**: 12 (4x3 grid)
- **Rotary dials**: 6
- **Tactile buttons**: 8
- **Touch strips**: 2
- **Dial display strip**: Yes

**Note**: The Razer Stream Controller is identical hardware to the Loupedeck Live (rebranded), but uses a different device type identifier (`Loupedeck40`).

## Data Storage Location

Loupedeck stores profile data in:
```
%LocalAppData%\Logi\LogiPluginService\Applications\
```

Full path example:
```
C:\Users\<username>\AppData\Local\Logi\LogiPluginService\Applications\Loupedeck40\
```

### Folder Structure
```
Applications/
├── Loupedeck10/          # Original Loupedeck
├── Loupedeck15/          # Loupedeck+
├── Loupedeck20/          # Loupedeck CT
├── Loupedeck30/          # Loupedeck Live
├── Loupedeck40/          # Razer Stream Controller
├── Loupedeck50/          # Loupedeck Live S
├── Loupedeck60/          # Unknown
├── Loupedeck70/          # Unknown
├── Loupedeck71/          # Unknown
└── Loupedeck72/          # Unknown
```

## Log Files Location

Loupedeck logs are stored in:
```
%LocalAppData%\Logi\LogiPluginService\Logs\
```

Subfolders:
- `plugin_logs/` - Plugin-specific logs
- `firmware/` - Firmware update logs
- `installer_ca/` - Installation logs
- `sentry/` - Error reporting

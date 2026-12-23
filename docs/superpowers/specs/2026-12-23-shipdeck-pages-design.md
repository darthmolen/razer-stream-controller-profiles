# Shipdeck pages design

Status: awaiting approval

## Why

The owner loses track of Star Citizen's master modes and wants the Razer Stream Controller to show
the right buttons for what they are doing. Four of the twelve touch buttons are spent on mode tabs
today. The dials can hold those instead.

## Goals

- The deck follows the game: on foot, SCM, NAV, mining, salvage.
- All twelve touch buttons are free for the current mode.
- Any page can be opened by hand, and stays open until the game changes mode.
- Everything lives in this repository.

Not goals: repeating controls the owner's two sticks already cover (decoys, noise, targeting).
Eject and Self Destruct stay off the deck. The plugin never sends an action by itself.

## Controls

| Control | Click | Turn |
|---|---|---|
| Left dial, top | SCM | - |
| Left dial, middle | NAV | - |
| Left dial, bottom | Scan mode | Scan focus level (proposed) |
| Right dial, top | Mining mode | Mining laser power |
| Right dial, middle | Salvage mode | Beam spacing (convergence) |
| Right dial, bottom | Ship Systems page; again to go back (proposed) | - |

Round button 1 is always Home: On Foot, Flight, Salvage, as on the old profile. Round button 2 is the
current mode's main page. Buttons 3 to 7 are extra pages per mode, empty until the owner names
buttons for them.

## Pages

`K` marks a key press, because the game's API has no such action.

| Page | Row 1 | Row 2 | Row 3 |
|---|---|---|---|
| SCM | Guns, Missiles, Gimbal, Ping | Gear, Request landing, VTOL, Lights | Coupled, Staggered fire, Speed limiter, Shields |
| NAV | Quantum (hold: jump K), Star map, Ping, Docking | Gear, Request landing, VTOL, Lights | Coupled, Proximity assist, Speed limiter, empty |
| Mining | Laser type, Consumables 1 to 3 | Module, Ping, Gear, Lights | Coupled, Speed limiter, Jettison volatile cargo (hold), empty |
| Salvage | Left head, Right head, All heads, Gimbal | Fracture, Disintegrate, Beam axis, Reset gimbal | Left, Right and Structural modifiers, Lights |
| On Foot | Reload (hold: holster) K, Primary K, Secondary K, Sidearm K | Medpen K, Grenade K, Multi-tool K, Flashlight | Helmet, Wipe visor, Inventory, mobiGlas |
| Ship Systems | Flight ready, Power, Shields, Thrusters | Weapons power, Lights, Doors, Lock doors | Request landing, Gear, VTOL, Docking |

## Look

Icons lose their text and grow. The Loupedeck label under the icon carries the name, and is replaced
by a warning when there is one: NO SHIELDS, GEAR MOVING, BLOCKED, OFFLINE.

## Approaches

1. **The plugin draws every page (recommended).** Pages differ per mode, follow the game and are saved
   here. Changing a button means changing the plugin.
2. Ordinary Loupedeck pages. The owner can drag buttons, but we found no documented way for a plugin
   to switch them, so they would not follow the game.

## To prove first, on the device

- What a plugin can draw beside the dials.
- Whether a touch button reports press and release, which tap/hold needs.
- Which signal the game sends on foot; the fields exist but have not been seen live.
- Mining power and quantum jump have no API action. Both need a key or the mouse wheel. The jump
  (`v_toggle_jump_request`) and mining power (`v_mining_throttle`) are bound to a stick. Their keyboard
  bindings are unknown, so the owner may need to bind spare keys.

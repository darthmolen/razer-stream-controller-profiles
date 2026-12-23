# SC Telemetry Deck

A plugin for the Loupedeck software that shows live ship buttons on a Razer Stream Controller. It
is an unofficial, independent fan project, neither endorsed nor supported by Roberts Space
Industries or Cloud Imperium Games.

## What it does

It adds twelve actions, **Star Citizen > Ship Button 1** to **12**, one per touch button position
counted from the top left. Together they form a page that follows the ship's master mode: SCM or NAV. Buttons show live state, such as gear up, down or moving.
A press sends one game action. The plugin never sends an action by itself.

| Note on a button | Meaning |
|---|---|
| OFFLINE | The game is closed, or Game Telemetry is off |
| NO SHIP | Connected, but you aren't at a ship's controls |
| N/A | This ship doesn't have that part |
| BLOCKED | The game refused the action, or Game Telemetry Actions is off |

## Set up

1. In the game, open Options > Comms, FOIP, VR & Head Tracking. Turn on Game Telemetry and Game
   Telemetry Actions, and set Local Services Access to Local Only.
2. In the Loupedeck software, put **Ship Button 1** to **12** on one touch page, in order.
   [../shipdeck-profile/ProfileInfo.json](../shipdeck-profile/ProfileInfo.json) is a profile with
   that page filled in.

## Data

The plugin connects only to the game on this PC (127.0.0.1:2942). It reads the telemetry
passphrase from the game's own profile and never logs or copies it. It keeps no telemetry on disk.
Its log is `%LocalAppData%\Logi\LogiPluginService\Logs\plugin_logs\ScTelemetryDeck.log`. Report
problems in this repository's issues.

## Limits

- Only the SCM and NAV pages exist. MINING and SALVAGE change the seat mode but have no page yet.
- The game offers no "missiles" action, so MISSILES steps the seat mode forward once. This is untested
  in the game.
- In NAV, the game reports the mode as never "spooled", so the plugin ignores that value.

## Build, test and install

Needs the .NET 10 SDK or later, the Loupedeck software, and `dotnet tool install -g LogiPluginTool`.
Run these in Git Bash from this folder:

```bash
dotnet test tests
rm -rf out/pkg && dotnet build src -c Release -o out/pkg/bin && cp -r src/package/. out/pkg/
logiplugintool pack out/pkg out/ScTelemetryDeck.lplug4
logiplugintool install out/ScTelemetryDeck.lplug4
```

With the game closed, `dotnet run --project fakegame` stands in for it and changes master mode every
ten seconds. `logiplugintool uninstall ScTelemetryDeck` removes the plugin.

## License

This folder is not covered by the GPL-3.0 license at the root of the repository. The files in
`proto/` come unchanged from CIG's [sc-stardeck-plugin](https://github.com/cig-oss/sc-stardeck-plugin),
under the Star Citizen Developer Terms and Licence in [proto/LICENSE.txt](proto/LICENSE.txt), which
allows free, non-commercial Star Citizen projects only. The icons are credited in
[../icons/CREDITS.md](../icons/CREDITS.md).

# razer-stream-controller-profiles

Configuration profiles for the **Razer Stream Controller** (rebranded Loupedeck Live
hardware, driven by the Logi/Loupedeck desktop software as device type `Loupedeck40`).

## Profiles

| Folder | What it is | Status |
|---|---|---|
| [`star-citizen/`](star-citizen/) | Razer Stream Controller port of a Star Citizen deck configuration | Working |
| [`emoji/`](emoji/) | Emoji keyboard — tap-to-type emoji, dials navigate categories/pages, lives in the global Default profile | In progress (see [`planning/`](planning/)) |

## Repo layout

- **`star-citizen/`** — the converted Razer profile (`converted_profile/`, packaged `.lp5`, and the `convert_icons.py` converter).
- **`star-citizen/plugin/`** — live telemetry buttons for the Loupedeck software; it has its own license terms.
- **`emoji/`** — the emoji profile build (dataset, generator, rendered icons).
- **`docs/`** — reverse-engineered documentation of the Loupedeck `.lp5` profile format, device types, and conversion process.
- **`planning/`** — design/implementation plans.
- **`research/`** — *(git-ignored)* local reference clone of the upstream project this work builds on; not part of this repo.

## Credits & license

The Star Citizen profile here is a **derivative work** of the community project
[**makerlu/starcitizen-loupedecker**](https://github.com/makerlu/starcitizen-loupedecker)
(originally authored for the Loupedeck Live S), converted here for the Razer Stream
Controller. All credit for the original Star Citizen deck layout goes to makerlu.

Licensed under **GPL-3.0** (inherited from the upstream project). See [`LICENSE`](LICENSE).
Exceptions: [`star-citizen/plugin/`](star-citizen/plugin/README.md#license) and
[`star-citizen/icons/`](star-citizen/icons/CREDITS.md) have their own terms.

Star Citizen®, Roberts Space Industries® and Cloud Imperium® are registered trademarks of
Cloud Imperium Rights LLC. This is an unofficial community fan project, not affiliated with
the Cloud Imperium group of companies.

# Star Citizen — Razer Stream Controller profile

A port of makerlu's [starcitizen-loupedecker](https://github.com/makerlu/starcitizen-loupedecker)
profile (built for the Loupedeck Live S, `Loupedeck50`) to the **Razer Stream Controller**
(`Loupedeck40`).

## Contents

- `converted_profile/` — the profile files (`ProfileInfo.json`, `ApplicationInfo.json`,
  `ActionIcons/*.ict`, `metadata/`) targeting `Loupedeck40`.
- `star_citizen_razer_stream_controller.lp5` — the packaged, importable profile.
- `modified_profile_star_citizen.lp5` — minimal/stripped variant.
- `convert_icons.py` — converter that turns the Live S source (PNG + Fabric.js icon
  metadata) into Razer `.ict` icons and packages the `.lp5`.

## Source / reproducing the conversion

`convert_icons.py` expects the **original Live S profile** (makerlu's, unzipped) as sibling
folders `original_dev_profile/` and `converted_profile/`. That source lives in the local
reference clone under the repo's git-ignored `research/` folder:

```
research/starcitizen-loupedecker/loupedeck_live_s/original_dev_profile/
```

Copy it next to `convert_icons.py` (or adjust the `ORIGINAL_PROFILE` path in the script) to
re-run the conversion.

## Credit

Original Star Citizen deck design: **makerlu**. GPL-3.0 (see repo root `LICENSE`).

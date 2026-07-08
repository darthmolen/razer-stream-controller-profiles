# Emoji — Razer Stream Controller profile

An emoji keyboard for the Razer Stream Controller (`Loupedeck40`): tap a touch tile to type
the emoji into whatever Windows app is focused, with the **dials** navigating categories and
pages. It installs into the deck's **global Default profile**, so it's available everywhere
you're not in an app-specific profile (e.g. Star Citizen).

**Status: in progress.** See the design + build steps in
[`../planning/emoji-profile-plan.md`](../planning/emoji-profile-plan.md).

## Planned contents

- `build_emoji_profile.py` — generator (curated emoji dataset → tiles, actions, `.ict` icons, merged `ProfileInfo.json`).
- `emoji_data.(py|json)` — curated ~300–500 emoji across 6 categories.
- `assets/` — source emoji images (Twemoji PNGs) or the color-emoji font used to render icons.

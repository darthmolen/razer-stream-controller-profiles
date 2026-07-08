# Emoji Profile for Razer Stream Controller (Loupedeck40)

## Context

The user runs a Razer Stream Controller — rebranded Loupedeck Live hardware that the
Logi/Loupedeck desktop software drives as device type `Loupedeck40`. They already built a
**Star Citizen** configuration for it (in `starcitizen-loupedecker/`) and now want a second
profile that turns the deck into an **emoji keyboard**: a curated set of ~300–500 popular
emoji, grouped into 6 categories, with the touchscreen tiles typing the literal emoji into
whatever Windows app is focused, and the dials driving navigation.

The sibling folder `emoji/` exists but is **empty** — this is a fresh build that
reuses the StarCitizen project's proven `.lp5` profile format and `convert_icons.py` tooling.

### Decisions locked with the user
- **Scope:** Popular curated set (~300–500 emoji), not the full ~1900 Unicode set.
- **Navigation:** driven by the **dials**, not the bottom buttons. Tap a tile = type; one dial changes category, another dial pages within a category. Bottom buttons are freed (favorites / Fn / unused).
- **Insertion:** each tile types the literal Unicode emoji via the built-in **Type Text** action.
- **Device:** Razer Stream Controller → `deviceType: Loupedeck40` (12 touch tiles 4×3, 6 dials, 8 tactile bottom buttons).
- **Activation:** live in the deck's **global Default profile** (not a process-bound app like StarCitizen). Emoji has no process to auto-trigger on and is typed across many apps, so it belongs in the Default profile — always shown whenever no app-specific profile (e.g. Star Citizen) is active. **No switch button needed.**

## Reference material (reuse, do not reinvent)

| What | Path |
|---|---|
| Profile format spec | `docs/LP5_PROFILE_FORMAT.md` |
| Device IDs / install paths | `docs/LOUPEDECK_DEVICE_TYPES.md` |
| Working profile to model | `research/starcitizen-loupedecker/loupedeck_live_s/original_dev_profile/ProfileInfo.json` |
| App identity file | `research/starcitizen-loupedecker/loupedeck_live_s/original_dev_profile/ApplicationInfo.json` |
| Package manifest | `research/starcitizen-loupedecker/loupedeck_live_s/original_dev_profile/metadata/LoupedeckPackage.yaml` |
| Icon + packaging helpers to reuse | `star-citizen/convert_icons.py` |
| Razer `.ict` icon example | `star-citizen/converted_profile/ActionIcons/*.ict` |

## Design

### Layout (native Loupedeck40 — author 12-tile pages directly, no 15→12 remap)
- **6 workspaces**, one per category. Proposed grouping (final names tweakable in the dataset):
  1. **Smileys & People** (😀 emotions, gestures, people)
  2. **Animals & Nature** (🐶 plants, weather)
  3. **Food & Drink** (🍕☕)
  4. **Activities & Travel** (⚽🎉✈️🚗 places)
  5. **Objects** (💻📱🎁 tools)
  6. **Symbols & Flags** (❤️✅🔣 + common flags)
- Each workspace holds **N touch pages of 12 tiles** (12 emoji/page). ~400 emoji / 6 ≈ ~6 pages/category; page count is per-category, computed from the dataset.
- Each workspace references one **navigation encoder page** carrying the PAGE + CATEGORY dial bindings (see Inputs), plus one empty wheel page — the schema wires `encoderPageNames`/`wheelPageNames` per workspace (see StarCitizen `ProfileLayoutWorkspace20`). The same encoder page can be shared across all workspaces.
- `homeWorkspaceName` = category 1's UUID.

### Inputs — tiles type, dials navigate

**Touch tiles (12, `touchPages[].controls`):** each tile's `pressAction` = the emoji's Type Text/Macro action → tap to type. This is the only "type" surface.

**Dials (6, `encoderPages[].controls` = `ProfileLayoutEncoder`, each has `rotateAction` + `pressAction` + `fnRotateAction`/`fnPressAction`):** each dial is an independent input (rotate + press), *not* a modifier of the buttons. Assign:
- **PAGE dial** — `rotateAction` = a `macroAdjustment` whose `actionsRight`/`actionsLeft` = `$@Generic___@NextTouchPage` / `$@Generic___@PreviousTouchPage`. Pages within the current category. **Low risk** — these are built-in navigation actions.
- **CATEGORY dial** — intended: `rotateAction` cycles categories (workspaces). **Risk:** the format switches workspaces by explicit `@ChangeWorkspace___Main|<UUID>` (a named jump); there is no proven "next/previous workspace" primitive in the repo. So:
  - *Preferred (verify first):* a `macroAdjustment` / multi-state action that advances through the 6 `ChangeWorkspace` targets on rotate. Confirm the software supports cycling before relying on it.
  - *Guaranteed fallback:* bind **dial presses to categories** — press dial N = `@ChangeWorkspace` to category N (6 dials → 6 categories), rotate = paging. This needs only `ChangeWorkspace` + `NextTouchPage`, all confirmed to exist.
- Remaining dial press actions and the **Fn layer** (`fnPressAction`/`fnRotateAction`) are spare — candidates for jump-to-home, skin-tone variant toggle, or favorites later.

**Bottom buttons (`layout.roundPage.controls`, 8 slots):** now freed by moving navigation to the dials. Leave as-is from the discovered Default profile (don't clobber the user's existing global bottom buttons), or optionally add a few conveniences (e.g. a "recent emoji" jump). Decide against the discovered Default contents.

Optionally tint category indicators via `ActionColors/ActionColors.json` (StarCitizen already uses this file).

### Emoji tile action — the one real unknown, resolve FIRST
The existing profile proves the *reference* form `$@Generic___@TypeText___` but only ever with an **empty** payload, and provides **no** example of the payload serialization for actual text/emoji. Before generating 400 tiles, lock the exact format with a spike:

1. In the Windows Logi/Loupedeck desktop app, add ONE custom **Type Text** action that types `😀`, save, then export/inspect that profile (unzip the `.lp5`, read `ProfileInfo.json`). NOTE: you may also be able to find an existing profile on the machine that already contains a non-empty Type Text action — check `%LocalAppData%\Logi\LogiPluginService\Applications\` first.
2. Capture exactly how the emoji is stored — inline after `@TypeText___`, URL/percent-encoded, or as a `templateActionName: "$@Generic___@TypeText"` `profileActions` entry with a `text` parameter (analogous to how KeyboardKey uses `actionParameters.parameters.keyboardKey`).
3. Generate all emoji actions in **that** exact shape.

**Default assumption if the spike is deferred:** wrap each emoji in a `macroCommands` entry (UUID name, `showAsSingleAction: true`, `actions: ["$@Generic___@TypeText___<emoji>"]`) — this mirrors the existing "Standard Actions" macro and keeps **icon filenames clean ASCII** (`$@Generic___@Macro___<UUID>.ict`) instead of putting raw emoji in filenames. Tiles then reference `$@Generic___@Macro___<UUID>`. Adjust to the spike's findings.

### Icons
- One icon per emoji action, keyed by the (URL-encoded) action reference filename — same convention as StarCitizen.
- **Image source (primary):** Twemoji PNG assets (72×72, CC-BY 4.0, named by codepoint e.g. `1f600.png`) resized to 90×90 on a dark background. **Fallback:** render the glyph with Pillow + a color emoji font (`fonts-noto-color-emoji`) using `draw.text(..., embedded_color=True)`. Verify a color-emoji source is available in the build env as a prerequisite.
- Build `.ict` directly from the PNG base64 using the existing `create_ict_file()` / `convert_color_to_int()` / `read_png_as_base64()` in `convert_icons.py` (skip the Fabric.js metadata path — we render fresh). Image-only tiles (the glyph is self-explanatory); optional small short-name label via the `.ict` Text item.

### Activation target — the global Default profile (discover its shape first)
Emoji goes into the deck's **Default profile** (active whenever no app-specific profile like Star Citizen is), not a new process-bound application. The repo only contains *app-specific* profiles, so the Default profile's exact folder name and `ApplicationInfo.json` shape are **unknown and must be discovered on the Windows machine before generating**:

1. Browse `%LocalAppData%\Logi\LogiPluginService\Applications\Loupedeck40\` and identify the **Default/global** application folder (likely a reserved name such as `default`/`Default`/a built-in GUID — confirm by inspection, not assumption). From WSL this is `/mnt/c/Users/<user>/AppData/Local/Logi/LogiPluginService/Applications/Loupedeck40/`.
2. Read its `ApplicationInfo.json` (capture `name`, `processOrBundleName`, `defaultProfileName`) and its `Profiles/<UUID>/ProfileInfo.json` to see the existing global layout.
3. Generate emoji content that **matches that Default app's identity** (reuse its `name`/`deviceType`), and **merge** the 6 emoji workspaces + encoder page into the existing Default `ProfileInfo.json` rather than overwriting it — so any global buttons the user already has are preserved. Back up the original first.
4. Package/install accordingly: either import via `.lp5` if the importer targets the Default app, or (more reliable) **copy the merged `ProfileInfo.json` + `ActionIcons/` directly** into the Default profile folder and restart the Loupedeck software (the manual-copy path documented in `LOUPEDECK_DEVICE_TYPES.md` / `LP5_PROFILE_FORMAT.md`).

`metadata/LoupedeckPackage.yaml` (if packaging as `.lp5`): `type: Profile5`, the Default profile's name UUID, `displayName`, a version string.

## Files to create (all under `emoji/`)

```text
emoji/
├── build_emoji_profile.py        # generator (adapts convert_icons.py helpers)
├── emoji_data.py (or .json)      # curated ~300-500 emoji: char, codepoint, name, category
├── assets/                       # source emoji PNGs (twemoji) OR font, if bundled
├── default_profile_backup/       # untouched copy of the user's current Default ProfileInfo.json
└── (generated) razer_profile/
    ├── ProfileInfo.json          # Default profile's JSON with 6 emoji workspaces + encoder page merged in
    ├── ActionColors/ActionColors.json
    ├── ActionIcons/*.ict
    └── metadata/{LoupedeckPackage.yaml, ...}   # only if packaging as .lp5
```

The generator targets the **existing Default profile** discovered above: it loads the real Default `ProfileInfo.json`, appends the 6 emoji workspaces + their pages + the navigation encoder page, and writes the merged result — it does not fabricate a new standalone application.

`build_emoji_profile.py` responsibilities:
1. Load the curated emoji dataset grouped into the 6 categories.
2. For each emoji: resolve/render a 90×90 PNG, assign a UUID, build its action (Macro or TypeText per spike) and its `.ict` icon.
3. Assemble `ProfileInfo.json`: 6 workspaces, their paged 12-tile touch pages, shared navigation encoder page + empty wheel page.
4. Assemble `ActionColors.json`, and `metadata/` (if packaging).
5. Zip `razer_profile/` → `emoji_razer_stream_controller.lp5` (reuse `create_lp5_package()`), or copy files directly into the Default profile folder.

The **emoji dataset** is the one piece of genuinely new content: a curated list of the most-used emoji per category (buildable by filtering the Unicode `emoji-test.txt` "fully-qualified" entries to a popular subset, then hand-trimming). Keep it as a data file so categories/counts are easy to edit.

## Verification

1. **Structural (in build env):** unzip the generated output; `python -m json.tool` every JSON; assert: 6 workspaces, each touchPage has exactly 12 controls, every tile's `pressAction` resolves to an action present in `profileActions`/`macroCommands`, every referenced `.ict` exists, the encoder page's dial `rotateAction`s resolve to the page/category navigation adjustments, `deviceType == Loupedeck40` in all 3 spots (root, `layout`, `layoutModes[]`) and in `ApplicationInfo.json`.
2. **Format spike (Windows):** confirm the Type Text serialization from a hand-made single action (or an existing profile that uses one) BEFORE trusting the generated 400 (see design). Highest-risk item — do it before bulk generation.
3. **End-to-end (Windows, on device):** install the merged Default `ProfileInfo.json` + `ActionIcons/` and restart the Loupedeck software. With no game running (so the Default profile is active), on the Razer deck: turn the CATEGORY dial → category screens change; turn the PAGE dial → pages cycle within a category; tap a tile with Discord/a browser/Slack focused → the literal emoji is inserted. Then launch Star Citizen and confirm its profile still auto-takes-over (emoji shouldn't interfere). Fix the TypeText shape and rebuild if insertion fails or inserts wrong characters.

## Notes / risks
- Real risk #1: TypeText Unicode payload format (mitigated by the spike). Real risk #2: color-emoji rendering in the build env (mitigated by Twemoji PNG assets as primary source). Both are front-loaded before mass generation.
- Icon filenames: prefer the Macro-wrapper approach so filenames stay ASCII; if using inline `@TypeText___😀`, verify emoji-in-filename survives zip round-trip and the Loupedeck importer.
- **Category-dial cycling** is the main new unknown (see Inputs) — verify the software supports rotate-through-workspaces; otherwise use the dial-press-per-category fallback. Do this alongside the TypeText spike.
- **Default profile conflict:** navigation now lives on the dials, so the shared bottom buttons are largely left alone — but the dials and any Fn bindings in the Default profile are also shared. Inspect the discovered Default profile; if its dials/buttons are already bound to global functions, confirm before repurposing them.

## Suggested execution order (on Windows)
1. **Discover** the Default profile folder + identity (`Applications/Loupedeck40/`), back up its `ProfileInfo.json`.
2. **Spike** the Type Text serialization (hand-made action or existing profile) → lock the emoji-action shape.
3. **Verify** the category-dial mechanism (rotate-cycle vs. press-per-category fallback).
4. **Curate** the emoji dataset (~300–500, 6 categories).
5. **Render** icons (Twemoji PNG primary; Noto color font fallback).
6. **Generate** the merged `ProfileInfo.json` + `.ict` icons via `build_emoji_profile.py`.
7. **Structural-verify**, then **install + on-device test**; iterate on the TypeText shape if needed.

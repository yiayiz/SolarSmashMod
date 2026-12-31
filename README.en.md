# Solar Smash Mod — Weapons & Magic Expansion

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

An unofficial fan-made mod for the Android version of *Solar Smash*, written in C# and loaded through LemonLoader / MelonLoader. It adds **7 new weapons** and **32 magic spells** on top of the game's own IL2CPP API. The new weapons and spells follow the game's own two-level weapon bar: in the Spaceships category two extra icons — **扩展武器 (extra weapons)** and **魔法 (magic)** — appear right after the vanilla `Wildcard / Haywire / Ironclad`, and tapping one opens the matching 7 weapon / 32 spell tiles above the bar (icons + Chinese names). The draggable mod panel remains as a second entry point.

> Current version: **v1.4.0 (fifth release)** — the whole native weapon bar (category tab row + weapon row) sits lower, the picker strip opens right above the native weapon row (no empty row in between, and the 4-row spell grid no longer covers the planet), and the Chinese labels are larger (weapons 30/32, spells 14–19). Dual-Vector Foil now cross-fades a snapshot disc in over the 3D planet instead of hard-cutting, and the held 2D plane stays still with a slowly pulsing golden ring. The Devour Whale bites outside the planet's surface instead of pushing its head inside. Eight spell effects were reworked to look more distinct (3D tilted arcane rings, Inferno fireball barrage, Hellfire staggered double-ring pillars, Dark Fire spiralling fireballs, Holy Nova radial rays + rising pillars, Consecration glowing ground disc + golden pillars, Acid Burst parabolic splashes + bubbling orbs, Death Blossom spiralling petals).
>
> [中文](README.md) | English

## Features

Once you enter planet mode there are two ways to use the mod, and both work at the same time:

1. **The game's own weapon bar (two levels)**: switch to the **Spaceships** category — right after the vanilla `Wildcard / Haywire / Ironclad` there are two extra buttons: **扩展武器** (blue grid icon) and **魔法** (purple sparkle icon). Tapping "扩展武器" pops up 7 weapon tiles directly above the native weapon row (one row of 7, separated by a thin gap); tapping "魔法" pops up 32 spell tiles (8 columns × 4 rows, clear of the planet). Tapping the same entry again collapses it, and it auto-closes when you switch vanilla category, pick a vanilla weapon or reset the planet. The selected tile is highlighted in gold and stays in sync with the top-left panel.
2. **The top-left MOD panel**: drag the title bar to move it, `OFF` cancels the active mod weapon, `收起 / 展开` collapses the panel, and the panel has `武器 WEAPONS` and `魔法 MAGIC` tabs (the active page is rebuilt on every tab switch; includes the droplet's `HITS` and `SPEED` controls).

### WEAPONS (7)

| Name | Effect |
| --- | --- |
| **Super Ice Ray** | Hold on the planet to aim; a thin light-blue ray charges for 5 seconds and then shatters the planet (releasing early loses the charge) |
| **Devour Whale** | Tap the planet to summon a realistic baleen whale: it stays outside the planet's surface (the snout only touches it), opens its lower jaw (a separate jaw mesh rotating around a hinge, with a dark mouth cavity) on the approach, lunges and snaps it shut; every bite leaves a curved row of upper/lower tooth pits plus a deep centre, and tears 3–5 planet-coloured chunks that fly into its mouth. It leaves once it is full (or the planet is nearly gone) |
| **Dual-Vector Foil** | Tap the planet to launch a foil; it unfolds and flattens the whole planet (including Earth's shell, clouds and atmosphere), turning it into a 2D disc made from a live planet snapshot. **The 2D picture stays on screen**; after a short hold the planet's mass is zeroed and the completion screen pops up directly (the disc neither shrinks nor disappears). Resetting the planet restores everything |
| **Trisolaris Droplet** | Tap the planet to launch a droplet that pierces back and forth; after every exit it changes trajectory. HITS (1–100, default 20) and SPEED (0.25–3.0x) are configurable in the panel |
| **Death Star** | Tap the planet to charge and fire a red superlaser beam that cuts through the planet; repeatable |
| **Photoid Spike** | Tap the planet; after a 10-second countdown a black spike with orange stripes slams into the planet, which shatters into debris and drops straight to 0% |
| **4D Slice** | Tap the planet to cut it with 16 purple lines, then turn its image into a spinning purple 4D hypercube (outer cube textured with the planet snapshot, inner cube translucent purple + purple edges) that shrinks and fades away, destroying the planet to 0% with no leftovers |

### MAGIC (32)

> Since v1.3.0 every spell carves its own destruction pattern (no longer one generic round blast) and has distinct visuals: lightning spells leave long jagged cracks, Frost Ring / Death Ripple leave ring pits, Smite a cross, Starburst / Frost Nova a starburst, Arcane Explosion a spiral, Hellfire a 3×3 grid, Acid Burst / Poison Cloud scattered shallow pits, Dragon Breath / Sunray sweeping grooves, Meteor Shower craters with ejecta rims, and so on. The 7 projectile spells (Pyroblast, Chaos Bolt, Shadow Bolt, Lava Burst, Smite, Magic Arrow, Ice Bolt) also differ in projectile shape, trajectory (erratic / high arc / light pillar / dart / ice crystal) and impact effects.

**The 8 base spells inspired by *Heroes of Might and Magic III***

| Name | Effect |
| --- | --- |
| **Fireball** | A fireball falls from the sky and explodes at the tapped location |
| **Lightning Bolt** | A jagged lightning bolt strikes the planet |
| **Chain Lightning** | Lightning chains across 6 targets on the surface |
| **Meteor Shower** | 8 meteors strike random spots in succession |
| **Inferno** | Expanding fire ring plus 6 fireballs flying out and landing to burn |
| **Frost Ring** | An ice ring expands from the impact point |
| **Death Ripple** | A purple death ripple expands across the planet |
| **Armageddon** | 10 random sky strikes (fire + lightning) followed by a large blast |

**The 12 World of Warcraft-inspired spells (merged into MAGIC, no separate tab)**

| Name | Effect |
| --- | --- |
| **Pyroblast** | A huge fireball falls from the sky and leaves a large field of orange embers |
| **Chaos Bolt** | A green chaos bolt with a purple-tinged burst |
| **Shadow Bolt** | A dark purple shadow bolt |
| **Lava Burst** | An orange-red lava ball explodes, splashing 8 lava sparks |
| **Smite** | A golden pillar of holy light drops straight down with a golden burst |
| **Frost Nova** | A double ice-blue ring expands while 12 ice spikes rise from the impact point |
| **Blizzard** | 16 ice shards fall from the sky onto the planet one after another |
| **Arcane Explosion** | Three tilted, spinning purple arcane rings forming a 3D arcane sphere |
| **Hellfire** | 12 green fel fire pillars in staggered inner/outer rings burning in waves |
| **Holy Nova** | 12 radial golden rays plus 8 rising pillars of light |
| **Consecration** | Pulsing golden ground disc + 8 standing golden pillars + a single ring for sustained damage |
| **Thunderstorm** | 8 lightning bolts strike random spots, ending with a large thunder blast |

**12 new spells inspired by *Heroes of Might and Magic III* and *Might and Magic 6/7/8/9***

| Name | Effect |
| --- | --- |
| **Magic Arrow** | A pink-purple magic arrow falls from the sky and explodes on impact |
| **Ice Bolt** | An ice-blue bolt hits and bursts into frost |
| **Implosion** | Purple energy implodes inward at the impact point, then bursts outward |
| **Dark Fire** | 5 dark-red fireballs spiral down from the sky and burst on landing, leaving a double ring and embers |
| **Starburst** | Blue-white starlight radiates outward from the impact point |
| **Dragon Breath** | 12 bursts of orange-red dragon breath sweep across the surface |
| **Rock Blast** | 7 rocks fall from the sky and hammer the planet in succession |
| **Acid Burst** | 12 acid globs splash in arcs onto the target plus 6 bubbling acid orbs |
| **Poison Cloud** | A yellow-green poison cloud covers the impact point and deals damage over time |
| **Sunray** | A golden pillar of sunlight strikes straight down with an expanding halo |
| **Death Blossom** | 12 petals spiral open into a flower-like multi-stage burst |
| **Mass Distortion** | A dark distortion sphere plus purple distortion ripples expand in several waves |

### Misc

- Destroying a planet (mass below 25%) with a mod weapon automatically triggers the game's original planet completion screen.
- Selecting any vanilla weapon cancels the active mod weapon and closes the picker strip; resetting the planet cleans up all mod effects and restores the planet (including the renderers hidden by Dual-Vector Foil / 4D Slice).
- Chinese text: at startup the mod builds a TMP font asset dynamically from the system font `/system/fonts/NotoSansCJK-Regular.ttc`; the mod panel, the injected entry buttons and the picker tiles all use it. The status line stays in English.
- The two injected entry buttons follow the visibility of the vanilla category buttons and are maintained automatically across category switches and planet resets (scale, Chinese label and icon); they are re-injected if the game rebuilds its weapon list.

## Repository layout

```
mod/SolarSmashMod/          Mod source (C# / .NET 8)
  ModMain.cs                Entry point, Harmony patches, input dispatch, lifecycle callbacks
  ModUi.cs                  Draggable panel UI (WEAPONS / MAGIC tabs rebuilt on switch, Chinese labels, CJK font)
  NativeBar.cs              Two-level native bar entries (extra weapons / magic buttons + maintain/re-inject)
  NativePicker.cs           Popup picker strip (7 weapons 1×7 / 32 spells 4×8 tiles, selection synced with the panel)
  Patterns.cs               Surface destruction templates (crater / jagged crack / ring / double ring / star / spiral / grid / cross / web / scatter / band / bite arc)
  IconGen.cs                Procedural icon sprites (incl. entry icons and picker frame) and fallback planet texture
  Weapons.cs                7 weapons + 32 spells + effects + completion trigger
  PlanetApi.cs              Game API wrappers (voxel damage, planet info, mesh/material/beam/snapshot helpers)
  AssetModels.cs            Embedded model & texture loader (SMOD mesh format)
  SolarSmashMod.csproj      Project file
  Refs.props                Compile references (locally generated interop assemblies + MelonLoader runtime)
assets/
  whale.mesh.gz             Whale mesh (simplified from a CC0 model)
  whale_tex.jpg             Whale texture (from the same CC0 model)
tools/
  glb2modmesh.py            GLB → SMOD mesh converter
README.md / README.en.md
DISCLAIMER.md               Disclaimer (please read)
NOTICE.md                   Third-party components and assets
LICENSE                     MIT (covers only the source code in this repository)
```

## Build

This repository contains **mod source code only** — no game, no game assets, no APK and no decompiled output. To build it you need:

1. **.NET 8 SDK**.
2. **Game interop assemblies**: the first run of LemonLoader / MelonLoader on your own copy of *Solar Smash* generates the IL2CPP interop assemblies on the phone (`Assembly-CSharp.dll`, `UnityEngine.*.dll`, etc. produced by Il2CppInterop). Copy those DLLs into `build/InteropAssemblies/`.
3. **MelonLoader runtime**: put the MelonLoader `net6/` folder (`MelonLoader.dll`, `0Harmony.dll`, `Il2CppInterop.*.dll`, …) into `melon_data/MelonLoader/net6/`.

Then build:

```bash
cd mod/SolarSmashMod
dotnet build -c Release
```

Output: `mod/SolarSmashMod/bin/Release/SolarSmashModWeapons.dll`.

### Optional model assets

- `assets/whale.mesh.gz` and `assets/whale_tex.jpg` (CC0 whale model) are included and embedded automatically.
- The Death Star mesh is **not included** for third-party licensing reasons. Without `assets/deathstar.mesh.gz` the build still succeeds and the in-game Death Star falls back to a simple procedural model. To use a high-detail Death Star, supply a GLB model you have the right to use and convert it:

```bash
python tools/glb2modmesh.py <outdir> <whale.glb> [deathstar.glb]
# e.g. python tools/glb2modmesh.py assets whale.glb deathstar.glb
```

The script simplifies, normalizes and packs the model into `*.mesh.gz` (`SMOD` format); re-run `dotnet build` afterwards to embed it.

## Install

1. Patch **your own legally owned copy** of *Solar Smash* with LemonLoader (Android port of MelonLoader) — see the official LemonLoader instructions.
2. Copy `SolarSmashModWeapons.dll` to `/storage/emulated/0/MelonLoader/<your game package>/Mods/` on the phone.
3. Launch the game and enter planet mode: the **MOD panel** at the top-left and the two extra 「扩展武器」「魔法」 icons in the Spaceships category mean it loaded.
4. Logs: `/storage/emulated/0/MelonLoader/<your game package>/MelonLoader/Logs/` (`[Completion]`, `[Foil] snapshot ok/failed`, `[4D] snapshot ok/failed`, `[Native] injected ...`, `[Picker] show mode=...` and `[Ui] tab=...` help debug the completion screen, foil, 4D slice, native bar injection and panel tab switching).

## Version history

See [Releases](../../releases) for each version's notes, listed here in version order (oldest first):

| Version | Highlights | Download |
| --- | --- | --- |
| [v1.0.0 (first version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.0.0) | First version: co-existing modded Solar Smash 2.7.6 + LemonLoader / MelonLoader + C# mod; 5 new weapons (Super Ice Ray, Devour Whale, Dual-Vector Foil, Trisolaris Droplet, Death Star) and a new category; faster startup and shop dialog fix | Source only / release notes (no APK distributed) |
| [v1.1.0 (second version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.1.0) | MAGIC category (8 spells); triggers the game's planet completion screen; draggable compact panel; droplet re-aiming; two-dimensional foil; thinner ice ray, new whale model | Source only |
| [v1.2.0 (third version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.2.0) | Native weapon bar embedding (39 buttons in 7 categories with icons and Chinese names); Chinese UI; 32 spells; foil / 4D slice fixes; Photoid Spike and 4D Slice; bigger, brighter whale; reworked flash effects | Source only |
| [v1.3.0 (fourth version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.3.0) | Two-level native weapon bar (extra weapons / magic entries after Wildcard / Haywire / Ironclad in Spaceships that open a 7-weapon / 32-spell picker strip); mod panel tabs rebuilt on every switch; distinct projectile shapes, trajectories and effects for the 7 projectile spells; unique destruction patterns for all 32 spells and 7 weapons (jagged cracks, ring pits, crosses, starbursts, spirals, grids, webs, scatter, sweeping bands, bite arcs, …); Dual-Vector Foil keeps its 2D picture until the completion dialog; Devour Whale jaw animation, multi-chunk bite marks and chunks flying into its mouth | Source only |
| [v1.4.0 (fifth version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.4.0) (latest) | Native weapon bar shifted down with the picker opening right above it; larger Chinese icon labels; Dual-Vector Foil cross-fades its snapshot disc in and holds a still 2D plane with a pulsing golden ring; Devour Whale bites outside the planet surface; 8 spell effects reworked for stronger visual differences | Source only |

## Disclaimer (summary)

- This is an **unofficial fan project**, not affiliated with, endorsed by, or authorized by Paradyme Games.
- This repository **does not contain** the *Solar Smash* game, its art/audio assets, any APK, decompiled code, or modified game binaries. The game and all of its assets, trademarks and code are the property of Paradyme Games and its affiliates.
- You must own a legitimate copy of the game to use this mod. Modifying a game client may violate its terms of service and may damage saves or cause other issues — **you use it entirely at your own risk**.
- For learning, personal and non-commercial use only. **Do not** use commercially and **do not** redistribute modified APKs or bundles containing game assets.
- Names such as "Three-Body / Droplet / Dual-Vector Foil", "Death Star", "Heroes of Might and Magic III / Might and Magic" and "World of Warcraft" are used only to describe gameplay and pay tribute to those works; all related intellectual property belongs to their respective owners. No official assets from those works are included.

See [DISCLAIMER.md](DISCLAIMER.md) for the full terms and [NOTICE.md](NOTICE.md) for third-party components and assets.

## License

Source code written by the author is released under the [MIT License](LICENSE). That license **does not** cover *Solar Smash* itself, any game assets, or third-party assets (see [NOTICE.md](NOTICE.md)).

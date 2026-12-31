# Solar Smash Mod — Weapons & Magic Expansion

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

An unofficial fan-made mod for the Android version of *Solar Smash*, written in C# and loaded through LemonLoader / MelonLoader. It adds **7 new weapons** and **32 magic spells** on top of the game's own IL2CPP API. The new weapons and spells are embedded directly into the game's own weapon bar categories (with icons and Chinese names, side by side with vanilla weapons, tap to select), while a draggable mod panel stays available as a second entry point.

> Current version: **v1.2.0 (third release)** — native weapon bar integration (39 buttons injected into 7 vanilla categories with icons and Chinese names), Chinese UI (a TMP dynamic font is created from the system CJK font), the WoW-style spells merged into MAGIC plus 12 new *Heroes of Might and Magic III* / *Might and Magic 6–9*-inspired spells (32 spells total), Dual-Vector Foil 2D picture and post-completion planet cleanup fixed, two new weapons (Photoid Spike and 4D Slice), a larger and brighter whale, and all flash effects switched to additive glow.
>
> [中文](README.md) | English

## Features

Once you enter planet mode there are two ways to use the mod, and both work at the same time:

1. **The game's own weapon bar**: every category has the mod weapons/spells injected next to the vanilla buttons (procedurally generated icons + Chinese names). Tap one to select it just like a vanilla weapon; the status line shows how to use it.
2. **The top-left MOD panel**: drag the title bar to move it, `OFF` cancels the active mod weapon, `收起 / 展开` collapses the panel, and the panel has `武器 WEAPONS` and `魔法 MAGIC` tabs (including the droplet's `HITS` and `SPEED` controls).

### Native weapon bar categories

| Vanilla category | Injected mod weapons / spells |
| --- | --- |
| Phenomena | Dual-Vector Foil, Photoid Spike + Meteor Shower, Fireball, Inferno, Armageddon, Starburst, Sunray |
| Projectiles | Trisolaris Droplet + Magic Arrow, Ice Bolt, Pyroblast, Rock Blast |
| Energy | Super Ice Ray, 4D Slice + Lightning Bolt, Chain Lightning, Thunderstorm, Arcane Explosion, Mass Distortion |
| Ships | Death Star + Smite, Holy Nova, Consecration, Lava Burst |
| Monsters | Devour Whale + Dragon Breath, Poison Cloud, Acid Burst, Dark Fire |
| Defensive | Frost Ring, Frost Nova, Blizzard, Implosion |
| Spaceships | Chaos Bolt, Shadow Bolt, Hellfire, Death Blossom, Death Ripple |

### WEAPONS (7)

| Name | Effect |
| --- | --- |
| **Super Ice Ray** | Hold on the planet to aim; a thin light-blue ray charges for 5 seconds and then shatters the planet (releasing early loses the charge) |
| **Devour Whale** | Tap the planet to summon a realistic baleen whale that bites chunks off the planet until it is full (enlarged and brightened in v1.2.0) |
| **Dual-Vector Foil** | Tap the planet to launch a foil; it unfolds and flattens the whole planet (including Earth's shell, clouds and atmosphere), turning it into a 2D disc made from a live planet snapshot; it holds for a moment, then rotates, shrinks and collapses the planet to zero. The planet does not reappear afterwards and the completion screen pops up directly; resetting the planet restores everything |
| **Trisolaris Droplet** | Tap the planet to launch a droplet that pierces back and forth; after every exit it changes trajectory. HITS (1–100, default 20) and SPEED (0.25–3.0x) are configurable in the panel |
| **Death Star** | Tap the planet to charge and fire a red superlaser beam that cuts through the planet; repeatable |
| **Photoid Spike** | Tap the planet; after a 10-second countdown a black spike with orange stripes slams into the planet, which shatters into debris and drops straight to 0% |
| **4D Slice** | Tap the planet to cut it with 16 purple lines, then turn its image into a spinning purple 4D hypercube (outer cube textured with the planet snapshot, inner cube translucent purple + purple edges) that shrinks and fades away, destroying the planet to 0% with no leftovers |

### MAGIC (32)

**The 8 base spells inspired by *Heroes of Might and Magic III***

| Name | Effect |
| --- | --- |
| **Fireball** | A fireball falls from the sky and explodes at the tapped location |
| **Lightning Bolt** | A jagged lightning bolt strikes the planet |
| **Chain Lightning** | Lightning chains across 6 targets on the surface |
| **Meteor Shower** | 8 meteors strike random spots in succession |
| **Inferno** | Expanding fire ring plus 6 fire pillars |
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
| **Arcane Explosion** | Three purple arcane rings expand in succession |
| **Hellfire** | A green fel fire ring plus 8 green fire pillars |
| **Holy Nova** | A golden double ring of holy light expands |
| **Consecration** | Three waves of golden holy rings expand for sustained damage |
| **Thunderstorm** | 8 lightning bolts strike random spots, ending with a large thunder blast |

**12 new spells inspired by *Heroes of Might and Magic III* and *Might and Magic 6/7/8/9***

| Name | Effect |
| --- | --- |
| **Magic Arrow** | A pink-purple magic arrow falls from the sky and explodes on impact |
| **Ice Bolt** | An ice-blue bolt hits and bursts into frost |
| **Implosion** | Purple energy implodes inward at the impact point, then bursts outward |
| **Dark Fire** | Dark red fire falls from the sky and leaves orange-red embers |
| **Starburst** | Blue-white starlight radiates outward from the impact point |
| **Dragon Breath** | 12 bursts of orange-red dragon breath sweep across the surface |
| **Rock Blast** | 7 rocks fall from the sky and hammer the planet in succession |
| **Acid Burst** | A bright green acid ball explodes and splashes acid sparks |
| **Poison Cloud** | A yellow-green poison cloud covers the impact point and deals damage over time |
| **Sunray** | A golden pillar of sunlight strikes straight down with an expanding halo |
| **Death Blossom** | Red energy blooms into a flower-like multi-stage burst |
| **Mass Distortion** | A dark distortion sphere plus purple distortion ripples expand in several waves |

### Misc

- Destroying a planet (mass below 25%) with a mod weapon automatically triggers the game's original planet completion screen.
- Selecting any vanilla weapon cancels the active mod weapon; resetting the planet cleans up all mod effects and restores the planet (including the renderers hidden by Dual-Vector Foil / 4D Slice).
- Chinese text: at startup the mod builds a TMP font asset dynamically from the system font `/system/fonts/NotoSansCJK-Regular.ttc`; the mod panel and the buttons injected into the vanilla weapon bar both use it. The status line stays in English.
- Injected weapon bar buttons are maintained automatically across category switches and planet resets (layout, grid, scale, Chinese label and icon), and are re-injected if the game rebuilds its weapon list.

## Repository layout

```
mod/SolarSmashMod/          Mod source (C# / .NET 8)
  ModMain.cs                Entry point, Harmony patches, input dispatch, lifecycle callbacks
  ModUi.cs                  Draggable panel UI (WEAPONS / MAGIC tabs, Chinese labels, CJK font)
  NativeBar.cs              Native weapon bar integration (cloned buttons + procedural icons + maintain/re-inject)
  IconGen.cs                Procedural icon sprites and fallback planet texture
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
3. Launch the game and enter planet mode: the **MOD panel** at the top-left and the Chinese-labelled mod icons in every weapon category mean it loaded.
4. Logs: `/storage/emulated/0/MelonLoader/<your game package>/MelonLoader/Logs/` (`[Completion]`, `[Foil] snapshot ok/failed`, `[4D] snapshot ok/failed` and `[Native] injected ...` help debug the completion screen, foil, 4D slice and native bar injection).

## Version history

See [Releases](../../releases) for each version's notes, listed here in version order (oldest first):

| Version | Highlights | Download |
| --- | --- | --- |
| [v1.0.0 (first version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.0.0) | First version: co-existing modded Solar Smash 2.7.6 + LemonLoader / MelonLoader + C# mod; 5 new weapons (Super Ice Ray, Devour Whale, Dual-Vector Foil, Trisolaris Droplet, Death Star) and a new category; faster startup and shop dialog fix | Source only / release notes (no APK distributed) |
| [v1.1.0 (second version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.1.0) | MAGIC category (8 spells); triggers the game's planet completion screen; draggable compact panel; droplet re-aiming; two-dimensional foil; thinner ice ray, new whale model | Source only |
| [v1.2.0 (third version)](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.2.0) (latest) | Native weapon bar embedding (39 buttons in 7 categories with icons and Chinese names); Chinese UI; 32 spells; foil / 4D slice fixes; Photoid Spike and 4D Slice; bigger, brighter whale; reworked flash effects | Source only |

## Disclaimer (summary)

- This is an **unofficial fan project**, not affiliated with, endorsed by, or authorized by Paradyme Games.
- This repository **does not contain** the *Solar Smash* game, its art/audio assets, any APK, decompiled code, or modified game binaries. The game and all of its assets, trademarks and code are the property of Paradyme Games and its affiliates.
- You must own a legitimate copy of the game to use this mod. Modifying a game client may violate its terms of service and may damage saves or cause other issues — **you use it entirely at your own risk**.
- For learning, personal and non-commercial use only. **Do not** use commercially and **do not** redistribute modified APKs or bundles containing game assets.
- Names such as "Three-Body / Droplet / Dual-Vector Foil", "Death Star", "Heroes of Might and Magic III / Might and Magic" and "World of Warcraft" are used only to describe gameplay and pay tribute to those works; all related intellectual property belongs to their respective owners. No official assets from those works are included.

See [DISCLAIMER.md](DISCLAIMER.md) for the full terms and [NOTICE.md](NOTICE.md) for third-party components and assets.

## License

Source code written by the author is released under the [MIT License](LICENSE). That license **does not** cover *Solar Smash* itself, any game assets, or third-party assets (see [NOTICE.md](NOTICE.md)).

# Solar Smash Mod — Weapons & Magic Expansion

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

An unofficial fan-made mod for the Android version of *Solar Smash*, written in C# and loaded through LemonLoader / MelonLoader. It adds **5 new weapons** and **8 magic spells** on top of the game's own IL2CPP API, together with a draggable mod panel.

> Current version: **v1.1.0 (second release)** — adds completion-screen triggering, a draggable compact panel, droplet trajectory changes, the dual-vector foil 2D-collapse effect, a thinner ice ray, new whale / Death Star models, and a brand-new MAGIC category.
>
> [中文](README.md) | English

## Features

Once you enter planet mode, a **MOD MENU** panel appears at the top-left: drag the title bar to move it, `OFF` cancels the active mod weapon, `HIDE / SHOW` collapses the panel. There are two tabs: `WEAPONS` and `MAGIC`.

### WEAPONS

| Name | Effect |
| --- | --- |
| **Super Ice Ray** | Hold on the planet to aim; a thin light-blue ray charges for 5 seconds and then shatters the planet (releasing early loses the charge) |
| **Devour Whale** | Tap the planet to summon a realistic baleen whale that bites chunks off the planet until it is full |
| **Dual-Vector Foil** | Tap the planet to launch a foil; it unfolds, flattens the planet into a 2D disc snapshot, holds for a moment, then rotates, shrinks and collapses the planet to zero |
| **Trisolaris Droplet** | Tap the planet to launch a droplet that pierces back and forth; after every exit it changes trajectory. HITS (1–100, default 20) and SPEED (0.25–3.0x) are configurable in the panel |
| **Death Star** | Tap the planet to charge and fire a red superlaser beam that cuts through the planet; repeatable |

### MAGIC (inspired by *Heroes of Might and Magic III*)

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

### Misc

- Destroying a planet (mass below 25%) with a mod weapon automatically triggers the game's original planet completion screen.
- Selecting any vanilla weapon cancels the active mod weapon; resetting the planet cleans up all mod effects and restores the planet transform.
- Panel text is English-only because the game's TMP font has no CJK glyphs.

## Repository layout

```
mod/SolarSmashMod/          Mod source (C# / .NET 8)
  ModMain.cs                Entry point, Harmony patches, input dispatch
  ModUi.cs                  Draggable panel UI (WEAPONS / MAGIC tabs)
  Weapons.cs                5 weapons + 8 spells + completion trigger
  PlanetApi.cs              Game API wrappers (voxel damage, planet info, mesh/material/beam helpers)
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
3. Launch the game and enter planet mode; the **MOD MENU** panel at the top-left means it loaded.
4. Logs: `/storage/emulated/0/MelonLoader/<your game package>/MelonLoader/Logs/` (`[Completion]` and `[Foil] snapshot ok/failed` help debug the completion screen and foil snapshot).

## Disclaimer (summary)

- This is an **unofficial fan project**, not affiliated with, endorsed by, or authorized by Paradyme Games.
- This repository **does not contain** the *Solar Smash* game, its art/audio assets, any APK, decompiled code, or modified game binaries. The game and all of its assets, trademarks and code are the property of Paradyme Games and its affiliates.
- You must own a legitimate copy of the game to use this mod. Modifying a game client may violate its terms of service and may damage saves or cause other issues — **you use it entirely at your own risk**.
- For learning, personal and non-commercial use only. **Do not** use commercially and **do not** redistribute modified APKs or bundles containing game assets.
- Names such as "Three-Body / Droplet / Dual-Vector Foil", "Death Star" and "Heroes of Might and Magic III" are used only to describe gameplay and pay tribute to those works; all related intellectual property belongs to their respective owners. No official assets from those works are included.

See [DISCLAIMER.md](DISCLAIMER.md) for the full terms and [NOTICE.md](NOTICE.md) for third-party components and assets.

## License

Source code written by the author is released under the [MIT License](LICENSE). That license **does not** cover *Solar Smash* itself, any game assets, or third-party assets (see [NOTICE.md](NOTICE.md)).

# Solar Smash Mod — Weapons & Magic Expansion

[![release](https://img.shields.io/github/v/release/yiayiz/SolarSmashMod?label=release&sort=semver)](https://github.com/yiayiz/SolarSmashMod/releases) [![license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE) ![platform](https://img.shields.io/badge/platform-Android-green) ![language](https://img.shields.io/badge/language-C%23%2097.3%25%20%7C%20Python%202.7%25-blue) [![code size](https://img.shields.io/github/languages/code-size/yiayiz/SolarSmashMod?label=code%20size)](https://github.com/yiayiz/SolarSmashMod) [![last commit](https://img.shields.io/github/last-commit/yiayiz/SolarSmashMod?label=last%20commit)](https://github.com/yiayiz/SolarSmashMod/commits/main)

**English** | [中文](README.zh-CN.md)

An unofficial fan-made mod for the Android version of *Solar Smash*, written in C# and loaded through LemonLoader / MelonLoader. It adds **8 new weapons** and **48 magic spells** on top of the game's own IL2CPP API. The new weapons and spells follow the game's own two-level weapon bar: in the Spaceships category two extra icons — **扩展武器 (extra weapons)** and **魔法 (magic)** — appear right after the vanilla `Wildcard / Haywire / Ironclad`, and tapping one opens the matching 8 weapon / 24 spell tiles per page above the bar (icons + Chinese names, with paging). The draggable mod panel remains as a second entry point.

> Current version: **v1.6.1** — fixes weapon damage and some visual effects, plus assorted bugs: every ice / frost spell now freezes the planet surface instead of burning it; Frost Nova, Arcane Explosion, Holy Nova and Consecration deal real damage; Charged Bolt, Nova and Starburst hit 5× harder; Chain Lightning chains 24 times and Thunderstorm strikes 24 times with more branches; Armageddon and Thunderstorm now end at about 30% total damage instead of wiping the planet in one blast; new visuals for the whale (irregular grey rock chunks), droplet (through-holes), Volcano (layered cone eruption), Black Hole (covers the whole screen and swallows the planet to 0%), Bone Spear (vertical arrow impact), arrow spells (real arrow models), Blizzard (large snowflakes), Sunray (sweeps the front of the planet) and the redrawn icons; casts no longer block each other — any number of weapons and spells can overlap; closing the picker cancels the active mod weapon; the new **Purple Laser** weapon fires a planet-wide purple beam after a 10-second countdown and wipes the planet to 0%; and the native **FREEZE RAY** / **ANTIMITTER MISSILE** are patched to match ENERGY BEAM damage and to freeze the planet. v1.6.1 tightens the picker layout: the 8 weapons are laid out in a single row directly above the native weapon row, and the picker (weapons and spells) sits right on top of that row with a small gap instead of a large empty band, so it no longer covers the planet.

## Features

Once you enter planet mode there are two ways to use the mod, and both work at the same time:

1. **The game's own weapon bar (two levels)**: switch to the **Spaceships** category — right after the vanilla `Wildcard / Haywire / Ironclad` there are two extra buttons: **扩展武器** (blue grid icon) and **魔法** (purple sparkle icon). Tapping "扩展武器" pops up 8 weapon tiles directly above the native weapon row (one row of 8, separated by a thin gap); tapping "魔法" pops up the spell grid (8 columns × 3 rows = 24 per page, 2 pages, with 上一页 / 下一页 buttons and a `1 / 2` page indicator below the grid). On the unfolded fold screen (landscape) the picker sits at the bottom centre so it stays clear of the planet. Picking a tile keeps the picker open with that tile highlighted in gold and arms the weapon / spell for the next tap on the planet (tap the planet as many times as you like, or pick another tile to switch without cancelling the running casts); tapping the same entry again closes the picker and cancels the active mod weapon, and it also closes / cancels when you switch vanilla category, pick a vanilla weapon or reset the planet. The selected tile is highlighted in gold and stays in sync with the top-left panel.
2. **The top-left MOD panel**: drag the title bar to move it, `OFF` cancels the active mod weapon, `收起 / 展开` collapses the panel, and the panel has `武器 WEAPONS` and `魔法 MAGIC` tabs (the active page is rebuilt on every tab switch; includes the droplet's `HITS` and `SPEED` controls).

### WEAPONS (8)

| Name | Effect |
| --- | --- |
| **Super Ice Ray** | Hold on the planet to aim; a thin light-blue ray charges for 5 seconds and then shatters the planet (releasing early loses the charge); the beam freezes the planet surface instead of heating it |
| **Devour Whale** | Tap the planet to summon a realistic baleen whale: it stays outside the planet's surface (the snout only touches it), opens its lower jaw (a separate jaw mesh rotating around a hinge, with a dark mouth cavity) on the approach, lunges and snaps it shut; every bite leaves a curved row of upper/lower tooth pits plus a deep centre, and tears 4–7 irregular grey-brown rock chunks (rock-coloured, non-cubic meshes) that fly into its mouth. It leaves once it is full (or the planet is nearly gone) |
| **Dual-Vector Foil** | Tap the planet to launch a foil; it unfolds and flattens the whole planet (including Earth's shell, clouds and atmosphere), turning it into a 2D disc made from a live planet snapshot. **The 2D picture stays on screen**; after a short hold the planet's mass is zeroed and the completion screen pops up directly (the disc neither shrinks nor disappears). Resetting the planet restores everything |
| **Trisolaris Droplet** | Tap the planet to launch a droplet that pierces back and forth; every entry and exit punches a through-hole with a crater rim, and the tunnel is carved along the whole path inside the planet. HITS (1–100, default 20) and SPEED (0.25–3.0x) are configurable in the panel |
| **Death Star** | Tap the planet to charge and fire a red superlaser beam that cuts through the planet; after firing it flies away, and every tap summons a new one (several can fire at once) |
| **Photoid Spike** | Tap the planet; after a 10-second countdown a black spike with orange stripes slams into the planet, which shatters into debris and drops straight to 0% |
| **4D Slice** | Tap the planet to cut it with 16 purple lines, then turn its image into a spinning purple 4D hypercube (outer cube textured with the planet snapshot, inner cube translucent purple + purple edges) that shrinks and fades away, destroying the planet to 0% with no leftovers |
| **Purple Laser** (紫光灭世) | Tap the planet to arm a 10-second countdown (purple targeting beam + ring, status shows the remaining seconds). At zero a purple laser about as wide as the planet fires straight down from above, pierces the planet, zeroes its mass and triggers the completion screen |

### MAGIC (48)

> Since v1.3.0 every spell carves its own destruction pattern (no longer one generic round blast) and has distinct visuals: lightning spells leave long jagged cracks, Frost Ring / Death Ripple leave ring pits, Smite a cross, Starburst / Frost Nova a starburst, Arcane Explosion a spiral, Hellfire a 3×3 grid, Acid Burst / Poison Cloud scattered shallow pits, Dragon Breath / Sunray sweeping grooves, Meteor Shower craters with ejecta rims, and so on. The 7 projectile spells (Pyroblast, Chaos Bolt, Shadow Bolt, Lava Burst, Smite, Magic Arrow, Ice Bolt) also differ in projectile shape, trajectory (erratic / high arc / light pillar / dart / ice crystal) and impact effects.
>
> Since v1.5.0 every spell's damage brush is guaranteed to be larger than a voxel (small brushes are scaled up to 19–25% of the planet radius with deeper removal), so each cast leaves a visible crater and really reduces planet mass (about 1–6% per cast, more for the big spells) instead of being pure visuals.
>
> Since v1.6.0 every ice / frost spell (Frost Ring, Frost Nova, Blizzard, Frozen Orb, Ice Bolt, Glacial Spike, Super Ice Ray) uses the game's reduced-heat damage so the planet surface stays frozen instead of glowing with lava. Casts are independent and can overlap without limit: tapping the planet again (with the same or another weapon / spell selected) starts a new cast while all previous ones keep running.

**The 8 base spells inspired by *Heroes of Might and Magic III***

| Name | Effect |
| --- | --- |
| **Fireball** | A fireball falls from the sky and explodes at the tapped location |
| **Lightning Bolt** | A jagged lightning bolt strikes the planet |
| **Chain Lightning** | Lightning chains across 24 targets on the surface |
| **Meteor Shower** | 8 meteors strike random spots in succession |
| **Inferno** | Expanding fire ring plus 6 fireballs flying out and landing to burn |
| **Frost Ring** | An ice ring expands from the impact point |
| **Death Ripple** | A purple death ripple expands across the planet |
| **Armageddon** | 10 random sky strikes (fire + lightning) followed by a final barrage that brings the total damage to about 30% of the planet's mass (no longer a one-shot wipe) |

**The 12 World of Warcraft-inspired spells (merged into MAGIC, no separate tab)**

| Name | Effect |
| --- | --- |
| **Pyroblast** | A huge fireball falls from the sky and leaves a large field of orange embers |
| **Chaos Bolt** | A green chaos arrow (arrow model with shaft, head and fletching) flies a wobbling path and bursts with a purple-tinged blast |
| **Shadow Bolt** | A dark purple shadow arrow flies along its arc and bursts into shadow |
| **Lava Burst** | An orange-red lava ball explodes, splashing 8 lava sparks |
| **Smite** | A golden pillar of holy light drops straight down with a golden burst |
| **Frost Nova** | A double ice-blue ring expands while 12 ice spikes rise from the impact point; deals real freezing damage (crater + ice star + ring hits) |
| **Blizzard** | 68 large snowflakes (billboard snowflake sprites, each about 1.6–3.0 units) drift down from just above the surface one after another and freeze the surface |
| **Arcane Explosion** | Three tilted, spinning purple arcane rings forming a 3D arcane sphere; deals real damage (crater + spiral + ring hits) |
| **Hellfire** | 12 green fel fire pillars in staggered inner/outer rings burning in waves |
| **Holy Nova** | 12 radial golden rays plus 8 rising pillars of light; deals real damage (crater + cross + ring hits) |
| **Consecration** | Pulsing golden ground disc + 8 standing golden pillars + a single ring for sustained damage (crater + web + direct hits) |
| **Thunderstorm** | 24 lightning bolts with forked branches strike random spots; total damage ends at about 30% of the planet's mass (no longer a one-shot wipe) |

**12 new spells inspired by *Heroes of Might and Magic III* and *Might and Magic 6/7/8/9***

| Name | Effect |
| --- | --- |
| **Magic Arrow** | A pink-purple magic arrow (proper arrow model with shaft, head and fletching, pointing along its flight direction) falls from the sky and explodes on impact |
| **Ice Bolt** | An ice-blue arrow hits, bursts into frost and freezes the surface |
| **Implosion** | Purple energy implodes inward at the impact point, then bursts outward |
| **Dark Fire** | 5 dark-red fireballs spiral down from the sky and burst on landing, leaving a double ring and embers |
| **Starburst** | Blue-white starlight radiates outward from the impact point, 5× the previous damage |
| **Dragon Breath** | 12 bursts of orange-red dragon breath sweep across the surface |
| **Rock Blast** | 7 rocks fall from the sky and hammer the planet in succession |
| **Acid Burst** | 12 acid globs splash in arcs onto the target plus 6 bubbling acid orbs |
| **Poison Cloud** | A yellow-green poison cloud covers the impact point and deals damage over time |
| **Sunray** | A golden pillar of sunlight sweeps across the front (camera-facing side) of the planet, carving a groove along the arc |
| **Death Blossom** | 12 petals spiral open into a flower-like multi-stage burst |
| **Mass Distortion** | A dark distortion sphere plus purple distortion ripples expand in several waves |

**The 16 spells inspired by *Diablo 2 / 3 / 4* (new in v1.5.0, 48 total)**

| Spell | Effect |
| --- | --- |
| **Frozen Orb** | An ice orb falls from the sky and shatters into 12 ice shards flying outward (D2 / D3 / D4 Sorceress) |
| **Nova** | A blue-white lightning ring with 10 spinning lightning rays expands outward, 5× the previous damage (D2 Sorceress) |
| **Fire Wall** | 10 fire pillars form a wall of fire burning across the surface (D2 / D4 Sorceress) |
| **Charged Bolt** | 12 small lightning bolts strike in sequence, each exploding on impact with 5× the previous damage (D2 / D3 Sorceress) |
| **Glacial Spike** | 7 ice spikes erupt from the target point and burst into an ice ring (D2 Sorceress) |
| **Poison Nova** | A green poison ring with 8 bubbling poison orbs expanding outward (D2 Necromancer) |
| **Bone Spear** | A giant bone arrow drops straight down from directly above the target (along the camera's up axis) and strikes head-first, leaving an arrowhead cross crack and crater (D2 / D4 Necromancer) |
| **Blessed Hammer** | 6 golden war hammers orbit the target point (D2 Paladin) |
| **Fist of the Heavens** | A sky lightning strike plus 8 holy bolts scattering outward (D2 Paladin) |
| **Volcano** | A volcano cone is built from 5 stacked rock tiers with a glowing lava crater and lava flows running down the slopes; it erupts lava bombs in arcs plus a rising smoke column (D2 Druid) |
| **Tornado** | 3 spinning twisters sweep back and forth across the surface (D2 / D4 Druid) |
| **Arcane Torrent** | 10 purple arcane orbs rain down one after another (D3 Wizard) |
| **Black Hole** | A black sphere grows with purple accretion rings until it covers the whole screen, swallows the planet (mass → 0%) and shrinks away to empty space, triggering the completion screen (D3 Wizard). Mass Distortion keeps its own implosion visuals |
| **Heaven's Fury** | 6 beams of holy light strike in sequence around the target (D3 Crusader) |
| **Ball Lightning** | 3 electric balls orbit and crawl across the surface, discharging continuously (D4 Sorcerer) |
| **Bone Storm** | 16 bone blades spin around the target into a bone storm (D4 Necromancer) |

### Misc

- Destroying a planet (mass below 25%) with a mod weapon automatically triggers the game's original planet completion screen.
- Casts are independent: any number of weapons and spells can be in flight at the same time (several whales, Death Stars, droplets, Purple Lasers, overlapping spells, …); selecting another weapon or spell does not cancel the running casts.
- Native weapons patched via Harmony: **FREEZE RAY** now deals the same damage as **ENERGY BEAM** (its per-tick ice damage is calibrated against ENERGY BEAM's live `Laser` damage parameters, which are also captured at runtime) and keeps the planet frozen; **ANTIMITTER MISSILE**'s blast is turned into a freezing ice burst (ice damage + ice-blue flash and crystal shards instead of fire damage).
- Selecting any vanilla weapon cancels the active mod weapon and closes the picker strip; resetting the planet cleans up all mod effects and restores the planet (including the renderers hidden by Dual-Vector Foil / 4D Slice).
- Chinese text: at startup the mod builds a TMP font asset dynamically from the system font `/system/fonts/NotoSansCJK-Regular.ttc`; the mod panel, the injected entry buttons and the picker tiles all use it. The status line stays in English.
- The two injected entry buttons follow the visibility of the vanilla category buttons and are maintained automatically across category switches and planet resets (scale, Chinese label and icon); they are re-injected if the game rebuilds its weapon list.

## Repository layout

```
mod/SolarSmashMod/          Mod source (C# / .NET 8)
  ModMain.cs                Entry point, Harmony patches, input dispatch, lifecycle callbacks
  ModUi.cs                  Draggable panel UI (WEAPONS / MAGIC tabs rebuilt on switch, Chinese labels, CJK font)
  NativeBar.cs              Two-level native bar entries (extra weapons / magic buttons + maintain/re-inject)
  NativePicker.cs           Popup picker strip (8 weapons 1×8 / 24 spells per page 3×8 tiles with paging, selection synced with the panel)
  NativeTweaks.cs           Harmony patches for the native FREEZE RAY / ANTIMITTER MISSILE and the ice-burst effect they use
  Patterns.cs               Surface destruction templates (crater / jagged crack / ring / double ring / star / spiral / grid / cross / web / scatter / band / bite arc), each with an ice (reduced-heat) variant
  IconGen.cs                Procedural icon sprites (incl. entry icons and picker frame) and fallback planet texture
  Weapons.cs                8 weapons + 48 spells + effects + concurrent cast manager + completion trigger
  PlanetApi.cs              Game API wrappers (voxel damage incl. reduced-heat ice damage, planet info, mesh/material/beam/snapshot/rock/arrow helpers)
  AssetModels.cs            Embedded model & texture loader (SMOD mesh format)
  SolarSmashMod.csproj      Project file
  Refs.props                Compile references (locally generated interop assemblies + MelonLoader runtime)
assets/
  whale.mesh.gz             Whale mesh (simplified from a CC0 model)
  whale_tex.jpg             Whale texture (from the same CC0 model)
tools/
  glb2modmesh.py            GLB → SMOD mesh converter
README.md / README.zh-CN.md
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
4. Logs: `/storage/emulated/0/MelonLoader/<your game package>/MelonLoader/Logs/` (`[Completion]`, `[Foil] snapshot ok/failed`, `[4D] snapshot ok/failed`, `[Native] injected ...`, `[Native] FreezeRay ice tick ...`, `[PurpleLaser] ...`, `[Spell] <name> end mass=... start=...`, `[Picker] show mode=...` and `[Ui] tab=...` help debug the completion screen, foil, 4D slice, native patches, the Purple Laser, spell damage and panel tab switching).

## Version history

See [Releases](../../releases) for each version's notes, listed here in version order (oldest first):

| Version | Highlights | Download |
| --- | --- | --- |
| [v1.0.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.0.0) | First version: co-existing modded Solar Smash 2.7.6 + LemonLoader / MelonLoader + C# mod; 5 new weapons (Super Ice Ray, Devour Whale, Dual-Vector Foil, Trisolaris Droplet, Death Star) and a new category; faster startup and shop dialog fix | Source only / release notes (no APK distributed) |
| [v1.1.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.1.0) | MAGIC category (8 spells); triggers the game's planet completion screen; draggable compact panel; droplet re-aiming; two-dimensional foil; thinner ice ray, new whale model | Source only |
| [v1.2.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.2.0) | Native weapon bar embedding (39 buttons in 7 categories with icons and Chinese names); Chinese UI; 32 spells; foil / 4D slice fixes; Photoid Spike and 4D Slice; bigger, brighter whale; reworked flash effects | Source only |
| [v1.3.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.3.0) | Two-level native weapon bar (extra weapons / magic entries after Wildcard / Haywire / Ironclad in Spaceships that open a 7-weapon / 32-spell picker strip); mod panel tabs rebuilt on every switch; distinct projectile shapes, trajectories and effects for the 7 projectile spells; unique destruction patterns for all 32 spells and 7 weapons (jagged cracks, ring pits, crosses, starbursts, spirals, grids, webs, scatter, sweeping bands, bite arcs, …); Dual-Vector Foil keeps its 2D picture until the completion dialog; Devour Whale jaw animation, multi-chunk bite marks and chunks flying into its mouth | Source only |
| [v1.4.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.4.0) | Native weapon bar shifted down with the picker opening right above it; larger Chinese icon labels; Dual-Vector Foil cross-fades its snapshot disc in and holds a still 2D plane with a pulsing golden ring; Devour Whale bites outside the planet surface; 8 spell effects reworked for stronger visual differences | Source only |
| [v1.5.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.5.0) | Fixed most spells having damage brushes smaller than a voxel (pure visuals, no destruction) — every hit now leaves a visible molten crater and reduces mass; paged spell picker and panel MAGIC page (3 rows × 24 per page with prev/next buttons); 16 new *Diablo 2/3/4*-inspired spells (48 total) | Source only |
| [v1.6.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.6.0) | Fixed weapon damage and some visual effects, plus assorted bugs: ice spells freeze the planet instead of burning it; Frost Nova / Arcane Explosion / Holy Nova / Consecration deal real damage; Charged Bolt / Nova / Starburst 5× damage; 24-chain Chain Lightning; 24-bolt Thunderstorm; Armageddon / Thunderstorm capped at ~30% damage; new Purple Laser weapon (10 s countdown → planet-wide purple beam wipes the planet to 0%); reworked Volcano, Black Hole, Bone Spear, arrow spells, Blizzard snowflakes, Sunray sweep, whale rock chunks, droplet through-holes and icons; unlimited overlapping casts; closing the picker cancels the active mod weapon; native FREEZE RAY and ANTIMITTER MISSILE patched | Source only |
| [v1.6.1](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.6.1) (latest) | Picker layout fix: the 8 weapons are laid out in one row and the picker (weapons and spells) sits directly above the native weapon row with a small gap instead of a large empty band, so it no longer covers the planet | Source only |

## Disclaimer (summary)

- This is an **unofficial fan project**, not affiliated with, endorsed by, or authorized by Paradyme Games.
- This repository **does not contain** the *Solar Smash* game, its art/audio assets, any APK, decompiled code, or modified game binaries. The game and all of its assets, trademarks and code are the property of Paradyme Games and its affiliates.
- You must own a legitimate copy of the game to use this mod. Modifying a game client may violate its terms of service and may damage saves or cause other issues — **you use it entirely at your own risk**.
- For learning, personal and non-commercial use only. **Do not** use commercially and **do not** redistribute modified APKs or bundles containing game assets.
- Names such as "Three-Body / Droplet / Dual-Vector Foil", "Death Star", "Heroes of Might and Magic III / Might and Magic" and "World of Warcraft" are used only to describe gameplay and pay tribute to those works; all related intellectual property belongs to their respective owners. No official assets from those works are included.

See [DISCLAIMER.md](DISCLAIMER.md) for the full terms and [NOTICE.md](NOTICE.md) for third-party components and assets.

## License

Source code written by the author is released under the [MIT License](LICENSE). That license **does not** cover *Solar Smash* itself, any game assets, or third-party assets (see [NOTICE.md](NOTICE.md)).

# 第三方组件与素材声明 / Third-Party Notices

本仓库不包含下列游戏与工具本身，仅在构建或运行时依赖它们。相关版权与许可归各自作者所有。

This repository does not include the game or the tools listed below; they are only required at build time or runtime. All rights and licenses belong to their respective authors.

## 运行环境 / Runtime

| 组件 | 说明 | 许可 / License |
| --- | --- | --- |
| **Solar Smash** | Android 游戏本体（© Paradyme Games）。本仓库不包含其任何代码或资源，使用本 Mod 需自行合法拥有该游戏。 | 专有软件 / Proprietary |
| **LemonLoader** | MelonLoader 的 Android 分支，用于在 Android IL2CPP 游戏上加载 C# Mod。 | 见 [LemonLoader/MelonLoader](https://github.com/LemonLoader/MelonLoader) 仓库 |
| **MelonLoader** | 通用 Unity Mod 加载器。 | Apache-2.0（见 [LavaGang/MelonLoader](https://github.com/LavaGang/MelonLoader)） |
| **Harmony (HarmonyLib)** | 运行时方法补丁库，MelonLoader 自带。 | MIT（见 [pardeike/Harmony](https://github.com/pardeike/Harmony)） |
| **Il2CppInterop** | IL2CPP ↔ .NET 互操作运行时与程序集生成器，MelonLoader 自带。 | 见 [BepInEx/Il2CppInterop](https://github.com/BepInEx/Il2CppInterop) |

本仓库的 `mod/SolarSmashMod/Refs.props` 仅列出编译所需的程序集名称与本地路径，不包含上述任何程序集文件。

## 模型与贴图素材 / Models & Textures

| 文件 | 来源 | 许可 / License |
| --- | --- | --- |
| `assets/whale.mesh.gz`、`assets/whale_tex.jpg` | 长须鲸（fin whale）3D 模型及其贴图，经简化、归一化后转换为 SMOD 网格格式。 | **CC0 1.0**（公有领域贡献，来自 mint.gg 的 CC0 模型） |
| `assets/deathstar.mesh.gz`（**未包含 / not included**） | 死星模型，来源为 willitblender.dev；该模型是对《星球大战》中死星设计的同人复刻，商用需获得相关品牌方许可。为尊重第三方许可与知识产权，本仓库不分发该模型文件；缺少该文件时游戏内会回退为程序化简易死星。 | 第三方模型，不在本仓库内分发 |

如果你希望使用高精度死星模型，请自行获取拥有合法授权的模型文件，并使用 `tools/glb2modmesh.py` 转换后放入 `assets/`。

## 工具 / Tools

| 文件 | 说明 | 许可 / License |
| --- | --- | --- |
| `tools/glb2modmesh.py` | 作者编写的 GLB → SMOD 网格转换脚本（依赖 Python 3 与 Pillow）。 | MIT（随本仓库） |

## 概念与名称引用 / Name References

“三体 / 水滴 / 二向箔”“死星”“英雄无敌 3”等名称仅用于描述玩法与致敬相关作品，相关知识产权归各自权利人所有；本仓库不包含这些作品的任何官方素材。

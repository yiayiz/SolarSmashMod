# Solar Smash Mod — 新武器与魔法扩展

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

一个面向 Android 版《Solar Smash》的非官方粉丝 Mod（基于 LemonLoader / MelonLoader + C# 编写），通过游戏自身的 IL2CPP 接口新增 **5 个武器** 和 **8 个魔法**，并提供一个可拖动的 Mod 面板。

> 当前版本：**v1.1.0（第二版）** —— 在第一版 5 个武器的基础上，加入了结算画面触发、可拖动紧凑面板、水滴变轨、二向箔二维化坍缩效果、更细的冰射线、新鲸鱼/死星模型，以及全新的 MAGIC 魔法分类。
>
> 中文 | [English](README.en.md)

## 功能

进入星球模式后，屏幕左上角会出现 **MOD MENU** 面板：按住标题栏可拖动整块面板，右上角 `OFF` 取消 Mod 武器，`HIDE / SHOW` 折叠面板。面板分为 `WEAPONS` 和 `MAGIC` 两个标签页。

### WEAPONS

| 名称 | 效果 |
| --- | --- |
| **Super Ice Ray** 超级冰射线 | 按住星球瞄准，细浅蓝射线蓄力 5 秒后星球炸裂粉碎（中途松手会掉蓄力） |
| **Devour Whale** 吞噬鲸鱼 | 点击星球召唤鲸鱼，一口一口啃掉星球，直到吃饱离开（写实长须鲸模型） |
| **Dual-Vector Foil** 二向箔 | 点击星球发射二向箔，展开后把星球压扁并拍成二维圆盘画面，停留片刻后旋转收缩归零 |
| **Trisolaris Droplet** 三体水滴 | 点击星球发射水滴，在星球两侧来回穿透冲撞，每次穿出后都会改变轨道；面板内可调撞击次数（1~100，默认 20）与速度（0.25~3.0x） |
| **Death Star** 死星 | 点击星球后充能并发射红色死亡射线，穿透并切割星球，可重复发射 |

### MAGIC（参考《英雄无敌 3》的法术分类）

| 名称 | 效果 |
| --- | --- |
| **Fireball** 火球术 | 火球从天而降砸向点击位置并爆炸 |
| **Lightning Bolt** 雷电术 | 一道锯齿闪电劈落，范围伤害 |
| **Chain Lightning** 连锁闪电 | 闪电在星球表面连续跳跃 6 个目标 |
| **Meteor Shower** 陨石雨 | 连续 8 颗陨石随机砸向星球 |
| **Inferno** 地狱烈焰 | 火环扩散 + 6 道火柱燃烧 |
| **Frost Ring** 寒冰环 | 冰环从落点扩散，沿途造成伤害 |
| **Death Ripple** 死亡波纹 | 紫色死亡波纹从落点扩散，范围伤害 |
| **Armageddon** 末日审判 | 10 次随机天罚（火焰 + 闪电）轰炸全星球，最后大范围爆发 |

### 其他

- 用 Mod 武器把星球打到毁灭（质量低于 25%）后，会自动弹出游戏原本的星球结算界面。
- 直接点原版武器栏里的任意武器会自动取消 Mod 武器；重置星球会清理所有 Mod 特效并恢复星球状态。
- 面板文字使用纯英文（游戏自带 TMP 字体不含中文字形）。

## 目录结构

```
mod/SolarSmashMod/          Mod 源码（C# / .NET 8）
  ModMain.cs                入口、Harmony 补丁、输入分发
  ModUi.cs                  可拖动面板 UI（WEAPONS / MAGIC 两标签）
  Weapons.cs                5 个武器 + 8 个法术 + 结算画面触发
  PlanetApi.cs              游戏 API 封装（体素伤害、星球信息、网格/材质/光束工具）
  AssetModels.cs            嵌入模型与贴图加载（SMOD 网格格式）
  SolarSmashMod.csproj      工程文件
  Refs.props                编译引用（本地生成的 interop 程序集 + MelonLoader 运行库）
assets/
  whale.mesh.gz             鲸鱼网格（来自 CC0 模型，已简化）
  whale_tex.jpg             鲸鱼贴图（来自 CC0 模型）
tools/
  glb2modmesh.py            GLB → SMOD 网格转换脚本
README.md / README.en.md
DISCLAIMER.md               免责声明（请务必阅读）
NOTICE.md                   第三方组件与素材声明
LICENSE                     MIT（仅覆盖本仓库自有源码）
```

## 构建

本仓库**只包含 Mod 源码**，不包含游戏本体、游戏资源、APK 或任何反编译产物。要编译 Mod，需要你自行准备：

1. **.NET 8 SDK**。
2. **游戏 interop 程序集**：用 LemonLoader / MelonLoader 在你自己的《Solar Smash》游戏副本上首次运行时，会在手机上自动生成 IL2CPP interop 程序集（`Il2CppInterop` 生成的 `Assembly-CSharp.dll`、`UnityEngine.*.dll` 等）。把这些 DLL 拷贝到本仓库的 `build/InteropAssemblies/`。
3. **MelonLoader 运行库**：把 MelonLoader 的 `net6/` 目录（含 `MelonLoader.dll`、`0Harmony.dll`、`Il2CppInterop.*.dll` 等）放到本仓库的 `melon_data/MelonLoader/net6/`。

然后编译：

```bash
cd mod/SolarSmashMod
dotnet build -c Release
```

产物：`mod/SolarSmashMod/bin/Release/SolarSmashModWeapons.dll`。

### 可选模型素材

- 仓库自带 `assets/whale.mesh.gz` 与 `assets/whale_tex.jpg`（CC0 鲸鱼模型，构建时会自动嵌入）。
- 死星模型因第三方许可原因**未包含在仓库中**；缺少 `assets/deathstar.mesh.gz` 时构建仍会成功，游戏内死星会回退为程序化拼出的简易模型。若要使用高精度死星模型，请自行获取有合法授权的 GLB 模型并转换：

```bash
python tools/glb2modmesh.py <输出目录> <whale.glb> [deathstar.glb]
# 例如：python tools/glb2modmesh.py assets whale.glb deathstar.glb
```

脚本会把模型简化、归一化并打包成 `*.mesh.gz`（`SMOD` 格式），然后重新运行 `dotnet build` 即可嵌入。

## 安装

1. 用 LemonLoader（MelonLoader 的 Android 分支）处理**你自己合法拥有的**《Solar Smash》副本，得到可加载 Mod 的游戏（具体步骤见 LemonLoader 官方说明）。
2. 把编译好的 `SolarSmashModWeapons.dll` 放到手机的：
   `/storage/emulated/0/MelonLoader/<你的游戏包名>/Mods/`
3. 启动游戏并进入星球模式，左上角出现 **MOD MENU** 面板即加载成功。
4. 日志位置：`/storage/emulated/0/MelonLoader/<你的游戏包名>/MelonLoader/Logs/`（其中 `[Completion]`、`[Foil] snapshot ok/failed` 可用于排查结算画面与二向箔快照）。

## 免责声明（摘要）

- 本项目是**非官方粉丝作品**，与《Solar Smash》的开发商 Paradyme Games 没有任何关联，也未获其认可或授权。
- 本仓库**不包含**《Solar Smash》的游戏本体、美术/音频资源、APK、反编译代码或修改后的游戏二进制文件；游戏及其全部素材、商标和代码版权归 Paradyme Games 及其关联方所有。
- 使用本 Mod 需要你自行合法拥有该游戏；修改游戏客户端可能违反游戏的服务条款，并可能导致存档损坏、账号问题或设备异常，**一切风险由使用者自行承担**。
- 本项目仅供学习交流与个人非商业使用；**禁止**商业使用、**禁止**二次分发修改后的游戏 APK 或包含游戏资源的整合包。
- 文中出现的“三体 / 水滴 / 二向箔”“死星”“英雄无敌 3”等名称仅用于描述玩法与致敬相关作品，其相关知识产权归各自权利人所有；本仓库不包含这些作品的任何官方素材。

完整条款见 [DISCLAIMER.md](DISCLAIMER.md)，第三方组件与素材许可见 [NOTICE.md](NOTICE.md)。

## 许可证

本仓库中由作者编写的源代码以 [MIT License](LICENSE) 发布。该许可**不适用于**《Solar Smash》游戏本身、任何游戏资源或第三方素材（详见 [NOTICE.md](NOTICE.md)）。

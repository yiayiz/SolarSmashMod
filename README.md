# Solar Smash Mod — 新武器与魔法扩展

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

一个面向 Android 版《Solar Smash》的非官方粉丝 Mod（基于 LemonLoader / MelonLoader + C# 编写），通过游戏自身的 IL2CPP 接口新增 **7 个武器** 和 **32 个魔法**。新武器与新魔法直接嵌入游戏自带的武器栏分类中（图标 + 中文名，和原生武器并排显示、点击即选中），同时保留可拖动的 Mod 面板作为第二入口。

> 当前版本：**v1.2.0（第三版）** —— 新增原生武器栏嵌入（7 个分类共 39 个按钮，带图标和中文名）、中文界面（加载系统 CJK 字体动态生成 TMP 字体）、MAGIC 合并魔兽风格法术并新增 12 个《英雄无敌 3》/《魔法门 6–9》风格法术（共 32 个）、修复二向箔二维化与结算后星球残留问题、新增光粒钉与 4D 切割两个武器、鲸鱼放大调亮、全部闪光特效改为加色发光。
>
> 中文 | [English](README.en.md)

## 功能

进入星球模式后有两种使用方式，二者同时存在：

1. **游戏自带的武器栏**：每个分类里都并排注入了 Mod 武器/魔法的按钮（程序生成的图标 + 中文名），点一下即可选中，和选原生武器一样；选中后状态栏会提示用法。
2. **左上角 MOD 菜单面板**：按住标题栏可拖动，`OFF` 取消 Mod 武器，`收起 / 展开` 折叠面板，面板内有 `武器 WEAPONS` 与 `魔法 MAGIC` 两个标签（含水滴的撞击次数 `HITS` 与速度 `SPEED` 配置）。

### 原生武器栏分类

| 原生分类 | 注入的 Mod 武器 / 魔法 |
| --- | --- |
| Phenomena 现象 | 二向箔、光粒钉 + 陨石雨、火球术、地狱烈焰、末日审判、星光爆发、日光射线 |
| Projectiles 弹道 | 三体水滴 + 魔法箭、寒冰箭、炎爆术、落石 |
| Energy 能量 | 超级冰射线、四维切割 + 闪电术、连锁闪电、雷暴、奥术爆炸、质量扭曲 |
| Ships 飞船 | 死星 + 惩击、神圣新星、奉献、熔岩爆裂 |
| Monsters 怪兽 | 吞噬鲸鱼 + 龙息、毒云、酸液喷发、黑暗之火 |
| Defensive 防御 | 寒冰环、冰霜新星、暴风雪、内爆 |
| Spaceships 太空船 | 混乱箭、暗影箭、地狱火、死亡之花、死亡波纹 |

### WEAPONS 武器（7 个）

| 名称 | 效果 |
| --- | --- |
| **Super Ice Ray** 超级冰射线 | 按住星球瞄准，细浅蓝射线蓄力 5 秒后星球炸裂粉碎（中途松手会掉蓄力） |
| **Devour Whale** 吞噬鲸鱼 | 点击星球召唤写实长须鲸，一口一口啃掉星球，直到吃饱离开（v1.2.0 放大并调亮） |
| **Dual-Vector Foil** 二向箔 | 点击星球发射二向箔，展开后把星球（含地球外壳、云层、大气）整体压扁，画面变成用星球实时快照做的二维圆盘；停留片刻后旋转收缩归零，星球不再出现并直接弹出结算画面；重置星球后完整恢复 |
| **Trisolaris Droplet** 三体水滴 | 点击星球发射水滴，在星球两侧来回穿透冲撞，每次穿出后都会改变轨道；面板内可调撞击次数（1~100，默认 20）与速度（0.25~3.0x） |
| **Death Star** 死星 | 点击星球后充能并发射红色死亡射线，穿透并切割星球，可重复发射 |
| **Photoid Spike** 光粒钉 | 点击星球后倒计时 10 秒，黑色带橙色条纹的钉子从远处高速撞向星球，命中后星球爆炸成碎片、直接 0% 毁灭 |
| **4D Slice** 四维切割 | 点击星球后用 16 条紫色线条切割星球，随后把星球画面变成一个旋转的紫色四维超立方体（外立方体贴星球快照、内立方体半透明紫 + 紫色棱线），之后逐渐旋转缩小消失，星球 0% 毁灭且不再出现 |

### MAGIC 魔法（32 个）

**参考《英雄无敌 3》的 8 个基础法术**

| 名称 | 效果 |
| --- | --- |
| **Fireball** 火球术 | 火球从天而降砸向点击位置并爆炸 |
| **Lightning Bolt** 闪电术 | 一道锯齿闪电劈落，范围伤害 |
| **Chain Lightning** 连锁闪电 | 闪电在星球表面连续跳跃 6 个目标 |
| **Meteor Shower** 陨石雨 | 连续 8 颗陨石随机砸向星球 |
| **Inferno** 地狱烈焰 | 火环扩散 + 6 道火柱燃烧 |
| **Frost Ring** 寒冰环 | 冰环从落点扩散，沿途造成伤害 |
| **Death Ripple** 死亡波纹 | 紫色死亡波纹从落点扩散，范围伤害 |
| **Armageddon** 末日审判 | 10 次随机天罚（火焰 + 闪电）轰炸全星球，最后大范围爆发 |

**魔兽世界风格 12 个（已并入 MAGIC，不再单独分页）**

| 名称 | 效果 |
| --- | --- |
| **Pyroblast** 炎爆术 | 大火球从天而降，爆炸后留下大片橙色余烬 |
| **Chaos Bolt** 混乱箭 | 绿色混沌箭矢（带紫色混色爆发） |
| **Shadow Bolt** 暗影箭 | 暗紫色暗影箭矢 |
| **Lava Burst** 熔岩爆裂 | 橙红熔岩球爆炸，溅出 8 处熔岩火花 |
| **Smite** 惩击 | 金色圣光从天垂直落下，带光柱和金色爆发 |
| **Frost Nova** 冰霜新星 | 冰蓝色双层冰环扩散 + 12 根冰锥从落点竖起 |
| **Blizzard** 暴风雪 | 16 片冰晶从天而降依次砸在星球表面 |
| **Arcane Explosion** 奥术爆炸 | 三层紫色奥术环依次扩散 |
| **Hellfire** 地狱火 | 绿色邪能火环 + 8 道绿色火柱持续燃烧 |
| **Holy Nova** 神圣新星 | 金色双环圣光扩散 |
| **Consecration** 奉献 | 金色圣环连续 3 波扩散，持续伤害 |
| **Thunderstorm** 雷暴 | 连续 8 道闪电随机劈向星球，最后大范围雷爆 |

**新增 12 个（参考《英雄无敌 3》《魔法门 6/7/8/9》）**

| 名称 | 效果 |
| --- | --- |
| **Magic Arrow** 魔法箭 | 粉紫色魔法箭矢从天而降，命中处小范围爆炸 |
| **Ice Bolt** 寒冰箭 | 冰蓝色箭矢命中后冻结爆裂，溅出冰屑 |
| **Implosion** 内爆 | 紫色能量向落点内聚，随后内爆扩散 |
| **Dark Fire** 黑暗之火 | 暗红色火焰从天而降，留下橙红余烬 |
| **Starburst** 星光爆发 | 蓝白色星光从落点向外放射爆发 |
| **Dragon Breath** 龙息 | 12 段橙红色龙息扫过星球表面 |
| **Rock Blast** 落石 | 7 块岩石从天而降连续砸击星球 |
| **Acid Burst** 酸液喷发 | 亮绿色酸液球爆炸，溅出酸液火花 |
| **Poison Cloud** 毒云 | 黄绿色毒云笼罩落点并持续伤害 |
| **Sunray** 日光射线 | 金色光柱从天垂直轰击，带光晕扩散 |
| **Death Blossom** 死亡之花 | 红色能量在落点绽放成花状多段爆发 |
| **Mass Distortion** 质量扭曲 | 暗色扭曲球体 + 紫色扭曲波纹以落点为中心多轮扩散 |

### 其他

- 用 Mod 武器把星球打到毁灭（质量低于 25%）后，会自动弹出游戏原本的星球结算界面。
- 直接点原版武器栏里的任意武器会自动取消 Mod 武器；重置星球会清理所有 Mod 特效并恢复星球状态（包括二向箔 / 四维切割隐藏的星球渲染）。
- 中文显示：Mod 启动时从系统字体 `/system/fonts/NotoSansCJK-Regular.ttc` 动态生成 TMP 字体资源，Mod 面板和注入到原生武器栏的按钮文字都使用该字体；状态栏提示仍为英文。
- 注入到原生武器栏的按钮会在切换分类、重置星球后自动维持（位置、网格、缩放、中文名与图标），如果游戏重建了武器列表会自动重新注入。

## 目录结构

```
mod/SolarSmashMod/          Mod 源码（C# / .NET 8）
  ModMain.cs                入口、Harmony 补丁、输入分发、生命周期回调
  ModUi.cs                  可拖动面板 UI（WEAPONS / MAGIC 两标签、中文标签、CJK 字体）
  NativeBar.cs              原生武器栏嵌入（克隆按钮 + 程序化图标 + 维持/重注入）
  IconGen.cs                程序化图标 Sprite 与星球贴图回退
  Weapons.cs                7 个武器 + 32 个法术 + 特效 + 结算画面触发
  PlanetApi.cs              游戏 API 封装（体素伤害、星球信息、网格/材质/光束/快照工具）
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
3. 启动游戏并进入星球模式：左上角出现 **MOD 菜单** 面板、武器栏各分类出现带中文名的 Mod 图标即加载成功。
4. 日志位置：`/storage/emulated/0/MelonLoader/<你的游戏包名>/MelonLoader/Logs/`（其中 `[Completion]`、`[Foil] snapshot ok/failed`、`[4D] snapshot ok/failed`、`[Native] injected ...` 可用于排查结算画面、二向箔、四维切割与原生武器栏注入）。

## 版本历史

每个版本的说明见 [Releases](../../releases)，下面按版本顺序（从旧到新）列出：

| 版本 | 主要更新 | 下载 |
| --- | --- | --- |
| [v1.0.0（第一版）](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.0.0) | 首个版本：Solar Smash 2.7.6 可共存改版 + LemonLoader / MelonLoader + C# Mod；5 个新武器（超级冰射线、吞噬鲸鱼、二向箔、三体水滴、死星）与新分类；启动加速、商店弹窗修复 | 仅源码 / 版本记录（不分发 APK） |
| [v1.1.0（第二版）](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.1.0) | MAGIC 魔法分类（8 个法术）；星球毁灭后触发游戏结算画面；可拖动紧凑面板；水滴变轨；二向箔二维化；更细的冰射线、新鲸鱼模型 | 仅源码 |
| [v1.2.0（第三版）](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.2.0)（最新） | 原生武器栏嵌入（7 个分类共 39 个按钮，带图标和中文名）；中文界面；32 个魔法；二向箔 / 4D 切割修复；光粒钉、4D 切割；鲸鱼放大调亮；闪光特效重做 | 仅源码 |

## 免责声明（摘要）

- 本项目是**非官方粉丝作品**，与《Solar Smash》的开发商 Paradyme Games 没有任何关联，也未获其认可或授权。
- 本仓库**不包含**《Solar Smash》的游戏本体、美术/音频资源、APK、反编译代码或修改后的游戏二进制文件；游戏及其全部素材、商标和代码版权归 Paradyme Games 及其关联方所有。
- 使用本 Mod 需要你自行合法拥有该游戏；修改游戏客户端可能违反游戏的服务条款，并可能导致存档损坏、账号问题或设备异常，**一切风险由使用者自行承担**。
- 本项目仅供学习交流与个人非商业使用；**禁止**商业使用、**禁止**二次分发修改后的游戏 APK 或包含游戏资源的整合包。
- 文中出现的“三体 / 水滴 / 二向箔 / 光粒”“死星”“英雄无敌 3 / 魔法门”“魔兽世界”等名称仅用于描述玩法与致敬相关作品，其相关知识产权归各自权利人所有；本仓库不包含这些作品的任何官方素材。

完整条款见 [DISCLAIMER.md](DISCLAIMER.md)，第三方组件与素材许可见 [NOTICE.md](NOTICE.md)。

## 许可证

本仓库中由作者编写的源代码以 [MIT License](LICENSE) 发布。该许可**不适用于**《Solar Smash》游戏本身、任何游戏资源或第三方素材（详见 [NOTICE.md](NOTICE.md)）。

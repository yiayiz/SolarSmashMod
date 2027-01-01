# Solar Smash Mod — 新武器与魔法扩展

[![release](https://img.shields.io/github/v/release/yiayiz/SolarSmashMod?label=release&sort=semver)](https://github.com/yiayiz/SolarSmashMod/releases) [![license](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE) ![platform](https://img.shields.io/badge/platform-Android-green) ![language](https://img.shields.io/badge/language-C%23%2097.3%25%20%7C%20Python%202.7%25-blue) [![code size](https://img.shields.io/github/languages/code-size/yiayiz/SolarSmashMod?label=code%20size)](https://github.com/yiayiz/SolarSmashMod) [![last commit](https://img.shields.io/github/last-commit/yiayiz/SolarSmashMod?label=last%20commit)](https://github.com/yiayiz/SolarSmashMod/commits/main)

**中文** | [English](README.md)

一个面向 Android 版《Solar Smash》的非官方粉丝 Mod（基于 LemonLoader / MelonLoader + C# 编写），通过游戏自身的 IL2CPP 接口新增 **7 个武器** 和 **48 个魔法**。新武器与新魔法以游戏自带武器栏的「两层结构」呈现：在太空船（Spaceships）分类里原生 `Wildcard / Haywire / Ironclad` 后面多出 **扩展武器** 与 **魔法** 两个图标，点一下就在上方展开对应的 7 种武器 / 每页 24 个法术格子（图标 + 中文名，可翻页），同时保留可拖动的 Mod 面板作为第二入口。

> 当前版本：**v1.5.0** —— 修复大量法术「只有特效、没有伤害」的问题（原来多数法术的伤害笔刷只有星球半径的 6%~9%，比一个体素还小，几乎挖不动星球；现在统一保证每次命中都在星球上留下可见的熔融坑并真实削减质量）；魔法列表改为分页（每页 3 排 24 个，格子下方有「上一页 / 下一页」两个小按钮，左上角面板的 MAGIC 页同样分页）；新增 16 个参考《暗黑破坏神 2 / 3 / 4》的法术（冰封球、新星、火墙、充能弹、冰尖柱、剧毒新星、骨矛、祝福之锤、天堂之拳、火山、龙卷风、奥术洪流、黑洞、天堂之怒、球状闪电、骨风暴），法术总数达到 48 个（正好 2 页）。

## 功能

进入星球模式后有两种使用方式，二者同时存在：

1. **游戏自带的武器栏（两层结构）**：切到 **Spaceships 太空船** 分类，原生 `Wildcard / Haywire / Ironclad` 后面并排多了两个按钮 —— **扩展武器**（蓝色格子图标）和 **魔法**（紫色星芒图标）。点「扩展武器」会在原生武器行正上方弹出 7 个武器格子（一行 7 列，与武器行只留一条窄缝），点「魔法」弹出法术格子（每页 8 列 × 3 行 = 24 个，共 2 页，格子下方有「上一页 / 下一页」和页码 `1 / 2`）；再点一次同一个入口按钮收起，切换原生分类 / 选择原生武器 / 重置星球时自动收起。选中的格子会金色高亮，并与左上角面板的状态同步。折叠屏展开（横屏）时选择条改为贴在屏幕底部中央，不再挡住星球。
2. **左上角 MOD 菜单面板**：按住标题栏可拖动，`OFF` 取消 Mod 武器，`收起 / 展开` 折叠面板，面板内有 `武器 WEAPONS` 与 `魔法 MAGIC` 两个标签（每次切换标签都会重建该页内容，含水滴的撞击次数 `HITS` 与速度 `SPEED` 配置）。

### WEAPONS 武器（7 个）

| 名称 | 效果 |
| --- | --- |
| **Super Ice Ray** 超级冰射线 | 按住星球瞄准，细浅蓝射线蓄力 5 秒后星球炸裂粉碎（中途松手会掉蓄力）；蓄力时留下点状深坑 |
| **Devour Whale** 吞噬鲸鱼 | 点击星球召唤写实长须鲸，在星球表面外贴近（吻部只碰到表面，不再插进星球内部），靠近时张开下颌（单独的下颌网格绕铰链旋转 + 口腔内壁）、扑上去咬合闭嘴，每次咬下在星球表面留下一排上/下牙弧形的多块咬痕，并撕下 3~5 块星球碎块飞进嘴里消失；直到吃饱（或星球快毁）后离开（v1.3.0 加入嘴部动作与碎块） |
| **Dual-Vector Foil** 二向箔 | 点击星球发射二向箔，展开后把星球（含地球外壳、云层、大气）整体压扁，画面变成用星球实时快照做的二维圆盘；**二维画面会一直保持显示**，短暂停留后直接把星球质量归零并弹出结算画面（平面不收缩、不消失）；重置星球后完整恢复 |
| **Trisolaris Droplet** 三体水滴 | 点击星球发射水滴，在星球两侧来回穿透冲撞，每次穿出后都会改变轨道；面板内可调撞击次数（1~100，默认 20）与速度（0.25~3.0x） |
| **Death Star** 死星 | 点击星球后充能并发射红色死亡射线，穿透并切割星球，可重复发射 |
| **Photoid Spike** 光粒钉 | 点击星球后倒计时 10 秒，黑色带橙色条纹的钉子从远处高速撞向星球，命中后星球爆炸成碎片、直接 0% 毁灭 |
| **4D Slice** 四维切割 | 点击星球后用 16 条紫色线条切割星球，随后把星球画面变成一个旋转的紫色四维超立方体（外立方体贴星球快照、内立方体半透明紫 + 紫色棱线），之后逐渐旋转缩小消失，星球 0% 毁灭且不再出现 |

### MAGIC 魔法（48 个）

> v1.3.0 起每个法术都有各自的星球破坏痕迹（不再是一律的圆形爆炸坑）与差异化特效，例如：闪电系是细长锯齿裂缝、寒冰环/死亡波纹是环形坑、惩击是十字坑、星爆/冰霜新星是星芒、奥术是螺旋坑、地狱火是 3×3 网格、酸液/毒云是散点浅坑、龙息/日光射线是扫过的沟槽、陨石是带溅射环的陨石坑等；7 个飞行法术（炎爆术、混乱箭、暗影箭、熔岩爆裂、惩击、魔法箭、寒冰箭）的弹体形状、飞行轨迹（曲折 / 高抛 / 光柱 / 飞镖 / 冰晶）与命中特效也各不相同。
>
> v1.5.0 起所有法术的伤害笔刷都保证大于一个体素（小笔刷统一放大到星球半径的 19%~25%，并提高破坏深度），每次施放都会在星球表面留下可见的熔融坑并真实削减星球质量（一次施放约削减 1%~6%，大法术更多），不再出现「只有特效、没有破坏力」的情况。

**参考《英雄无敌 3》的 8 个基础法术**

| 名称 | 效果 |
| --- | --- |
| **Fireball** 火球术 | 火球从天而降砸向点击位置并爆炸 |
| **Lightning Bolt** 闪电术 | 一道锯齿闪电劈落，范围伤害 |
| **Chain Lightning** 连锁闪电 | 闪电在星球表面连续跳跃 6 个目标 |
| **Meteor Shower** 陨石雨 | 连续 8 颗陨石随机砸向星球 |
| **Inferno** 地狱烈焰 | 火环扩散 + 6 个向外飞散的火球依次砸落燃烧 |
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
| **Arcane Explosion** 奥术爆炸 | 3 个倾斜旋转的紫色奥术环组成 3D 奥术球 |
| **Hellfire** 地狱火 | 内外双圈共 12 道交错的绿色邪能火柱波浪式燃烧 |
| **Holy Nova** 神圣新星 | 12 条径向金色光线 + 8 根升起的光柱 |
| **Consecration** 奉献 | 金色地面发光圆盘脉动 + 8 根立地金柱 + 单环，持续伤害 |
| **Thunderstorm** 雷暴 | 连续 8 道闪电随机劈向星球，最后大范围雷爆 |

**新增 12 个（参考《英雄无敌 3》《魔法门 6/7/8/9》）**

| 名称 | 效果 |
| --- | --- |
| **Magic Arrow** 魔法箭 | 粉紫色魔法箭矢从天而降，命中处小范围爆炸 |
| **Ice Bolt** 寒冰箭 | 冰蓝色箭矢命中后冻结爆裂，溅出冰屑 |
| **Implosion** 内爆 | 紫色能量向落点内聚，随后内爆扩散 |
| **Dark Fire** 黑暗之火 | 5 个暗红火球从天空螺旋下落，落地爆裂并留下双环与余烬 |
| **Starburst** 星光爆发 | 蓝白色星光从落点向外放射爆发 |
| **Dragon Breath** 龙息 | 12 段橙红色龙息扫过星球表面 |
| **Rock Blast** 落石 | 7 块岩石从天而降连续砸击星球 |
| **Acid Burst** 酸液喷发 | 12 个酸液球抛物线飞溅到落点 + 6 个冒泡酸球 |
| **Poison Cloud** 毒云 | 黄绿色毒云笼罩落点并持续伤害 |
| **Sunray** 日光射线 | 金色光柱从天垂直轰击，带光晕扩散 |
| **Death Blossom** 死亡之花 | 12 片花瓣旋转螺旋绽开成花状多段爆发 |
| **Mass Distortion** 质量扭曲 | 暗色扭曲球体 + 紫色扭曲波纹以落点为中心多轮扩散 |

**参考《暗黑破坏神 2 / 3 / 4》的 16 个（v1.5.0 新增，总数 48 个）**

| 名称 | 效果 |
| --- | --- |
| **Frozen Orb** 冰封球 | 冰球从天而降砸落，炸开后向四周射出 12 片冰晶（D2 / D3 / D4 法师） |
| **Nova** 新星 | 蓝白色闪电环 + 10 条旋转闪电射线向外扩散（D2 法师） |
| **Fire Wall** 火墙 | 10 根火柱排成一道火墙横贯星球表面燃烧（D2 / D4 法师） |
| **Charged Bolt** 充能弹 | 12 道小型闪电弹依次劈落，每发落地小范围炸裂（D2 / D3 法师） |
| **Glacial Spike** 冰尖柱 | 7 根冰柱从落点刺出并炸成冰环（D2 法师） |
| **Poison Nova** 剧毒新星 | 绿色毒环 + 8 个冒泡毒球环绕扩散（D2 死灵法师） |
| **Bone Spear** 骨矛 | 巨大骨矛从天空刺入星球表面，留下长沟与十字裂坑（D2 / D4 死灵法师） |
| **Blessed Hammer** 祝福之锤 | 6 把金色战锤绕落点旋转盘旋（D2 圣骑士） |
| **Fist of the Heavens** 天堂之拳 | 天雷劈落 + 8 个圣光弹四散（D2 圣骑士） |
| **Volcano** 火山 | 落点隆起火山口并连续喷出 6 个火球砸向四周（D2 德鲁伊） |
| **Tornado** 龙卷风 | 3 道旋转龙卷风在星球表面来回横扫（D2 / D4 德鲁伊） |
| **Arcane Torrent** 奥术洪流 | 10 个紫色奥术球依次从天而降连砸（D3 秘术师） |
| **Black Hole** 黑洞 | 黑色奇点吸拢光环后爆发，留下大坑 + 螺旋 + 环坑（D3 秘术师） |
| **Heaven's Fury** 天堂之怒 | 6 道天光柱依次轰击落点四周（D3 圣教军） |
| **Ball Lightning** 球状闪电 | 3 个电球在星球表面盘旋游走持续放电（D4 法师） |
| **Bone Storm** 骨风暴 | 16 片骨刃绕落点高速旋转形成骨风暴（D4 死灵法师） |

### 其他

- 用 Mod 武器把星球打到毁灭（质量低于 25%）后，会自动弹出游戏原本的星球结算界面。
- 直接点原版武器栏里的任意武器会自动取消 Mod 武器并收起弹出选择条；重置星球会清理所有 Mod 特效并恢复星球状态（包括二向箔 / 四维切割隐藏的星球渲染）。
- 中文显示：Mod 启动时从系统字体 `/system/fonts/NotoSansCJK-Regular.ttc` 动态生成 TMP 字体资源，Mod 面板、注入到原生武器栏的入口按钮和弹出选择条的文字都使用该字体；状态栏提示仍为英文。
- 注入的两个入口按钮会跟随原生分类按钮显隐，在切换分类、重置星球后自动维持（缩放、中文名与图标），如果游戏重建了武器列表会自动重新注入。

## 目录结构

```
mod/SolarSmashMod/          Mod 源码（C# / .NET 8）
  ModMain.cs                入口、Harmony 补丁、输入分发、生命周期回调
  ModUi.cs                  可拖动面板 UI（WEAPONS / MAGIC 两标签动态重建、中文标签、CJK 字体）
  NativeBar.cs              原生武器栏两层入口（扩展武器 / 魔法 两个按钮 + 维持/重注入）
  NativePicker.cs           弹出式选择条（7 武器 1×7 / 32 法术 4×8 格子，高亮与面板同步）
  Patterns.cs               星球表面破坏痕迹模板（陨石坑 / 锯齿裂缝 / 环形 / 双环 / 星芒 / 螺旋 / 网格 / 十字 / 蛛网 / 散点 / 扫带 / 咬痕弧）
  IconGen.cs                程序化图标 Sprite（含扩展/魔法入口图标与选择格边框）与星球贴图回退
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
README.md / README.zh-CN.md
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
3. 启动游戏并进入星球模式：左上角出现 **MOD 菜单** 面板、Spaceships 分类出现「扩展武器」「魔法」两个图标即加载成功。
4. 日志位置：`/storage/emulated/0/MelonLoader/<你的游戏包名>/MelonLoader/Logs/`（其中 `[Completion]`、`[Foil] snapshot ok/failed`、`[4D] snapshot ok/failed`、`[Native] injected ...`、`[Picker] show mode=...`、`[Ui] tab=...` 可用于排查结算画面、二向箔、四维切割、原生武器栏注入与面板标签切换）。

## 版本历史

每个版本的说明见 [Releases](../../releases)，下面按版本顺序（从旧到新）列出：

| 版本 | 主要更新 | 下载 |
| --- | --- | --- |
| [v1.0.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.0.0) | 首个版本：Solar Smash 2.7.6 可共存改版 + LemonLoader / MelonLoader + C# Mod；5 个新武器（超级冰射线、吞噬鲸鱼、二向箔、三体水滴、死星）与新分类；启动加速、商店弹窗修复 | 仅源码 / 版本记录（不分发 APK） |
| [v1.1.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.1.0) | MAGIC 魔法分类（8 个法术）；星球毁灭后触发游戏结算画面；可拖动紧凑面板；水滴变轨；二向箔二维化；更细的冰射线、新鲸鱼模型 | 仅源码 |
| [v1.2.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.2.0) | 原生武器栏嵌入（7 个分类共 39 个按钮，带图标和中文名）；中文界面；32 个魔法；二向箔 / 4D 切割修复；光粒钉、4D 切割；鲸鱼放大调亮；闪光特效重做 | 仅源码 |
| [v1.3.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.3.0) | 原生武器栏改为两层结构（Spaceships 分类在 Wildcard / Haywire / Ironclad 后加「扩展武器」「魔法」两个入口，点击弹出 7 武器 / 32 法术选择条）；Mod 面板标签页每次切换动态重建；7 个飞行法术的弹体、弹道与特效各不相同；32 个法术 + 7 个武器各自的星球破坏痕迹（锯齿裂缝 / 环形坑 / 十字 / 星芒 / 螺旋 / 网格 / 蛛网 / 散点 / 扫带 / 咬痕弧等）；二向箔二维画面保持显示直到结算画面；吞噬鲸鱼下颌开合咬合动作 + 多块弧形咬痕 + 碎块飞入嘴中 | 仅源码 |
| [v1.4.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.4.0) | 原生武器栏（分类标签行 + 武器行）整体下移，选择条紧贴原生武器行上方展开；图标中文名放大；二向箔改为快照圆盘交叉淡入替换三维星球、二维平面静止不晃 + 金环脉动；吞噬鲸鱼在星球表面外咬合；重做 8 个魔法特效（奥术三环球、地狱烈焰火球雨、地狱火双圈交错火柱、暗影烈焰螺旋陨落火球、神圣新星径向光线、奉献金盘光柱、酸液飞溅、死亡花瓣螺旋绽开） | 仅源码 |
| [v1.5.0](https://github.com/yiayiz/SolarSmashMod/releases/tag/v1.5.0)（最新） | 修复多数法术伤害笔刷小于体素导致「只有特效没有破坏力」的问题（所有法术每次命中都会留下可见熔融坑并削减质量）；魔法选择条与面板 MAGIC 页改为分页（每页 3 排 24 个 + 上一页/下一页）；新增 16 个《暗黑破坏神 2/3/4》风格法术（冰封球、新星、火墙、充能弹、冰尖柱、剧毒新星、骨矛、祝福之锤、天堂之拳、火山、龙卷风、奥术洪流、黑洞、天堂之怒、球状闪电、骨风暴），总数 48 个 | 仅源码 |

## 免责声明（摘要）

- 本项目是**非官方粉丝作品**，与《Solar Smash》的开发商 Paradyme Games 没有任何关联，也未获其认可或授权。
- 本仓库**不包含**《Solar Smash》的游戏本体、美术/音频资源、APK、反编译代码或修改后的游戏二进制文件；游戏及其全部素材、商标和代码版权归 Paradyme Games 及其关联方所有。
- 使用本 Mod 需要你自行合法拥有该游戏；修改游戏客户端可能违反游戏的服务条款，并可能导致存档损坏、账号问题或设备异常，**一切风险由使用者自行承担**。
- 本项目仅供学习交流与个人非商业使用；**禁止**商业使用、**禁止**二次分发修改后的游戏 APK 或包含游戏资源的整合包。
- 文中出现的“三体 / 水滴 / 二向箔 / 光粒”“死星”“英雄无敌 3 / 魔法门”“魔兽世界”等名称仅用于描述玩法与致敬相关作品，其相关知识产权归各自权利人所有；本仓库不包含这些作品的任何官方素材。

完整条款见 [DISCLAIMER.md](DISCLAIMER.md)，第三方组件与素材许可见 [NOTICE.md](NOTICE.md)。

## 许可证

本仓库中由作者编写的源代码以 [MIT License](LICENSE) 发布。该许可**不适用于**《Solar Smash》游戏本身、任何游戏资源或第三方素材（详见 [NOTICE.md](NOTICE.md)）。

using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Il2CppInterop.Runtime;

namespace SolarSmashMod;

internal sealed class ModUi
{
    private static readonly Color PanelBg = new Color(0.04f, 0.06f, 0.11f, 0.90f);
    private static readonly Color HeaderBg = new Color(0.08f, 0.13f, 0.22f, 0.97f);
    private static readonly Color BtnNormal = new Color(0.12f, 0.17f, 0.28f, 0.96f);
    private static readonly Color BtnSelected = new Color(0.15f, 0.40f, 0.72f, 1f);
    private static readonly Color TabIdle = new Color(0.16f, 0.23f, 0.38f, 0.98f);
    private static readonly Color SmallBtn = new Color(0.18f, 0.25f, 0.38f, 0.98f);
    private static readonly Color TextMain = new Color(0.92f, 0.96f, 1f, 1f);
    private static readonly Color TextDim = new Color(0.62f, 0.72f, 0.86f, 1f);

    private const float PanelWidth = 500f;
    private const float HeaderH = 48f;
    private const float TabsH = 46f;
    private const float ContentTop = 100f;
    private const float StatusH = 62f;
    private const float WeaponPageH = 350f;
    private const float MagicPageH = 604f;
    private const float BtnW = 239f;
    private const float BtnH = 54f;
    private const float BtnGap = 6f;
    private const float SpellBtnH = 42f;
    private const float SpellBtnGap = 4f;
    private const float Col0 = 8f;
    private const float Col1 = 253f;
    private const float TabW = 239f;

    private GameObject _canvasGo;
    private Canvas _canvas;
    private RectTransform _canvasRt;
    private RectTransform _panel;
    private RectTransform _header;
    private RectTransform _cancelRt;
    private RectTransform _collapseRt;
    private RectTransform _weaponPage;
    private RectTransform _magicPage;
    private RectTransform _tabWeaponRt;
    private RectTransform _tabMagicRt;
    private RectTransform _dropCfg;
    private Image _panelBg;
    private Image _tabWeaponImg;
    private Image _tabMagicImg;
    private Il2CppTMPro.TextMeshProUGUI _statusText;
    private Il2CppTMPro.TextMeshProUGUI _dropCountText;
    private Il2CppTMPro.TextMeshProUGUI _dropSpeedText;
    private Il2CppTMPro.TextMeshProUGUI _collapseLabel;
    private Il2CppTMPro.TextMeshProUGUI _titleText;

    private readonly Image[] _weaponImgs = new Image[8];
    private readonly Image[] _magicImgs = new Image[MagicPerPage];

    private WeaponRuntime _rt;
    private Il2CppTMPro.TMP_FontAsset _font;
    private bool _fontTried;
    private bool _cjkOk;
    private bool _collapsed;
    private bool _built;
    private int _tab;
    private string _lastStatus;
    private int _lastCount = -1;
    private float _lastSpeed = -1f;
    private CustomWeapon _lastActive = CustomWeapon.None;
    private MagicSpell _lastSpell = MagicSpell.None;
    private Vector2 _dragLastScreen;

    internal static readonly string[] WeaponLabelsEn =
    {
        "Super Ice Ray",
        "Devour Whale",
        "Dual-Vector Foil",
        "Trisolaris Droplet",
        "Death Star",
        "Photoid Spike",
        "4D Slice",
        "Purple Laser",
    };

    internal static readonly string[] WeaponLabelsZh =
    {
        "超级冰射线",
        "吞噬鲸鱼",
        "二向箔",
        "三体水滴",
        "死星",
        "光粒钉",
        "四维切割",
        "紫光灭世",
    };

    internal static readonly CustomWeapon[] WeaponOrder =
    {
        CustomWeapon.IceRay,
        CustomWeapon.Whale,
        CustomWeapon.Foil,
        CustomWeapon.Droplet,
        CustomWeapon.DeathStar,
        CustomWeapon.Spike,
        CustomWeapon.Slice4D,
        CustomWeapon.PurpleLaser,
    };

    internal static readonly string[] SpellLabelsEn =
    {
        "Fireball",
        "Lightning Bolt",
        "Chain Lightning",
        "Meteor Shower",
        "Inferno",
        "Frost Ring",
        "Death Ripple",
        "Armageddon",
        "Pyroblast",
        "Chaos Bolt",
        "Shadow Bolt",
        "Lava Burst",
        "Smite",
        "Frost Nova",
        "Blizzard",
        "Arcane Explosion",
        "Hellfire",
        "Holy Nova",
        "Consecration",
        "Thunderstorm",
        "Magic Arrow",
        "Ice Bolt",
        "Implosion",
        "Dark Fire",
        "Starburst",
        "Dragon Breath",
        "Rock Blast",
        "Acid Burst",
        "Poison Cloud",
        "Sunray",
        "Death Blossom",
        "Mass Distortion",
        "Frozen Orb",
        "Nova",
        "Fire Wall",
        "Charged Bolt",
        "Glacial Spike",
        "Poison Nova",
        "Bone Spear",
        "Blessed Hammer",
        "Fist of the Heavens",
        "Volcano",
        "Tornado",
        "Arcane Torrent",
        "Black Hole",
        "Heaven's Fury",
        "Ball Lightning",
        "Bone Storm",
    };

    internal static readonly string[] SpellLabelsZh =
    {
        "火球术",
        "闪电术",
        "连锁闪电",
        "陨石雨",
        "地狱烈焰",
        "寒冰环",
        "死亡波纹",
        "末日审判",
        "炎爆术",
        "混乱箭",
        "暗影箭",
        "熔岩爆裂",
        "惩击",
        "冰霜新星",
        "暴风雪",
        "奥术爆炸",
        "地狱火",
        "神圣新星",
        "奉献",
        "雷暴",
        "魔法箭",
        "寒冰箭",
        "内爆",
        "黑暗之火",
        "星光爆发",
        "龙息",
        "落石",
        "酸液喷发",
        "毒云",
        "日光射线",
        "死亡之花",
        "质量扭曲",
        "冰封球",
        "新星",
        "火墙",
        "充能弹",
        "冰尖柱",
        "剧毒新星",
        "骨矛",
        "祝福之锤",
        "天堂之拳",
        "火山",
        "龙卷风",
        "奥术洪流",
        "黑洞",
        "天堂之怒",
        "球状闪电",
        "骨风暴",
    };

    internal static readonly MagicSpell[] MagicOrder =
    {
        MagicSpell.Fireball,
        MagicSpell.Lightning,
        MagicSpell.ChainLightning,
        MagicSpell.MeteorShower,
        MagicSpell.Inferno,
        MagicSpell.FrostRing,
        MagicSpell.DeathRipple,
        MagicSpell.Armageddon,
        MagicSpell.Pyroblast,
        MagicSpell.ChaosBolt,
        MagicSpell.ShadowBolt,
        MagicSpell.LavaBurst,
        MagicSpell.Smite,
        MagicSpell.FrostNova,
        MagicSpell.Blizzard,
        MagicSpell.ArcaneExplosion,
        MagicSpell.Hellfire,
        MagicSpell.HolyNova,
        MagicSpell.Consecration,
        MagicSpell.Thunderstorm,
        MagicSpell.MagicArrow,
        MagicSpell.IceBolt,
        MagicSpell.Implosion,
        MagicSpell.DarkFire,
        MagicSpell.Starburst,
        MagicSpell.DragonBreath,
        MagicSpell.RockBlast,
        MagicSpell.AcidBurst,
        MagicSpell.PoisonCloud,
        MagicSpell.Sunray,
        MagicSpell.DeathBlossom,
        MagicSpell.MassDistortion,
        MagicSpell.FrozenOrb,
        MagicSpell.Nova,
        MagicSpell.FireWall,
        MagicSpell.ChargedBolt,
        MagicSpell.GlacialSpike,
        MagicSpell.PoisonNova,
        MagicSpell.BoneSpear,
        MagicSpell.BlessedHammer,
        MagicSpell.FistOfHeavens,
        MagicSpell.Volcano,
        MagicSpell.Tornado,
        MagicSpell.ArcaneTorrent,
        MagicSpell.BlackHole,
        MagicSpell.HeavensFury,
        MagicSpell.BallLightning,
        MagicSpell.BoneStorm,
    };

    internal const int MagicPerPage = 24;
    internal static int SpellPage;

    internal static int SpellPageCount => Mathf.Max(1, (MagicOrder.Length + MagicPerPage - 1) / MagicPerPage);

    internal static void SetSpellPage(int page)
    {
        try
        {
            int n = SpellPageCount;
            page = Mathf.Clamp(page, 0, n - 1);
            if (page == SpellPage) return;
            SpellPage = page;
            try { ModMain.Ui?.OnSpellPageChanged(); } catch { }
            try { NativePicker.OnPageChanged(); } catch { }
            try { ModMain.Instance?.LoggerInstance.Msg($"[Ui] spellPage={SpellPage + 1}/{n}"); } catch { }
        }
        catch { }
    }

    internal static Il2CppTMPro.TMP_FontAsset CjkFont;
    internal static bool CjkOk;

    public static string ExpandWeaponLabel() => CjkOk ? "扩展武器" : "EXTRAS";

    public static string ExpandSpellLabel() => CjkOk ? "魔法" : "MAGIC";

    public static string WeaponLabel(CustomWeapon w)
    {
        for (int i = 0; i < WeaponOrder.Length; i++)
            if (WeaponOrder[i] == w) return CjkOk ? WeaponLabelsZh[i] : WeaponLabelsEn[i];
        return w.ToString();
    }

    public static string SpellLabel(MagicSpell s)
    {
        for (int i = 0; i < MagicOrder.Length; i++)
            if (MagicOrder[i] == s) return CjkOk ? SpellLabelsZh[i] : SpellLabelsEn[i];
        return s.ToString();
    }

    public bool Exists => _canvasGo != null && _panel != null;

    public void Build(WeaponRuntime rt)
    {
        _rt = rt;
        try
        {
            EnsureEventSystem();
            ResolveFont();
            _canvasGo = new GameObject("SolarSmashMod_Canvas");
            _canvas = _canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 32000;
            var scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRt = _canvasGo.GetComponent<RectTransform>();

            float panelH = HeaderH + ContentTop + WeaponPageH + 8f + StatusH;
            _panel = CreateRect("Panel", _canvasGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(PanelWidth, panelH));
            _panelBg = _panel.gameObject.AddComponent<Image>();
            _panelBg.color = PanelBg;
            _panelBg.raycastTarget = true;

            _header = CreateRect("Header", _panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, HeaderH));
            var headerBg = _header.gameObject.AddComponent<Image>();
            headerBg.color = HeaderBg;
            headerBg.raycastTarget = true;

            _titleText = CreateText(_header, "Title", _cjkOk ? "MOD 菜单" : "MOD MENU", 25f, new Color(0.62f, 0.92f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            SetOffsets(_titleText.rectTransform, 16f, 0f, 190f, 0f);

            _cancelRt = CreateRect("Cancel", _header, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -6f), new Vector2(78f, 36f));
            CreateButton(_cancelRt, SmallBtn, _cjkOk ? "关闭" : "OFF", 20f, () => ModMain.Instance?.CancelModWeapons(), true);
            _collapseRt = CreateRect("Collapse", _header, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-92f, -6f), new Vector2(78f, 36f));
            var cbtn = CreateButton(_collapseRt, SmallBtn, _cjkOk ? "收起" : "HIDE", 20f, ToggleCollapsed, true);
            _collapseLabel = cbtn != null ? cbtn.GetComponentInChildren<Il2CppTMPro.TextMeshProUGUI>() : null;

            var tabSize = new Vector2(TabW, TabsH);
            var tabWeaponRt = CreateRect("TabWeapons", _panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0, -HeaderH - 4f), tabSize);
            _tabWeaponRt = tabWeaponRt;
            var tb = CreateButton(tabWeaponRt, TabIdle, _cjkOk ? "武器 WEAPONS" : "WEAPONS", 20f, () => SetTab(0), true);
            _tabWeaponImg = tb != null ? tb.GetComponent<Image>() : null;
            var tabMagicRt = CreateRect("TabMagic", _panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col1, -HeaderH - 4f), tabSize);
            _tabMagicRt = tabMagicRt;
            var mb = CreateButton(tabMagicRt, TabIdle, _cjkOk ? "魔法 MAGIC" : "MAGIC", 20f, () => SetTab(1), true);
            _tabMagicImg = mb != null ? mb.GetComponent<Image>() : null;

            _weaponPage = CreateRect("WeaponPage", _panel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            SetOffsets(_weaponPage, 0f, 0f, 0f, ContentTop);
            _magicPage = CreateRect("MagicPage", _panel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            SetOffsets(_magicPage, 0f, 0f, 0f, ContentTop);

            _statusText = CreateText(_panel, "Status", "", 21f, new Color(0.85f, 0.92f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.TopLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(14f, 8f), new Vector2(-28f, 54f));

            _built = true;
            _collapsed = true;
            if (_collapseLabel != null) _collapseLabel.text = _cjkOk ? "展开" : "SHOW";
            SetTab(0);
            Refresh();
            ModMain.Instance?.LoggerInstance.Msg($"[Ui] built weapons={WeaponOrder.Length} spells={MagicOrder.Length} cjk={_cjkOk}");
        }
        catch (Exception e)
        {
            ModMain.Instance?.LoggerInstance.Error("Build UI error: " + e);
            _built = false;
        }
    }

    private static void ClearChildren(RectTransform rt)
    {
        if (rt == null) return;
        try
        {
            for (int k = rt.childCount - 1; k >= 0; k--)
            {
                var ch = rt.GetChild(k);
                if (ch == null) continue;
                try { ch.gameObject.SetActive(false); } catch { }
                UnityEngine.Object.Destroy(ch.gameObject);
            }
        }
        catch { }
    }

    private void BuildWeaponPage()
    {
        ClearChildren(_weaponPage);
        for (int i = 0; i < _weaponImgs.Length; i++) _weaponImgs[i] = null;
        _dropCfg = null;
        _dropCountText = null;
        _dropSpeedText = null;
        if (_weaponPage == null) return;
        for (int i = 0; i < WeaponOrder.Length; i++)
        {
            int col = i % 2;
            int row = i / 2;
            var w = WeaponOrder[i];
            var rtBtn = CreateRect("Weapon_" + w, _weaponPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(col == 0 ? Col0 : Col1, -row * (BtnH + BtnGap)), new Vector2(BtnW, BtnH));
            var idx = i;
            var label = _cjkOk ? WeaponLabelsZh[i] : WeaponLabelsEn[i];
            var btn = CreateButton(rtBtn, BtnNormal, label, _cjkOk ? 24f : 21f, () => ModMain.Instance?.SelectWeapon(WeaponOrder[idx]));
            if (i < _weaponImgs.Length) _weaponImgs[i] = btn != null ? btn.GetComponent<Image>() : null;
        }

        float cfgTop = 4 * BtnH + 3 * BtnGap + 8f;
        _dropCfg = CreateRect("DropletCfg", _weaponPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0, -cfgTop), new Vector2(484f, 104f));
        var cfgBg = _dropCfg.gameObject.AddComponent<Image>();
        cfgBg.color = new Color(0.07f, 0.10f, 0.18f, 0.94f);
        cfgBg.raycastTarget = true;

        CreateText(_dropCfg, "CountLabel", _cjkOk ? "撞击次数" : "HITS", 22f, TextMain, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -4f), new Vector2(84f, 44f));
        _dropCountText = CreateText(_dropCfg, "CountValue", "20", 26f, new Color(0.65f, 0.95f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.Midline, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -4f), new Vector2(64f, 44f));
        var cMinus = CreateRect("CountMinus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170f, -4f), new Vector2(64f, 44f));
        CreateButton(cMinus, SmallBtn, "-", 28f, () => AdjustDropletCount(-1), true);
        var cPlus = CreateRect("CountPlus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -4f), new Vector2(64f, 44f));
        CreateButton(cPlus, SmallBtn, "+", 28f, () => AdjustDropletCount(1), true);
        CreateText(_dropCfg, "CountHint", "1 - 100", 19f, TextDim, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(322f, -4f), new Vector2(140f, 44f));

        CreateText(_dropCfg, "SpeedLabel", _cjkOk ? "速度" : "SPEED", 22f, TextMain, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -54f), new Vector2(84f, 44f));
        _dropSpeedText = CreateText(_dropCfg, "SpeedValue", "x1.0", 26f, new Color(0.65f, 0.95f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.Midline, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -54f), new Vector2(70f, 44f));
        var sMinus = CreateRect("SpeedMinus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170f, -54f), new Vector2(64f, 44f));
        CreateButton(sMinus, SmallBtn, "-", 28f, () => AdjustDropletSpeed(-1), true);
        var sPlus = CreateRect("SpeedPlus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -54f), new Vector2(64f, 44f));
        CreateButton(sPlus, SmallBtn, "+", 28f, () => AdjustDropletSpeed(1), true);
        CreateText(_dropCfg, "SpeedHint", "0.25 - 3.0x", 19f, TextDim, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(322f, -54f), new Vector2(150f, 44f));
    }

    private void BuildMagicPage()
    {
        ClearChildren(_magicPage);
        for (int i = 0; i < _magicImgs.Length; i++) _magicImgs[i] = null;
        if (_magicPage == null) return;
        int pages = SpellPageCount;
        if (SpellPage >= pages) SpellPage = pages - 1;
        if (SpellPage < 0) SpellPage = 0;
        int start = SpellPage * MagicPerPage;
        int end = Mathf.Min(MagicOrder.Length, start + MagicPerPage);
        for (int i = start; i < end; i++)
        {
            int idx = i - start;
            int col = idx % 2;
            int row = idx / 2;
            var s = MagicOrder[i];
            var rtBtn = CreateRect("Spell_" + s, _magicPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(col == 0 ? Col0 : Col1, -row * (SpellBtnH + SpellBtnGap)), new Vector2(BtnW, SpellBtnH));
            var gi = i;
            var label = _cjkOk ? SpellLabelsZh[i] : SpellLabelsEn[i];
            var btn = CreateButton(rtBtn, BtnNormal, label, _cjkOk ? 21f : 17f, () => ModMain.Instance?.SelectSpell(MagicOrder[gi]));
            if (idx < _magicImgs.Length) _magicImgs[idx] = btn != null ? btn.GetComponent<Image>() : null;
        }
        if (pages > 1)
        {
            float y = -(12 * (SpellBtnH + SpellBtnGap) - SpellBtnGap + 8f);
            var prevRt = CreateRect("SpellPrev", _magicPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0, y), new Vector2(150f, 44f));
            CreateButton(prevRt, SmallBtn, _cjkOk ? "上一页" : "PREV", 20f, () => SetSpellPage(SpellPage - 1), true);
            CreateText(_magicPage, "SpellPageText", $"{SpellPage + 1} / {pages}", 21f, TextDim, Il2CppTMPro.TextAlignmentOptions.Midline, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0 + 158f, y), new Vector2(152f, 44f));
            var nextRt = CreateRect("SpellNext", _magicPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0 + 318f, y), new Vector2(150f, 44f));
            CreateButton(nextRt, SmallBtn, _cjkOk ? "下一页" : "NEXT", 20f, () => SetSpellPage(SpellPage + 1), true);
        }
    }

    internal void OnSpellPageChanged()
    {
        try
        {
            if (!_built) return;
            if (_tab == 1) { BuildMagicPage(); Refresh(); }
        }
        catch { }
    }

    internal static void EnsureEventSystem()
    {
        try
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("SolarSmashMod_EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }
        catch { }
    }

    private float PageHeight(int tab)
    {
        if (tab == 0) return WeaponPageH;
        return MagicPageH;
    }

    private void ApplyPanelHeight()
    {
        if (_panel == null) return;
        float h = _collapsed ? HeaderH : HeaderH + ContentTop + PageHeight(_tab) + 8f + StatusH;
        _panel.sizeDelta = new Vector2(PanelWidth, h);
    }

    private void SetTab(int tab)
    {
        try
        {
            _tab = tab;
            if (tab == 0) BuildWeaponPage(); else BuildMagicPage();
            if (_weaponPage != null) _weaponPage.gameObject.SetActive(!_collapsed && tab == 0);
            if (_magicPage != null) _magicPage.gameObject.SetActive(!_collapsed && tab == 1);
            if (_tabWeaponImg != null) _tabWeaponImg.color = tab == 0 ? BtnSelected : TabIdle;
            if (_tabMagicImg != null) _tabMagicImg.color = tab == 1 ? BtnSelected : TabIdle;
            if (_tabWeaponRt != null) _tabWeaponRt.gameObject.SetActive(!_collapsed);
            if (_tabMagicRt != null) _tabMagicRt.gameObject.SetActive(!_collapsed);
            ApplyPanelHeight();
            Refresh();
            try { ModMain.Instance?.LoggerInstance.Msg($"[Ui] tab={tab} collapsed={_collapsed} weapons={WeaponOrder.Length} spells={MagicOrder.Length} panelH={(int)_panel.sizeDelta.y}"); } catch { }
        }
        catch { }
    }

    private Il2CppTMPro.TMP_FontAsset ResolveFont()
    {
        if (_font != null || _fontTried) return _font;
        _fontTried = true;
        try
        {
            string[] paths =
            {
                "/system/fonts/NotoSansCJK-Regular.ttc",
                "/system/fonts/DroidSansFallbackBBK.ttf",
                "/system/fonts/NotoSansSC-Regular.otf",
            };
            foreach (var p in paths)
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var fa = Il2CppTMPro.TMP_FontAsset.CreateFontAsset(p, 0, 48, 4, (UnityEngine.TextCore.LowLevel.GlyphRenderMode)4165, 1024, 1024);
                    if (fa != null)
                    {
                        _font = fa;
                        _cjkOk = true;
                        CjkFont = fa;
                        CjkOk = true;
                        ModMain.Instance?.LoggerInstance.Msg("[Font] CJK dynamic font loaded from " + p);
                        break;
                    }
                }
                catch (Exception e)
                {
                    ModMain.Instance?.LoggerInstance.Warning("[Font] failed " + p + ": " + e.Message);
                }
            }
        }
        catch { }
        if (_font == null)
        {
            try { _font = Il2CppTMPro.TMP_Settings.defaultFontAsset; } catch { }
            if (_font == null)
            {
                try
                {
                    var arr = Resources.FindObjectsOfTypeAll<Il2CppTMPro.TMP_FontAsset>();
                    if (arr != null && arr.Length > 0) _font = arr[0];
                }
                catch { }
            }
            ModMain.Instance?.LoggerInstance.Msg("[Font] using default font (CJK unavailable)");
        }
        return _font;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        if (parent != null) rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return rt;
    }

    private static void SetOffsets(RectTransform rt, float left, float bottom, float right, float top)
    {
        if (rt == null) return;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private Il2CppTMPro.TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color, Il2CppTMPro.TextAlignmentOptions align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sz)
    {
        var rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, pos, sz);
        var t = rt.gameObject.AddComponent<Il2CppTMPro.TextMeshProUGUI>();
        var font = ResolveFont();
        if (font != null)
        {
            try { t.font = font; } catch { }
        }
        t.text = text ?? "";
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        try { t.margin = new Vector4(2f, 2f, 2f, 2f); } catch { }
        return t;
    }

    private Button CreateButton(RectTransform rt, Color bg, string label, float fontSize, Action onClick, bool centered = false)
    {
        try
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            try { btn.transition = Selectable.Transition.ColorTint; } catch { }
            if (onClick != null)
            {
                var action = DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(onClick);
                btn.onClick.AddListener(action);
            }
            if (label != null)
            {
                var align = centered ? Il2CppTMPro.TextAlignmentOptions.Midline : Il2CppTMPro.TextAlignmentOptions.MidlineLeft;
                var t = CreateText(rt, "Label", label, fontSize, TextMain, align, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0f));
                if (centered) SetOffsets(t.rectTransform, 2f, 0f, 2f, 0f);
                else SetOffsets(t.rectTransform, 14f, 0f, 8f, 0f);
            }
            return btn;
        }
        catch
        {
            return null;
        }
    }

    public void Expand()
    {
        try
        {
            if (!_built || !_collapsed) return;
            _collapsed = false;
            if (_collapseLabel != null) _collapseLabel.text = _cjkOk ? "收起" : "HIDE";
            SetTab(_tab);
        }
        catch { }
    }

    private void ToggleCollapsed()
    {
        try
        {
            _collapsed = !_collapsed;
            if (_collapseLabel != null) _collapseLabel.text = _collapsed ? (_cjkOk ? "展开" : "SHOW") : (_cjkOk ? "收起" : "HIDE");
            SetTab(_tab);
        }
        catch { }
    }

    private void AdjustDropletCount(int delta)
    {
        if (_rt == null) return;
        _rt.DropletCount = Mathf.Clamp(_rt.DropletCount + delta, 1, 100);
        _rt.SaveDropletConfig();
        if (_rt.Active == CustomWeapon.Droplet)
            _rt.Status = $"Trisolaris Droplet: tap planet ({_rt.DropletCount} hits, speed x{_rt.DropletSpeed:F1})";
        Refresh();
    }

    private void AdjustDropletSpeed(int delta)
    {
        if (_rt == null) return;
        _rt.DropletSpeed = Mathf.Clamp(Mathf.Round((_rt.DropletSpeed + delta * 0.25f) * 4f) / 4f, 0.25f, 3.0f);
        _rt.SaveDropletConfig();
        if (_rt.Active == CustomWeapon.Droplet)
            _rt.Status = $"Trisolaris Droplet: tap planet ({_rt.DropletCount} hits, speed x{_rt.DropletSpeed:F1})";
        Refresh();
    }

    public void Refresh()
    {
        if (!_built || _rt == null) return;
        try
        {
            for (int i = 0; i < WeaponOrder.Length; i++)
            {
                bool sel = _rt.Active == WeaponOrder[i];
                if (_weaponImgs[i] != null)
                {
                    try { _weaponImgs[i].color = sel ? BtnSelected : BtnNormal; } catch { }
                }
            }
            int mstart = SpellPage * MagicPerPage;
            int mend = Mathf.Min(MagicOrder.Length, mstart + MagicPerPage);
            for (int i = mstart; i < mend; i++)
            {
                int idx = i - mstart;
                if (idx < 0 || idx >= _magicImgs.Length) continue;
                bool sel = _rt.ActiveSpell == MagicOrder[i];
                if (_magicImgs[idx] != null)
                {
                    try { _magicImgs[idx].color = sel ? BtnSelected : BtnNormal; } catch { }
                }
            }
            if (_dropCfg != null) _dropCfg.gameObject.SetActive(_rt.Active == CustomWeapon.Droplet);
            if (_dropCountText != null) _dropCountText.text = _rt.DropletCount.ToString();
            if (_dropSpeedText != null) _dropSpeedText.text = $"x{_rt.DropletSpeed:F1}";
            _lastActive = _rt.Active;
            _lastSpell = _rt.ActiveSpell;
            _lastCount = _rt.DropletCount;
            _lastSpeed = _rt.DropletSpeed;
        }
        catch { }
    }

    public void RefreshIfNeeded(WeaponRuntime rt)
    {
        if (!_built || rt == null) return;
        if (rt.Active != _lastActive || rt.ActiveSpell != _lastSpell || rt.DropletCount != _lastCount || Mathf.Abs(rt.DropletSpeed - _lastSpeed) > 0.001f)
            Refresh();
    }

    public void SetStatus(string status)
    {
        if (!_built || _statusText == null) return;
        status = status ?? "";
        if (status == _lastStatus) return;
        _lastStatus = status;
        try { _statusText.text = status; } catch { }
    }

    public bool ContainsPointer(Vector2 screenPos)
    {
        if (_panel == null) return false;
        try
        {
            return RectTransformUtility.RectangleContainsScreenPoint(_panel, screenPos, null);
        }
        catch { return false; }
    }

    public bool TryBeginDrag(Vector2 screenPos)
    {
        if (_panel == null || _header == null) return false;
        try
        {
            if (_cancelRt != null && RectTransformUtility.RectangleContainsScreenPoint(_cancelRt, screenPos, null)) return false;
            if (_collapseRt != null && RectTransformUtility.RectangleContainsScreenPoint(_collapseRt, screenPos, null)) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_header, screenPos, null)) return false;
            _dragLastScreen = screenPos;
            return true;
        }
        catch { return false; }
    }

    public void DragTo(Vector2 screenPos)
    {
        if (_panel == null) return;
        try
        {
            Vector2 delta = screenPos - _dragLastScreen;
            _dragLastScreen = screenPos;
            float sf = _canvas != null && _canvas.scaleFactor > 0.0001f ? _canvas.scaleFactor : 1f;
            Vector2 p = _panel.anchoredPosition + delta / sf;
            Vector2 parentSize = new Vector2(1920f, 1080f);
            try { if (_canvasRt != null) parentSize = new Vector2(_canvasRt.rect.width, _canvasRt.rect.height); } catch { }
            float pw = _panel.sizeDelta.x;
            float ph = _panel.sizeDelta.y;
            float maxX = Mathf.Max(0f, parentSize.x - pw);
            float minY = -Mathf.Max(0f, parentSize.y - ph);
            p.x = Mathf.Clamp(p.x, 0f, maxX);
            p.y = Mathf.Clamp(p.y, minY, 0f);
            _panel.anchoredPosition = p;
        }
        catch { }
    }

    public bool IsOurs(GameObject go)
    {
        if (go == null || _canvasGo == null) return false;
        try
        {
            var root = _canvasGo.transform;
            var t = go.transform;
            for (int i = 0; i < 40 && t != null; i++)
            {
                if (t == root) return true;
                t = t.parent;
            }
        }
        catch { }
        return false;
    }

    public void Destroy()
    {
        try
        {
            if (_canvasGo != null) UnityEngine.Object.Destroy(_canvasGo);
        }
        catch { }
        _canvasGo = null;
        _canvas = null;
        _canvasRt = null;
        _panel = null;
        _header = null;
        _cancelRt = null;
        _collapseRt = null;
        _weaponPage = null;
        _magicPage = null;
        _tabWeaponRt = null;
        _tabMagicRt = null;
        _dropCfg = null;
        _panelBg = null;
        _tabWeaponImg = null;
        _tabMagicImg = null;
        _statusText = null;
        _dropCountText = null;
        _dropSpeedText = null;
        _collapseLabel = null;
        _titleText = null;
        for (int i = 0; i < _weaponImgs.Length; i++) _weaponImgs[i] = null;
        for (int i = 0; i < _magicImgs.Length; i++) _magicImgs[i] = null;
        _built = false;
        _lastStatus = null;
        _lastActive = CustomWeapon.None;
        _lastSpell = MagicSpell.None;
        _lastCount = -1;
        _lastSpeed = -1f;
    }
}

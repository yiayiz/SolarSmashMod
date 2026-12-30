using System;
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
    private static readonly Color TabIdle = new Color(0.10f, 0.14f, 0.24f, 0.96f);
    private static readonly Color SmallBtn = new Color(0.18f, 0.25f, 0.38f, 0.98f);
    private static readonly Color TextMain = new Color(0.92f, 0.96f, 1f, 1f);
    private static readonly Color TextDim = new Color(0.62f, 0.72f, 0.86f, 1f);

    private const float PanelWidth = 500f;
    private const float HeaderH = 48f;
    private const float TabsH = 40f;
    private const float ContentTop = 94f;
    private const float StatusH = 62f;
    private const float WeaponPageH = 286f;
    private const float MagicPageH = 234f;
    private const float BtnW = 239f;
    private const float BtnH = 54f;
    private const float BtnGap = 6f;
    private const float Col0 = 8f;
    private const float Col1 = 253f;

    private GameObject _canvasGo;
    private Canvas _canvas;
    private RectTransform _canvasRt;
    private RectTransform _panel;
    private RectTransform _header;
    private RectTransform _cancelRt;
    private RectTransform _collapseRt;
    private RectTransform _weaponPage;
    private RectTransform _magicPage;
    private RectTransform _dropCfg;
    private Image _panelBg;
    private Image _tabWeaponImg;
    private Image _tabMagicImg;
    private Il2CppTMPro.TextMeshProUGUI _statusText;
    private Il2CppTMPro.TextMeshProUGUI _dropCountText;
    private Il2CppTMPro.TextMeshProUGUI _dropSpeedText;
    private Il2CppTMPro.TextMeshProUGUI _collapseLabel;

    private readonly Image[] _weaponImgs = new Image[5];
    private readonly Image[] _magicImgs = new Image[8];

    private WeaponRuntime _rt;
    private Il2CppTMPro.TMP_FontAsset _font;
    private bool _collapsed;
    private bool _built;
    private bool _magicTab;
    private string _lastStatus;
    private int _lastCount = -1;
    private float _lastSpeed = -1f;
    private CustomWeapon _lastActive = CustomWeapon.None;
    private MagicSpell _lastSpell = MagicSpell.None;
    private Vector2 _dragLastScreen;

    private static readonly string[] WeaponLabels =
    {
        "Super Ice Ray",
        "Devour Whale",
        "Dual-Vector Foil",
        "Trisolaris Droplet",
        "Death Star",
    };

    private static readonly CustomWeapon[] WeaponOrder =
    {
        CustomWeapon.IceRay,
        CustomWeapon.Whale,
        CustomWeapon.Foil,
        CustomWeapon.Droplet,
        CustomWeapon.DeathStar,
    };

    private static readonly string[] MagicLabels =
    {
        "Fireball",
        "Lightning Bolt",
        "Chain Lightning",
        "Meteor Shower",
        "Inferno",
        "Frost Ring",
        "Death Ripple",
        "Armageddon",
    };

    private static readonly MagicSpell[] MagicOrder =
    {
        MagicSpell.Fireball,
        MagicSpell.Lightning,
        MagicSpell.ChainLightning,
        MagicSpell.MeteorShower,
        MagicSpell.Inferno,
        MagicSpell.FrostRing,
        MagicSpell.DeathRipple,
        MagicSpell.Armageddon,
    };

    public bool Exists => _canvasGo != null && _panel != null;

    public void Build(WeaponRuntime rt)
    {
        _rt = rt;
        try
        {
            EnsureEventSystem();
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

            var title = CreateText(_header, "Title", "MOD MENU", 25f, new Color(0.62f, 0.92f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            SetOffsets(title.rectTransform, 16f, 0f, 190f, 0f);

            _cancelRt = CreateRect("Cancel", _header, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -6f), new Vector2(78f, 36f));
            CreateButton(_cancelRt, SmallBtn, "OFF", 20f, () => ModMain.Instance?.CancelModWeapons(), true);
            _collapseRt = CreateRect("Collapse", _header, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-92f, -6f), new Vector2(78f, 36f));
            var cbtn = CreateButton(_collapseRt, SmallBtn, "HIDE", 20f, ToggleCollapsed, true);
            _collapseLabel = cbtn != null ? cbtn.GetComponentInChildren<Il2CppTMPro.TextMeshProUGUI>() : null;

            var tabW = new Vector2(239f, TabsH);
            var tabWeaponRt = CreateRect("TabWeapons", _panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0, -HeaderH - 4f), tabW);
            var tb = CreateButton(tabWeaponRt, TabIdle, "WEAPONS", 20f, () => SetTab(false), true);
            _tabWeaponImg = tb != null ? tb.GetComponent<Image>() : null;
            var tabMagicRt = CreateRect("TabMagic", _panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col1, -HeaderH - 4f), tabW);
            var mb = CreateButton(tabMagicRt, TabIdle, "MAGIC", 20f, () => SetTab(true), true);
            _tabMagicImg = mb != null ? mb.GetComponent<Image>() : null;

            _weaponPage = CreateRect("WeaponPage", _panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 0f));
            SetOffsets(_weaponPage, 0f, 0f, 0f, ContentTop);
            _magicPage = CreateRect("MagicPage", _panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 0f));
            SetOffsets(_magicPage, 0f, 0f, 0f, ContentTop);

            for (int i = 0; i < WeaponOrder.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                var w = WeaponOrder[i];
                var rtBtn = CreateRect("Weapon_" + w, _weaponPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(col == 0 ? Col0 : Col1, -row * (BtnH + BtnGap)), new Vector2(BtnW, BtnH));
                var idx = i;
                var btn = CreateButton(rtBtn, BtnNormal, WeaponLabels[i], 21f, () => ModMain.Instance?.SelectWeapon(WeaponOrder[idx]));
                _weaponImgs[i] = btn != null ? btn.GetComponent<Image>() : null;
            }

            float cfgTop = 3 * BtnH + 2 * BtnGap + 8f;
            _dropCfg = CreateRect("DropletCfg", _weaponPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Col0, -cfgTop), new Vector2(484f, 104f));
            var cfgBg = _dropCfg.gameObject.AddComponent<Image>();
            cfgBg.color = new Color(0.07f, 0.10f, 0.18f, 0.94f);
            cfgBg.raycastTarget = true;

            CreateText(_dropCfg, "CountLabel", "HITS", 22f, TextMain, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -4f), new Vector2(80f, 44f));
            _dropCountText = CreateText(_dropCfg, "CountValue", "20", 26f, new Color(0.65f, 0.95f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.Midline, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -4f), new Vector2(64f, 44f));
            var cMinus = CreateRect("CountMinus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170f, -4f), new Vector2(64f, 44f));
            CreateButton(cMinus, SmallBtn, "-", 28f, () => AdjustDropletCount(-1), true);
            var cPlus = CreateRect("CountPlus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -4f), new Vector2(64f, 44f));
            CreateButton(cPlus, SmallBtn, "+", 28f, () => AdjustDropletCount(1), true);
            CreateText(_dropCfg, "CountHint", "1 - 100", 19f, TextDim, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(322f, -4f), new Vector2(140f, 44f));

            CreateText(_dropCfg, "SpeedLabel", "SPEED", 22f, TextMain, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -54f), new Vector2(84f, 44f));
            _dropSpeedText = CreateText(_dropCfg, "SpeedValue", "x1.0", 26f, new Color(0.65f, 0.95f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.Midline, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -54f), new Vector2(70f, 44f));
            var sMinus = CreateRect("SpeedMinus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(170f, -54f), new Vector2(64f, 44f));
            CreateButton(sMinus, SmallBtn, "-", 28f, () => AdjustDropletSpeed(-1), true);
            var sPlus = CreateRect("SpeedPlus", _dropCfg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -54f), new Vector2(64f, 44f));
            CreateButton(sPlus, SmallBtn, "+", 28f, () => AdjustDropletSpeed(1), true);
            CreateText(_dropCfg, "SpeedHint", "0.25 - 3.0x", 19f, TextDim, Il2CppTMPro.TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(322f, -54f), new Vector2(150f, 44f));

            for (int i = 0; i < MagicOrder.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                var s = MagicOrder[i];
                var rtBtn = CreateRect("Spell_" + s, _magicPage, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(col == 0 ? Col0 : Col1, -row * (BtnH + BtnGap)), new Vector2(BtnW, BtnH));
                var idx = i;
                var btn = CreateButton(rtBtn, BtnNormal, MagicLabels[i], 21f, () => ModMain.Instance?.SelectSpell(MagicOrder[idx]));
                _magicImgs[i] = btn != null ? btn.GetComponent<Image>() : null;
            }

            _statusText = CreateText(_panel, "Status", "", 21f, new Color(0.85f, 0.92f, 1f, 1f), Il2CppTMPro.TextAlignmentOptions.TopLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(14f, 8f), new Vector2(-28f, 54f));

            _built = true;
            SetTab(false);
            Refresh();
        }
        catch (Exception e)
        {
            ModMain.Instance?.LoggerInstance.Error("Build UI error: " + e);
            _built = false;
        }
    }

    private void EnsureEventSystem()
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

    private void SetTab(bool magic)
    {
        try
        {
            _magicTab = magic;
            if (_weaponPage != null) _weaponPage.gameObject.SetActive(!magic);
            if (_magicPage != null) _magicPage.gameObject.SetActive(magic);
            if (_tabWeaponImg != null) _tabWeaponImg.color = magic ? TabIdle : BtnSelected;
            if (_tabMagicImg != null) _tabMagicImg.color = magic ? BtnSelected : TabIdle;
            if (_panel != null && !_collapsed)
                _panel.sizeDelta = new Vector2(PanelWidth, HeaderH + ContentTop + (magic ? MagicPageH : WeaponPageH) + 8f + StatusH);
            Refresh();
        }
        catch { }
    }

    private Il2CppTMPro.TMP_FontAsset ResolveFont()
    {
        if (_font != null) return _font;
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

    private void ToggleCollapsed()
    {
        try
        {
            _collapsed = !_collapsed;
            if (_weaponPage != null) _weaponPage.gameObject.SetActive(!_collapsed && !_magicTab);
            if (_magicPage != null) _magicPage.gameObject.SetActive(!_collapsed && _magicTab);
            if (_panel != null)
                _panel.sizeDelta = new Vector2(PanelWidth, _collapsed ? HeaderH : HeaderH + ContentTop + (_magicTab ? MagicPageH : WeaponPageH) + 8f + StatusH);
            if (_collapseLabel != null) _collapseLabel.text = _collapsed ? "SHOW" : "HIDE";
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
            for (int i = 0; i < MagicOrder.Length; i++)
            {
                bool sel = _rt.ActiveSpell == MagicOrder[i];
                if (_magicImgs[i] != null)
                {
                    try { _magicImgs[i].color = sel ? BtnSelected : BtnNormal; } catch { }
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
        _dropCfg = null;
        _panelBg = null;
        _tabWeaponImg = null;
        _tabMagicImg = null;
        _statusText = null;
        _dropCountText = null;
        _dropSpeedText = null;
        _collapseLabel = null;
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

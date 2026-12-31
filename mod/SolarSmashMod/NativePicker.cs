using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Il2CppInterop.Runtime;

namespace SolarSmashMod;

internal static class NativePicker
{
    private const int ModeNone = 0;
    private const int ModeWeapons = 1;
    private const int ModeSpells = 2;

    private const float TileSize = 92f;
    private const float TileGap = 8f;
    private const float Pad = 8f;
    private const float BarY = 300f;
    private const float RowGap = 9f;
    private const int WeaponCols = 7;
    private const int SpellCols = 8;

    private sealed class Tile
    {
        public RectTransform Rt;
        public Image Frame;
        public Image Icon;
        public Il2CppTMPro.TextMeshProUGUI Label;
        public CustomWeapon Weapon;
        public MagicSpell Spell;
        public bool IsSpell;
        public bool Selected;
    }

    private static int _mode = ModeNone;
    private static GameObject _canvasGo;
    private static Canvas _canvas;
    private static RectTransform _root;
    private static float _barY = BarY;
    private static readonly List<Tile> _tiles = new List<Tile>();
    private static readonly List<Sprite> _frameCache = new List<Sprite>();

    public static bool IsVisible => _mode != ModeNone && _canvasGo != null && _canvasGo.activeSelf;
    public static int Mode => _mode;

    public static void Toggle(int mode)
    {
        if (_mode == mode) Hide();
        else Show(mode);
    }

    public static void Hide()
    {
        _mode = ModeNone;
        try { if (_canvasGo != null) _canvasGo.SetActive(false); } catch { }
    }

    public static void Show(int mode)
    {
        try
        {
            if (!EnsureCanvas()) return;
            _mode = mode;
            Rebuild();
            _canvasGo.SetActive(true);
            Refresh();
            try { ModMain.Instance?.LoggerInstance.Msg($"[Picker] show mode={mode}"); } catch { }
        }
        catch (Exception e)
        {
            _mode = ModeNone;
            try { ModMain.Instance?.LoggerInstance.Error("[Picker] show error: " + e.Message); } catch { }
        }
    }

    public static void Refresh()
    {
        if (_mode == ModeNone) return;
        try
        {
            var rt = ModMain.Runtime;
            if (rt == null) return;
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                if (t == null || t.Rt == null) continue;
                bool sel = t.IsSpell ? rt.ActiveSpell == t.Spell : rt.Active == t.Weapon;
                if (sel == t.Selected && t.Frame != null) continue;
                t.Selected = sel;
                if (t.Frame != null) t.Frame.sprite = GetFrame(sel);
                if (t.Label != null) t.Label.color = sel ? new Color(1f, 0.95f, 0.62f, 1f) : new Color(0.9f, 0.95f, 1f, 1f);
            }
        }
        catch { }
    }

    public static void Destroy()
    {
        _mode = ModeNone;
        _tiles.Clear();
        _root = null;
        try { if (_canvasGo != null) UnityEngine.Object.Destroy(_canvasGo); } catch { }
        _canvasGo = null;
    }

    private static bool EnsureCanvas()
    {
        if (_canvasGo != null) return true;
        try { ModUi.EnsureEventSystem(); } catch { }
        _canvasGo = new GameObject("SolarSmashMod_PickerCanvas");
        var canvas = _canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        _canvas = canvas;
        var scaler = _canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        _canvasGo.AddComponent<GraphicRaycaster>();
        return true;
    }

    private static Sprite GetFrame(bool selected)
    {
        return IconGen.Frame(selected);
    }

    private static void Rebuild()
    {
        _tiles.Clear();
        if (_root != null)
        {
            try { UnityEngine.Object.Destroy(_root.gameObject); } catch { }
            _root = null;
        }
        bool spells = _mode == ModeSpells;
        int count = spells ? ModUi.MagicOrder.Length : ModUi.WeaponOrder.Length;
        int cols = spells ? SpellCols : WeaponCols;
        int rows = Mathf.Max(1, (count + cols - 1) / cols);
        float gridW = cols * TileSize + (cols - 1) * TileGap;
        float gridH = rows * TileSize + (rows - 1) * TileGap;

        var rootGo = new GameObject("PickerRoot");
        _root = rootGo.AddComponent<RectTransform>();
        _root.SetParent(_canvasGo.transform, false);
        _root.anchorMin = new Vector2(0.5f, 0f);
        _root.anchorMax = new Vector2(0.5f, 0f);
        _root.pivot = new Vector2(0.5f, 0f);
        _barY = BarY;
        float sf = _canvas != null && _canvas.scaleFactor > 0.0001f ? _canvas.scaleFactor : 1f;
        if (NativeBar.TryGetRowTopScreenY(out float rowTopScreen))
        {
            float logical = rowTopScreen / sf;
            if (logical > 40f && logical < 1200f) _barY = logical + RowGap;
        }
        _root.anchoredPosition = new Vector2(0f, _barY);
        _root.sizeDelta = new Vector2(gridW + Pad * 2f, gridH + Pad * 2f);

        var bg = rootGo.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.06f, 0.12f, 0.90f);
        bg.raycastTarget = true;

        for (int i = 0; i < count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            var tile = new Tile();
            tile.IsSpell = spells;
            tile.Weapon = spells ? CustomWeapon.None : ModUi.WeaponOrder[i];
            tile.Spell = spells ? ModUi.MagicOrder[i] : MagicSpell.None;

            var rtGo = new GameObject("Tile_" + (spells ? tile.Spell.ToString() : tile.Weapon.ToString()));
            var rt = rtGo.AddComponent<RectTransform>();
            rt.SetParent(_root, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(Pad + col * (TileSize + TileGap), -(Pad + row * (TileSize + TileGap)));
            rt.sizeDelta = new Vector2(TileSize, TileSize);
            tile.Rt = rt;

            var frame = rtGo.AddComponent<Image>();
            frame.sprite = GetFrame(false);
            frame.type = Image.Type.Simple;
            frame.color = Color.white;
            frame.raycastTarget = true;
            tile.Frame = frame;

            var btn = rtGo.AddComponent<Button>();
            btn.targetGraphic = frame;
            try { btn.transition = Selectable.Transition.None; } catch { }
            var w = tile.Weapon;
            var s = tile.Spell;
            var isSpell = tile.IsSpell;
            try
            {
                var action = DelegateSupport.ConvertDelegate<UnityEngine.Events.UnityAction>(() => OnTileClicked(isSpell, w, s));
                btn.onClick.AddListener(action);
            }
            catch { }

            var iconGo = new GameObject("Icon");
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.SetParent(rt, false);
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -2f);
            iconRt.sizeDelta = new Vector2(62f, 62f);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = isSpell ? IconGen.ForSpell(s) : IconGen.ForWeapon(w);
            icon.color = Color.white;
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            tile.Icon = icon;

            var labelGo = new GameObject("Label");
            var labelRt = labelGo.AddComponent<RectTransform>();
            labelRt.SetParent(rt, false);
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 0f);
            labelRt.pivot = new Vector2(0.5f, 0f);
            labelRt.anchoredPosition = new Vector2(0f, 1f);
            labelRt.sizeDelta = new Vector2(-2f, 26f);
            var label = labelGo.AddComponent<Il2CppTMPro.TextMeshProUGUI>();
            try
            {
                if (ModUi.CjkFont != null)
                {
                    label.font = ModUi.CjkFont;
                    try { label.fontSharedMaterial = ModUi.CjkFont.material; } catch { }
                }
            }
            catch { }
            label.text = isSpell ? ModUi.SpellLabel(s) : ModUi.WeaponLabel(w);
            int tlen = label.text != null ? label.text.Length : 0;
            label.fontSize = tlen > 4 ? 14f : (tlen == 4 ? 17f : 19f);
            label.enableAutoSizing = false;
            label.color = new Color(0.9f, 0.95f, 1f, 1f);
            label.alignment = Il2CppTMPro.TextAlignmentOptions.Midline;
            label.raycastTarget = false;
            try { label.overflowMode = Il2CppTMPro.TextOverflowModes.Overflow; } catch { }
            try { label.enableWordWrapping = false; } catch { }
            try { label.margin = new Vector4(1f, 1f, 1f, 1f); } catch { }
            tile.Label = label;
            _tiles.Add(tile);
        }
    }

    private static void OnTileClicked(bool isSpell, CustomWeapon w, MagicSpell s)
    {
        try
        {
            if (isSpell)
            {
                ModMain.Instance?.SelectSpell(s, true);
                try { ModMain.Instance?.LoggerInstance.Msg("[Picker] spell=" + s); } catch { }
            }
            else
            {
                ModMain.Instance?.SelectWeapon(w, true);
                try { ModMain.Instance?.LoggerInstance.Msg("[Picker] weapon=" + w); } catch { }
            }
            Refresh();
        }
        catch { }
    }
}

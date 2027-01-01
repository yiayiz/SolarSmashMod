using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Il2Cpp;
using Il2CppParadyme.Tween;

namespace SolarSmashMod;

internal static class NativeBar
{
    internal const string IdExpandWeapons = "ModW_Expand";
    internal const string IdExpandSpells = "ModS_Expand";

    private sealed class Injected
    {
        public GameObject Go;
        public GameObject NativeSample;
        public UIToggleSetWeapon Btn;
        public WeaponSpawner Spawner;
        public string Label;
        public Sprite Sprite;
        public Vector3 BaseScale;
    }

    private static bool _injected;
    private static bool _failed;
    private static float _timer;
    private static readonly List<Injected> _items = new List<Injected>();
    private static readonly List<object> _keep = new List<object>();
    private static Transform _container;
    private static RectTransform _weaponGroupRt;
    private static Vector2 _weaponGroupBase;
    private const float WeaponGroupShiftY = -260f;

    public static bool IsInjected => _injected;

    public static bool IsExpandSelected()
    {
        try
        {
            var sp = Il2CppParadyme.PlanetSmash.Controllers.WeaponController.selectedWeaponSpawner;
            if (sp == null) return false;
            string n = sp.WeaponName ?? "";
            return n == IdExpandWeapons || n == IdExpandSpells;
        }
        catch { return false; }
    }

    public static void Reset()
    {
        RemoveInjectedChildren();
        RestoreWeaponGroup();
        _injected = false;
        _failed = false;
        _timer = 0f;
        _items.Clear();
        _keep.Clear();
        _container = null;
        NativePicker.Hide();
    }

    private static void RemoveInjectedChildren()
    {
        try
        {
            if (_container == null) return;
            for (int k = _container.childCount - 1; k >= 0; k--)
            {
                var ch = _container.GetChild(k);
                if (ch == null) continue;
                string n = ch.name;
                if (n == IdExpandWeapons || n == IdExpandSpells) UnityEngine.Object.Destroy(ch.gameObject);
            }
        }
        catch { }
    }

    private static void RestoreWeaponGroup()
    {
        try
        {
            if (_weaponGroupRt != null) _weaponGroupRt.anchoredPosition = _weaponGroupBase;
        }
        catch { }
        _weaponGroupRt = null;
    }

    private static void ApplyWeaponGroupShift()
    {
        try
        {
            var menu = UIWeaponMenu.instance;
            if (menu == null || menu.weaponGroup == null) return;
            if (_weaponGroupRt == null)
            {
                _weaponGroupRt = menu.weaponGroup.gameObject.transform as RectTransform;
                if (_weaponGroupRt == null) return;
                _weaponGroupBase = _weaponGroupRt.anchoredPosition;
            }
            var want = new Vector2(_weaponGroupBase.x, _weaponGroupBase.y + WeaponGroupShiftY);
            if ((_weaponGroupRt.anchoredPosition - want).sqrMagnitude > 0.25f)
                _weaponGroupRt.anchoredPosition = want;
        }
        catch { }
    }

    public static bool TryGetRowTopScreenY(out float screenY)
    {
        screenY = 0f;
        try
        {
            Camera cam = null;
            try
            {
                var menu = UIWeaponMenu.instance;
                Canvas canvas = null;
                if (menu != null)
                {
                    if (menu.weaponGroup != null) canvas = menu.weaponGroup.GetComponentInParent<Canvas>();
                    if (canvas == null) canvas = menu.GetComponentInParent<Canvas>();
                }
                if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
            }
            catch { }
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (it == null || it.Go == null || !it.Go.activeInHierarchy) continue;
                float top = 0f;
                try { MaxVisibleTop(it.Go.transform, cam, ref top); } catch { }
                if (top <= 0f)
                {
                    try
                    {
                        var rt = it.Go.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            Vector3 world = rt.TransformPoint(new Vector3(rt.rect.xMin, rt.rect.yMax, 0f));
                            top = RectTransformUtility.WorldToScreenPoint(cam, world).y;
                        }
                    }
                    catch { }
                }
                if (top <= 0f) continue;
                screenY = top;
                return true;
            }
        }
        catch { }
        return false;
    }

    private static void MaxVisibleTop(Transform t, Camera cam, ref float top)
    {
        if (t == null) return;
        try { if (!t.gameObject.activeSelf) return; } catch { return; }
        try
        {
            var gr = t.GetComponent<Graphic>();
            if (gr != null && gr.color.a >= 0.05f)
            {
                var rt = t.GetComponent<RectTransform>();
                if (rt != null)
                {
                    Vector3 w1 = rt.TransformPoint(new Vector3(rt.rect.xMin, rt.rect.yMax, 0f));
                    Vector3 w2 = rt.TransformPoint(new Vector3(rt.rect.xMax, rt.rect.yMax, 0f));
                    float y = Mathf.Max(RectTransformUtility.WorldToScreenPoint(cam, w1).y, RectTransformUtility.WorldToScreenPoint(cam, w2).y);
                    if (y > top) top = y;
                }
            }
        }
        catch { }
        int n = 0;
        try { n = t.childCount; } catch { return; }
        for (int i = 0; i < n; i++)
        {
            Transform ch = null;
            try { ch = t.GetChild(i); } catch { }
            if (ch != null) MaxVisibleTop(ch, cam, ref top);
        }
    }

    private static void RequestReinject()
    {
        RemoveInjectedChildren();
        RestoreWeaponGroup();
        _injected = false;
        _timer = 0f;
        _items.Clear();
        _keep.Clear();
        _container = null;
        NativePicker.Hide();
    }

    public static void LateTick()
    {
        if (_failed || !_injected) return;
        try { Maintain(); } catch { }
    }

    public static void Tick(float dt)
    {
        if (_failed) return;
        try
        {
            if (_injected) { Maintain(); return; }
            _timer += dt;
            if (_timer < 0.4f) return;
            _timer = 0f;
            var menu = UIWeaponMenu.instance;
            if (menu == null || menu.weaponCategories == null) return;
            Transform container = null;
            bool matched = false;
            for (int i = 0; i < menu.weaponCategories.Count; i++)
            {
                var c = menu.weaponCategories[i];
                if (c.container != null && c.container.childCount > 0)
                {
                    if (c.weaponCategory == WeaponSpawner.WeaponCategory.Spaceships) { container = c.container; matched = true; break; }
                    if (container == null) container = c.container;
                }
            }
            if (container == null) return;
            if (!matched && container.Find("WildcardSpawner") == null && container.Find("Wildcard") == null && container.name.IndexOf("Spaceships", StringComparison.OrdinalIgnoreCase) < 0) return;
            Inject(container);
        }
        catch (Exception e)
        {
            _failed = true;
            try { ModMain.Instance?.LoggerInstance.Error("[Native] inject failed: " + e); } catch { }
        }
    }

    private static void Inject(Transform container)
    {
        var log = ModMain.Instance?.LoggerInstance;
        WeaponSpawner templateSpawner = null;
        UIToggleSetWeapon template = null;
        for (int i = 0; i < container.childCount; i++)
        {
            var ch = container.GetChild(i);
            if (ch == null) continue;
            var usw = ch.GetComponent<UIToggleSetWeapon>();
            if (usw == null || usw.spawner == null) continue;
            var vs = usw.spawner.variants;
            if (vs != null && vs.Count > 0) continue;
            try { if (usw.spawner.isPermanentSceneWeapon) continue; } catch { }
            template = usw;
            templateSpawner = usw.spawner;
            break;
        }
        if (template == null || templateSpawner == null) return;
        _container = container;
        int created = 0;
        created += SpawnButton(container, template, templateSpawner, IdExpandWeapons, ModUi.ExpandWeaponLabel(), IconGen.ForExpand(false));
        created += SpawnButton(container, template, templateSpawner, IdExpandSpells, ModUi.ExpandSpellLabel(), IconGen.ForExpand(true));
        _injected = true;
        ApplyWeaponGroupShift();
        log?.Msg($"[Native] injected {created} mod category buttons into {container.name}");

    }

    private static int SpawnButton(Transform container, UIToggleSetWeapon template, WeaponSpawner templateSpawner, string id, string label, Sprite sprite)
    {
        try
        {
            var sp = UnityEngine.Object.Instantiate(templateSpawner);
            sp.name = id;
            sp.WeaponName = id;
            sp.WeaponUIText = label;
            sp.icon = sprite;
            sp.category = WeaponSpawner.WeaponCategory.Spaceships;
            sp.status = WeaponSpawner.WeaponStatus.Primary;
            sp.order = 900;
            sp.overrideOrdering = true;
            sp.unlockType = UnlockType.None;
            sp.levelRequired = 0;
            sp.allowLevelPurchase = false;
            sp.achievement = null;
            sp.purchasable = null;
            sp.purchasableAlternate = null;
            try { sp.variants = new Il2CppSystem.Collections.Generic.List<WeaponSpawner>(); } catch { }
            _keep.Add(sp);

            var go = UnityEngine.Object.Instantiate(template.gameObject, container, false);
            go.name = id;
            var usw = go.GetComponent<UIToggleSetWeapon>();
            if (usw == null) { UnityEngine.Object.Destroy(go); return 0; }
            usw.spawner = sp;
            try { usw.childVariants = new Il2CppSystem.Collections.Generic.List<UIToggleSetWeaponVariant>(); } catch { }
            usw.selectedVariant = null;
            usw.sceneWeapon = null;
            try { if (usw.levelObj != null) usw.levelObj.SetActive(false); } catch { }
            try { if (usw.achievementObj != null) usw.achievementObj.SetActive(false); } catch { }
            try { if (usw.rewardedObj != null) usw.rewardedObj.SetActive(false); } catch { }
            try { if (usw.purchasableObj != null) usw.purchasableObj.SetActive(false); } catch { }
            try { if (usw.purchasableObjAlternative != null) usw.purchasableObjAlternative.SetActive(false); } catch { }
            try { if (usw.pips != null) foreach (var p in usw.pips) if (p != null) p.gameObject.SetActive(false); } catch { }
            for (int i = 0; i < go.transform.childCount; i++)
            {
                var ch = go.transform.GetChild(i);
                if (ch == null) continue;
                string n = ch.name;
                if (n == "Level" || n == "Achievement" || n == "Rewarded" || n == "IAPButton" || n == "RewardedUses" || n == "SettingsBadge" || n == "Pips" || n == "Arrow")
                    ch.gameObject.SetActive(false);
            }
            try { if (usw.weaponIconObj != null) { usw.weaponIconObj.sprite = sprite; usw.weaponIconObj.color = Color.white; } } catch { }
            try
            {
                var wt = go.transform.Find("Weapon");
                if (wt != null)
                {
                    var img = wt.GetComponent<Image>();
                    if (img != null) { img.sprite = sprite; img.color = Color.white; }
                }
            }
            catch { }
            try { if (usw.weaponName != null) StyleName(usw.weaponName, label); } catch { }
            try
            {
                var tg = go.GetComponent<Toggle>();
                if (tg != null) { tg.isOn = false; tg.interactable = true; }
            }
            catch { }
            go.SetActive(template.gameObject.activeSelf);
            var baseScale = go.transform.localScale;
            if (baseScale.sqrMagnitude < 0.01f) baseScale = Vector3.one;
            _items.Add(new Injected { Go = go, NativeSample = template.gameObject, Btn = usw, Spawner = sp, Label = label, Sprite = sprite, BaseScale = baseScale });
            return 1;
        }
        catch (Exception e)
        {
            try { ModMain.Instance?.LoggerInstance.Error($"[Native] spawn {id} failed: {e.Message}"); } catch { }
            return 0;
        }
    }

    private static void Maintain()
    {
        try
        {
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (it == null || it.Go == null || it.NativeSample == null)
                {
                    RequestReinject();
                    return;
                }
            }
            if (_container == null) { RequestReinject(); return; }
            ApplyWeaponGroupShift();
            bool categoryVisible = false;
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (it == null || it.Go == null) continue;
                bool show = it.NativeSample != null && it.NativeSample.activeInHierarchy;
                if (show) categoryVisible = true;
                if (it.Go.activeSelf != show) it.Go.SetActive(show);
                if (show && (it.Go.transform.localScale - it.BaseScale).sqrMagnitude > 1e-4f)
                    it.Go.transform.localScale = it.BaseScale;
                try
                {
                    if (it.Btn != null && it.Btn.weaponName != null)
                    {
                        var nm = it.Btn.weaponName;
                        if (nm.text != it.Label || (ModUi.CjkFont != null && nm.font != ModUi.CjkFont))
                            StyleName(nm, it.Label);
                    }
                    if (it.Btn != null && it.Btn.weaponIconObj != null && it.Btn.weaponIconObj.sprite != it.Sprite)
                        it.Btn.weaponIconObj.sprite = it.Sprite;
                }
                catch { }
            }
            if (!categoryVisible && NativePicker.IsVisible) NativePicker.Hide();
        }
        catch { }
    }

    private static void StyleName(Il2CppTMPro.TextMeshProUGUI nm, string label)
    {
        try
        {
            if (nm == null) return;
            if (ModUi.CjkFont != null)
            {
                try { if (nm.font != ModUi.CjkFont) nm.font = ModUi.CjkFont; } catch { }
                try { nm.fontSharedMaterial = ModUi.CjkFont.material; } catch { }
            }
            int len = label != null ? label.Length : 0;
            try { nm.fontSize = len >= 5 ? 26f : (len == 4 ? 30f : 32f); } catch { }
            try { nm.enableAutoSizing = false; } catch { }
            try { nm.color = new Color(1f, 0.96f, 0.88f, 1f); } catch { }
            try { nm.overflowMode = Il2CppTMPro.TextOverflowModes.Overflow; } catch { }
            try { nm.enableWordWrapping = false; } catch { }
            nm.text = label;
            try { nm.ForceMeshUpdate(); } catch { }
        }
        catch { }
    }

    public static bool HandleSpawner(WeaponSpawner sp, bool selected)
    {
        try
        {
            if (sp == null) return false;
            string n = sp.WeaponName ?? "";
            if (n == IdExpandWeapons)
            {
                if (selected) NativePicker.Toggle(1);
                else if (NativePicker.Mode == 1) { NativePicker.Hide(); ModMain.Instance?.CancelModWeapons(true); }
                return true;
            }
            if (n == IdExpandSpells)
            {
                if (selected) NativePicker.Toggle(2);
                else if (NativePicker.Mode == 2) { NativePicker.Hide(); ModMain.Instance?.CancelModWeapons(true); }
                return true;
            }
            if (!n.StartsWith("ModW_") && !n.StartsWith("ModS_")) return false;
            if (!selected) return true;
            if (n.StartsWith("ModW_"))
            {
                if (Enum.TryParse<CustomWeapon>(n.Substring(5), out var w))
                    ModMain.Instance?.SelectWeapon(w, true);
            }
            else
            {
                if (Enum.TryParse<MagicSpell>(n.Substring(5), out var s))
                    ModMain.Instance?.SelectSpell(s, true);
            }
            return true;
        }
        catch { return false; }
    }
}

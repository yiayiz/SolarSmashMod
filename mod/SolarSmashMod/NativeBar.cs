using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Il2Cpp;
using Il2CppParadyme.Tween;

namespace SolarSmashMod;

internal static class NativeBar
{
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

    private sealed class ContainerInfo
    {
        public Transform Container;
        public GameObject NativeSample;
        public GridLayoutGroup Grid;
        public int LastConstraint = -1;
        public int LastCount = -1;
        public float TargetY;
        public float TargetH;
        public int ItemCount;
    }

    private static bool _injected;
    private static bool _failed;
    private static float _timer;
    private static readonly List<Injected> _items = new List<Injected>();
    private static readonly List<ContainerInfo> _containers = new List<ContainerInfo>();
    private static readonly List<object> _keep = new List<object>();
    private static readonly Dictionary<string, WeaponSpawner> _byId = new Dictionary<string, WeaponSpawner>();
    private static Transform _variantTransform;

    public static bool IsInjected => _injected;

    public static void Reset()
    {
        RemoveInjectedChildren();
        _injected = false;
        _failed = false;
        _timer = 0f;
        _items.Clear();
        _containers.Clear();
        _keep.Clear();
        _byId.Clear();
    }

    private static void RemoveInjectedChildren()
    {
        try
        {
            for (int i = 0; i < _containers.Count; i++)
            {
                var c = _containers[i];
                if (c == null || c.Container == null) continue;
                for (int k = c.Container.childCount - 1; k >= 0; k--)
                {
                    var ch = c.Container.GetChild(k);
                    if (ch == null) continue;
                    string n = ch.name;
                    if (n.StartsWith("ModW_") || n.StartsWith("ModS_")) UnityEngine.Object.Destroy(ch.gameObject);
                }
            }
        }
        catch { }
    }

    private static void RequestReinject()
    {
        RemoveInjectedChildren();
        _injected = false;
        _timer = 0f;
        _items.Clear();
        _containers.Clear();
        _byId.Clear();
        _variantTransform = null;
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
            bool any = false;
            for (int i = 0; i < menu.weaponCategories.Count; i++)
            {
                var c = menu.weaponCategories[i];
                if (c.container != null && c.container.childCount > 0) { any = true; break; }
            }
            if (!any) return;
            Inject(menu);
        }
        catch (Exception e)
        {
            _failed = true;
            try { ModMain.Instance?.LoggerInstance.Error("[Native] inject failed: " + e); } catch { }
        }
    }

    private static readonly Dictionary<WeaponSpawner.WeaponCategory, CustomWeapon[]> WeaponsByCategory = new Dictionary<WeaponSpawner.WeaponCategory, CustomWeapon[]>
    {
        { WeaponSpawner.WeaponCategory.Phenomena, new[] { CustomWeapon.Foil, CustomWeapon.Spike } },
        { WeaponSpawner.WeaponCategory.Projectiles, new[] { CustomWeapon.Droplet } },
        { WeaponSpawner.WeaponCategory.Energy, new[] { CustomWeapon.IceRay, CustomWeapon.Slice4D } },
        { WeaponSpawner.WeaponCategory.Ships, new[] { CustomWeapon.DeathStar } },
        { WeaponSpawner.WeaponCategory.Monsters, new[] { CustomWeapon.Whale } },
        { WeaponSpawner.WeaponCategory.Defensive, new CustomWeapon[0] },
        { WeaponSpawner.WeaponCategory.Spaceships, new CustomWeapon[0] },
    };

    private static readonly Dictionary<WeaponSpawner.WeaponCategory, MagicSpell[]> SpellsByCategory = new Dictionary<WeaponSpawner.WeaponCategory, MagicSpell[]>
    {
        { WeaponSpawner.WeaponCategory.Phenomena, new[] { MagicSpell.MeteorShower, MagicSpell.Fireball, MagicSpell.Inferno, MagicSpell.Armageddon, MagicSpell.Starburst, MagicSpell.Sunray } },
        { WeaponSpawner.WeaponCategory.Projectiles, new[] { MagicSpell.MagicArrow, MagicSpell.IceBolt, MagicSpell.Pyroblast, MagicSpell.RockBlast } },
        { WeaponSpawner.WeaponCategory.Energy, new[] { MagicSpell.Lightning, MagicSpell.ChainLightning, MagicSpell.Thunderstorm, MagicSpell.ArcaneExplosion, MagicSpell.MassDistortion } },
        { WeaponSpawner.WeaponCategory.Ships, new[] { MagicSpell.Smite, MagicSpell.HolyNova, MagicSpell.Consecration, MagicSpell.LavaBurst } },
        { WeaponSpawner.WeaponCategory.Monsters, new[] { MagicSpell.DragonBreath, MagicSpell.PoisonCloud, MagicSpell.AcidBurst, MagicSpell.DarkFire } },
        { WeaponSpawner.WeaponCategory.Defensive, new[] { MagicSpell.FrostRing, MagicSpell.FrostNova, MagicSpell.Blizzard, MagicSpell.Implosion } },
        { WeaponSpawner.WeaponCategory.Spaceships, new[] { MagicSpell.ChaosBolt, MagicSpell.ShadowBolt, MagicSpell.Hellfire, MagicSpell.DeathBlossom, MagicSpell.DeathRipple } },
    };

    private static void Inject(UIWeaponMenu menu)
    {
        var log = ModMain.Instance?.LoggerInstance;
        try { _variantTransform = menu.variantTransform; } catch { }
        int created = 0;
        for (int ci = 0; ci < menu.weaponCategories.Count; ci++)
        {
            var cat = menu.weaponCategories[ci];
            var container = cat.container;
            if (container == null) continue;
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
            if (template == null || templateSpawner == null)
            {
                log?.Msg($"[Native] no template for category {cat.weaponCategory}");
                continue;
            }
            var info = new ContainerInfo { Container = container, NativeSample = template.gameObject, Grid = container.GetComponent<GridLayoutGroup>() };
            if (info.Grid != null)
            {
                info.Grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                info.Grid.constraintCount = 7;
                info.Grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                info.Grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                info.Grid.childAlignment = TextAnchor.MiddleCenter;
                info.LastConstraint = (int)info.Grid.constraint;
                info.LastCount = info.Grid.constraintCount;
            }
            _containers.Add(info);
            // hide native spacer clones in modified containers
            for (int i = 0; i < container.childCount; i++)
            {
                var ch = container.GetChild(i);
                if (ch == null) continue;
                if (ch.name.StartsWith("Spacer")) ch.gameObject.SetActive(false);
            }

            int before = created;
            if (WeaponsByCategory.TryGetValue(cat.weaponCategory, out var weapons))
            {
                foreach (var w in weapons)
                    created += SpawnButton(container, template, templateSpawner, cat.weaponCategory, "ModW_" + w, ModUi.WeaponLabel(w), IconGen.ForWeapon(w));
            }
            if (SpellsByCategory.TryGetValue(cat.weaponCategory, out var spells))
            {
                foreach (var s in spells)
                    created += SpawnButton(container, template, templateSpawner, cat.weaponCategory, "ModS_" + s, ModUi.SpellLabel(s), IconGen.ForSpell(s));
            }
            int total = 0;
            for (int i = 0; i < container.childCount; i++)
            {
                var ch = container.GetChild(i);
                if (ch == null || ch.name.StartsWith("Spacer")) continue;
                if (ch.GetComponent<UIToggleSetWeapon>() != null) total++;
            }
            int rows = Mathf.Max(1, Mathf.CeilToInt(total / 7f));
            info.ItemCount = total;
            info.TargetH = rows * 160f + (rows - 1) * 35f + 24f;
            info.TargetY = 492f + info.TargetH * 0.5f;
            ApplyContainerRect(info);
        }
        _injected = true;
        log?.Msg($"[Native] injected {created} native weapon buttons into {_containers.Count} categories");
    }

    private static void ApplyContainerRect(ContainerInfo info)
    {
        try
        {
            if (info == null || info.Container == null) return;
            var rt = info.Container.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, info.TargetH);
            var p = rt.anchoredPosition;
            rt.anchoredPosition = new Vector2(p.x, info.TargetY);
        }
        catch { }
    }

    private static int SpawnButton(Transform container, UIToggleSetWeapon template, WeaponSpawner templateSpawner, WeaponSpawner.WeaponCategory category, string id, string label, Sprite sprite)
    {
        try
        {
            var sp = UnityEngine.Object.Instantiate(templateSpawner);
            sp.name = id;
            sp.WeaponName = id;
            sp.WeaponUIText = label;
            sp.icon = sprite;
            sp.category = category;
            sp.status = WeaponSpawner.WeaponStatus.Primary;
            sp.order = 500;
            sp.overrideOrdering = true;
            sp.unlockType = UnlockType.None;
            sp.levelRequired = 0;
            sp.allowLevelPurchase = false;
            sp.achievement = null;
            sp.purchasable = null;
            sp.purchasableAlternate = null;
            try { sp.variants = new Il2CppSystem.Collections.Generic.List<WeaponSpawner>(); } catch { }
            _byId[id] = sp;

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
            try
            {
                if (usw.weaponName != null)
                {
                    StyleName(usw.weaponName, label);
                }
            }
            catch { }
            try
            {
                var tg = go.GetComponent<Toggle>();
                if (tg != null)
                {
                    tg.isOn = false;
                    tg.interactable = true;
                }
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
            for (int i = 0; i < _containers.Count; i++)
            {
                var c = _containers[i];
                if (c.Container == null) continue;
                if (c.Grid != null)
                {
                    if ((int)c.Grid.constraint != (int)GridLayoutGroup.Constraint.FixedColumnCount)
                        c.Grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    if (c.Grid.constraintCount != 7) c.Grid.constraintCount = 7;
                }
                var crt = c.Container.GetComponent<RectTransform>();
                if (crt != null && (Mathf.Abs(crt.sizeDelta.y - c.TargetH) > 1f || Mathf.Abs(crt.anchoredPosition.y - c.TargetY) > 1f))
                    ApplyContainerRect(c);
                for (int k = 0; k < c.Container.childCount; k++)
                {
                    var ch = c.Container.GetChild(k);
                    if (ch != null && ch.name.StartsWith("Spacer") && ch.gameObject.activeSelf)
                        ch.gameObject.SetActive(false);
                }
            }
            try
            {
                if (_variantTransform != null)
                {
                    var vrt = _variantTransform.GetComponent<RectTransform>();
                    if (vrt != null && Mathf.Abs(vrt.anchoredPosition.y - 900f) > 1f)
                        vrt.anchoredPosition = new Vector2(vrt.anchoredPosition.x, 900f);
                }
            }
            catch { }
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                if (it.Go == null) continue;
                bool show = it.NativeSample != null && it.NativeSample.activeSelf;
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
            try { nm.fontSize = (label != null && label.Length >= 5) ? 22f : 24f; } catch { }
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

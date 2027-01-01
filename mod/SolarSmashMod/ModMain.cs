using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Il2CppParadyme.PlanetSmash.Controllers;
using Il2CppParadyme.Tween;

[assembly: MelonInfo(typeof(SolarSmashMod.ModMain), "Solar Smash Mod: New Weapons", "1.6.1", "Stuart")]
[assembly: MelonGame]

namespace SolarSmashMod;

public class ModMain : MelonMod
{
    internal static ModMain Instance;
    internal static WeaponRuntime Runtime;
    internal static ModUi Ui;
    private static bool _patched;
    private bool _pointerOverUi;
    private bool _dragging;

    internal static CustomWeapon CurrentWeapon => Runtime != null ? Runtime.Active : CustomWeapon.None;
    internal static MagicSpell CurrentSpell => Runtime != null ? Runtime.ActiveSpell : MagicSpell.None;

    public override void OnInitializeMelon()
    {
        Instance = this;
        Runtime = new WeaponRuntime();
        try { Patch(); }
        catch (Exception e) { LoggerInstance.Error("Patch error: " + e); }
        LoggerInstance.Msg("Solar Smash Mod: New Weapons initialized.");
    }

    private static void Patch()
    {
        if (_patched) return;
        _patched = true;
        var harmony = new HarmonyLib.Harmony("com.stuart.solarsmashmod.weapons");
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        var self = typeof(ModMain);

        var spawn = typeof(WeaponController).GetMethod("SpawnWeapon", new[] { typeof(Vector3), typeof(bool) });
        if (spawn != null)
        {
            harmony.Patch(spawn, prefix: new HarmonyMethod(self.GetMethod(nameof(SpawnWeaponPrefix), flags)));
            Instance?.LoggerInstance.Msg("Patched WeaponController.SpawnWeapon(Vector3,bool).");
        }
        else Instance?.LoggerInstance.Warning("WeaponController.SpawnWeapon(Vector3,bool) not found.");

        var setSpawned = typeof(WeaponController).GetMethod("SetSpawnedWeapon", new[] { typeof(Il2Cpp.WeaponSpawner), typeof(bool), typeof(bool) });
        if (setSpawned != null)
        {
            harmony.Patch(setSpawned, prefix: new HarmonyMethod(self.GetMethod(nameof(NativeWeaponSelectedPrefix), flags)));
            Instance?.LoggerInstance.Msg("Patched WeaponController.SetSpawnedWeapon.");
        }
        else Instance?.LoggerInstance.Warning("WeaponController.SetSpawnedWeapon not found.");

        var reset = typeof(PlanetController).GetMethod("ResetPlanet", Type.EmptyTypes);
        if (reset != null)
        {
            harmony.Patch(reset, postfix: new HarmonyMethod(self.GetMethod(nameof(PlanetResetPostfix), flags)));
            Instance?.LoggerInstance.Msg("Patched PlanetController.ResetPlanet.");
        }
        else Instance?.LoggerInstance.Warning("PlanetController.ResetPlanet not found.");

        try { NativeTweaks.Patch(harmony); }
        catch (Exception e) { Instance?.LoggerInstance.Error("NativeTweaks patch error: " + e.Message); }
    }

    private static bool SpawnWeaponPrefix(Vector3 __0, bool __1)
    {
        try
        {
            if (Instance != null && Instance.IsPointerOverUi(CurrentPointerPos())) return false;
            if (Runtime != null && Runtime.HasActive)
            {
                Runtime.OnTap(__0);
                return false;
            }
            if (NativeBar.IsExpandSelected()) return false;
        }
        catch (Exception e)
        {
            Instance?.LoggerInstance.Error("SpawnWeaponPrefix: " + e.Message);
        }
        return true;
    }

    private static bool NativeWeaponSelectedPrefix(Il2Cpp.WeaponSpawner __0, bool __2)
    {
        try
        {
            if (NativeBar.HandleSpawner(__0, __2)) return false;
            if (Runtime != null && Runtime.HasActive && __0 != null && __2)
            {
                Instance?.LoggerInstance.Msg("[Native] native weapon selected: " + __0.WeaponName);
                Instance?.CancelModWeapons(true);
            }
        }
        catch { }
        return true;
    }

    private static void PlanetResetPostfix()
    {
        try { Runtime?.ResetAll(); } catch { }
    }

    internal void SelectWeapon(CustomWeapon w, bool fromNative = false)
    {
        try
        {
            if (Runtime == null) return;
            Runtime.SetWeapon(w);
            if (w == CustomWeapon.Droplet) Ui?.Expand();
            Ui?.Refresh();
            NativePicker.Refresh();
            if (Ui != null) Ui.SetStatus(Runtime.Status);
            if (!fromNative)
                LoggerInstance.Msg("Selected mod weapon: " + w);
        }
        catch (Exception e)
        {
            LoggerInstance.Error("SelectWeapon error: " + e);
        }
    }

    internal void SelectSpell(MagicSpell s, bool fromNative = false)
    {
        try
        {
            if (Runtime == null) return;
            Runtime.SetSpell(s);
            Ui?.Refresh();
            NativePicker.Refresh();
            if (Ui != null) Ui.SetStatus(Runtime.Status);
            if (!fromNative)
                LoggerInstance.Msg("Selected magic spell: " + s);
        }
        catch (Exception e)
        {
            LoggerInstance.Error("SelectSpell error: " + e);
        }
    }

    internal void CancelModWeapons(bool fromNative = false)
    {
        try
        {
            if (Runtime == null) return;
            Runtime.CancelAll();
            Ui?.Refresh();
            NativePicker.Hide();
            if (Ui != null) Ui.SetStatus(Runtime.Status);
            if (!fromNative)
                LoggerInstance.Msg("Mod weapons OFF.");
        }
        catch (Exception e)
        {
            LoggerInstance.Error("CancelModWeapons error: " + e);
        }
    }

    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        CleanupForScene();
    }

    public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
    {
        CleanupForScene();
    }

    public override void OnDeinitializeMelon()
    {
        CleanupForScene();
    }

    private void CleanupForScene()
    {
        try { Ui?.Destroy(); } catch { }
        Ui = null;
        _dragging = false;
        try { Runtime?.ResetAll(); } catch { }
        try { NativeBar.Reset(); } catch { }
        try { NativePicker.Destroy(); } catch { }
    }

    private bool IsInGameplay()
    {
        try
        {
            var menu = UIWeaponMenu.instance;
            if (menu == null) return false;
            return menu.mode == UIWeaponMenu.GameMode.Planet;
        }
        catch { return false; }
    }

    public override void OnLateUpdate()
    {
        try { if (IsInGameplay()) NativeBar.LateTick(); } catch { }
    }

    public override void OnUpdate()
    {
        try
        {
            if (!IsInGameplay())
            {
                if (Ui != null) { try { Ui.Destroy(); } catch { } Ui = null; }
                _dragging = false;
                if (Runtime != null && Runtime.HasSpawnedObjects) Runtime.ResetAll();
                return;
            }

            if (Ui == null || !Ui.Exists)
            {
                Ui = new ModUi();
                Ui.Build(Runtime);
                LoggerInstance.Msg("Mod weapon panel created.");
            }

            float dt = Time.deltaTime;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            bool paused = dt <= 0.00001f;
            dt = Mathf.Clamp(dt, 0.001f, 0.05f);

            bool pointerDown = false, pointerJustDown = false;
            Vector2 screenPos = Vector2.zero;
            try
            {
                int tc = Input.touchCount;
                if (tc > 0)
                {
                    var touch = Input.GetTouch(0);
                    screenPos = touch.position;
                    pointerDown = touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
                    pointerJustDown = touch.phase == TouchPhase.Began;
                }
                else
                {
                    var mp = Input.mousePosition;
                    screenPos = new Vector2(mp.x, mp.y);
                    pointerDown = Input.GetMouseButton(0);
                    pointerJustDown = Input.GetMouseButtonDown(0);
                }
            }
            catch { }

            if (pointerJustDown && Ui != null && Ui.TryBeginDrag(screenPos))
            {
                _dragging = true;
                _pointerOverUi = true;
            }
            else if (!pointerDown)
            {
                _dragging = false;
            }
            if (_dragging && pointerDown && Ui != null)
            {
                Ui.DragTo(screenPos);
                _pointerOverUi = true;
            }

            bool overUi = false;
            if (pointerJustDown && !_dragging) _pointerOverUi = IsPointerOverUi(screenPos);
            if (pointerDown || pointerJustDown) overUi = _pointerOverUi || _dragging;
            else _pointerOverUi = false;

            bool onPlanet = false;
            Vector3 worldHit = Vector3.zero;
            if ((pointerDown || pointerJustDown) && !overUi)
                onPlanet = TryGetWorldHit(screenPos, out worldHit);

            try { NativeTweaks.Tick(dt); } catch { }
            if (!paused)
                Runtime.Update(dt, pointerDown && !overUi, pointerJustDown && !overUi, onPlanet, worldHit);
            Ui.RefreshIfNeeded(Runtime);
            Ui.SetStatus(Runtime.Status);
            NativeBar.Tick(dt);
        }
        catch (Exception e)
        {
            try
            {
                if (Time.frameCount % 240 == 0)
                    LoggerInstance.Error("OnUpdate: " + e.Message);
            }
            catch { }
        }
    }

    private static Vector2 CurrentPointerPos()
    {
        try
        {
            if (Input.touchCount > 0) return Input.GetTouch(0).position;
            var mp = Input.mousePosition;
            return new Vector2(mp.x, mp.y);
        }
        catch { return new Vector2(-1f, -1f); }
    }

    private bool IsPointerOverUi(Vector2 screenPos)
    {
        try
        {
            if (Ui != null && Ui.ContainsPointer(screenPos)) return true;
            if (NativePicker.ContainsPointer(screenPos)) return true;
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            var ped = new UnityEngine.EventSystems.PointerEventData(es);
            ped.position = screenPos;
            var results = new Il2CppSystem.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(ped, results);
            for (int i = 0; i < results.Count; i++)
            {
                var r = results[i];
                var go = r.gameObject;
                if (go == null) continue;
                if (Ui != null && Ui.IsOurs(go)) return true;
                try
                {
                    if (go.GetComponentInParent<Selectable>() != null) return true;
                }
                catch { }
            }
        }
        catch { }
        return false;
    }

    private static bool TryGetWorldHit(Vector2 screenPos, out Vector3 worldHit)
    {
        worldHit = Vector3.zero;
        try
        {
            var cam = Camera.main;
            if (cam == null) return false;
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return false;
            var ray = cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));

            Vector3 oc = ray.origin - c;
            float b = Vector3.Dot(oc, ray.direction);
            float cc = Vector3.Dot(oc, oc) - r * r;
            float disc = b * b - cc;
            if (disc >= 0f)
            {
                float t = -b - Mathf.Sqrt(disc);
                if (t < 0f) t = -b + Mathf.Sqrt(disc);
                if (t > 0f)
                {
                    worldHit = ray.origin + ray.direction * t;
                    return true;
                }
            }

            try
            {
                if (Physics.Raycast(ray, out var hit, 5000f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider != null && (hit.collider.GetComponentInParent<Il2CppParadyme.PlanetSmash.Voxel>() != null || hit.collider.GetComponentInParent<Il2CppParadyme.PlanetSmash.VoxelGasGiant>() != null))
                    {
                        worldHit = hit.point;
                        return true;
                    }
                }
            }
            catch { }
        }
        catch { }
        return false;
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Il2CppParadyme.PlanetSmash.Weapons;
using Il2CppParadyme.Weapons;

namespace SolarSmashMod;

internal static class NativeTweaks
{
    internal static float LaserRange = 7.3f;
    internal static float LaserIntensity = 2.5f;
    internal static float LaserAmplitude = 1f;
    internal static bool LaserDebris = false;
    private static bool _laserLogged;
    private static float _lastFreezeTick;
    private static bool _freezeLogged;
    private static float _lastFreezeLog;
    private static float _lastAntiLog;
    private static bool _antiLogged;
    private static bool _scanLogged;
    private const float FreezeTickInterval = 0.058f;

    private sealed class FxItem
    {
        public GameObject Go;
        public float T;
        public float Dur;
        public float BaseScale;
        public float MaxScale;
    }

    private sealed class FxShard
    {
        public Transform Go;
        public Vector3 Vel;
        public float T;
        public float Dur;
        public Vector3 BaseScale;
    }

    private static Transform _fxRoot;
    private static readonly List<FxItem> _fx = new List<FxItem>();
    private static readonly List<FxShard> _shards = new List<FxShard>();

    private static Transform FxRoot
    {
        get
        {
            try
            {
                if (_fxRoot == null)
                {
                    var go = new GameObject("SolarSmashMod_NativeFX");
                    _fxRoot = go.transform;
                }
                return _fxRoot;
            }
            catch { return null; }
        }
    }

    internal static void Patch(HarmonyLib.Harmony harmony)
    {
        var log = ModMain.Instance?.LoggerInstance;
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        var self = typeof(NativeTweaks);

        try
        {
            var frDmg = typeof(FreezeRay).GetMethod("DamageArea", new[] { typeof(Vector3), typeof(float), typeof(float), typeof(bool), typeof(bool) });
            if (frDmg != null)
            {
                harmony.Patch(frDmg, prefix: new HarmonyMethod(self.GetMethod(nameof(FreezeRayDamageAreaPrefix), flags)));
                log?.Msg("[Native] patched FreezeRay.DamageArea");
            }
            else log?.Warning("[Native] FreezeRay.DamageArea not found");

            var frFire = typeof(FreezeRay).GetMethod("Fire", new[] { typeof(Vector3), typeof(WeaponData) });
            if (frFire != null)
            {
                harmony.Patch(frFire, prefix: new HarmonyMethod(self.GetMethod(nameof(FreezeRayFirePrefix), flags)));
                log?.Msg("[Native] patched FreezeRay.Fire");
            }

            var laserFire = typeof(Laser).GetMethod("Fire", new[] { typeof(Vector3), typeof(WeaponData) });
            if (laserFire != null)
            {
                harmony.Patch(laserFire, prefix: new HarmonyMethod(self.GetMethod(nameof(LaserFirePrefix), flags)));
                log?.Msg("[Native] patched Laser.Fire");
            }

            var wbDmg = typeof(WeaponBase).GetMethod("DamageArea", new[] { typeof(Vector3), typeof(float), typeof(float), typeof(bool), typeof(bool) });
            if (wbDmg != null)
            {
                harmony.Patch(wbDmg, prefix: new HarmonyMethod(self.GetMethod(nameof(WeaponDamageAreaPrefix), flags)));
                log?.Msg("[Native] patched WeaponBase.DamageArea");
            }
            else log?.Warning("[Native] WeaponBase.DamageArea not found");
        }
        catch (Exception e)
        {
            log?.Error("[Native] patch error: " + e);
        }

        ScanLaser();
    }

    private static void ScanLaser()
    {
        try
        {
            var arr = Resources.FindObjectsOfTypeAll<Laser>();
            int n = arr != null ? arr.Length : 0;
            if (!_scanLogged || n > 0)
            {
                _scanLogged = true;
                ModMain.Instance?.LoggerInstance.Msg($"[Native] Laser instances={n}");
            }
            if (arr == null) return;
        }
        catch (Exception e)
        {
            ModMain.Instance?.LoggerInstance.Error("[Native] ScanLaser: " + e.Message);
        }
    }

    private static void LaserFirePrefix(Laser __instance)
    {
        try
        {
            if (_laserLogged) return;
            _laserLogged = true;
            if (__instance.damageRange > 0.05f) LaserRange = __instance.damageRange;
            if (__instance.damageIntensity > 0.01f) LaserIntensity = __instance.damageIntensity;
            LaserAmplitude = __instance.amplitude;
            LaserDebris = __instance.spawnDebris;
            ModMain.Instance?.LoggerInstance.Msg($"[Native] Laser.Fire: range={__instance.damageRange} intensity={__instance.damageIntensity} amp={__instance.amplitude} debris={__instance.spawnDebris}");
        }
        catch { }
    }

    private static void FreezeRayFirePrefix(FreezeRay __instance, Vector3 hitPos)
    {
        try
        {
            if (_freezeLogged) return;
            _freezeLogged = true;
            ModMain.Instance?.LoggerInstance.Msg($"[Native] FreezeRay.Fire: hit={hitPos} range={__instance.damageRange} intensity={__instance.damageIntensity} amp={__instance.amplitude}");
        }
        catch { }
    }

    private static bool FreezeRayDamageAreaPrefix(FreezeRay __instance, Vector3 hitPos, float intensity, float range, bool hitShield, bool checkShield, ref bool __result)
    {
        try
        {
            float now = Time.unscaledTime;
            if (now - _lastFreezeTick >= FreezeTickInterval)
            {
                _lastFreezeTick = now;
                float r = LaserRange > 0f ? LaserRange : Mathf.Max(range, __instance.damageRange);
                float it = LaserIntensity > 0f ? LaserIntensity : Mathf.Max(intensity, __instance.damageIntensity);
                float a = LaserAmplitude > 0.05f ? LaserAmplitude : (__instance.amplitude > 0.05f ? __instance.amplitude : 1f);
                bool db = LaserRange > 0f ? LaserDebris : false;
                if (r <= 0.05f) r = 0.9f;
                if (it <= 0.01f) it = 0.9f;
                if (a <= 0.05f) a = 1f;
                PlanetApi.IceDamage(hitPos, r * 0.55f, it * 0.2f, a, db, -8f);
                if (now - _lastFreezeLog > 3f)
                {
                    _lastFreezeLog = now;
                    ModMain.Instance?.LoggerInstance.Msg($"[Native] FreezeRay ice tick: r={r * 0.55f:F2} i={it * 0.2f:F2} a={a:F2} debris={db} mass={PlanetApi.GetMass():F3}");
                }
            }
            __result = true;
            return false;
        }
        catch (Exception e)
        {
            try { ModMain.Instance?.LoggerInstance.Error("[Native] FreezeRay prefix: " + e.Message); } catch { }
            return true;
        }
    }

    private static bool WeaponDamageAreaPrefix(WeaponBase __instance, Vector3 hitPos, float intensity, float range, bool shockwave, bool checkShield, ref bool __result)
    {
        try
        {
            if (__instance == null) return true;
            var lt = __instance.GetType();
            if (lt == typeof(Laser))
            {
                if (range > 0.05f && intensity > 0.01f)
                {
                    LaserRange = range;
                    LaserIntensity = intensity;
                    LaserAmplitude = __instance.amplitude;
                    LaserDebris = __instance.spawnDebris;
                }
                return true;
            }
            if (lt == typeof(FreezeRay)) return true;
            if (__instance is Antimatter)
            {
                float now = Time.unscaledTime;
                if (!_antiLogged || now - _lastAntiLog > 2f)
                {
                    _antiLogged = true;
                    _lastAntiLog = now;
                    ModMain.Instance?.LoggerInstance.Msg($"[Native] Antimatter ice blast: range={range:F2} intensity={intensity:F2} amp={__instance.amplitude} mass={PlanetApi.GetMass():F1}");
                }
                float r = Mathf.Clamp(range, 0.5f, 8f);
                float it = Mathf.Max(intensity, 0.5f);
                float a = Mathf.Clamp(__instance.amplitude, 1f, 12f);
                PlanetApi.IceDamage(hitPos, r, it, a, true, -6f);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 d = UnityEngine.Random.onUnitSphere;
                    PlanetApi.IceDamage(hitPos + d * (r * 0.45f), r * 0.7f, it, a * 0.8f, true, -6f);
                }
                IceBurst(hitPos, r);
                __result = true;
                return false;
            }
        }
        catch (Exception e)
        {
            try { ModMain.Instance?.LoggerInstance.Error("[Native] WeaponDamageArea prefix: " + e.Message); } catch { }
        }
        return true;
    }

    internal static void IceBurst(Vector3 pos, float radius)
    {
        try
        {
            var root = FxRoot;
            float u = Mathf.Max(0.5f, radius / 1.2f);
            for (int i = 0; i < 5; i++)
            {
                float s = (0.6f + i * 0.45f) * u;
                var go = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, root, pos + UnityEngine.Random.insideUnitSphere * (radius * 0.25f), new Vector3(s, s, s), new Color(0.72f, 0.93f, 1f, 0.55f));
                if (go == null) continue;
                _fx.Add(new FxItem { Go = go, T = 0f, Dur = 0.45f + i * 0.07f, BaseScale = s, MaxScale = s * 2.4f });
            }
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                float s = UnityEngine.Random.Range(0.1f, 0.24f) * u;
                var go = PlanetApi.CreatePrimitive(PrimitiveType.Cube, root, pos + d * (radius * 0.35f), new Vector3(s * 0.45f, s * 0.45f, s * 2.4f), new Color(0.86f, 0.97f, 1f, 0.95f));
                if (go == null) continue;
                try { go.transform.rotation = PlanetApi.LookRot(d, Vector3.up); } catch { }
                _shards.Add(new FxShard { Go = go.transform, Vel = d * (radius * UnityEngine.Random.Range(1.4f, 3.0f)), T = 0f, Dur = UnityEngine.Random.Range(0.4f, 0.7f), BaseScale = go.transform.localScale });
            }
        }
        catch { }
    }

    internal static void Tick(float dt)
    {
        for (int i = _fx.Count - 1; i >= 0; i--)
        {
            var f = _fx[i];
            if (f.Go == null) { _fx.RemoveAt(i); continue; }
            f.T += dt;
            float k = Mathf.Clamp01(f.T / f.Dur);
            float s = Mathf.Lerp(f.BaseScale, f.MaxScale, Mathf.Sqrt(k));
            try { f.Go.transform.localScale = new Vector3(s, s, s); } catch { }
            if (k >= 1f)
            {
                PlanetApi.Destroy(f.Go);
                _fx.RemoveAt(i);
            }
        }
        for (int i = _shards.Count - 1; i >= 0; i--)
        {
            var s = _shards[i];
            if (s.Go == null) { _shards.RemoveAt(i); continue; }
            s.T += dt;
            float k = Mathf.Clamp01(s.T / s.Dur);
            try
            {
                s.Go.position += s.Vel * dt;
                s.Go.Rotate(new Vector3(260f, 180f, 140f) * dt, Space.Self);
                float sc = Mathf.Max(0.02f, 1f - k * k);
                s.Go.localScale = s.BaseScale * sc;
            }
            catch { }
            if (k >= 1f)
            {
                PlanetApi.Destroy(s.Go.gameObject);
                _shards.RemoveAt(i);
            }
        }
    }
}

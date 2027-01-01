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
    internal static float LaserRange = -1f;
    internal static float LaserIntensity = -1f;
    internal static float LaserAmplitude = -1f;
    private static bool _laserLogged;
    private static float _lastFreezeTick;
    private static bool _freezeLogged;
    private static float _lastFreezeLog;
    private static float _lastAntiLog;
    private static bool _antiLogged;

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

            var antiDmg = typeof(Antimatter).GetMethod("ApplyDamage", new[] { typeof(Vector3) });
            if (antiDmg != null)
            {
                harmony.Patch(antiDmg, prefix: new HarmonyMethod(self.GetMethod(nameof(AntimatterApplyDamagePrefix), flags)));
                log?.Msg("[Native] patched Antimatter.ApplyDamage");
            }
            else log?.Warning("[Native] Antimatter.ApplyDamage not found");
        }
        catch (Exception e)
        {
            log?.Error("[Native] patch error: " + e);
        }

        ScanLaser();
    }

    private static bool _scanLogged;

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
            for (int i = 0; i < arr.Length && i < 8; i++)
            {
                var l = arr[i];
                if (l == null) continue;
                string dn = "null";
                try { if (l.data != null) dn = l.data.name; } catch { }
                ModMain.Instance?.LoggerInstance.Msg($"[Native] Laser[{i}] name={l.name} data={dn} range={l.damageRange} intensity={l.damageIntensity} amp={l.amplitude} ball={l.ballDamage} debris={l.spawnDebris}");
                if (LaserRange < 0f && l.damageRange > 0f)
                {
                    LaserRange = l.damageRange;
                    LaserIntensity = l.damageIntensity;
                    LaserAmplitude = l.amplitude;
                }
            }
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
            LaserRange = __instance.damageRange;
            LaserIntensity = __instance.damageIntensity;
            LaserAmplitude = __instance.amplitude;
            string dn = "null";
            try { if (__instance.data != null) dn = __instance.data.name; } catch { }
            ModMain.Instance?.LoggerInstance.Msg($"[Native] Laser.Fire captured: name={__instance.name} data={dn} range={LaserRange} intensity={LaserIntensity} amp={LaserAmplitude} debris={__instance.spawnDebris}");
        }
        catch { }
    }

    private static void FreezeRayFirePrefix(FreezeRay __instance, Vector3 hitPos)
    {
        try
        {
            if (_freezeLogged) return;
            _freezeLogged = true;
            string dn = "null";
            try { if (__instance.data != null) dn = __instance.data.name; } catch { }
            ModMain.Instance?.LoggerInstance.Msg($"[Native] FreezeRay.Fire first: hit={hitPos} data={dn} range={__instance.damageRange} intensity={__instance.damageIntensity} amp={__instance.amplitude} debris={__instance.spawnDebris}");
        }
        catch { }
    }

    private static bool FreezeRayDamageAreaPrefix(FreezeRay __instance, Vector3 hitPos, float intensity, float range, bool hitShield, bool checkShield, ref bool __result)
    {
        try
        {
            float now = Time.unscaledTime;
            if (!_freezeLogged)
            {
                _freezeLogged = true;
                ModMain.Instance?.LoggerInstance.Msg($"[Native] FreezeRay.DamageArea first: hit={hitPos} intensity={intensity} range={range} instRange={__instance.damageRange} instIntensity={__instance.damageIntensity} instAmp={__instance.amplitude}");
            }
            if (now - _lastFreezeTick >= 0.05f)
            {
                _lastFreezeTick = now;
                float r = LaserRange > 0f ? LaserRange : Mathf.Max(range, __instance.damageRange);
                float it = LaserIntensity > 0f ? LaserIntensity : Mathf.Max(intensity, __instance.damageIntensity);
                float a = LaserAmplitude > 0f ? LaserAmplitude : Mathf.Max(__instance.amplitude, 2.2f);
                if (r <= 0.05f) r = 0.9f;
                if (it <= 0.01f) it = 0.9f;
                if (a <= 0.05f) a = 2.2f;
                PlanetApi.IceDamage(hitPos, r, it, a, true);
                if (now - _lastFreezeLog > 1.5f)
                {
                    _lastFreezeLog = now;
                    ModMain.Instance?.LoggerInstance.Msg($"[Native] FreezeRay ice tick: r={r:F2} i={it:F2} a={a:F2} mass={PlanetApi.GetMass():F3}");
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

    private static bool AntimatterApplyDamagePrefix(Antimatter __instance, Vector3 point)
    {
        try
        {
            float now = Time.unscaledTime;
            if (!_antiLogged || now - _lastAntiLog > 1f)
            {
                _antiLogged = true;
                _lastAntiLog = now;
                ModMain.Instance?.LoggerInstance.Msg($"[Native] Antimatter.ApplyDamage point={point} range={__instance.damageRange} intensity={__instance.damageIntensity} amp={__instance.amplitude} ball={__instance.ballDamage} hp={__instance.hpDamage}");
            }
            float r = __instance.damageRange > 0.05f ? __instance.damageRange : 1.0f;
            float it = __instance.damageIntensity > 0.01f ? __instance.damageIntensity : 1.0f;
            float a = __instance.amplitude > 0.05f ? __instance.amplitude : 3.2f;
            PlanetApi.IceDamage(point, r, it, a, true);
            for (int i = 0; i < 6; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                PlanetApi.IceDamage(point + d * (r * 0.45f), r * 0.7f, it, a * 0.8f, true);
            }
            IceBurst(point, r);
            return false;
        }
        catch (Exception e)
        {
            try { ModMain.Instance?.LoggerInstance.Error("[Native] Antimatter prefix: " + e.Message); } catch { }
            return true;
        }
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

    private static float _scanTimer;

    internal static void Tick(float dt)
    {
        if (LaserRange < 0f)
        {
            _scanTimer += dt;
            if (_scanTimer >= 2f)
            {
                _scanTimer = 0f;
                ScanLaser();
            }
        }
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

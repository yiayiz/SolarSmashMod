using System;
using System.Collections.Generic;
using UnityEngine;
using Il2CppParadyme.PlanetSmash.Controllers;

namespace SolarSmashMod;

internal enum CustomWeapon
{
    None = 0,
    IceRay = 1,
    Whale = 2,
    Foil = 3,
    Droplet = 4,
    DeathStar = 5,
}

internal enum MagicSpell
{
    None = 0,
    Fireball = 1,
    Lightning = 2,
    ChainLightning = 3,
    MeteorShower = 4,
    Inferno = 5,
    FrostRing = 6,
    DeathRipple = 7,
    Armageddon = 8,
}

internal sealed class WeaponRuntime
{
    public CustomWeapon Active = CustomWeapon.None;
    public MagicSpell ActiveSpell = MagicSpell.None;
    public int DropletCount = 20;
    public float DropletSpeed = 1.0f;
    public string Status = "";
    public float LastTapTime = -10f;

    public bool HasActive => Active != CustomWeapon.None || ActiveSpell != MagicSpell.None;

    private Transform _fxRoot;
    private GameObject _fxRootGo;

    private sealed class FlashFx
    {
        public GameObject Go;
        public Material Mat;
        public float T;
        public float Dur;
        public float MaxScale;
        public Color Color;
    }

    private sealed class TempLine
    {
        public LineRenderer Lr;
        public float T;
        public float Dur;
        public Color Color;
        public float Width;
        public bool Flicker;
    }

    private readonly List<FlashFx> _flashes = new List<FlashFx>();
    private readonly List<TempLine> _tempLines = new List<TempLine>();

    public WeaponRuntime()
    {
        try
        {
            DropletCount = Mathf.Clamp(PlayerPrefs.GetInt("SSM_DropletCount", 20), 1, 100);
            DropletSpeed = Mathf.Clamp(PlayerPrefs.GetFloat("SSM_DropletSpeed", 1.0f), 0.25f, 3.0f);
        }
        catch { }
    }

    public void SaveDropletConfig()
    {
        try
        {
            PlayerPrefs.SetInt("SSM_DropletCount", DropletCount);
            PlayerPrefs.SetFloat("SSM_DropletSpeed", DropletSpeed);
            PlayerPrefs.Save();
        }
        catch { }
    }

    public bool HasSpawnedObjects => _fxRootGo != null || _whaleRoot != null || _foilRoot != null || _dropRoot != null || _dsRoot != null
        || _spellProj != null || _foilDiscGo != null || _foilSnapCamGo != null || _meteorGos != null;

    private Transform FxRoot
    {
        get
        {
            try
            {
                if (_fxRoot == null || _fxRootGo == null)
                {
                    _fxRootGo = new GameObject("SolarSmashMod_FX");
                    _fxRoot = _fxRootGo.transform;
                }
                return _fxRoot;
            }
            catch { return null; }
        }
    }

    // ---------------------------------------------------------------- selection

    public void SetWeapon(CustomWeapon w)
    {
        try
        {
            CleanupAll(true);
            Active = w;
            ActiveSpell = MagicSpell.None;
            switch (w)
            {
                case CustomWeapon.None: Status = "Mod OFF - vanilla weapons restored"; break;
                case CustomWeapon.IceRay: Status = "Super Ice Ray: hold on planet 5s to shatter it"; break;
                case CustomWeapon.Whale: Status = "Devour Whale: tap planet to summon the whale"; break;
                case CustomWeapon.Foil: Status = "Dual-Vector Foil: tap planet to launch"; break;
                case CustomWeapon.Droplet: Status = $"Trisolaris Droplet: tap planet ({DropletCount} hits, speed x{DropletSpeed:F1})"; break;
                case CustomWeapon.DeathStar: Status = "Death Star: tap planet to fire the beam"; break;
            }
        }
        catch { }
    }

    public void SetSpell(MagicSpell s)
    {
        try
        {
            CleanupAll(true);
            Active = CustomWeapon.None;
            ActiveSpell = s;
            Status = SpellIntro(s);
        }
        catch { }
    }

    public void CancelAll()
    {
        try
        {
            CleanupAll(true);
            Active = CustomWeapon.None;
            ActiveSpell = MagicSpell.None;
            Status = "Mod OFF - vanilla weapons restored";
        }
        catch { }
    }

    private static string SpellIntro(MagicSpell s)
    {
        switch (s)
        {
            case MagicSpell.Fireball: return "Fireball: tap planet to cast";
            case MagicSpell.Lightning: return "Lightning Bolt: tap planet to cast";
            case MagicSpell.ChainLightning: return "Chain Lightning: tap planet to cast";
            case MagicSpell.MeteorShower: return "Meteor Shower: tap planet to cast";
            case MagicSpell.Inferno: return "Inferno: tap planet to cast";
            case MagicSpell.FrostRing: return "Frost Ring: tap planet to cast";
            case MagicSpell.DeathRipple: return "Death Ripple: tap planet to cast";
            case MagicSpell.Armageddon: return "Armageddon: tap planet to cast";
            default: return "Magic: tap planet to cast";
        }
    }

    public void ResetAll()
    {
        try
        {
            CleanupAll(true);
            _flashes.Clear();
            _tempLines.Clear();
            LastTapTime = -10f;
            PlanetApi.ClearCache();
            ResetCompletionWatch();
            _planetWasAlive = false;
            if (Active != CustomWeapon.None)
            {
                switch (Active)
                {
                    case CustomWeapon.IceRay: Status = "Super Ice Ray: hold on planet 5s to shatter it"; break;
                    case CustomWeapon.Whale: Status = "Devour Whale: tap planet to summon the whale"; break;
                    case CustomWeapon.Foil: Status = "Dual-Vector Foil: tap planet to launch"; break;
                    case CustomWeapon.Droplet: Status = $"Trisolaris Droplet: tap planet ({DropletCount} hits, speed x{DropletSpeed:F1})"; break;
                    case CustomWeapon.DeathStar: Status = "Death Star: tap planet to fire the beam"; break;
                }
            }
            else if (ActiveSpell != MagicSpell.None)
            {
                Status = SpellIntro(ActiveSpell);
            }
        }
        catch { }
    }

    private void CleanupAll(bool restorePlanet)
    {
        HideIceBeam();
        if (_iceImpact != null) { PlanetApi.Destroy(_iceImpact); _iceImpact = null; }
        _iceCharge = 0f;
        _iceShatterT = -1f;
        _iceBigDone = false;

        CleanupWhale();
        CleanupFoil(restorePlanet);
        CleanupDroplet();
        CleanupDeathStar();
        CleanupSpell();

        try
        {
            foreach (var f in _flashes)
                if (f.Go != null) PlanetApi.Destroy(f.Go);
        }
        catch { }
        _flashes.Clear();

        try
        {
            foreach (var l in _tempLines)
                if (l.Lr != null) PlanetApi.Destroy(l.Lr.gameObject);
        }
        catch { }
        _tempLines.Clear();

        try
        {
            if (_fxRootGo != null) { PlanetApi.Destroy(_fxRootGo); _fxRootGo = null; _fxRoot = null; }
        }
        catch { }
    }

    public void OnTap(Vector3 hitPos)
    {
        try
        {
            if (!HasActive) return;
            float now = Time.unscaledTime;
            if (now - LastTapTime < 0.15f) return;
            LastTapTime = now;

            if (ActiveSpell != MagicSpell.None)
            {
                if (_spellState == 0) CastSpell(hitPos);
                return;
            }

            switch (Active)
            {
                case CustomWeapon.IceRay:
                    break;
                case CustomWeapon.Whale:
                    if (_whaleRoot == null) StartWhale();
                    break;
                case CustomWeapon.Foil:
                    if (_foilPhase == 0 || _foilPhase == 5) StartFoil();
                    break;
                case CustomWeapon.Droplet:
                    if (_dropRoot == null) StartDroplet();
                    break;
                case CustomWeapon.DeathStar:
                    if (_dsRoot == null)
                    {
                        StartDeathStar();
                        _dsState = 2;
                        _dsT = 0f;
                        _dsAim = hitPos;
                    }
                    else if (_dsState == 1 || _dsState == 4)
                    {
                        _dsState = 2;
                        _dsT = 0f;
                        _dsAim = hitPos;
                    }
                    break;
            }
        }
        catch { }
    }

    public void Update(float dt, bool pointerDown, bool pointerJustDown, bool onPlanet, Vector3 hitPos)
    {
        try
        {
            UpdateFlashes(dt);
            UpdateTempLines(dt);
            UpdateCompletionWatch(dt);
            if (!HasActive) return;

            if (Active == CustomWeapon.IceRay)
            {
                UpdateIce(dt, pointerDown, onPlanet, hitPos);
                return;
            }

            if (ActiveSpell != MagicSpell.None)
            {
                if (pointerJustDown && onPlanet && _spellState == 0) OnTap(hitPos);
                UpdateSpell(dt);
                return;
            }

            if (pointerJustDown && onPlanet) OnTap(hitPos);

            switch (Active)
            {
                case CustomWeapon.Whale: UpdateWhale(dt); break;
                case CustomWeapon.Foil: UpdateFoil(dt); break;
                case CustomWeapon.Droplet: UpdateDroplet(dt); break;
                case CustomWeapon.DeathStar: UpdateDeathStar(dt); break;
            }
        }
        catch { }
    }

    // ---------------------------------------------------------------- completion screen

    private bool _planetWasAlive;
    private bool _completionTriggered;
    private float _planetDeadT = -1f;
    private int _completionStage;
    private float _completionWait;
    private float _completionWait2;

    private void ResetCompletionWatch()
    {
        _completionTriggered = false;
        _planetDeadT = -1f;
        _completionStage = 0;
        _completionWait = 0f;
        _completionWait2 = 0f;
    }

    private void UpdateCompletionWatch(float dt)
    {
        try
        {
            if (_completionTriggered)
            {
                bool aliveNow = PlanetApi.PlanetAlive();
                if (aliveNow)
                {
                    _planetWasAlive = true;
                    _planetDeadT = -1f;
                    _completionTriggered = false;
                    _completionStage = 0;
                    _completionWait = 0f;
                    return;
                }
                UpdateCompletionStages(dt);
                return;
            }
            if (!HasActive) return;
            bool alive = PlanetApi.PlanetAlive();
            if (alive)
            {
                _planetWasAlive = true;
                _planetDeadT = -1f;
                return;
            }
            if (!_planetWasAlive)
            {
                return;
            }
            if (PlanetApi.FindVoxel() == null)
            {
                _planetDeadT = -1f;
                return;
            }
            if (_planetDeadT < 0f) _planetDeadT = 0f;
            _planetDeadT += dt;
            if (_planetDeadT < 0.9f) return;

            _completionTriggered = true;
            _completionStage = 2;
            _completionWait = 0.8f;
            float mass = PlanetApi.GetMass();
            float full = -1f;
            try { full = PlanetController.fullMass; } catch { }
            bool dead = false;
            try { dead = PlanetController.planetDead; } catch { }
            ModMain.Instance?.LoggerInstance.Msg($"[Completion] planet destroyed detected: mass={mass:F3} fullMass={full:F3} planetDead={dead}");
            try
            {
                var pc = PlanetController.instance;
                if (pc != null)
                {
                    pc.PlanetDestroy();
                    ModMain.Instance?.LoggerInstance.Msg("[Completion] called PlanetController.PlanetDestroy().");
                }
            }
            catch (Exception e)
            {
                ModMain.Instance?.LoggerInstance.Error("[Completion] PlanetDestroy failed: " + e.Message);
            }
            try
            {
                var ui = Il2Cpp.UIPlanet.instance;
                if (ui != null)
                {
                    ui.ShowPlanetCompletion();
                    ModMain.Instance?.LoggerInstance.Msg("[Completion] called UIPlanet.ShowPlanetCompletion().");
                }
                else
                {
                    ModMain.Instance?.LoggerInstance.Warning("[Completion] UIPlanet.instance is null.");
                }
            }
            catch (Exception e)
            {
                ModMain.Instance?.LoggerInstance.Error("[Completion] ShowPlanetCompletion failed: " + e.Message);
            }
        }
        catch { }
    }

    private static Il2Cpp.UIPlanetCompletion FindCompletionObject()
    {
        try
        {
            var arr = Resources.FindObjectsOfTypeAll<Il2Cpp.UIPlanetCompletion>();
            if (arr != null && arr.Length > 0) return arr[0];
        }
        catch { }
        try
        {
            var arr2 = UnityEngine.Object.FindObjectsOfType<Il2Cpp.UIPlanetCompletion>(true);
            if (arr2 != null && arr2.Length > 0) return arr2[0];
        }
        catch { }
        return null;
    }

    private void UpdateCompletionStages(float dt)
    {
        if (_completionStage <= 0 || _completionStage >= 4) return;
        _completionWait -= dt;
        if (_completionWait > 0f) return;
        var comp = FindCompletionObject();
        if (comp != null)
        {
            try
            {
                comp.ShowDialog();
                ModMain.Instance?.LoggerInstance.Msg("[Completion] completion dialog found; called UIPlanetCompletion.ShowDialog().");
            }
            catch (Exception e)
            {
                ModMain.Instance?.LoggerInstance.Error("[Completion] ShowDialog failed: " + e.Message);
            }
            _completionStage = 4;
            _completionWait = 4f;
            return;
        }
        if (_completionStage == 2)
        {
            _completionStage = 3;
            _completionWait = 1.2f;
            return;
        }
        ModMain.Instance?.LoggerInstance.Warning("[Completion] completion dialog object not found after waiting; giving up.");
        _completionStage = 4;
        _completionWait = 4f;
    }

    // ---------------------------------------------------------------- flashes / lines

    private void SpawnFlash(Vector3 pos, float maxScale, Color color, float dur)
    {
        try
        {
            var go = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, pos, new Vector3(0.05f, 0.05f, 0.05f), color);
            if (go == null) return;
            try { go.transform.position = pos; } catch { }
            var r = go.GetComponent<Renderer>();
            Material mat = r != null ? r.material : null;
            _flashes.Add(new FlashFx { Go = go, Mat = mat, T = 0f, Dur = Mathf.Max(0.05f, dur), MaxScale = maxScale, Color = color });
        }
        catch { }
    }

    private void UpdateFlashes(float dt)
    {
        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            var f = _flashes[i];
            if (f.Go == null) { _flashes.RemoveAt(i); continue; }
            f.T += dt;
            float k = Mathf.Clamp01(f.T / f.Dur);
            float s = Mathf.Lerp(0.05f, f.MaxScale, Mathf.Sqrt(k));
            try { f.Go.transform.localScale = new Vector3(s, s, s); } catch { }
            if (f.Mat != null)
            {
                try
                {
                    var c = f.Color;
                    c.a = f.Color.a * (1f - k);
                    f.Mat.color = c;
                }
                catch { }
            }
            if (f.T >= f.Dur)
            {
                PlanetApi.Destroy(f.Go);
                _flashes.RemoveAt(i);
            }
        }
    }

    private LineRenderer SpawnLine(Vector3[] pts, Color color, float width, float dur, bool flicker = false)
    {
        try
        {
            if (pts == null || pts.Length < 2) return null;
            var lr = PlanetApi.CreateBeam(FxRoot, "Mod_TempLine", color, width);
            if (lr == null) return null;
            lr.positionCount = pts.Length;
            lr.loop = false;
            for (int i = 0; i < pts.Length; i++) lr.SetPosition(i, pts[i]);
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            _tempLines.Add(new TempLine { Lr = lr, T = 0f, Dur = Mathf.Max(0.05f, dur), Color = color, Width = width, Flicker = flicker });
            return lr;
        }
        catch { return null; }
    }

    private void UpdateTempLines(float dt)
    {
        for (int i = _tempLines.Count - 1; i >= 0; i--)
        {
            var l = _tempLines[i];
            if (l.Lr == null) { _tempLines.RemoveAt(i); continue; }
            l.T += dt;
            float k = Mathf.Clamp01(l.T / l.Dur);
            float a = 1f - k;
            if (l.Flicker) a *= 0.55f + 0.45f * UnityEngine.Random.value;
            try
            {
                var c = l.Color;
                c.a = l.Color.a * a;
                l.Lr.startColor = c;
                l.Lr.endColor = c;
                float w = l.Width * (0.4f + 0.6f * a);
                l.Lr.startWidth = w;
                l.Lr.endWidth = w;
            }
            catch { }
            if (l.T >= l.Dur)
            {
                PlanetApi.Destroy(l.Lr.gameObject);
                _tempLines.RemoveAt(i);
            }
        }
    }

    private static Vector3[] BuildJagged(Vector3 from, Vector3 to, int segs, float jitter)
    {
        try
        {
            segs = Mathf.Max(2, segs);
            var pts = new Vector3[segs + 1];
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.001f) { pts[0] = from; pts[1] = to; return pts; }
            Vector3 f = dir / len;
            Vector3 up = Mathf.Abs(Vector3.Dot(f, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 right = Vector3.Cross(f, up).normalized;
            Vector3 up2 = Vector3.Cross(right, f).normalized;
            pts[0] = from;
            pts[segs] = to;
            for (int i = 1; i < segs; i++)
            {
                float t = i / (float)segs;
                float env = Mathf.Sin(t * Mathf.PI);
                Vector3 off = right * (UnityEngine.Random.Range(-1f, 1f) * jitter * env) + up2 * (UnityEngine.Random.Range(-1f, 1f) * jitter * env);
                pts[i] = from + dir * t + off;
            }
            return pts;
        }
        catch { return new[] { from, to }; }
    }

    // ================================================================ 1. SUPER ICE RAY

    private float _iceCharge;
    private LineRenderer _iceCore, _iceGlow;
    private GameObject _iceImpact;
    private float _iceShatterT = -1f;
    private bool _iceBigDone;
    private Vector3 _iceTarget;

    private void UpdateIce(float dt, bool pointerDown, bool onPlanet, Vector3 hitPos)
    {
        if (_iceShatterT >= 0f)
        {
            _iceShatterT += dt;
            if (PlanetApi.GetPlanetSphere(out var c, out var r))
            {
                {
                    Vector3 dir = UnityEngine.Random.onUnitSphere;
                    Vector3 p = c + dir * (r * (0.7f + 0.22f * UnityEngine.Random.value));
                    PlanetApi.Damage(p, r * 0.6f, 1f, 3f, true);
                }
                if (!_iceBigDone && _iceShatterT >= 0.55f)
                {
                    _iceBigDone = true;
                    PlanetApi.Damage(c, r * 2.0f, 1f, 5f, true);
                    SpawnFlash(c, r * 2.6f, new Color(0.55f, 0.9f, 1f, 0.6f), 0.9f);
                }
            }
            Status = "Super Ice Ray: shattering planet...";
            if (_iceShatterT >= 1.15f)
            {
                _iceShatterT = -1f;
                _iceBigDone = false;
                _iceCharge = 0f;
                Status = "Super Ice Ray: planet shattered! Hold again to recharge";
            }
            return;
        }

        bool charging = pointerDown && onPlanet;
        if (charging)
        {
            _iceCharge = Mathf.Min(5f, _iceCharge + dt);
            _iceTarget = hitPos;
            ShowIceBeam(hitPos);
            UpdateIceImpact(hitPos);
            Status = $"Super Ice Ray: charging {_iceCharge:F1} / 5.0 s";
            if (_iceCharge >= 5f) StartIceShatter();
        }
        else
        {
            _iceCharge = Mathf.Max(0f, _iceCharge - dt * 2f);
            HideIceBeam();
            if (_iceCharge <= 0f) Status = "Super Ice Ray: hold on planet 5s to shatter it";
            else Status = $"Super Ice Ray: charge lost ({_iceCharge:F1} / 5.0 s)";
        }
    }

    private void StartIceShatter()
    {
        try
        {
            HideIceBeam();
            if (_iceImpact != null) { PlanetApi.Destroy(_iceImpact); _iceImpact = null; }
            _iceShatterT = 0f;
            _iceBigDone = false;
            if (PlanetApi.GetPlanetSphere(out var c, out var r))
                SpawnFlash(_iceTarget, r * 0.9f, new Color(0.7f, 0.95f, 1f, 0.7f), 0.5f);
            Status = "Super Ice Ray: SHATTER!";
        }
        catch { }
    }

    private void ShowIceBeam(Vector3 target)
    {
        try
        {
            if (_iceCore == null)
            {
                _iceCore = PlanetApi.CreateBeam(FxRoot, "Mod_IceBeamCore", new Color(0.72f, 0.95f, 1f, 1f), 0.1f);
                _iceGlow = PlanetApi.CreateBeam(FxRoot, "Mod_IceBeamGlow", new Color(0.35f, 0.8f, 1f, 0.32f), 0.3f);
            }
            if (_iceCore == null) return;
            float u = 1f;
            if (PlanetApi.GetPlanetSphere(out _, out var r)) u = Mathf.Max(0.6f, r / 5f);
            Vector3 src = IceSource(target);
            _iceCore.enabled = true;
            _iceCore.startWidth = 0.1f * u;
            _iceCore.endWidth = 0.075f * u;
            _iceCore.SetPosition(0, src);
            _iceCore.SetPosition(1, target);
            if (_iceGlow != null)
            {
                _iceGlow.enabled = true;
                float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 18f);
                _iceGlow.startWidth = 0.3f * u * pulse;
                _iceGlow.endWidth = 0.2f * u * pulse;
                _iceGlow.SetPosition(0, src);
                _iceGlow.SetPosition(1, target);
            }
        }
        catch { }
    }

    private Vector3 IceSource(Vector3 target)
    {
        try
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var ct = cam.transform;
                return ct.position + ct.forward * 3.4f - ct.right * 0.55f - ct.up * 0.45f;
            }
        }
        catch { }
        return target + Vector3.up * 8f;
    }

    private void UpdateIceImpact(Vector3 target)
    {
        try
        {
            float u = 1f;
            if (PlanetApi.GetPlanetSphere(out _, out var r)) u = Mathf.Max(0.6f, r / 5f);
            if (_iceImpact == null)
            {
                _iceImpact = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, target, new Vector3(0.28f, 0.28f, 0.28f) * u, new Color(0.75f, 0.96f, 1f, 0.85f));
            }
            if (_iceImpact != null)
            {
                _iceImpact.transform.position = target;
                float s = (0.28f + 0.07f * Mathf.Sin(Time.time * 22f)) * u;
                _iceImpact.transform.localScale = new Vector3(s, s, s);
            }
        }
        catch { }
    }

    private void HideIceBeam()
    {
        try
        {
            if (_iceCore != null) _iceCore.enabled = false;
            if (_iceGlow != null) _iceGlow.enabled = false;
            if (_iceImpact != null) { PlanetApi.Destroy(_iceImpact); _iceImpact = null; }
        }
        catch { }
    }

    // ================================================================ 2. DEVOUR WHALE

    private Transform _whaleRoot;
    private GameObject _whaleMesh;
    private int _whaleState; // 0 none, 1 approach, 2 lunge/bite, 3 chew, 4 leave
    private float _whaleT;
    private Vector3 _whaleFrom, _whaleTarget, _whaleNormal;
    private int _whaleBites;
    private float _whaleTotal;
    private float _whaleDur = 1.6f;
    private float _whaleU = 1f;
    private bool _whaleBitApplied;
    private Vector3 _whaleBasePos;
    private float _whaleLunge;
    private Quaternion _whaleBaseRot;

    private void StartWhale()
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupWhale();
            _whaleU = Mathf.Max(0.5f, r / 5f);
            var cam = Camera.main;
            Vector3 dir;
            if (cam != null)
                dir = (cam.transform.right * 1.0f + cam.transform.up * 0.8f - cam.transform.forward * 0.35f).normalized;
            else
                dir = new Vector3(1f, 0.7f, -0.3f).normalized;

            BuildWhaleModel(_whaleU);
            if (_whaleRoot == null) return;
            _whaleRoot.position = c + dir * (r * 3.2f);
            _whaleRoot.rotation = PlanetApi.LookRot((c - _whaleRoot.position).normalized, Vector3.up);
            _whaleBites = 0;
            _whaleTotal = 0f;
            _whaleDur = 1.6f;
            _whaleT = 0f;
            _whaleState = 1;
            _whaleFrom = _whaleRoot.position;
            _whaleBitApplied = false;
            _whaleLunge = 0f;
            PickWhaleTarget(c, r, cam);
            Status = "Devour Whale: approaching planet...";
        }
        catch { }
    }

    private void PickWhaleTarget(Vector3 c, float r, Camera cam)
    {
        Vector3 viewDir = cam != null ? (cam.transform.position - c).normalized : Vector3.up;
        Vector3 n = (viewDir + UnityEngine.Random.insideUnitSphere * 1.1f);
        if (n.sqrMagnitude < 0.01f) n = viewDir;
        n = n.normalized;
        _whaleNormal = n;
        _whaleTarget = c + n * (r * 0.98f);
    }

    private void BuildWhaleModel(float u)
    {
        try
        {
            var rootGo = new GameObject("Mod_Whale");
            _whaleRoot = rootGo.transform;
            if (FxRoot != null) _whaleRoot.SetParent(FxRoot, true);
            _whaleMesh = AssetModels.BuildWhale(_whaleRoot, 1.9f * u);
            if (_whaleMesh == null)
            {
                var fallback = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _whaleRoot, Vector3.zero, new Vector3(1.9f, 1.5f, 3.6f) * u, new Color(0.09f, 0.14f, 0.30f, 1f));
                _whaleMesh = fallback;
            }
        }
        catch { }
    }

    private void UpdateWhale(float dt)
    {
        if (_whaleRoot == null) { _whaleState = 0; return; }
        if (!PlanetApi.GetPlanetSphere(out var c, out var r)) { CleanupWhale(); return; }
        var cam = Camera.main;
        _whaleTotal += dt;

        switch (_whaleState)
        {
            case 1:
                _whaleT += dt / Mathf.Max(0.2f, _whaleDur);
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_whaleT));
                    float mouthDist = 2.25f * _whaleU;
                    Vector3 dest = _whaleTarget + _whaleNormal * mouthDist;
                    Vector3 pos = Vector3.Lerp(_whaleFrom, dest, k);
                    _whaleBasePos = pos;
                    _whaleLunge = 0f;
                    _whaleRoot.position = pos;
                    Vector3 fwd = (c - pos).normalized;
                    Vector3 up = cam != null ? cam.transform.up : Vector3.up;
                    Quaternion targetRot = PlanetApi.LookRot(fwd, up);
                    _whaleRoot.rotation = Quaternion.Slerp(_whaleRoot.rotation, targetRot, Mathf.Clamp01(dt * 6f));
                    Status = $"Devour Whale: closing in... (bites: {_whaleBites})";
                    if (_whaleT >= 1f) { _whaleState = 2; _whaleT = 0f; _whaleBitApplied = false; _whaleBaseRot = _whaleRoot.rotation; }
                }
                break;
            case 2:
                _whaleT += dt;
                {
                    float jk = Mathf.Clamp01(_whaleT / 0.38f);
                    float lunge = Mathf.Sin(jk * Mathf.PI) * (0.75f * _whaleU);
                    _whaleLunge = lunge;
                    _whaleRoot.rotation = _whaleBaseRot * Quaternion.Euler(Mathf.Sin(jk * Mathf.PI) * 10f, 0f, 0f);
                    _whaleRoot.position = _whaleBasePos + _whaleRoot.forward * lunge;
                    if (_whaleT >= 0.38f * 0.55f && !_whaleBitApplied)
                    {
                        _whaleBitApplied = true;
                        ApplyWhaleBite();
                    }
                    if (_whaleT >= 0.55f) { _whaleState = 3; _whaleT = 0f; }
                }
                break;
            case 3:
                _whaleT += dt;
                {
                    float bk = 1f - Mathf.Clamp01(_whaleT / 0.45f);
                    _whaleRoot.position = _whaleBasePos + _whaleRoot.forward * (_whaleLunge * bk);
                    if (_whaleT >= 0.55f)
                    {
                        bool alive = PlanetApi.PlanetAlive() && _whaleBites < 160 && _whaleTotal < 75f;
                        if (alive)
                        {
                            _whaleFrom = _whaleRoot.position;
                            PickWhaleTarget(c, r, cam);
                            _whaleDur = 1.0f;
                            _whaleState = 1;
                            _whaleT = 0f;
                            _whaleBitApplied = false;
                        }
                        else
                        {
                            _whaleState = 4;
                            _whaleT = 0f;
                        }
                    }
                }
                break;
            case 4:
                _whaleT += dt;
                {
                    Vector3 away = (_whaleRoot.position - c).normalized;
                    _whaleRoot.position += (away + Vector3.up * 0.3f) * (r * 1.6f * dt);
                    Vector3 up = cam != null ? cam.transform.up : Vector3.up;
                    _whaleRoot.rotation = Quaternion.Slerp(_whaleRoot.rotation, PlanetApi.LookRot(away, up), Mathf.Clamp01(dt * 3f));
                    Status = "Devour Whale: full, leaving...";
                    if (_whaleT >= 2.5f)
                    {
                        CleanupWhale();
                        Status = "Devour Whale: tap planet to summon again";
                    }
                }
                break;
        }
    }

    private void ApplyWhaleBite()
    {
        try
        {
            if (_whaleRoot == null) return;
            _whaleBites++;
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            Vector3 mouth = _whaleRoot.position + _whaleRoot.forward * (1.35f * _whaleU) - _whaleRoot.up * (0.12f * _whaleU);
            float range = r * 0.30f;
            PlanetApi.Damage(mouth, range, 0.95f, 2.2f, true);
            for (int i = 0; i < 2; i++)
            {
                Vector3 off = UnityEngine.Random.insideUnitSphere * (range * 0.9f);
                PlanetApi.Damage(mouth + off, range * 0.8f, 0.85f, 1.8f, true);
            }
            SpawnFlash(mouth, range * 1.4f, new Color(0.9f, 0.4f, 0.5f, 0.5f), 0.35f);
            Status = $"Devour Whale: bite #{_whaleBites}!";
        }
        catch { }
    }

    private void CleanupWhale()
    {
        try
        {
            if (_whaleRoot != null) PlanetApi.Destroy(_whaleRoot.gameObject);
        }
        catch { }
        _whaleRoot = null;
        _whaleMesh = null;
        _whaleState = 0;
        _whaleT = 0f;
        _whaleBitApplied = false;
    }

    // ================================================================ 3. DUAL-VECTOR FOIL

    private int _foilPhase; // 0 none, 1 fly, 2 unfold, 3 flatten, 4 collapse, 5 done
    private float _foilT;
    private Transform _foilRoot, _foilCard;
    private Vector3 _foilNormal, _foilSpawn, _foilSurface, _foilCenter;
    private float _foilRadius, _foilU = 1f;
    private Transform _foilPlanetRoot;
    private Vector3 _foilOrigScale;
    private Quaternion _foilOrigRot;
    private bool _foilSaved;

    private GameObject _foilSnapCamGo;
    private Camera _foilSnapCam;
    private RenderTexture _foilSnapRt;
    private int _foilSnapState; // 0 none, 1 waiting, 2 captured, 3 failed
    private int _foilSnapFrames;
    private GameObject _foilDiscGo;
    private Transform _foilDisc;
    private Material _foilDiscMat;
    private LineRenderer _foilRim;
    private float _foilHoldT;
    private float _foilSparkT;
    private float _foilCollapseT;

    private void StartFoil()
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupFoil(true);
            var vox = PlanetApi.FindVoxel();
            _foilPlanetRoot = PlanetApi.GetPlanetRoot(vox);
            _foilSaved = false;
            if (_foilPlanetRoot != null)
            {
                _foilOrigScale = _foilPlanetRoot.localScale;
                _foilOrigRot = _foilPlanetRoot.rotation;
                _foilSaved = true;
            }
            _foilCenter = c;
            _foilRadius = r;
            _foilU = Mathf.Max(0.5f, r / 5f);
            var cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : c + Vector3.up * 20f;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
            _foilNormal = (camPos - c).normalized;
            _foilSurface = c + _foilNormal * (r * 1.03f);
            _foilSpawn = c + _foilNormal * (r * 2.4f) + camRight * (r * 1.6f) + camUp * (r * 0.8f);

            BuildFoilCard(_foilU);
            if (_foilRoot == null) return;
            _foilRoot.position = _foilSpawn;
            _foilRoot.rotation = PlanetApi.LookRot(_foilNormal, camUp);
            _foilPhase = 1;
            _foilT = 0f;
            _foilHoldT = 0f;
            _foilCollapseT = 0f;
            Status = "Dual-Vector Foil: launching...";
        }
        catch { }
    }

    private void BuildFoilCard(float u)
    {
        try
        {
            var rootGo = new GameObject("Mod_Foil");
            _foilRoot = rootGo.transform;
            if (FxRoot != null) _foilRoot.SetParent(FxRoot, true);
            var card = PlanetApi.CreatePrimitive(PrimitiveType.Cube, _foilRoot, Vector3.zero, new Vector3(2.2f * u, 2.2f * u, 0.08f * u), new Color(1f, 0.82f, 0.3f, 1f));
            if (card != null)
            {
                _foilCard = card.transform;
                PlanetApi.CreatePrimitive(PrimitiveType.Cube, _foilCard, new Vector3(0f, 0f, -0.6f), new Vector3(0.72f, 0.72f, 0.5f), new Color(1f, 0.97f, 0.82f, 1f));
            }
        }
        catch { }
    }

    private void StartFoilSnapshot()
    {
        _foilSnapState = 1;
        _foilSnapFrames = 0;
        try
        {
            var rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            rt.name = "Mod_FoilSnapRT";
            rt.Create();
            _foilSnapRt = rt;
            var go = new GameObject("Mod_FoilSnapCam");
            var cam = go.AddComponent<Camera>();
            var main = Camera.main;
            if (main != null)
            {
                try { cam.transform.position = main.transform.position; } catch { }
                try { cam.transform.rotation = main.transform.rotation; } catch { }
                try { cam.fieldOfView = main.fieldOfView; } catch { }
                try
                {
                    float dist = Vector3.Distance(main.transform.position, _foilCenter);
                    if (dist > _foilRadius * 1.05f)
                    {
                        float fov = 2f * Mathf.Atan(_foilRadius * 1.12f / dist) * Mathf.Rad2Deg;
                        if (fov >= 4f && fov <= 120f) cam.fieldOfView = fov;
                    }
                }
                catch { }
                try { cam.nearClipPlane = main.nearClipPlane; } catch { }
                try { cam.farClipPlane = main.farClipPlane; } catch { }
                try { cam.depth = main.depth - 2f; } catch { }
            }
            try { cam.aspect = 1f; } catch { }
            try { cam.clearFlags = CameraClearFlags.SolidColor; } catch { }
            try { cam.backgroundColor = new Color(0.02f, 0.02f, 0.04f, 1f); } catch { }
            try { cam.cullingMask = PlanetApi.GetPlanetLayerMask(); } catch { }
            try { cam.allowHDR = false; } catch { }
            try { cam.allowMSAA = false; } catch { }
            try { cam.targetTexture = rt; } catch { }
            _foilSnapCamGo = go;
            _foilSnapCam = cam;
        }
        catch
        {
            _foilSnapState = 3;
        }
    }

    private void CreateFoilDisc()
    {
        try
        {
            var go = new GameObject("Mod_Foil2D");
            if (FxRoot != null) go.transform.SetParent(FxRoot, true);
            var mesh = PlanetApi.BuildDiscMesh(64);
            if (mesh != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.mesh = mesh;
            }
            var mr = go.AddComponent<MeshRenderer>();
            try { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
            try { mr.receiveShadows = false; } catch { }
            Material mat = null;
            if (_foilSnapRt != null && _foilSnapState == 2)
                mat = PlanetApi.MakeTexturedMat(new Color(1f, 1f, 1f, 0f), _foilSnapRt);
            if (mat == null)
                mat = PlanetApi.MakeTexturedMat(new Color(1f, 1f, 1f, 0f), null);
            if (mat != null) mr.material = mat;
            _foilDiscMat = mat;
            _foilDiscGo = go;
            _foilDisc = go.transform;
            var cam = Camera.main;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            _foilDisc.position = _foilCenter;
            _foilDisc.rotation = PlanetApi.LookRot(_foilNormal, camUp);
            float s = _foilRadius * 0.85f;
            _foilDisc.localScale = new Vector3(s, s, s);

            _foilRim = PlanetApi.CreateRing(FxRoot, "Mod_FoilRim", new Color(1f, 0.85f, 0.35f, 0.85f), 0.12f * _foilU, 64);
            if (_foilRim != null)
            {
                Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
                PlanetApi.SetRingPositions(_foilRim, _foilCenter, _foilNormal, refDir, _foilRadius * 0.9f, 64);
                _foilRim.enabled = true;
            }
        }
        catch { }
    }

    private void StopFoilSnapshot()
    {
        try
        {
            if (_foilSnapCamGo != null) { PlanetApi.Destroy(_foilSnapCamGo); }
        }
        catch { }
        _foilSnapCamGo = null;
        _foilSnapCam = null;
    }

    private void ReleaseFoilSnapshot()
    {
        StopFoilSnapshot();
        try
        {
            if (_foilSnapRt != null)
            {
                try { _foilSnapRt.Release(); } catch { }
                PlanetApi.Destroy(_foilSnapRt);
            }
        }
        catch { }
        _foilSnapRt = null;
    }

    private void UpdateFoil(float dt)
    {
        if (_foilPhase == 0) return;
        if (_foilPhase == 5)
        {
            Status = "Dual-Vector Foil: tap planet to launch again";
            return;
        }
        if (_foilRoot == null) { _foilPhase = 0; return; }
        if (!PlanetApi.GetPlanetSphere(out var c, out var r))
        {
            CleanupFoil(true);
            _foilPhase = 0;
            return;
        }
        var cam = Camera.main;
        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;

        switch (_foilPhase)
        {
            case 1:
                _foilT += dt / 1.3f;
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_foilT));
                    _foilRoot.position = Vector3.Lerp(_foilSpawn, _foilSurface, k);
                    _foilRoot.Rotate(new Vector3(0f, 0f, 180f * dt), Space.Self);
                    Status = "Dual-Vector Foil: approaching planet...";
                    if (_foilT >= 1f) { _foilPhase = 2; _foilT = 0f; }
                }
                break;
            case 2:
                _foilT += dt / 0.9f;
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_foilT));
                    if (_foilCard != null)
                    {
                        Vector3 baseS = new Vector3(2.2f * _foilU, 2.2f * _foilU, 0.08f * _foilU);
                        Vector3 bigS = new Vector3(r * 6.5f, r * 6.5f, 0.06f * _foilU);
                        _foilCard.localScale = Vector3.Lerp(baseS, bigS, k);
                    }
                    _foilRoot.Rotate(new Vector3(0f, 0f, 60f * dt), Space.Self);
                    Status = "Dual-Vector Foil: unfolding 2D plane...";
                    if (_foilT >= 1f)
                    {
                        _foilPhase = 3;
                        _foilT = 0f;
                        StartFoilSnapshot();
                    }
                }
                break;
            case 3:
                _foilT += dt / 3.6f;
                {
                    if (_foilSnapState == 1)
                    {
                        _foilSnapFrames++;
                        if (_foilSnapFrames >= 2)
                        {
                            if (_foilSnapRt != null && _foilSnapRt.IsCreated())
                            {
                                _foilSnapState = 2;
                                StopFoilSnapshot();
                            }
                            else
                            {
                                _foilSnapState = 3;
                                StopFoilSnapshot();
                            }
                            CreateFoilDisc();
                            ModMain.Instance?.LoggerInstance.Msg("[Foil] snapshot " + (_foilSnapState == 2 ? "ok" : "failed"));
                        }
                    }
                    float t = Mathf.Clamp01(_foilT);
                    if (_foilPlanetRoot != null && _foilSaved)
                    {
                        Quaternion targetRot = PlanetApi.LookRot(_foilNormal, camUp);
                        float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.12f));
                        _foilPlanetRoot.rotation = Quaternion.Slerp(_foilOrigRot, targetRot, rk);
                        float fk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.08f) / 0.80f));
                        Vector3 s = _foilOrigScale;
                        float bulge = 1f + 0.10f * Mathf.Sin(fk * Mathf.PI);
                        s.x *= bulge;
                        s.y *= bulge;
                        s.z *= Mathf.Lerp(1f, 0.015f, fk);
                        _foilPlanetRoot.localScale = s;
                    }
                    if (_foilDisc != null)
                    {
                        float dk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.08f) / 0.30f));
                        float dScale = Mathf.Lerp(0.85f, 1.08f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.08f) / 0.80f)));
                        float s = _foilRadius * dScale;
                        _foilDisc.localScale = new Vector3(s, s, s);
                        if (_foilDiscMat != null)
                        {
                            var col = Color.Lerp(new Color(1f, 1f, 1f, 0f), new Color(1f, 0.98f, 0.92f, 1f), dk);
                            try { _foilDiscMat.color = col; } catch { }
                            try { if (_foilDiscMat.HasProperty("_BaseColor")) _foilDiscMat.SetColor("_BaseColor", col); } catch { }
                        }
                    }
                    if (_foilRim != null)
                    {
                        float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.08f) / 0.75f));
                        float rr = _foilRadius * Mathf.Lerp(0.6f, 1.12f, rk);
                        PlanetApi.SetRingPositions(_foilRim, _foilCenter, _foilNormal, camRight, rr, 64);
                        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 10f);
                        var rc = new Color(1f, 0.85f, 0.35f, 0.9f * rk * pulse);
                        try { _foilRim.startColor = rc; _foilRim.endColor = rc; _foilRim.startWidth = 0.14f * _foilU; _foilRim.endWidth = 0.14f * _foilU; } catch { }
                    }
                    _foilSparkT -= dt;
                    if (_foilSparkT <= 0f && t > 0.2f && t < 0.98f)
                    {
                        _foilSparkT = 0.16f;
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        Vector3 refDir = camRight;
                        Vector3 side = Vector3.Cross(_foilNormal, refDir).normalized;
                        Vector3 rimPos = _foilCenter + (refDir * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * (_foilRadius * Mathf.Lerp(0.85f, 1.1f, t));
                        SpawnFlash(rimPos, _foilRadius * 0.14f, new Color(1f, 0.88f, 0.45f, 0.8f), 0.35f);
                    }
                    Status = $"Dual-Vector Foil: flattening {Mathf.RoundToInt(t * 100f)}%";
                    if (_foilT >= 1f)
                    {
                        _foilPhase = 4;
                        _foilT = 0f;
                        _foilHoldT = 0f;
                        _foilCollapseT = 0f;
                        SpawnFlash(_foilCenter, _foilRadius * 1.6f, new Color(1f, 0.9f, 0.55f, 0.55f), 0.7f);
                        Status = "Dual-Vector Foil: 2D picture formed";
                    }
                }
                break;
            case 4:
                {
                    if (_foilHoldT < 1.1f)
                    {
                        _foilHoldT += dt;
                        if (_foilDisc != null)
                        {
                            float s = _foilRadius * (1.08f + 0.02f * Mathf.Sin(Time.time * 5f));
                            _foilDisc.localScale = new Vector3(s, s, s);
                            try { _foilDisc.Rotate(new Vector3(0f, 0f, 8f * dt), Space.Self); } catch { }
                        }
                        if (_foilRim != null)
                        {
                            PlanetApi.SetRingPositions(_foilRim, _foilCenter, _foilNormal, camRight, _foilRadius * (1.12f + 0.015f * Mathf.Sin(Time.time * 6f)), 64);
                            var rc = new Color(1f, 0.86f, 0.4f, 0.55f + 0.35f * Mathf.Sin(Time.time * 6f));
                            try { _foilRim.startColor = rc; _foilRim.endColor = rc; } catch { }
                        }
                        Status = "Dual-Vector Foil: 2D picture formed";
                    }
                    else
                    {
                        _foilCollapseT += dt / 1.3f;
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_foilCollapseT));
                        if (_foilDisc != null)
                        {
                            float s = _foilRadius * 1.08f * (1f - t);
                            _foilDisc.localScale = new Vector3(Mathf.Max(0.0001f, s), Mathf.Max(0.0001f, s), Mathf.Max(0.0001f, s));
                            try { _foilDisc.Rotate(new Vector3(0f, 0f, (160f + 640f * t) * dt), Space.Self); } catch { }
                            if (_foilDiscMat != null)
                            {
                                var col = Color.Lerp(new Color(1f, 0.98f, 0.92f, 1f), new Color(1f, 0.85f, 0.4f, 0f), t);
                                try { _foilDiscMat.color = col; } catch { }
                                try { if (_foilDiscMat.HasProperty("_BaseColor")) _foilDiscMat.SetColor("_BaseColor", col); } catch { }
                            }
                        }
                        if (_foilRim != null)
                        {
                            PlanetApi.SetRingPositions(_foilRim, _foilCenter, _foilNormal, camRight, _foilRadius * 1.12f * (1f - t), 64);
                            var rc = new Color(1f, 0.86f, 0.4f, 0.85f * (1f - t));
                            try { _foilRim.startColor = rc; _foilRim.endColor = rc; } catch { }
                        }
                        _foilSparkT -= dt;
                        if (_foilSparkT <= 0f && t < 0.9f)
                        {
                            _foilSparkT = 0.12f;
                            Vector3 p = _foilCenter + UnityEngine.Random.insideUnitSphere * (_foilRadius * 0.9f * (1f - t));
                            SpawnFlash(p, _foilRadius * 0.12f, new Color(1f, 0.9f, 0.5f, 0.85f), 0.3f);
                        }
                        Status = $"Dual-Vector Foil: collapsing {Mathf.RoundToInt(t * 100f)}%";
                        if (_foilCollapseT >= 1f)
                        {
                            var ctr = _foilCenter;
                            var rad = _foilRadius;
                            SpawnFlash(ctr, rad * 3.2f, new Color(1f, 0.9f, 0.55f, 0.75f), 1.1f);
                            for (int i = 0; i < 8; i++)
                                PlanetApi.Damage(ctr + UnityEngine.Random.insideUnitSphere * (rad * 0.5f), rad * 1.3f, 1f, 4f, true);
                            PlanetApi.Damage(ctr, rad * 3f, 1f, 6f, true);
                            RestoreFoilPlanet();
                            ReleaseFoilSnapshot();
                            if (_foilDiscGo != null) { PlanetApi.Destroy(_foilDiscGo); _foilDiscGo = null; _foilDisc = null; _foilDiscMat = null; }
                            if (_foilRim != null) { PlanetApi.Destroy(_foilRim.gameObject); _foilRim = null; }
                            if (_foilRoot != null) PlanetApi.Destroy(_foilRoot.gameObject);
                            _foilRoot = null;
                            _foilCard = null;
                            _foilPhase = 5;
                            Status = "Dual-Vector Foil: planet collapsed to zero";
                        }
                    }
                }
                break;
        }
    }

    private void RestoreFoilPlanet()
    {
        try
        {
            if (_foilSaved && _foilPlanetRoot != null)
            {
                _foilPlanetRoot.localScale = _foilOrigScale;
                _foilPlanetRoot.rotation = _foilOrigRot;
            }
        }
        catch { }
        _foilSaved = false;
    }

    private void CleanupFoil(bool restorePlanet)
    {
        if (restorePlanet) RestoreFoilPlanet();
        try
        {
            if (_foilRoot != null) PlanetApi.Destroy(_foilRoot.gameObject);
            if (_foilDiscGo != null) PlanetApi.Destroy(_foilDiscGo);
            if (_foilRim != null) PlanetApi.Destroy(_foilRim.gameObject);
        }
        catch { }
        ReleaseFoilSnapshot();
        _foilRoot = null;
        _foilCard = null;
        _foilPlanetRoot = null;
        _foilDiscGo = null;
        _foilDisc = null;
        _foilDiscMat = null;
        _foilRim = null;
        _foilSnapState = 0;
        _foilSnapFrames = 0;
        _foilPhase = 0;
        _foilT = 0f;
        _foilHoldT = 0f;
        _foilCollapseT = 0f;
    }

    // ================================================================ 4. DROPLET

    private Transform _dropRoot;
    private LineRenderer _dropTrail;
    private int _dropState; // 0 none, 1 moving, 2 leaving
    private int _dropHitsLeft;
    private Vector3 _dropDir, _dropCenter;
    private Vector3 _dropTarget;
    private bool _dropHasTarget;
    private bool _dropInside;
    private float _dropRadius, _dropU = 1f;
    private float _dropHitCooldown;
    private float _dropLeaveT;
    private float _dropTrailTick;

    private void StartDroplet()
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupDroplet();
            _dropCenter = c;
            _dropRadius = r;
            _dropU = Mathf.Max(0.5f, r / 5f);
            _dropHitsLeft = Mathf.Clamp(DropletCount, 1, 100);
            var cam = Camera.main;
            Vector3 dir;
            if (cam != null)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                dir = (cam.transform.right * Mathf.Cos(a) + cam.transform.up * Mathf.Sin(a)).normalized;
            }
            else
            {
                dir = new Vector3(1f, 0.35f, 0f).normalized;
            }
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.right;
            _dropDir = dir;
            _dropHasTarget = false;
            _dropInside = false;
            float startDist = r * 3.2f;
            Vector3 pos = c - dir * startDist;

            BuildDroplet(_dropU);
            if (_dropRoot == null) return;
            _dropRoot.position = pos;
            _dropRoot.rotation = PlanetApi.LookRot(dir, Vector3.up);
            _dropState = 1;
            _dropHitCooldown = 0f;
            _dropLeaveT = 0f;
            _dropTrailTick = 0f;
            Status = $"Trisolaris Droplet: {_dropHitsLeft} hits left, speed x{Mathf.Clamp(DropletSpeed, 0.25f, 3f):F1}";
        }
        catch { }
    }

    private void BuildDroplet(float u)
    {
        try
        {
            var rootGo = new GameObject("Mod_Droplet");
            _dropRoot = rootGo.transform;
            if (FxRoot != null) _dropRoot.SetParent(FxRoot, true);
            var silver = new Color(0.82f, 0.88f, 0.95f, 1f);
            var glow = new Color(0.45f, 0.75f, 1f, 0.9f);
            PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _dropRoot, Vector3.zero, new Vector3(0.34f, 0.34f, 0.62f) * u, silver);
            PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _dropRoot, new Vector3(0f, 0f, 0.3f) * u, new Vector3(0.24f, 0.24f, 0.34f) * u, new Color(0.95f, 0.98f, 1f, 1f));
            PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _dropRoot, new Vector3(0f, 0f, -0.1f) * u, new Vector3(0.5f, 0.5f, 0.5f) * u, new Color(0.4f, 0.7f, 1f, 0.25f));
            _dropTrail = PlanetApi.CreateBeam(FxRoot, "Mod_DropletTrail", glow, 0.16f * u);
        }
        catch { }
    }

    private void UpdateDroplet(float dt)
    {
        if (_dropRoot == null) { _dropState = 0; return; }
        if (_dropState == 2)
        {
            _dropLeaveT += dt;
            Vector3 away = _dropDir;
            _dropRoot.position += away * (_dropRadius * 6f * dt);
            if (_dropTrail != null) _dropTrail.enabled = false;
            Status = "Trisolaris Droplet: done, leaving";
            if (_dropLeaveT >= 1.2f)
            {
                CleanupDroplet();
                Status = "Trisolaris Droplet: tap planet to launch again";
            }
            return;
        }
        if (!PlanetApi.GetPlanetSphere(out var c, out var r)) { CleanupDroplet(); return; }
        _dropCenter = c;
        _dropRadius = r;

        float speedMul = Mathf.Clamp(DropletSpeed, 0.25f, 3.0f);
        float speed = _dropRadius * 5.0f * speedMul;
        Vector3 pos = _dropRoot.position;
        float distNow = (pos - c).magnitude;

        if (_dropHasTarget)
        {
            Vector3 desired = _dropTarget - pos;
            if (desired.sqrMagnitude < 1e-4f)
            {
                _dropHasTarget = false;
            }
            else
            {
                desired = desired.normalized;
                _dropDir = Vector3.RotateTowards(_dropDir, desired, 4.6f * dt, 0f);
                if (_dropDir.sqrMagnitude < 0.01f) _dropDir = desired;
                _dropDir = _dropDir.normalized;
                if ((_dropTarget - pos).magnitude < _dropRadius * 0.25f) _dropHasTarget = false;
            }
        }
        else if (!_dropInside && distNow > _dropRadius * 2.7f)
        {
            Vector3 desired = (c - pos).normalized;
            _dropDir = Vector3.RotateTowards(_dropDir, desired, 2.6f * dt, 0f);
            if (_dropDir.sqrMagnitude < 0.01f) _dropDir = desired;
            _dropDir = _dropDir.normalized;
        }

        Vector3 prev = pos;
        Vector3 next = prev + _dropDir * (speed * dt);
        float distNext = (next - c).magnitude;

        if (!_dropInside && distNext <= _dropRadius * 1.02f)
        {
            _dropInside = true;
        }
        else if (_dropInside && distNext > _dropRadius * 1.12f)
        {
            _dropInside = false;
            if (_dropHitsLeft > 0)
            {
                Vector3 outDir = (next - c).normalized;
                Vector3 rnd = UnityEngine.Random.onUnitSphere;
                Vector3 perp = rnd - outDir * Vector3.Dot(rnd, outDir);
                if (perp.sqrMagnitude < 0.01f) perp = Vector3.Cross(outDir, Vector3.up);
                if (perp.sqrMagnitude < 0.01f) perp = Vector3.Cross(outDir, Vector3.right);
                perp = perp.normalized;
                float ang = UnityEngine.Random.Range(65f, 150f);
                Vector3 aimDir = Quaternion.AngleAxis(ang, perp) * outDir;
                _dropTarget = c + aimDir * (_dropRadius * 0.5f);
                _dropHasTarget = true;
            }
        }

        float alongPrev = Vector3.Dot(prev - c, _dropDir);
        float alongNext = Vector3.Dot(next - c, _dropDir);
        if (alongPrev < 0f && alongNext >= 0f && _dropHitsLeft > 0)
        {
            _dropHitsLeft--;
            SpawnFlash(c, r * 0.9f, new Color(0.6f, 0.85f, 1f, 0.5f), 0.3f);
            if (_dropHitsLeft <= 0)
            {
                _dropState = 2;
                _dropLeaveT = 0f;
                _dropRoot.position = next;
                _dropRoot.rotation = PlanetApi.LookRot(_dropDir, Vector3.up);
                if (_dropTrail != null) _dropTrail.enabled = false;
                Status = "Trisolaris Droplet: complete";
                return;
            }
        }

        _dropRoot.position = next;
        _dropRoot.rotation = PlanetApi.LookRot(_dropDir, Vector3.up);

        _dropHitCooldown -= dt;
        if (distNext <= _dropRadius * 1.05f && _dropHitCooldown <= 0f)
        {
            _dropHitCooldown = 0.05f;
            PlanetApi.Damage(next, _dropRadius * 0.24f, 0.9f, 2.5f, true);
        }

        if (_dropTrail != null)
        {
            _dropTrail.enabled = true;
            _dropTrail.SetPosition(0, next);
            _dropTrail.SetPosition(1, next - _dropDir * (_dropRadius * 0.9f));
        }
        Status = $"Trisolaris Droplet: {_dropHitsLeft} hits left, speed x{speedMul:F1}";
    }

    private void CleanupDroplet()
    {
        try
        {
            if (_dropRoot != null) PlanetApi.Destroy(_dropRoot.gameObject);
            if (_dropTrail != null) PlanetApi.Destroy(_dropTrail.gameObject);
        }
        catch { }
        _dropRoot = null;
        _dropTrail = null;
        _dropState = 0;
        _dropHasTarget = false;
        _dropInside = false;
    }

    // ================================================================ 5. DEATH STAR

    private Transform _dsRoot, _dsModelRoot, _dsMeshRoot;
    private LineRenderer _dsBeam, _dsBeamGlow;
    private Material _dsDishMat;
    private int _dsState; // 0 none, 1 idle, 2 charge, 3 fire, 4 cool
    private float _dsT, _dsFireTick;
    private Vector3 _dsAim;
    private float _dsU = 1f;

    private void StartDeathStar()
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupDeathStar();
            _dsU = Mathf.Max(0.5f, r / 5f);
            var cam = Camera.main;
            Vector3 dir;
            if (cam != null)
                dir = (-cam.transform.right * 1.0f + cam.transform.up * 0.85f - cam.transform.forward * 0.25f).normalized;
            else
                dir = new Vector3(-1f, 0.8f, -0.2f).normalized;
            Vector3 pos = c + dir * (r * 3.4f);

            BuildDeathStar(_dsU);
            if (_dsRoot == null) return;
            _dsRoot.position = pos;
            _dsRoot.rotation = PlanetApi.LookRot((c - pos).normalized, Vector3.up);
            _dsState = 1;
            _dsT = 0f;
            _dsAim = c;
            Status = "Death Star: tap planet to fire the beam";
        }
        catch { }
    }

    private void BuildDeathStar(float u)
    {
        try
        {
            var rootGo = new GameObject("Mod_DeathStar");
            _dsRoot = rootGo.transform;
            if (FxRoot != null) _dsRoot.SetParent(FxRoot, true);
            var modelGo = new GameObject("Model");
            _dsModelRoot = modelGo.transform;
            _dsModelRoot.SetParent(_dsRoot, false);

            var mesh = AssetModels.BuildDeathStar(_dsModelRoot, 2.1f * u);
            if (mesh != null)
            {
                _dsMeshRoot = mesh.transform;
            }
            else
            {
                var hull = new Color(0.55f, 0.58f, 0.62f, 1f);
                var dark = new Color(0.25f, 0.27f, 0.30f, 1f);
                PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _dsModelRoot, Vector3.zero, new Vector3(4.2f, 4.2f, 4.2f) * u, hull);
                PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, _dsModelRoot, Vector3.zero, new Vector3(4.55f, 0.05f, 4.55f) * u, dark);
                var dish = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _dsModelRoot, new Vector3(0f, 0f, 1.72f) * u, new Vector3(1.7f, 1.7f, 0.35f) * u, new Color(0.18f, 0.2f, 0.24f, 1f));
                if (dish != null) dish.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            var glow = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _dsRoot, new Vector3(0f, 0f, 1.92f * u), new Vector3(0.42f, 0.42f, 0.42f) * u, new Color(0.3f, 1f, 0.45f, 1f));
            if (glow != null)
            {
                var rr = glow.GetComponent<Renderer>();
                if (rr != null) _dsDishMat = rr.material;
            }
        }
        catch { }
    }

    private void UpdateDeathStar(float dt)
    {
        if (_dsRoot == null) { _dsState = 0; return; }
        if (!PlanetApi.GetPlanetSphere(out var c, out var r)) { CleanupDeathStar(); return; }
        if (_dsModelRoot != null)
        {
            try { _dsModelRoot.Rotate(new Vector3(0f, 0f, 7f * dt), Space.Self); } catch { }
        }
        var cam = Camera.main;
        switch (_dsState)
        {
            case 1:
                {
                    Vector3 fwd = (c - _dsRoot.position).normalized;
                    _dsRoot.rotation = Quaternion.Slerp(_dsRoot.rotation, PlanetApi.LookRot(fwd, Vector3.up), Mathf.Clamp01(dt * 2f));
                    Status = "Death Star: tap planet to fire the beam";
                }
                break;
            case 2:
                _dsT += dt;
                {
                    float k = Mathf.Clamp01(_dsT / 1.6f);
                    if (_dsDishMat != null)
                    {
                        try { _dsDishMat.color = Color.Lerp(new Color(0.3f, 1f, 0.45f, 1f), new Color(1f, 0.15f, 0.1f, 1f), k); } catch { }
                    }
                    Status = $"Death Star: charging {Mathf.RoundToInt(k * 100f)}%";
                    if (_dsT >= 1.6f)
                    {
                        _dsState = 3;
                        _dsT = 0f;
                        _dsFireTick = 0f;
                        Status = "Death Star: FIRING!";
                    }
                }
                break;
            case 3:
                _dsT += dt;
                _dsFireTick += dt;
                {
                    Vector3 origin = _dsRoot.position + _dsRoot.forward * (2.05f * _dsU);
                    Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                    Vector3 aim = c + Vector3.up * (Mathf.Sin(_dsT * 1.2f) * r * 0.55f) + right * (Mathf.Cos(_dsT * 0.9f) * r * 0.3f);
                    Vector3 dir = (aim - origin).normalized;
                    float len = Vector3.Distance(origin, aim) + r * 2.6f;
                    Vector3 end = origin + dir * len;
                    ShowDsBeam(origin, end);
                    if (_dsFireTick >= 0.08f)
                    {
                        _dsFireTick = 0f;
                        for (float d = 0f; d <= len; d += r * 0.3f)
                        {
                            Vector3 p = origin + dir * d;
                            if ((p - c).magnitude <= r * 1.05f)
                                PlanetApi.Damage(p, r * 0.28f, 0.95f, 2.8f, true);
                        }
                    }
                    Status = "Death Star: beam cutting through!";
                    if (_dsT >= 3.0f)
                    {
                        HideDsBeam();
                        if (_dsDishMat != null)
                        {
                            try { _dsDishMat.color = new Color(0.3f, 1f, 0.45f, 1f); } catch { }
                        }
                        _dsState = 4;
                        _dsT = 0f;
                        Status = "Death Star: tap planet to fire again";
                    }
                }
                break;
            case 4:
                _dsState = 1;
                break;
        }
    }

    private void ShowDsBeam(Vector3 origin, Vector3 end)
    {
        try
        {
            if (_dsBeam == null)
            {
                _dsBeam = PlanetApi.CreateBeam(FxRoot, "Mod_DsBeamCore", new Color(1f, 0.35f, 0.22f, 1f), 0.5f);
                _dsBeamGlow = PlanetApi.CreateBeam(FxRoot, "Mod_DsBeamGlow", new Color(1f, 0.08f, 0.05f, 0.45f), 2.0f);
            }
            if (_dsBeam == null) return;
            float u = _dsU;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 30f);
            _dsBeam.enabled = true;
            _dsBeam.startWidth = 0.45f * u * pulse;
            _dsBeam.endWidth = 0.35f * u * pulse;
            _dsBeam.SetPosition(0, origin);
            _dsBeam.SetPosition(1, end);
            if (_dsBeamGlow != null)
            {
                _dsBeamGlow.enabled = true;
                _dsBeamGlow.startWidth = 1.7f * u * pulse;
                _dsBeamGlow.endWidth = 1.3f * u * pulse;
                _dsBeamGlow.SetPosition(0, origin);
                _dsBeamGlow.SetPosition(1, end);
            }
        }
        catch { }
    }

    private void HideDsBeam()
    {
        try
        {
            if (_dsBeam != null) _dsBeam.enabled = false;
            if (_dsBeamGlow != null) _dsBeamGlow.enabled = false;
        }
        catch { }
    }

    private void CleanupDeathStar()
    {
        HideDsBeam();
        try
        {
            if (_dsRoot != null) PlanetApi.Destroy(_dsRoot.gameObject);
        }
        catch { }
        _dsRoot = null;
        _dsModelRoot = null;
        _dsMeshRoot = null;
        _dsBeam = null;
        _dsBeamGlow = null;
        _dsDishMat = null;
        _dsState = 0;
        _dsT = 0f;
    }

    // ================================================================ 6. MAGIC SPELLS

    private int _spellState; // 0 idle, 1 casting
    private float _spellT;
    private float _spellDur;
    private Vector3 _spellPos, _spellCenter, _spellNormal;
    private float _spellR, _spellU = 1f;
    private GameObject _spellProj;
    private LineRenderer _spellRing, _spellRing2;
    private readonly List<GameObject> _spellPillars = new List<GameObject>();
    private readonly List<Vector3> _spellPillarBase = new List<Vector3>();
    private GameObject[] _meteorGos;
    private Vector3[] _meteorFrom;
    private Vector3[] _meteorTo;
    private float[] _meteorT;
    private bool[] _meteorHit;
    private Vector3[] _chainPts;
    private float _spellTick;
    private int _spellIndex;
    private int _spellTotal;

    private void CleanupSpell()
    {
        try { if (_spellProj != null) PlanetApi.Destroy(_spellProj); } catch { }
        _spellProj = null;
        try { if (_spellRing != null) PlanetApi.Destroy(_spellRing.gameObject); } catch { }
        try { if (_spellRing2 != null) PlanetApi.Destroy(_spellRing2.gameObject); } catch { }
        _spellRing = null;
        _spellRing2 = null;
        try { foreach (var g in _spellPillars) if (g != null) PlanetApi.Destroy(g); } catch { }
        _spellPillars.Clear();
        _spellPillarBase.Clear();
        _meteorHit0 = false;
        if (_meteorGos != null)
        {
            for (int i = 0; i < _meteorGos.Length; i++)
                try { if (_meteorGos[i] != null) PlanetApi.Destroy(_meteorGos[i]); } catch { }
        }
        _meteorGos = null;
        _meteorFrom = null;
        _meteorTo = null;
        _meteorT = null;
        _meteorHit = null;
        _chainPts = null;
        _spellState = 0;
        _spellT = 0f;
        _spellIndex = 0;
        _spellTotal = 0;
        _spellTick = 0f;
    }

    private void CastSpell(Vector3 hitPos)
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupSpell();
            _spellPos = hitPos;
            _spellCenter = c;
            _spellR = r;
            _spellU = Mathf.Max(0.5f, r / 5f);
            _spellNormal = (hitPos - c).normalized;
            if (_spellNormal.sqrMagnitude < 0.01f) _spellNormal = Vector3.up;
            _spellState = 1;
            _spellT = 0f;
            _spellTick = 0f;
            _spellIndex = 0;
            _spellTotal = 0;

            switch (ActiveSpell)
            {
                case MagicSpell.Fireball: StartFireball(); break;
                case MagicSpell.Lightning: CastLightningBolt(); break;
                case MagicSpell.ChainLightning: StartChainLightning(); break;
                case MagicSpell.MeteorShower: StartMeteorShower(); break;
                case MagicSpell.Inferno: StartInferno(); break;
                case MagicSpell.FrostRing: StartFrostRing(); break;
                case MagicSpell.DeathRipple: StartDeathRipple(); break;
                case MagicSpell.Armageddon: StartArmageddon(); break;
            }
        }
        catch { }
    }

    private Vector3 SkyAbove(Vector3 point, float height, float sideOffset)
    {
        var cam = Camera.main;
        Vector3 up = cam != null ? cam.transform.up : Vector3.up;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        return point + up * height + right * sideOffset;
    }

    private void StartFireball()
    {
        try
        {
            _spellDur = 0.95f;
            _meteorHit0 = false;
            var go = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _spellPos, new Vector3(0.5f, 0.5f, 0.5f) * _spellU, new Color(1f, 0.55f, 0.15f, 1f));
            _spellProj = go;
            if (go != null) go.transform.position = SkyAbove(_spellPos, _spellR * 2.2f, -_spellR * 1.4f);
            Status = "Fireball: incoming!";
        }
        catch { }
    }

    private void CastLightningBolt()
    {
        try
        {
            _spellDur = 0.5f;
            Vector3 top = SkyAbove(_spellPos, _spellR * 2.6f, 0f);
            var pts = BuildJagged(top, _spellPos, 10, _spellR * 0.16f);
            SpawnLine(pts, new Color(0.75f, 0.92f, 1f, 1f), 0.22f * _spellU, 0.38f, true);
            var pts2 = BuildJagged(top, _spellPos, 8, _spellR * 0.1f);
            SpawnLine(pts2, new Color(0.55f, 0.8f, 1f, 0.8f), 0.4f * _spellU, 0.3f, true);
            SpawnFlash(_spellPos, _spellR * 0.55f, new Color(0.8f, 0.95f, 1f, 0.85f), 0.35f);
            PlanetApi.Damage(_spellPos, _spellR * 0.30f, 1f, 3.0f, true);
            PlanetApi.Damage(_spellPos + UnityEngine.Random.insideUnitSphere * (_spellR * 0.12f), _spellR * 0.2f, 0.9f, 2.2f, true);
            Status = "Lightning Bolt!";
        }
        catch { }
    }

    private void StartChainLightning()
    {
        try
        {
            _spellDur = 1.1f;
            int n = 6;
            _chainPts = new Vector3[n];
            _chainPts[0] = _spellPos;
            for (int i = 1; i < n; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                _chainPts[i] = _spellCenter + d * (_spellR * (0.95f + 0.05f * UnityEngine.Random.value));
            }
            Vector3 top = SkyAbove(_spellPos, _spellR * 2.6f, 0f);
            SpawnLine(BuildJagged(top, _spellPos, 10, _spellR * 0.16f), new Color(0.7f, 0.9f, 1f, 1f), 0.22f * _spellU, 0.4f, true);
            SpawnFlash(_spellPos, _spellR * 0.5f, new Color(0.75f, 0.92f, 1f, 0.85f), 0.35f);
            PlanetApi.Damage(_spellPos, _spellR * 0.26f, 1f, 2.8f, true);
            _spellIndex = 1;
            _spellTick = 0.1f;
            _spellTotal = n;
            Status = "Chain Lightning!";
        }
        catch { }
    }

    private void StartMeteorShower()
    {
        try
        {
            int n = 8;
            _spellDur = n * 0.24f + 0.7f;
            _meteorGos = new GameObject[n];
            _meteorFrom = new Vector3[n];
            _meteorTo = new Vector3[n];
            _meteorT = new float[n];
            _meteorHit = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                _meteorTo[i] = _spellCenter + d * (_spellR * 0.98f);
                _meteorFrom[i] = SkyAbove(_meteorTo[i], _spellR * 3.2f, UnityEngine.Random.Range(-1.5f, 1.5f) * _spellR);
                _meteorT[i] = -i * 0.24f;
            }
            _spellIndex = 0;
            Status = "Meteor Shower!";
        }
        catch { }
    }

    private void StartInferno()
    {
        try
        {
            _spellDur = 1.5f;
            _spellRing = PlanetApi.CreateRing(FxRoot, "Mod_InfernoRing", new Color(1f, 0.5f, 0.15f, 0.9f), 0.4f * _spellU, 48);
            if (_spellRing != null)
            {
                var cam = Camera.main;
                Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
                PlanetApi.SetRingPositions(_spellRing, _spellPos + _spellNormal * (0.05f * _spellR), _spellNormal, refDir, _spellR * 0.2f, 48);
            }
            var cam2 = Camera.main;
            Vector3 right = cam2 != null ? cam2.transform.right : Vector3.right;
            Vector3 fwd = cam2 != null ? cam2.transform.forward : Vector3.forward;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion pillarRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            _spellPillarBase.Clear();
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Vector3 off = (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * (_spellR * 0.35f);
                Vector3 basePos = _spellPos + off;
                var p = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.22f, 0.05f, 0.22f) * _spellU, new Color(1f, 0.45f, 0.1f, 0.85f));
                if (p != null)
                {
                    p.transform.position = basePos;
                    p.transform.rotation = pillarRot;
                    _spellPillars.Add(p);
                    _spellPillarBase.Add(basePos);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.8f, new Color(1f, 0.5f, 0.15f, 0.75f), 0.5f);
            Status = "Inferno!";
        }
        catch { }
    }

    private void StartFrostRing()
    {
        try
        {
            _spellDur = 1.1f;
            _spellRing = PlanetApi.CreateRing(FxRoot, "Mod_FrostRing", new Color(0.65f, 0.92f, 1f, 0.95f), 0.3f * _spellU, 48);
            _spellRing2 = PlanetApi.CreateRing(FxRoot, "Mod_FrostRing2", new Color(0.9f, 0.98f, 1f, 0.8f), 0.14f * _spellU, 48);
            var cam = Camera.main;
            Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
            refDir = refDir - _spellNormal * Vector3.Dot(refDir, _spellNormal);
            if (refDir.sqrMagnitude < 0.01f) refDir = Vector3.Cross(_spellNormal, Vector3.up);
            if (refDir.sqrMagnitude < 0.01f) refDir = Vector3.Cross(_spellNormal, Vector3.right);
            refDir = refDir.normalized;
            Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
            Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
            if (_spellRing != null) PlanetApi.SetRingPositions(_spellRing, planeCenter, _spellNormal, refDir, 0.1f * _spellR, 48);
            if (_spellRing2 != null) PlanetApi.SetRingPositions(_spellRing2, planeCenter, _spellNormal, refDir, 0.1f * _spellR, 48);
            SpawnFlash(_spellPos, _spellR * 0.5f, new Color(0.7f, 0.94f, 1f, 0.8f), 0.4f);
            PlanetApi.Damage(_spellPos, _spellR * 0.28f, 1f, 2.4f, true);
            Status = "Frost Ring!";
        }
        catch { }
    }

    private void StartDeathRipple()
    {
        try
        {
            _spellDur = 1.6f;
            _spellRing = PlanetApi.CreateRing(FxRoot, "Mod_DeathRing", new Color(0.55f, 0.25f, 0.85f, 0.95f), 0.34f * _spellU, 48);
            _spellRing2 = PlanetApi.CreateRing(FxRoot, "Mod_DeathRing2", new Color(0.3f, 0.1f, 0.5f, 0.8f), 0.18f * _spellU, 48);
            var cam = Camera.main;
            Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
            refDir = refDir - _spellNormal * Vector3.Dot(refDir, _spellNormal);
            if (refDir.sqrMagnitude < 0.01f) refDir = Vector3.Cross(_spellNormal, Vector3.up);
            if (refDir.sqrMagnitude < 0.01f) refDir = Vector3.Cross(_spellNormal, Vector3.right);
            refDir = refDir.normalized;
            Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
            if (_spellRing != null) PlanetApi.SetRingPositions(_spellRing, planeCenter, _spellNormal, refDir, 0.1f * _spellR, 48);
            if (_spellRing2 != null) PlanetApi.SetRingPositions(_spellRing2, planeCenter, _spellNormal, refDir, 0.1f * _spellR, 48);
            SpawnFlash(_spellPos, _spellR * 0.55f, new Color(0.5f, 0.2f, 0.85f, 0.75f), 0.5f);
            PlanetApi.Damage(_spellPos, _spellR * 0.25f, 1f, 2.2f, true);
            Status = "Death Ripple!";
        }
        catch { }
    }

    private void StartArmageddon()
    {
        try
        {
            _spellDur = 2.8f;
            _spellIndex = 0;
            _spellTotal = 10;
            _spellTick = 0f;
            Status = "Armageddon!";
        }
        catch { }
    }

    private void UpdateSpell(float dt)
    {
        if (_spellState == 0) return;
        if (!PlanetApi.GetPlanetSphere(out var c, out var r)) { CleanupSpell(); return; }
        _spellCenter = c;
        _spellR = r;
        _spellT += dt;
        switch (ActiveSpell)
        {
            case MagicSpell.Fireball: UpdateFireball(dt); break;
            case MagicSpell.Lightning: UpdateSimpleSpell(dt); break;
            case MagicSpell.ChainLightning: UpdateChainLightning(dt); break;
            case MagicSpell.MeteorShower: UpdateMeteorShower(dt); break;
            case MagicSpell.Inferno: UpdateInferno(dt); break;
            case MagicSpell.FrostRing: UpdateExpandingRing(dt, true); break;
            case MagicSpell.DeathRipple: UpdateExpandingRing(dt, false); break;
            case MagicSpell.Armageddon: UpdateArmageddon(dt); break;
        }
    }

    private void UpdateSimpleSpell(float dt)
    {
        if (_spellT >= _spellDur)
        {
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private void UpdateFireball(float dt)
    {
        float fly = 0.45f;
        if (_spellT < fly)
        {
            if (_spellProj != null)
            {
                Vector3 from = SkyAbove(_spellPos, _spellR * 2.2f, -_spellR * 1.4f);
                float k = Mathf.Clamp01(_spellT / fly);
                Vector3 p = Vector3.Lerp(from, _spellPos, k * k);
                p += (Camera.main != null ? Camera.main.transform.up : Vector3.up) * (Mathf.Sin(k * Mathf.PI) * _spellR * 0.25f);
                _spellProj.transform.position = p;
                float s = (0.5f + 0.1f * Mathf.Sin(Time.time * 30f)) * _spellU;
                _spellProj.transform.localScale = new Vector3(s, s, s);
                _spellTick -= dt;
                if (_spellTick <= 0f)
                {
                    _spellTick = 0.05f;
                    SpawnFlash(p, _spellR * 0.22f, new Color(1f, 0.6f, 0.2f, 0.8f), 0.3f);
                }
            }
            Status = "Fireball: incoming!";
            return;
        }
        if (_spellProj != null) { PlanetApi.Destroy(_spellProj); _spellProj = null; }
        if (!_meteorHit0)
        {
            _meteorHit0 = true;
            SpawnFlash(_spellPos, _spellR * 0.8f, new Color(1f, 0.65f, 0.2f, 0.85f), 0.6f);
            SpawnFlash(_spellPos, _spellR * 0.45f, new Color(1f, 0.9f, 0.5f, 0.9f), 0.4f);
            PlanetApi.Damage(_spellPos, _spellR * 0.42f, 1f, 3.2f, true);
            for (int i = 0; i < 5; i++)
            {
                Vector3 off = UnityEngine.Random.insideUnitSphere * (_spellR * 0.3f);
                PlanetApi.Damage(_spellPos + off, _spellR * 0.26f, 0.9f, 2.2f, true);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 off = UnityEngine.Random.onUnitSphere * (_spellR * 0.22f);
                SpawnFlash(_spellPos + off, _spellR * 0.3f, new Color(1f, 0.45f, 0.12f, 0.7f), 0.7f + i * 0.15f);
            }
            Status = "Fireball: BOOM!";
        }
        if (_spellT >= _spellDur)
        {
            _meteorHit0 = false;
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private bool _meteorHit0;

    private void UpdateChainLightning(float dt)
    {
        if (_spellIndex > 0 && _spellIndex < _spellTotal && _chainPts != null)
        {
            _spellTick -= dt;
            if (_spellTick <= 0f)
            {
                _spellTick = 0.1f;
                Vector3 a = _chainPts[_spellIndex - 1];
                Vector3 b = _chainPts[_spellIndex];
                SpawnLine(BuildJagged(a, b, 6, _spellR * 0.14f), new Color(0.75f, 0.92f, 1f, 1f), 0.18f * _spellU, 0.32f, true);
                SpawnFlash(b, _spellR * 0.38f, new Color(0.8f, 0.95f, 1f, 0.85f), 0.3f);
                PlanetApi.Damage(b, _spellR * 0.22f, 1f, 2.4f, true);
                _spellIndex++;
            }
        }
        if (_spellT >= _spellDur)
        {
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private void UpdateMeteorShower(float dt)
    {
        if (_meteorGos == null) { CleanupSpell(); return; }
        int n = _meteorGos.Length;
        for (int i = 0; i < n; i++)
        {
            _meteorT[i] += dt;
            if (_meteorT[i] < 0f) continue;
            if (!_meteorHit[i])
            {
                float k = Mathf.Clamp01(_meteorT[i] / 0.55f);
                if (_meteorGos[i] == null)
                {
                    _meteorGos[i] = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _meteorFrom[i], new Vector3(0.36f, 0.36f, 0.36f) * _spellU, new Color(1f, 0.55f, 0.2f, 1f));
                }
                if (_meteorGos[i] != null)
                {
                    Vector3 p = Vector3.Lerp(_meteorFrom[i], _meteorTo[i], k * k);
                    _meteorGos[i].transform.position = p;
                    float s = (0.36f + 0.08f * Mathf.Sin(Time.time * 26f + i)) * _spellU;
                    _meteorGos[i].transform.localScale = new Vector3(s, s, s);
                }
                if (k >= 1f)
                {
                    _meteorHit[i] = true;
                    if (_meteorGos[i] != null) { PlanetApi.Destroy(_meteorGos[i]); _meteorGos[i] = null; }
                    Vector3 hp = _meteorTo[i];
                    SpawnFlash(hp, _spellR * 0.55f, new Color(1f, 0.62f, 0.2f, 0.85f), 0.5f);
                    SpawnFlash(hp, _spellR * 0.3f, new Color(1f, 0.88f, 0.5f, 0.9f), 0.35f);
                    PlanetApi.Damage(hp, _spellR * 0.30f, 1f, 2.8f, true);
                    PlanetApi.Damage(hp + UnityEngine.Random.insideUnitSphere * (_spellR * 0.1f), _spellR * 0.2f, 0.9f, 2.2f, true);
                }
            }
        }
        Status = "Meteor Shower: incoming!";
        if (_spellT >= _spellDur)
        {
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private void UpdateInferno(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.2f, 1.05f, Mathf.SmoothStep(0f, 1f, k));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 planeCenter = _spellPos + _spellNormal * (0.08f * _spellR);
        if (_spellRing != null)
        {
            PlanetApi.SetRingPositions(_spellRing, planeCenter, _spellNormal, refDir, rad, 48);
            var c1 = new Color(1f, 0.5f, 0.15f, 0.9f * (1f - k * 0.8f));
            try { _spellRing.startColor = c1; _spellRing.endColor = c1; _spellRing.startWidth = 0.4f * _spellU * (1f - k * 0.5f); _spellRing.endWidth = _spellRing.startWidth; } catch { }
        }
        if (_spellPillars.Count > 0)
        {
            float pk = Mathf.Sin(Mathf.Clamp01(_spellT / 0.9f) * Mathf.PI);
            for (int i = 0; i < _spellPillars.Count; i++)
            {
                var p = _spellPillars[i];
                if (p == null) continue;
                float h = (0.15f + pk * 0.9f) * _spellU;
                p.transform.localScale = new Vector3(0.24f * _spellU, h, 0.24f * _spellU);
                Vector3 basePos = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
                p.transform.position = basePos + _spellNormal * h;
            }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.12f;
            Vector3 tangent = Vector3.Cross(_spellNormal, refDir).normalized;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 p = _spellPos + (refDir * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * (rad * UnityEngine.Random.Range(0.6f, 1.0f));
            Vector3 onSphere = _spellCenter + (p - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.32f, new Color(1f, 0.5f, 0.15f, 0.75f), 0.5f);
            PlanetApi.Damage(onSphere, _spellR * 0.24f, 0.95f, 2.4f, true);
        }
        Status = "Inferno!";
        if (_spellT >= _spellDur)
        {
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private void UpdateExpandingRing(float dt, bool frost)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.1f, 1.15f, Mathf.SmoothStep(0f, 1f, k));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        refDir = refDir - _spellNormal * Vector3.Dot(refDir, _spellNormal);
        if (refDir.sqrMagnitude < 0.01f) refDir = Vector3.Cross(_spellNormal, Vector3.up);
        if (refDir.sqrMagnitude < 0.01f) refDir = Vector3.Cross(_spellNormal, Vector3.right);
        refDir = refDir.normalized;
        Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
        Color col = frost ? new Color(0.65f, 0.92f, 1f, 0.95f) : new Color(0.55f, 0.25f, 0.85f, 0.95f);
        Color col2 = frost ? new Color(0.9f, 0.98f, 1f, 0.8f) : new Color(0.3f, 0.1f, 0.5f, 0.8f);
        if (_spellRing != null)
        {
            PlanetApi.SetRingPositions(_spellRing, planeCenter, _spellNormal, refDir, rad, 48);
            var c1 = col; c1.a *= (1f - k * 0.7f);
            try { _spellRing.startColor = c1; _spellRing.endColor = c1; } catch { }
        }
        if (_spellRing2 != null)
        {
            PlanetApi.SetRingPositions(_spellRing2, planeCenter, _spellNormal, refDir, rad * 0.72f, 48);
            var c2 = col2; c2.a *= (1f - k * 0.7f);
            try { _spellRing2.startColor = c2; _spellRing2.endColor = c2; } catch { }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.95f)
        {
            _spellTick = 0.09f;
            Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
            int segs = 7;
            for (int i = 0; i < segs; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = planeCenter + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
                Vector3 onSphere = _spellCenter + (p - _spellCenter).normalized * _spellR;
                PlanetApi.Damage(onSphere, _spellR * 0.2f, 0.9f, 2.0f, true);
                if (i == 0) SpawnFlash(onSphere, _spellR * 0.26f, frost ? new Color(0.7f, 0.94f, 1f, 0.7f) : new Color(0.55f, 0.25f, 0.85f, 0.7f), 0.4f);
            }
        }
        Status = frost ? "Frost Ring!" : "Death Ripple!";
        if (_spellT >= _spellDur)
        {
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private void UpdateArmageddon(float dt)
    {
        _spellTick -= dt;
        if (_spellIndex < _spellTotal && _spellTick <= 0f)
        {
            _spellTick = 0.2f;
            _spellIndex++;
            Vector3 d = UnityEngine.Random.onUnitSphere;
            Vector3 p = _spellCenter + d * (_spellR * 0.97f);
            bool fire = (_spellIndex % 2) == 0;
            if (fire)
            {
                SpawnFlash(p, _spellR * 0.75f, new Color(1f, 0.55f, 0.15f, 0.9f), 0.6f);
                SpawnFlash(p, _spellR * 0.4f, new Color(1f, 0.9f, 0.55f, 0.9f), 0.4f);
                PlanetApi.Damage(p, _spellR * 0.34f, 1f, 3.2f, true);
                SpawnLine(BuildJagged(SkyAbove(p, _spellR * 2.6f, 0f), p, 8, _spellR * 0.15f), new Color(1f, 0.6f, 0.25f, 0.9f), 0.16f * _spellU, 0.3f, true);
            }
            else
            {
                Vector3 top = SkyAbove(p, _spellR * 2.6f, 0f);
                SpawnLine(BuildJagged(top, p, 10, _spellR * 0.16f), new Color(0.8f, 0.94f, 1f, 1f), 0.2f * _spellU, 0.35f, true);
                SpawnFlash(p, _spellR * 0.55f, new Color(0.8f, 0.95f, 1f, 0.9f), 0.4f);
                PlanetApi.Damage(p, _spellR * 0.3f, 1f, 2.8f, true);
            }
        }
        Status = $"Armageddon! ({Mathf.Min(_spellIndex, _spellTotal)}/{_spellTotal})";
        if (_spellT >= _spellDur)
        {
            SpawnFlash(_spellCenter, _spellR * 2.4f, new Color(1f, 0.7f, 0.3f, 0.6f), 0.9f);
            PlanetApi.Damage(_spellCenter, _spellR * 2.0f, 1f, 5f, true);
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }
}

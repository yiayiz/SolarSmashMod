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
    Spike = 6,
    Slice4D = 7,
    PurpleLaser = 8,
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
    FrostNova = 9,
    Blizzard = 10,
    ArcaneExplosion = 11,
    Pyroblast = 12,
    Hellfire = 13,
    ChaosBolt = 14,
    HolyNova = 15,
    Smite = 16,
    Consecration = 17,
    LavaBurst = 18,
    Thunderstorm = 19,
    ShadowBolt = 20,
    MagicArrow = 21,
    IceBolt = 22,
    Implosion = 23,
    DarkFire = 24,
    Starburst = 25,
    DragonBreath = 26,
    RockBlast = 27,
    AcidBurst = 28,
    PoisonCloud = 29,
    Sunray = 30,
    DeathBlossom = 31,
    MassDistortion = 32,
    FrozenOrb = 33,
    Nova = 34,
    FireWall = 35,
    ChargedBolt = 36,
    GlacialSpike = 37,
    PoisonNova = 38,
    BoneSpear = 39,
    BlessedHammer = 40,
    FistOfHeavens = 41,
    Volcano = 42,
    Tornado = 43,
    ArcaneTorrent = 44,
    BlackHole = 45,
    HeavensFury = 46,
    BallLightning = 47,
    BoneStorm = 48,
}

internal sealed class WeaponRuntime
{
    public CustomWeapon Active = CustomWeapon.None;
    public MagicSpell ActiveSpell = MagicSpell.None;
    public int DropletCount = 20;
    public float DropletSpeed = 1.0f;
    public float LastTapTime = -10f;

    private string _status = "";
    public string Status
    {
        get => _status;
        set
        {
            _status = value ?? "";
            if (IsCast && _manager != null) _manager._status = _status;
        }
    }

    internal bool IsCast;
    private WeaponRuntime _manager;
    private readonly List<WeaponRuntime> _casts = new List<WeaponRuntime>();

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

    public bool HasSpawnedObjects => _casts.Count > 0 || _fxRootGo != null || _whaleRoot != null || _foilRoot != null || _dropRoot != null || _dsRoot != null
        || _spellProj != null || _foilDiscGo != null || _snapCamGo != null || _meteorGos != null || _spikeRoot != null || _sliceRoot != null || _plBeam != null || _plChargeLine != null;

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
            if (Active == CustomWeapon.IceRay && w != CustomWeapon.IceRay) StopIce();
            Active = w;
            ActiveSpell = MagicSpell.None;
            Status = WeaponIntro(w);
        }
        catch { }
    }

    private string WeaponIntro(CustomWeapon w)
    {
        switch (w)
        {
            case CustomWeapon.None: return "Mod OFF - vanilla weapons restored";
            case CustomWeapon.IceRay: return "Super Ice Ray: hold on planet 5s to shatter it";
            case CustomWeapon.Whale: return "Devour Whale: tap planet to summon the whale";
            case CustomWeapon.Foil: return "Dual-Vector Foil: tap planet to launch";
            case CustomWeapon.Droplet: return $"Trisolaris Droplet: tap planet ({DropletCount} hits, speed x{DropletSpeed:F1})";
            case CustomWeapon.DeathStar: return "Death Star: tap planet to fire the beam";
            case CustomWeapon.Spike: return "Photoid Spike: tap planet, impact in 10s";
            case CustomWeapon.Slice4D: return "4D Slice: tap planet to slice into 4D space";
            case CustomWeapon.PurpleLaser: return "Purple Laser: tap planet, beam strikes in 10s";
            default: return "";
        }
    }

    public void SetSpell(MagicSpell s)
    {
        try
        {
            if (Active == CustomWeapon.IceRay) StopIce();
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
            case MagicSpell.FrostNova: return "Frost Nova: tap planet to cast";
            case MagicSpell.Blizzard: return "Blizzard: tap planet to cast";
            case MagicSpell.ArcaneExplosion: return "Arcane Explosion: tap planet to cast";
            case MagicSpell.Pyroblast: return "Pyroblast: tap planet to cast";
            case MagicSpell.Hellfire: return "Hellfire: tap planet to cast";
            case MagicSpell.ChaosBolt: return "Chaos Bolt: tap planet to cast";
            case MagicSpell.HolyNova: return "Holy Nova: tap planet to cast";
            case MagicSpell.Smite: return "Smite: tap planet to cast";
            case MagicSpell.Consecration: return "Consecration: tap planet to cast";
            case MagicSpell.LavaBurst: return "Lava Burst: tap planet to cast";
            case MagicSpell.Thunderstorm: return "Thunderstorm: tap planet to cast";
            case MagicSpell.ShadowBolt: return "Shadow Bolt: tap planet to cast";
            case MagicSpell.MagicArrow: return "Magic Arrow: tap planet to cast";
            case MagicSpell.IceBolt: return "Ice Bolt: tap planet to cast";
            case MagicSpell.Implosion: return "Implosion: tap planet to cast";
            case MagicSpell.DarkFire: return "Dark Fire: tap planet to cast";
            case MagicSpell.Starburst: return "Starburst: tap planet to cast";
            case MagicSpell.DragonBreath: return "Dragon Breath: tap planet to cast";
            case MagicSpell.RockBlast: return "Rock Blast: tap planet to cast";
            case MagicSpell.AcidBurst: return "Acid Burst: tap planet to cast";
            case MagicSpell.PoisonCloud: return "Poison Cloud: tap planet to cast";
            case MagicSpell.Sunray: return "Sunray: tap planet to cast";
            case MagicSpell.DeathBlossom: return "Death Blossom: tap planet to cast";
            case MagicSpell.MassDistortion: return "Mass Distortion: tap planet to cast";
            case MagicSpell.FrozenOrb: return "Frozen Orb: tap planet to cast";
            case MagicSpell.Nova: return "Nova: tap planet to cast";
            case MagicSpell.FireWall: return "Fire Wall: tap planet to cast";
            case MagicSpell.ChargedBolt: return "Charged Bolt: tap planet to cast";
            case MagicSpell.GlacialSpike: return "Glacial Spike: tap planet to cast";
            case MagicSpell.PoisonNova: return "Poison Nova: tap planet to cast";
            case MagicSpell.BoneSpear: return "Bone Spear: tap planet to cast";
            case MagicSpell.BlessedHammer: return "Blessed Hammer: tap planet to cast";
            case MagicSpell.FistOfHeavens: return "Fist of the Heavens: tap planet to cast";
            case MagicSpell.Volcano: return "Volcano: tap planet to cast";
            case MagicSpell.Tornado: return "Tornado: tap planet to cast";
            case MagicSpell.ArcaneTorrent: return "Arcane Torrent: tap planet to cast";
            case MagicSpell.BlackHole: return "Black Hole: tap planet to cast";
            case MagicSpell.HeavensFury: return "Heaven's Fury: tap planet to cast";
            case MagicSpell.BallLightning: return "Ball Lightning: tap planet to cast";
            case MagicSpell.BoneStorm: return "Bone Storm: tap planet to cast";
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
                Status = WeaponIntro(Active);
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
        for (int i = _casts.Count - 1; i >= 0; i--)
        {
            try { _casts[i].CleanupSelf(restorePlanet); } catch { }
        }
        _casts.Clear();
        CleanupSelf(restorePlanet);
    }

    private void CleanupSelf(bool restorePlanet)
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
        CleanupSpike();
        CleanupSlice4D(restorePlanet);
        CleanupSpell();
        CleanupPurpleLaser();

        try
        {
            foreach (var f in _flashes)
            {
                if (f.Mat != null) PlanetApi.Destroy(f.Mat);
                if (f.Go != null) PlanetApi.Destroy(f.Go);
            }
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

    private WeaponRuntime NewCast()
    {
        var c = new WeaponRuntime();
        c.IsCast = true;
        c._manager = this;
        c.DropletCount = DropletCount;
        c.DropletSpeed = DropletSpeed;
        _casts.Add(c);
        return c;
    }

    private void RemoveCast(WeaponRuntime cast)
    {
        try { cast.CleanupSelf(true); } catch { }
        _casts.Remove(cast);
    }

    internal void TickCast(float dt)
    {
        UpdateFlashes(dt);
        UpdateTempLines(dt);
        if (ActiveSpell != MagicSpell.None)
        {
            UpdateSpell(dt);
            return;
        }
        switch (Active)
        {
            case CustomWeapon.Whale: UpdateWhale(dt); break;
            case CustomWeapon.Foil: UpdateFoil(dt); break;
            case CustomWeapon.Droplet: UpdateDroplet(dt); break;
            case CustomWeapon.DeathStar: UpdateDeathStar(dt); break;
            case CustomWeapon.Spike: UpdateSpike(dt); break;
            case CustomWeapon.Slice4D: UpdateSlice4D(dt); break;
            case CustomWeapon.PurpleLaser: UpdatePurpleLaser(dt); break;
        }
    }

    internal bool IsCastFinished
    {
        get
        {
            if (ActiveSpell != MagicSpell.None) return _spellState == 0;
            switch (Active)
            {
                case CustomWeapon.Whale: return _whaleState == 0;
                case CustomWeapon.Foil: return _foilPhase == 0;
                case CustomWeapon.Droplet: return _dropState == 0;
                case CustomWeapon.DeathStar: return _dsState == 0;
                case CustomWeapon.Spike: return _spikeState == 0;
                case CustomWeapon.Slice4D: return _sliceState == 0;
                case CustomWeapon.PurpleLaser: return _plState == 0;
                default: return true;
            }
        }
    }

    public void OnTap(Vector3 hitPos)
    {
        try
        {
            if (IsCast) return;
            if (!HasActive) return;
            float now = Time.unscaledTime;
            if (now - LastTapTime < 0.15f) return;
            LastTapTime = now;

            if (ActiveSpell != MagicSpell.None)
            {
                var cast = NewCast();
                cast.ActiveSpell = ActiveSpell;
                cast.CastSpell(hitPos);
                if (cast._spellState == 0) _casts.Remove(cast);
                return;
            }

            switch (Active)
            {
                case CustomWeapon.IceRay:
                    break;
                case CustomWeapon.Whale:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.Whale;
                    cast.StartWhale();
                    if (cast._whaleState == 0) _casts.Remove(cast);
                    break;
                }
                case CustomWeapon.Foil:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.Foil;
                    cast.StartFoil();
                    if (cast._foilPhase == 0) _casts.Remove(cast);
                    break;
                }
                case CustomWeapon.Droplet:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.Droplet;
                    cast.StartDroplet();
                    if (cast._dropState == 0) _casts.Remove(cast);
                    break;
                }
                case CustomWeapon.DeathStar:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.DeathStar;
                    cast.StartDeathStar();
                    cast._dsState = 2;
                    cast._dsT = 0f;
                    cast._dsAim = hitPos;
                    if (cast._dsRoot == null) _casts.Remove(cast);
                    break;
                }
                case CustomWeapon.Spike:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.Spike;
                    cast.StartSpike(hitPos);
                    if (cast._spikeState == 0) _casts.Remove(cast);
                    break;
                }
                case CustomWeapon.Slice4D:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.Slice4D;
                    cast.StartSlice4D(hitPos);
                    if (cast._sliceState == 0) _casts.Remove(cast);
                    break;
                }
                case CustomWeapon.PurpleLaser:
                {
                    var cast = NewCast();
                    cast.Active = CustomWeapon.PurpleLaser;
                    cast.StartPurpleLaser(hitPos);
                    if (cast._plState == 0) _casts.Remove(cast);
                    break;
                }
            }
        }
        catch { }
    }

    public void Update(float dt, bool pointerDown, bool pointerJustDown, bool onPlanet, Vector3 hitPos)
    {
        try
        {
            if (IsCast) { TickCast(dt); return; }
            UpdateFlashes(dt);
            UpdateTempLines(dt);
            UpdateCompletionWatch(dt);

            if (_casts.Count > 0)
            {
                for (int i = _casts.Count - 1; i >= 0; i--)
                {
                    var cast = _casts[i];
                    try
                    {
                        cast.TickCast(dt);
                        if (cast.IsCastFinished)
                        {
                            cast.CleanupSelf(true);
                            _casts.RemoveAt(i);
                        }
                    }
                    catch (Exception ce)
                    {
                        try { cast.CleanupSelf(true); } catch { }
                        _casts.RemoveAt(i);
                        ModMain.Instance?.LoggerInstance.Error("[Cast] tick error: " + ce.Message);
                    }
                }
            }

            if (Active == CustomWeapon.IceRay)
            {
                UpdateIce(dt, pointerDown, onPlanet, hitPos);
                return;
            }
            if (_iceShatterT >= 0f) UpdateIceShatter(dt);

            if (!HasActive) return;

            if (pointerJustDown && onPlanet) OnTap(hitPos);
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

    private Mesh _flashMesh;
    private Texture2D _flashTex;

    private Texture2D GetFlashTexture()
    {
        if (_flashTex != null) return _flashTex;
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f;
                float v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v));
                float a = 1f - r;
                a = a * a;
                a = a * a;
                px[y * N + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        try { tex.wrapMode = TextureWrapMode.Clamp; } catch { }
        _flashTex = tex;
        return tex;
    }

    private void SpawnFlash(Vector3 pos, float maxScale, Color color, float dur)
    {
        try
        {
            var go = new GameObject("Mod_Flash");
            if (FxRoot != null) go.transform.SetParent(FxRoot, true);
            try { go.transform.position = pos; } catch { }
            var cam = Camera.main;
            if (cam != null) { try { go.transform.rotation = cam.transform.rotation; } catch { } }
            go.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            if (_flashMesh == null) _flashMesh = PlanetApi.BuildQuadMesh();
            if (_flashMesh != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.mesh = _flashMesh;
            }
            var r = go.AddComponent<MeshRenderer>();
            try { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
            try { r.receiveShadows = false; } catch { }
            Material mat = PlanetApi.MakeMat(color, true);
            if (mat != null)
            {
                try { mat.mainTexture = GetFlashTexture(); } catch { }
                try { r.material = mat; } catch { }
            }
            _flashes.Add(new FlashFx { Go = go, Mat = mat, T = 0f, Dur = Mathf.Max(0.05f, dur), MaxScale = maxScale, Color = color });
        }
        catch { }
    }

    private void UpdateFlashes(float dt)
    {
        Camera cam = null;
        try { cam = Camera.main; } catch { }
        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            var f = _flashes[i];
            if (f.Go == null) { _flashes.RemoveAt(i); continue; }
            f.T += dt;
            float k = Mathf.Clamp01(f.T / f.Dur);
            float s = Mathf.Lerp(0.05f, f.MaxScale, Mathf.Sqrt(k));
            try { f.Go.transform.localScale = new Vector3(s, s, s); } catch { }
            if (cam != null) { try { f.Go.transform.rotation = cam.transform.rotation; } catch { } }
            if (f.Mat != null)
            {
                try
                {
                    var c = f.Color;
                    c.a = f.Color.a * (1f - k);
                    f.Mat.color = c;
                    try { if (f.Mat.HasProperty("_TintColor")) f.Mat.SetColor("_TintColor", c); } catch { }
                }
                catch { }
            }
            if (f.T >= f.Dur)
            {
                try { if (f.Mat != null) PlanetApi.Destroy(f.Mat); } catch { }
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

    private void StopIce()
    {
        HideIceBeam();
        _iceCharge = 0f;
    }

    private void UpdateIceShatter(float dt)
    {
        if (_iceShatterT < 0f) return;
        _iceShatterT += dt;
        if (PlanetApi.GetPlanetSphere(out var c, out var r))
        {
            {
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                Vector3 p = c + dir * (r * (0.7f + 0.22f * UnityEngine.Random.value));
                PlanetApi.IceDamage(p, r * 0.6f, 1f, 3f, true);
            }
            if (!_iceBigDone && _iceShatterT >= 0.55f)
            {
                _iceBigDone = true;
                PlanetApi.IceDamage(c, r * 2.0f, 1f, 5f, true);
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
    }

    private void UpdateIce(float dt, bool pointerDown, bool onPlanet, Vector3 hitPos)
    {
        if (_iceShatterT >= 0f)
        {
            UpdateIceShatter(dt);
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
    private Transform _whaleJaw;
    private float _whaleJawOpen;

    private sealed class WhaleChunk
    {
        public GameObject Go;
        public Vector3 From;
        public Vector3 BaseScale;
        public float T;
        public float Dur;
        public Vector3 Spin;
    }

    private readonly List<WhaleChunk> _whaleChunks = new List<WhaleChunk>();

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
            _whaleRoot.position = c + dir * (r * 3.6f);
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
            _whaleJaw = null;
            _whaleJawOpen = 0f;
            _whaleMesh = AssetModels.BuildWhale(_whaleRoot, 3.0f * u, out _whaleJaw);
            if (_whaleMesh == null)
            {
                var fallback = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _whaleRoot, Vector3.zero, new Vector3(3.0f, 2.3f, 5.8f) * u, new Color(0.22f, 0.38f, 0.62f, 1f));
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
        float jawTarget = 0f;

        switch (_whaleState)
        {
            case 1:
                _whaleT += dt / Mathf.Max(0.2f, _whaleDur);
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_whaleT));
                    float mouthDist = 3.4f * _whaleU;
                    Vector3 dest = _whaleTarget + _whaleNormal * mouthDist;
                    Vector3 pos = Vector3.Lerp(_whaleFrom, dest, k);
                    _whaleBasePos = pos;
                    _whaleLunge = 0f;
                    _whaleRoot.position = pos;
                    Vector3 fwd = (c - pos).normalized;
                    Vector3 up = cam != null ? cam.transform.up : Vector3.up;
                    Quaternion targetRot = PlanetApi.LookRot(fwd, up);
                    _whaleRoot.rotation = Quaternion.Slerp(_whaleRoot.rotation, targetRot, Mathf.Clamp01(dt * 6f));
                    jawTarget = 0.42f * k;
                    Status = $"Devour Whale: closing in... (bites: {_whaleBites})";
                    if (_whaleT >= 1f) { _whaleState = 2; _whaleT = 0f; _whaleBitApplied = false; _whaleBaseRot = _whaleRoot.rotation; }
                }
                break;
            case 2:
                _whaleT += dt;
                {
                    float jk = Mathf.Clamp01(_whaleT / 0.38f);
                    float lunge = Mathf.Sin(jk * Mathf.PI) * (0.5f * _whaleU);
                    _whaleLunge = lunge;
                    _whaleRoot.rotation = _whaleBaseRot * Quaternion.Euler(Mathf.Sin(jk * Mathf.PI) * 10f, 0f, 0f);
                    _whaleRoot.position = _whaleBasePos + _whaleRoot.forward * lunge;
                    if (_whaleT < 0.20f) jawTarget = Mathf.Lerp(0.42f, 1f, Mathf.SmoothStep(0f, 1f, _whaleT / 0.20f));
                    else if (_whaleT < 0.26f) jawTarget = 1f;
                    else if (_whaleT < 0.36f) jawTarget = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (_whaleT - 0.26f) / 0.10f));
                    else jawTarget = 0f;
                    if (_whaleT >= 0.31f && !_whaleBitApplied)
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
                    jawTarget = 0.07f + 0.07f * Mathf.Sin(_whaleT * 16f);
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
                    jawTarget = 0.18f + 0.06f * Mathf.Sin(_whaleTotal * 5f);
                    Status = "Devour Whale: full, leaving...";
                    if (_whaleT >= 2.5f)
                    {
                        CleanupWhale();
                        Status = "Devour Whale: tap planet to summon again";
                    }
                }
                break;
        }
        UpdateWhaleJaw(dt, jawTarget);
        UpdateWhaleChunks(dt);
    }

    private void UpdateWhaleJaw(float dt, float target)
    {
        try
        {
            if (_whaleJaw == null) return;
            _whaleJawOpen = Mathf.MoveTowards(_whaleJawOpen, Mathf.Clamp01(target), dt * 7f);
            _whaleJaw.localRotation = Quaternion.Euler(_whaleJawOpen * 36f, 0f, 0f);
        }
        catch { }
    }

    private void UpdateWhaleChunks(float dt)
    {
        try
        {
            for (int i = _whaleChunks.Count - 1; i >= 0; i--)
            {
                var ch = _whaleChunks[i];
                if (ch == null || ch.Go == null) { _whaleChunks.RemoveAt(i); continue; }
                ch.T += dt / Mathf.Max(0.05f, ch.Dur);
                float k = Mathf.Clamp01(ch.T);
                Vector3 to = _whaleRoot != null
                    ? _whaleRoot.position + _whaleRoot.forward * (2.15f * _whaleU) - _whaleRoot.up * (0.18f * _whaleU)
                    : ch.From;
                Vector3 pos = Vector3.Lerp(ch.From, to, k * k);
                pos += Vector3.up * (Mathf.Sin(k * Mathf.PI) * _whaleU * 0.22f);
                ch.Go.transform.position = pos;
                try { ch.Go.transform.Rotate(ch.Spin * dt, Space.Self); } catch { }
                float shrink = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.72f) / 0.28f));
                ch.Go.transform.localScale = ch.BaseScale * Mathf.Max(0.05f, shrink);
                if (ch.T >= 1f)
                {
                    PlanetApi.Destroy(ch.Go);
                    _whaleChunks.RemoveAt(i);
                }
            }
        }
        catch { }
    }

    private void SpawnWhaleChunks(Vector3 c, float r, Vector3 surface, Vector3 n, Vector3 mouth)
    {
        try
        {
            Ptn.Basis(n, out var t1, out var t2);
            int count = UnityEngine.Random.Range(4, 8);
            Color[] tones =
            {
                new Color(0.44f, 0.40f, 0.35f, 1f), new Color(0.36f, 0.33f, 0.30f, 1f),
                new Color(0.50f, 0.45f, 0.39f, 1f), new Color(0.31f, 0.28f, 0.26f, 1f),
                new Color(0.41f, 0.36f, 0.31f, 1f),
            };
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rr = UnityEngine.Random.Range(0.02f, 0.2f);
                Vector3 dir = (n + t1 * (Mathf.Cos(a) * rr) + t2 * (Mathf.Sin(a) * rr)).normalized;
                Vector3 from = c + dir * (r * 0.99f);
                float s = r * UnityEngine.Random.Range(0.05f, 0.09f);
                var scale = new Vector3(s * UnityEngine.Random.Range(0.8f, 1.25f), s * UnityEngine.Random.Range(0.6f, 1.0f), s * UnityEngine.Random.Range(0.7f, 1.2f));
                var go = PlanetApi.CreateRock(FxRoot, UnityEngine.Random.Range(0, 4), tones[UnityEngine.Random.Range(0, tones.Length)], scale);
                if (go == null) continue;
                go.transform.position = from;
                go.transform.rotation = UnityEngine.Random.rotation;
                _whaleChunks.Add(new WhaleChunk
                {
                    Go = go,
                    From = from,
                    BaseScale = scale,
                    T = 0f,
                    Dur = UnityEngine.Random.Range(0.28f, 0.42f),
                    Spin = UnityEngine.Random.insideUnitSphere * 720f,
                });
            }
        }
        catch { }
    }

    private void ApplyWhaleBite()
    {
        try
        {
            if (_whaleRoot == null) return;
            _whaleBites++;
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            Vector3 mouth = _whaleRoot.position + _whaleRoot.forward * (2.15f * _whaleU) - _whaleRoot.up * (0.18f * _whaleU);
            Vector3 n = mouth - c;
            if (n.sqrMagnitude < 1e-5f) n = _whaleNormal;
            n = n.normalized;
            Vector3 surface = c + n * (r * 0.985f);
            Vector3 axis = _whaleRoot.up - n * Vector3.Dot(_whaleRoot.up, n);
            if (axis.sqrMagnitude < 1e-4f) axis = Vector3.Cross(n, Vector3.right);
            if (axis.sqrMagnitude < 1e-4f) axis = Vector3.Cross(n, Vector3.up);
            axis = axis.normalized;
            Vector3 side = Vector3.Cross(n, axis).normalized;
            for (int row = -1; row <= 1; row += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float f = i / 4f;
                    float s = (f - 0.5f) * 0.46f;
                    float off = row * 0.09f + 0.03f * Mathf.Sin(f * Mathf.PI);
                    Vector3 d = (n + side * s + axis * off).normalized;
                    Vector3 p = c + d * (r * 0.985f);
                    PlanetApi.Damage(p, r * 0.12f, 0.95f, 2.8f, true);
                }
            }
            PlanetApi.Damage(surface, r * 0.18f, 1f, 3.2f, true);
            SpawnFlash(surface, r * 0.34f, new Color(0.9f, 0.4f, 0.5f, 0.5f), 0.35f);
            SpawnWhaleChunks(c, r, surface, n, mouth);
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
        _whaleJaw = null;
        _whaleJawOpen = 0f;
        _whaleState = 0;
        _whaleT = 0f;
        _whaleBitApplied = false;
        try
        {
            for (int i = 0; i < _whaleChunks.Count; i++)
                if (_whaleChunks[i] != null && _whaleChunks[i].Go != null) PlanetApi.Destroy(_whaleChunks[i].Go);
        }
        catch { }
        _whaleChunks.Clear();
    }

    // ================================================================ planet snapshot helper (foil / 4D slice)

    private RenderTexture _snapRt;
    private GameObject _snapCamGo;
    private Texture2D _snapTex;
    private int _snapState; // 0 none, 1 rendering, 2 ok, 3 failed
    private int _snapFrames;

    private void StartSnapshot(Vector3 center, float radius)
    {
        ReleaseSnapshot();
        _snapState = 1;
        _snapFrames = 0;
        try
        {
            var rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            rt.name = "Mod_PlanetSnapRT";
            rt.Create();
            _snapRt = rt;
            var go = new GameObject("Mod_PlanetSnapCam");
            var cam = go.AddComponent<Camera>();
            try
            {
                var urp = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (urp != null)
                {
                    urp.renderType = UnityEngine.Rendering.Universal.CameraRenderType.Base;
                    try { urp.renderPostProcessing = false; } catch { }
                    try { urp.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None; } catch { }
                }
            }
            catch (Exception ue) { ModMain.Instance?.LoggerInstance.Warning("[Foil] URP cam data failed: " + ue.Message); }
            var main = Camera.main;
            if (main != null)
            {
                try { cam.transform.position = main.transform.position; } catch { }
                try { cam.transform.rotation = main.transform.rotation; } catch { }
                try { cam.fieldOfView = main.fieldOfView; } catch { }
                try
                {
                    float dist = Vector3.Distance(main.transform.position, center);
                    if (dist > radius * 1.05f)
                    {
                        float fov = 2f * Mathf.Atan(radius * 1.12f / dist) * Mathf.Rad2Deg;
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
            int mask = PlanetApi.GetPlanetLayerMask();
            try { if (main != null) mask |= main.cullingMask; } catch { }
            try { cam.cullingMask = mask; } catch { }
            try { cam.allowHDR = false; } catch { }
            try { cam.allowMSAA = false; } catch { }
            try { cam.targetTexture = rt; } catch { }
            _snapCamGo = go;
        }
        catch { _snapState = 3; }
    }

    private void TickSnapshot()
    {
        if (_snapState != 1) return;
        _snapFrames++;
        if (_snapFrames < 2) return;
        try
        {
            if (_snapCamGo != null) { PlanetApi.Destroy(_snapCamGo); _snapCamGo = null; }
            bool ok = _snapRt != null && _snapRt.IsCreated();
            float bright = -1f;
            if (ok)
            {
                try
                {
                    var prev = RenderTexture.active;
                    RenderTexture.active = _snapRt;
                    var t = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                    t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
                    t.Apply();
                    RenderTexture.active = prev;
                    var pxs = t.GetPixels();
                    float sum = 0f;
                    int step = Mathf.Max(1, pxs.Length / 4000);
                    int cnt = 0;
                    for (int i = 0; i < pxs.Length; i += step) { sum += pxs[i].r + pxs[i].g + pxs[i].b; cnt++; }
                    bright = cnt > 0 ? sum / (cnt * 3f) : 0f;
                    if (bright < 0.02f) { PlanetApi.Destroy(t); ok = false; }
                    else
                    {
                        if (bright < 0.2f)
                        {
                            for (int i = 0; i < pxs.Length; i++)
                            {
                                var c = pxs[i];
                                pxs[i] = new Color(Mathf.Pow(Mathf.Clamp01(c.r), 0.55f) * 1.15f, Mathf.Pow(Mathf.Clamp01(c.g), 0.55f) * 1.15f, Mathf.Pow(Mathf.Clamp01(c.b), 0.55f) * 1.15f, 1f);
                            }
                            t.SetPixels(pxs);
                            t.Apply();
                        }
                        _snapTex = t;
                    }
                }
                catch (Exception pe) { ModMain.Instance?.LoggerInstance.Warning("[Foil] snap readback failed: " + pe.Message); }
            }
            _snapState = ok ? 2 : 3;
        }
        catch { _snapState = 3; }
    }

    private void ReleaseSnapshot()
    {
        try { if (_snapCamGo != null) { PlanetApi.Destroy(_snapCamGo); _snapCamGo = null; } } catch { }
        try
        {
            if (_snapRt != null)
            {
                try { _snapRt.Release(); } catch { }
                PlanetApi.Destroy(_snapRt);
            }
        }
        catch { }
        _snapRt = null;
        try { if (_snapTex != null) { PlanetApi.Destroy(_snapTex); _snapTex = null; } } catch { }
        _snapState = 0;
        _snapFrames = 0;
    }

    // ================================================================ 3. DUAL-VECTOR FOIL

    private int _foilPhase; // 0 none, 1 fly, 2 unfold, 3 flatten, 4 collapse, 5 done
    private float _foilT;
    private Transform _foilRoot, _foilCard;
    private Vector3 _foilNormal, _foilSpawn, _foilSurface, _foilCenter;
    private float _foilRadius, _foilU = 1f;
    private readonly List<Transform> _foilTargets = new List<Transform>();
    private readonly List<Vector3> _foilOrigScales = new List<Vector3>();
    private readonly List<Quaternion> _foilOrigRots = new List<Quaternion>();
    private readonly List<Renderer> _foilHiddenRenderers = new List<Renderer>();
    private bool _foilSaved;

    private GameObject _foilDiscGo;
    private Transform _foilDisc;
    private Material _foilDiscMat;
    private LineRenderer _foilRim;
    private float _foilHoldT;
    private float _foilSparkT;
    private float _foilCollapseT;
    private bool _foilKilled;
    private bool _foilHidden;

    private void StartFoil()
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupFoil(true);
            var vox = PlanetApi.FindVoxel();
            _foilTargets.Clear();
            _foilOrigScales.Clear();
            _foilOrigRots.Clear();
            var targets = PlanetApi.GetPlanetVisualTargets(vox);
            foreach (var t in targets)
            {
                if (t == null) continue;
                _foilTargets.Add(t);
                _foilOrigScales.Add(t.localScale);
                _foilOrigRots.Add(t.rotation);
            }
            _foilHiddenRenderers.Clear();
            var rends = PlanetApi.GetPlanetRenderers(_foilTargets);
            foreach (var rr in rends) if (rr != null) _foilHiddenRenderers.Add(rr);
            _foilSaved = _foilTargets.Count > 0;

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
            _foilKilled = false;
            _foilHidden = false;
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
            if (_snapTex != null && _snapState == 2)
                mat = PlanetApi.MakeTexturedMat(new Color(1f, 1f, 1f, 0f), _snapTex);
            if (mat == null)
                mat = PlanetApi.MakeTexturedMat(new Color(1f, 1f, 1f, 0f), IconGen.PlanetTexture());
            if (mat != null) mr.material = mat;
            _foilDiscMat = mat;
            _foilDiscGo = go;
            _foilDisc = go.transform;
            var cam = Camera.main;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            _foilDisc.position = _foilCenter + _foilNormal * (_foilRadius * 0.02f);
            _foilDisc.rotation = PlanetApi.LookRot(_foilNormal, camUp);
            float s = _foilRadius * 0.95f;
            _foilDisc.localScale = new Vector3(s, s, s);

            _foilRim = PlanetApi.CreateRing(FxRoot, "Mod_FoilRim", new Color(1f, 0.85f, 0.35f, 0.85f), 0.12f * _foilU, 64);
            if (_foilRim != null)
            {
                Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
                PlanetApi.SetRingPositions(_foilRim, _foilCenter + _foilNormal * (_foilRadius * 0.02f), _foilNormal, refDir, _foilRadius * 1.05f, 64);
                _foilRim.enabled = true;
            }
        }
        catch { }
    }

    private void ApplyFoilSquash(float t, Vector3 camUp)
    {
        try
        {
            if (!_foilSaved || _foilTargets.Count == 0) return;
            Quaternion targetRot = PlanetApi.LookRot(_foilNormal, camUp);
            float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.12f));
            float fk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.06f) / 0.42f));
            float bulge = 1f + 0.08f * Mathf.Sin(fk * Mathf.PI);
            float zs = Mathf.Lerp(1f, 0.004f, fk);
            for (int i = 0; i < _foilTargets.Count; i++)
            {
                var tr = _foilTargets[i];
                if (tr == null) continue;
                try { tr.rotation = Quaternion.Slerp(_foilOrigRots[i], targetRot, rk); } catch { }
                var os = _foilOrigScales[i];
                try { tr.localScale = new Vector3(os.x * bulge, os.y * bulge, os.z * zs); } catch { }
            }
        }
        catch { }
    }

    private void HideFoilPlanetRenderers()
    {
        try
        {
            foreach (var rr in _foilHiddenRenderers)
            {
                if (rr == null) continue;
                try { rr.enabled = false; } catch { }
            }
        }
        catch { }
    }

    private void HoldFoilDisc(float dt)
    {
        try
        {
            var cam = Camera.main;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
            Vector3 n = _foilNormal;
            if (cam != null)
            {
                var toCam = cam.transform.position - _foilCenter;
                if (toCam.sqrMagnitude > 1e-4f) n = toCam.normalized;
            }
            if (_foilDisc != null)
            {
                float s = _foilRadius * 1.08f;
                _foilDisc.localScale = new Vector3(s, s, s);
                try { _foilDisc.rotation = PlanetApi.LookRot(n, camUp); } catch { }
                try { _foilDisc.position = _foilCenter + n * (_foilRadius * 0.02f); } catch { }
            }
            if (_foilRim != null)
            {
                PlanetApi.SetRingPositions(_foilRim, _foilCenter + n * (_foilRadius * 0.02f), n, camRight, _foilRadius * 1.1f, 64);
                var rc = new Color(1f, 0.86f, 0.4f, 0.55f + 0.15f * Mathf.Sin(Time.time * 3f));
                try { _foilRim.startColor = rc; _foilRim.endColor = rc; _foilRim.startWidth = 0.14f * _foilU; _foilRim.endWidth = 0.14f * _foilU; } catch { }
            }
        }
        catch { }
    }

    private void UpdateFoil(float dt)
    {
        if (_foilPhase == 0) return;
        if (_foilPhase == 5)
        {
            HoldFoilDisc(dt);
            Status = "Dual-Vector Foil: 2D picture formed";
            return;
        }
        if (_foilRoot == null) { _foilPhase = 0; return; }
        if (!PlanetApi.GetPlanetSphere(out var c, out var r))
        {
            if (_foilPhase == 4) { HoldFoilDisc(dt); Status = "Dual-Vector Foil: 2D picture formed"; return; }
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
                        Vector3 bigS = new Vector3(r * 1.5f, r * 1.5f, 0.06f * _foilU);
                        _foilCard.localScale = Vector3.Lerp(baseS, bigS, k);
                    }
                    _foilRoot.Rotate(new Vector3(0f, 0f, 60f * dt), Space.Self);
                    Status = "Dual-Vector Foil: unfolding 2D plane...";
                    if (_foilT >= 1f)
                    {
                        _foilPhase = 3;
                        _foilT = 0f;
                        if (_foilCard != null) { PlanetApi.Destroy(_foilCard.gameObject); _foilCard = null; }
                        StartSnapshot(_foilCenter, _foilRadius);
                    }
                }
                break;
            case 3:
                _foilT += dt / 2.8f;
                {
                    TickSnapshot();
                    if (_foilDisc == null && (_snapState == 2 || _snapState == 3))
                    {
                        CreateFoilDisc();
                        ModMain.Instance?.LoggerInstance.Msg("[Foil] snapshot " + (_snapState == 2 ? "ok" : "failed"));
                    }
                    float t = Mathf.Clamp01(_foilT);
                    ApplyFoilSquash(t, camUp);
                    if (_foilDisc != null)
                    {
                        float dk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.10f) / 0.28f));
                        float dScale = t < 0.46f
                            ? Mathf.Lerp(0.95f, 1.045f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.08f) / 0.36f)))
                            : Mathf.Lerp(1.045f, 1.08f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.46f) / 0.42f)));
                        float s = _foilRadius * dScale;
                        _foilDisc.localScale = new Vector3(s, s, s);
                        try { _foilDisc.position = _foilCenter + _foilNormal * (_foilRadius * 0.02f); } catch { }
                        try { _foilDisc.rotation = PlanetApi.LookRot(_foilNormal, camUp); } catch { }
                        if (_foilDiscMat != null)
                        {
                            var col = Color.Lerp(new Color(1f, 1f, 1f, 0f), new Color(1f, 0.99f, 0.95f, 1f), dk);
                            try { _foilDiscMat.color = col; } catch { }
                            try { if (_foilDiscMat.HasProperty("_BaseColor")) _foilDiscMat.SetColor("_BaseColor", col); } catch { }
                        }
                    }
                    if (_foilRim != null)
                    {
                        float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.12f) / 0.42f));
                        float rr = _foilRadius * Mathf.Lerp(0.85f, 1.06f, rk);
                        PlanetApi.SetRingPositions(_foilRim, _foilCenter + _foilNormal * (_foilRadius * 0.02f), _foilNormal, camRight, rr, 64);
                        float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 8f);
                        var rc = new Color(1f, 0.85f, 0.35f, 0.9f * rk * pulse);
                        try { _foilRim.startColor = rc; _foilRim.endColor = rc; _foilRim.startWidth = 0.14f * _foilU; _foilRim.endWidth = 0.14f * _foilU; } catch { }
                    }
                    if (!_foilHidden && t >= 0.48f)
                    {
                        _foilHidden = true;
                        HideFoilPlanetRenderers();
                    }
                    _foilSparkT -= dt;
                    if (_foilSparkT <= 0f && t > 0.30f && t < 0.96f)
                    {
                        _foilSparkT = 0.14f;
                        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        Vector3 side = Vector3.Cross(_foilNormal, camRight).normalized;
                        Vector3 rimPos = _foilCenter + (camRight * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * (_foilRadius * 1.06f);
                        SpawnFlash(rimPos, _foilRadius * 0.12f, new Color(1f, 0.88f, 0.45f, 0.8f), 0.32f);
                    }
                    Status = $"Dual-Vector Foil: flattening {Mathf.RoundToInt(Mathf.Clamp01(t / 0.5f) * 100f)}%";
                    if (_foilT >= 1f)
                    {
                        _foilPhase = 4;
                        _foilT = 0f;
                        _foilHoldT = 0f;
                        _foilCollapseT = 0f;
                        if (!_foilHidden) { _foilHidden = true; HideFoilPlanetRenderers(); }
                        SpawnFlash(_foilCenter + _foilNormal * (_foilRadius * 0.05f), _foilRadius * 1.35f, new Color(1f, 0.92f, 0.6f, 0.5f), 0.6f);
                        Status = "Dual-Vector Foil: 2D picture formed";
                    }
                }
                break;
            case 4:
                {
                    _foilHoldT += dt;
                    HoldFoilDisc(dt);
                    Status = "Dual-Vector Foil: 2D picture formed";
                    if (!_foilKilled && _foilHoldT >= 1.5f)
                    {
                        _foilKilled = true;
                        var ctr = _foilCenter;
                        var rad = _foilRadius;
                        try
                        {
                            for (int i = 0; i < 6; i++)
                                PlanetApi.Damage(ctr + UnityEngine.Random.insideUnitSphere * (rad * 0.5f), rad * 1.4f, 1f, 4f, false);
                            PlanetApi.Damage(ctr, rad * 3.2f, 1f, 6f, false);
                        }
                        catch { }
                        SpawnFlash(ctr, rad * 1.2f, new Color(1f, 0.9f, 0.55f, 0.5f), 0.6f);
                        if (_foilRoot != null) PlanetApi.Destroy(_foilRoot.gameObject);
                        _foilRoot = null;
                        _foilCard = null;
                        _foilPhase = 5;
                        ModMain.Instance?.LoggerInstance.Msg($"[Foil] 2D picture held until result screen, mass={PlanetApi.GetMass():F3}");
                    }
                }
                break;
        }
    }

    private void RestoreFoilPlanet()
    {
        try
        {
            foreach (var rr in _foilHiddenRenderers)
            {
                if (rr == null) continue;
                try { rr.enabled = true; } catch { }
            }
            if (_foilSaved)
            {
                for (int i = 0; i < _foilTargets.Count; i++)
                {
                    var tr = _foilTargets[i];
                    if (tr == null) continue;
                    try { tr.localScale = _foilOrigScales[i]; } catch { }
                    try { tr.rotation = _foilOrigRots[i]; } catch { }
                }
            }
        }
        catch { }
        _foilHiddenRenderers.Clear();
        _foilTargets.Clear();
        _foilOrigScales.Clear();
        _foilOrigRots.Clear();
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
        ReleaseSnapshot();
        _foilRoot = null;
        _foilCard = null;
        _foilDiscGo = null;
        _foilDisc = null;
        _foilDiscMat = null;
        _foilRim = null;
        _foilPhase = 0;
        _foilT = 0f;
        _foilHoldT = 0f;
        _foilCollapseT = 0f;
        _foilKilled = false;
        _foilHidden = false;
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
            Vector3 inDir = (next - c).normalized;
            if (inDir.sqrMagnitude < 0.01f) inDir = _dropDir;
            Ptn.Crater(c, r, inDir, 1.15f);
            Ptn.Ring(c, r, inDir, 0.3f, 8, 0.09f, 3.4f);
            SpawnFlash(c + inDir * r, r * 0.45f, new Color(0.6f, 0.88f, 1f, 0.85f), 0.35f);
        }
        else if (_dropInside && distNext > _dropRadius * 1.12f)
        {
            _dropInside = false;
            Vector3 outDir = (next - c).normalized;
            if (outDir.sqrMagnitude < 0.01f) outDir = _dropDir;
            Ptn.Crater(c, r, outDir, 1.15f);
            Ptn.Ring(c, r, outDir, 0.3f, 8, 0.09f, 3.4f);
            SpawnFlash(c + outDir * r, r * 0.5f, new Color(0.65f, 0.9f, 1f, 0.9f), 0.4f);
            if (_dropHitsLeft > 0)
            {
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
        if (distNext <= _dropRadius * 1.05f)
        {
            if (_dropHitCooldown <= 0f)
            {
                _dropHitCooldown = 0.05f;
                PlanetApi.Damage(next, _dropRadius * 0.24f, 0.9f, 2.5f, true);
            }
            PlanetApi.Damage(next, _dropRadius * 0.17f, 1f, 4.8f, true);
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
                                PlanetApi.Damage(p, r * 0.14f, 0.95f, 2.8f, true);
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
                        Status = "Death Star: leaving...";
                    }
                }
                break;
            case 4:
                _dsT += dt;
                {
                    Vector3 away = (_dsRoot.position - c).normalized;
                    _dsRoot.position += (away + Vector3.up * 0.25f) * (r * 1.6f * dt);
                    if (_dsT >= 1.2f) CleanupDeathStar();
                }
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

    // ================================================================ 6. PHOTOID SPIKE

    private int _spikeState; // 0 none, 1 countdown, 2 flying, 3 aftermath
    private float _spikeT;
    private Vector3 _spikeTarget, _spikeCenter, _spikeFrom, _spikeTo;
    private float _spikeR, _spikeU = 1f;
    private Transform _spikeRoot;
    private LineRenderer _spikeTrail;
    private LineRenderer _spikeShock;
    private float _spikeShockT;
    private float _spikeSparkT;
    private float _spikeDebrisT;
    private readonly List<Transform> _spikeDebris = new List<Transform>();
    private readonly List<Vector3> _spikeDebrisVel = new List<Vector3>();

    private void StartSpike(Vector3 hitPos)
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupSpike();
            _spikeCenter = c;
            _spikeR = r;
            _spikeU = Mathf.Max(0.5f, r / 5f);
            _spikeTarget = hitPos;
            _spikeState = 1;
            _spikeT = 0f;
            Status = "Photoid Spike: impact in 10.0 s";
        }
        catch { }
    }

    private void BuildSpikeModel(float u)
    {
        try
        {
            var rootGo = new GameObject("Mod_PhotoidSpike");
            _spikeRoot = rootGo.transform;
            if (FxRoot != null) _spikeRoot.SetParent(FxRoot, true);
            var black = new Color(0.02f, 0.02f, 0.03f, 1f);
            var orange = new Color(1f, 0.5f, 0.1f, 1f);
            var body = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, _spikeRoot, Vector3.zero, new Vector3(0.34f * u, 1.5f * u, 0.34f * u), black);
            if (body != null) body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var nose = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, _spikeRoot, Vector3.zero, new Vector3(0.34f * u, 0.9f * u, 0.34f * u), black);
            if (nose != null)
            {
                nose.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                nose.transform.localPosition = new Vector3(0f, 0f, 2.4f * u);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = (-0.9f + i * 0.6f) * u;
                var stripe = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, _spikeRoot, Vector3.zero, new Vector3(0.42f * u, 0.055f * u, 0.42f * u), orange);
                if (stripe != null)
                {
                    stripe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    stripe.transform.localPosition = new Vector3(0f, 0f, z);
                }
            }
            var tip = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, _spikeRoot, new Vector3(0f, 0f, 2.1f * u), new Vector3(0.5f, 0.5f, 0.5f) * u, new Color(1f, 0.65f, 0.2f, 1f));
            if (tip != null) tip.name = "SpikeTip";
        }
        catch { }
    }

    private void UpdateSpike(float dt)
    {
        switch (_spikeState)
        {
            case 1:
                _spikeT += dt;
                {
                    float left = Mathf.Max(0f, 10f - _spikeT);
                    Status = $"Photoid Spike: impact in {left:F1} s";
                    if (_spikeT >= 10f)
                    {
                        if (!PlanetApi.GetPlanetSphere(out var c, out var r)) { CleanupSpike(); return; }
                        _spikeCenter = c;
                        _spikeR = r;
                        var cam = Camera.main;
                        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
                        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
                        Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
                        Vector3 startDir = (camUp * 0.95f + camRight * 0.5f - camFwd * 0.1f).normalized;
                        _spikeFrom = c + startDir * (r * 8.5f);
                        _spikeTo = c;
                        _spikeT = 0f;
                        _spikeState = 2;
                        BuildSpikeModel(_spikeU);
                        if (_spikeRoot != null)
                        {
                            _spikeRoot.position = _spikeFrom;
                            _spikeRoot.rotation = PlanetApi.LookRot((_spikeTo - _spikeFrom).normalized, camUp);
                        }
                        _spikeTrail = PlanetApi.CreateBeam(FxRoot, "Mod_SpikeTrail", new Color(1f, 0.55f, 0.15f, 0.75f), 0.9f * _spikeU);
                        Status = "Photoid Spike: incoming!";
                    }
                }
                break;
            case 2:
                _spikeT += dt;
                {
                    float dur = 1.15f;
                    float k = Mathf.Clamp01(_spikeT / dur);
                    Vector3 pos = Vector3.Lerp(_spikeFrom, _spikeTo, k * k);
                    if (_spikeRoot != null) _spikeRoot.position = pos;
                    if (_spikeTrail != null)
                    {
                        Vector3 dir = (_spikeTo - _spikeFrom).normalized;
                        _spikeTrail.enabled = true;
                        _spikeTrail.SetPosition(0, pos);
                        _spikeTrail.SetPosition(1, pos - dir * (_spikeR * 2.2f));
                    }
                    _spikeSparkT -= dt;
                    if (_spikeSparkT <= 0f)
                    {
                        _spikeSparkT = 0.04f;
                        Vector3 dir = (_spikeTo - _spikeFrom).normalized;
                        Vector3 p = pos - dir * UnityEngine.Random.Range(0.2f, 1.8f) * _spikeU;
                        SpawnFlash(p, _spikeR * 0.18f, new Color(1f, 0.55f, 0.15f, 0.75f), 0.3f);
                    }
                    Status = "Photoid Spike: incoming!";
                    if (k >= 1f) ImpactSpike();
                }
                break;
            case 3:
                _spikeT += dt;
                {
                    _spikeDebrisT += dt;
                    float speed = Mathf.Min(_spikeDebrisT, 2.2f);
                    for (int i = 0; i < _spikeDebris.Count; i++)
                    {
                        var tr = _spikeDebris[i];
                        if (tr == null) continue;
                        Vector3 p = tr.position + _spikeDebrisVel[i] * dt;
                        tr.position = p;
                        try { tr.Rotate(new Vector3(120f, 80f, 60f) * dt, Space.Self); } catch { }
                        float s = Mathf.Max(0.02f, 1f - _spikeDebrisT / 2.2f);
                        try { tr.localScale = tr.localScale * 0.995f; } catch { }
                    }
                    if (_spikeShock != null)
                    {
                        _spikeShockT += dt / 1.25f;
                        float sk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_spikeShockT));
                        var cam = Camera.main;
                        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
                        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
                        float rr = _spikeR * Mathf.Lerp(0.3f, 2.4f, sk);
                        PlanetApi.SetRingPositions(_spikeShock, _spikeCenter, (cam != null ? cam.transform.forward : Vector3.forward), camRight, rr, 48);
                        var sc = new Color(1f, 0.6f, 0.2f, 0.9f * (1f - sk));
                        try { _spikeShock.startColor = sc; _spikeShock.endColor = sc; _spikeShock.startWidth = 0.5f * _spikeU * (1f - sk * 0.6f); _spikeShock.endWidth = _spikeShock.startWidth; } catch { }
                    }
                    _spikeSparkT -= dt;
                    if (_spikeSparkT <= 0f && _spikeDebrisT < 1.6f)
                    {
                        _spikeSparkT = 0.07f;
                        Vector3 p = _spikeCenter + UnityEngine.Random.onUnitSphere * (_spikeR * UnityEngine.Random.Range(0.4f, 1.6f));
                        SpawnFlash(p, _spikeR * 0.4f, new Color(1f, 0.55f, 0.15f, 0.7f), 0.5f);
                    }
                    Status = "Photoid Spike: planet shattered!";
                    if (_spikeT >= 2.4f)
                    {
                        CleanupSpike();
                        Status = "Photoid Spike: tap planet to launch again";
                    }
                }
                break;
        }
    }

    private void ImpactSpike()
    {
        try
        {
            var c = _spikeCenter;
            var r = _spikeR;
            var u = _spikeU;
            if (_spikeRoot != null) { PlanetApi.Destroy(_spikeRoot.gameObject); _spikeRoot = null; }
            if (_spikeTrail != null) { PlanetApi.Destroy(_spikeTrail.gameObject); _spikeTrail = null; }
            _spikeT = 0f;
            _spikeDebrisT = 0f;
            _spikeShockT = 0f;
            _spikeSparkT = 0f;
            _spikeState = 3;

            SpawnFlash(c, r * 3.4f, new Color(1f, 0.72f, 0.35f, 0.9f), 0.9f);
            SpawnFlash(c, r * 1.8f, new Color(1f, 0.95f, 0.85f, 0.95f), 0.6f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                Vector3 p = c + d * (r * UnityEngine.Random.Range(0.3f, 0.95f));
                SpawnFlash(p, r * UnityEngine.Random.Range(0.5f, 1.1f), new Color(1f, 0.6f, 0.2f, 0.85f), UnityEngine.Random.Range(0.5f, 1.0f));
            }

            for (int i = 0; i < 16; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                PlanetApi.Damage(c + d * (r * UnityEngine.Random.Range(0.2f, 0.8f)), r * 1.0f, 1f, 4.5f, true);
            }
            for (int i = 0; i < 14; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                PlanetApi.Damage(c + d * (r * 0.98f), r * 0.55f, 1f, 3.5f, true);
            }
            PlanetApi.Damage(c, r * 3.2f, 1f, 6f, true);

            _spikeShock = PlanetApi.CreateRing(FxRoot, "Mod_SpikeShock", new Color(1f, 0.6f, 0.2f, 0.9f), 0.5f * u, 48);

            for (int i = 0; i < 28; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                Vector3 p = c + d * (r * UnityEngine.Random.Range(0.4f, 1.0f));
                var go = PlanetApi.CreatePrimitive(UnityEngine.Random.value < 0.5f ? PrimitiveType.Cube : PrimitiveType.Sphere, FxRoot, Vector3.zero, Vector3.one * (UnityEngine.Random.Range(0.25f, 0.7f) * u), UnityEngine.Random.value < 0.35f ? new Color(1f, 0.5f, 0.15f, 1f) : new Color(0.12f, 0.1f, 0.1f, 1f));
                if (go == null) continue;
                go.transform.position = p;
                go.transform.rotation = UnityEngine.Random.rotation;
                Vector3 vel = (d * UnityEngine.Random.Range(0.7f, 1.4f) + UnityEngine.Random.insideUnitSphere * 0.35f).normalized * (r * UnityEngine.Random.Range(0.9f, 2.0f));
                _spikeDebris.Add(go.transform);
                _spikeDebrisVel.Add(vel);
            }
            Status = "Photoid Spike: IMPACT!";
        }
        catch { }
    }

    private void CleanupSpike()
    {
        try
        {
            if (_spikeRoot != null) PlanetApi.Destroy(_spikeRoot.gameObject);
            if (_spikeTrail != null) PlanetApi.Destroy(_spikeTrail.gameObject);
            if (_spikeShock != null) PlanetApi.Destroy(_spikeShock.gameObject);
        }
        catch { }
        _spikeRoot = null;
        _spikeTrail = null;
        _spikeShock = null;
        try
        {
            foreach (var tr in _spikeDebris) if (tr != null) PlanetApi.Destroy(tr.gameObject);
        }
        catch { }
        _spikeDebris.Clear();
        _spikeDebrisVel.Clear();
        _spikeState = 0;
        _spikeT = 0f;
    }

    // ================================================================ 7. FOUR-DIMENSIONAL SLICE

    private int _sliceState; // 0 none, 1 cutting, 2 entering 4D, 3 fading out
    private float _sliceT;
    private Vector3 _slicePos, _sliceCenter, _sliceNormal;
    private float _sliceR, _sliceU = 1f;
    private Vector3[] _sliceCutDirs;
    private int _sliceCutIndex;
    private float _sliceCutTick;
    private Transform _sliceRoot, _sliceHyper;
    private readonly List<Material> _sliceMats = new List<Material>();
    private readonly List<Color> _sliceMatColors = new List<Color>();
    private readonly List<LineRenderer> _sliceEdges = new List<LineRenderer>();
    private readonly List<Color> _sliceEdgeColors = new List<Color>();
    private readonly List<Transform> _sliceTargets = new List<Transform>();
    private readonly List<Vector3> _sliceOrigScales = new List<Vector3>();
    private readonly List<Quaternion> _sliceOrigRots = new List<Quaternion>();
    private readonly List<Renderer> _sliceHiddenRenderers = new List<Renderer>();
    private bool _sliceSaved;
    private float _sliceSparkT;
    private float _sliceFadeT;
    private bool _sliceHyperBuilt;

    private void StartSlice4D(Vector3 hitPos)
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            CleanupSlice4D(true);
            _slicePos = hitPos;
            _sliceCenter = c;
            _sliceR = r;
            _sliceU = Mathf.Max(0.5f, r / 5f);
            _sliceNormal = (hitPos - c).normalized;
            if (_sliceNormal.sqrMagnitude < 0.01f) _sliceNormal = Vector3.up;
            _sliceCutDirs = new Vector3[16];
            for (int i = 0; i < _sliceCutDirs.Length; i++)
            {
                Vector3 n = UnityEngine.Random.onUnitSphere;
                Vector3 d = Vector3.Cross(n, UnityEngine.Random.onUnitSphere);
                if (d.sqrMagnitude < 0.01f) d = Vector3.Cross(n, Vector3.up);
                if (d.sqrMagnitude < 0.01f) d = Vector3.Cross(n, Vector3.right);
                _sliceCutDirs[i] = d.normalized;
            }
            var vox = PlanetApi.FindVoxel();
            _sliceTargets.Clear();
            _sliceOrigScales.Clear();
            _sliceOrigRots.Clear();
            var targets = PlanetApi.GetPlanetVisualTargets(vox);
            foreach (var t in targets)
            {
                if (t == null) continue;
                _sliceTargets.Add(t);
                _sliceOrigScales.Add(t.localScale);
                _sliceOrigRots.Add(t.rotation);
            }
            _sliceHiddenRenderers.Clear();
            var rends = PlanetApi.GetPlanetRenderers(_sliceTargets);
            foreach (var rr in rends) if (rr != null) _sliceHiddenRenderers.Add(rr);
            _sliceSaved = _sliceTargets.Count > 0;
            _sliceState = 1;
            _sliceT = 0f;
            _sliceCutIndex = 0;
            _sliceCutTick = 0f;
            _sliceHyperBuilt = false;
            Status = "4D Slice: slicing planet...";
        }
        catch { }
    }

    private void SpawnSliceCut(Vector3 dir)
    {
        try
        {
            Vector3 c = _sliceCenter;
            float r = _sliceR;
            float u = _sliceU;
            Vector3 a = c - dir * (r * 1.55f);
            Vector3 b = c + dir * (r * 1.55f);
            SpawnLine(new[] { a, b }, new Color(0.72f, 0.32f, 1f, 0.95f), 0.16f * u, 0.55f, true);
            SpawnLine(new[] { a, b }, new Color(0.95f, 0.85f, 1f, 0.9f), 0.05f * u, 0.4f, false);
            SpawnFlash(a, r * 0.16f, new Color(0.75f, 0.4f, 1f, 0.85f), 0.35f);
            SpawnFlash(b, r * 0.16f, new Color(0.75f, 0.4f, 1f, 0.85f), 0.35f);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 p = c + dir * (i * r * 0.36f);
                if ((p - c).magnitude <= r * 1.0f)
                {
                    SpawnFlash(p, r * 0.12f, new Color(0.8f, 0.5f, 1f, 0.8f), 0.3f);
                    PlanetApi.Damage(p, r * 0.16f, 0.9f, 2.0f, true);
                }
            }
        }
        catch { }
    }

    private LineRenderer MakeLocalLine(Transform parent, Vector3 a, Vector3 b, Color color, float width)
    {
        try
        {
            var lr = PlanetApi.CreateBeam(parent, "Mod_4DEdge", color, width);
            if (lr == null) return null;
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.numCapVertices = 0;
            lr.numCornerVertices = 0;
            return lr;
        }
        catch { return null; }
    }

    private void AddSliceMat(Material m, Color c)
    {
        if (m == null) return;
        _sliceMats.Add(m);
        _sliceMatColors.Add(c);
    }

    private void AddSliceEdge(LineRenderer lr, Color c)
    {
        if (lr == null) return;
        _sliceEdges.Add(lr);
        _sliceEdgeColors.Add(c);
    }

    private void AddCubeEdges(Transform parent, float h, Color color, float width)
    {
        Vector3[] p = new Vector3[8];
        int idx = 0;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    p[idx++] = new Vector3(x * h, y * h, z * h);
        int[,] e =
        {
            {0,1},{2,3},{4,5},{6,7},
            {0,2},{1,3},{4,6},{5,7},
            {0,4},{1,5},{2,6},{3,7}
        };
        for (int i = 0; i < e.GetLength(0); i++)
            AddSliceEdge(MakeLocalLine(parent, p[e[i, 0]], p[e[i, 1]], color, width), color);
    }

    private Mesh _sliceQuadMesh;

    private void AddCubeFace(Transform parent, Vector3 localPos, Quaternion localRot, float size, Material mat)
    {
        try
        {
            var go = new GameObject("Mod_4DFace");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(size, size, 1f);
            if (_sliceQuadMesh == null) _sliceQuadMesh = PlanetApi.BuildQuadMesh();
            if (_sliceQuadMesh != null)
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.mesh = _sliceQuadMesh;
            }
            var mr = go.AddComponent<MeshRenderer>();
            try { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
            try { mr.receiveShadows = false; } catch { }
            if (mat != null) mr.material = mat;
        }
        catch { }
    }

    private void CreateSliceHypercube()
    {
        try
        {
            var rootGo = new GameObject("Mod_4DSlice");
            _sliceRoot = rootGo.transform;
            if (FxRoot != null) _sliceRoot.SetParent(FxRoot, true);
            var hyperGo = new GameObject("Hyper");
            _sliceHyper = hyperGo.transform;
            _sliceHyper.SetParent(_sliceRoot, false);
            _sliceRoot.position = _sliceCenter;
            _sliceHyper.localPosition = Vector3.zero;

            float hs = _sliceR * 0.72f;
            float hs2 = hs * 0.45f;
            Color purple = new Color(0.62f, 0.3f, 1f, 0.95f);
            Color purpleDim = new Color(0.45f, 0.2f, 0.8f, 0.7f);

            bool snapOk = _snapTex != null && _snapState == 2;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 pos = Vector3.zero;
                    Quaternion rot = Quaternion.identity;
                    if (axis == 0)
                    {
                        pos = new Vector3(sign * hs, 0f, 0f);
                        rot = Quaternion.Euler(0f, sign > 0 ? 90f : -90f, 0f);
                    }
                    else if (axis == 1)
                    {
                        pos = new Vector3(0f, sign * hs, 0f);
                        rot = Quaternion.Euler(sign > 0 ? -90f : 90f, 0f, 0f);
                    }
                    else
                    {
                        pos = new Vector3(0f, 0f, sign * hs);
                        rot = sign > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                    }
                    Material mat;
                    if (snapOk) mat = PlanetApi.MakeTexturedMat(new Color(1f, 1f, 1f, 0f), _snapTex);
                    else mat = PlanetApi.MakeTexturedMat(new Color(1f, 1f, 1f, 0f), IconGen.PlanetTexture());
                    AddSliceMat(mat, new Color(1f, 1f, 1f, 1f));
                    AddCubeFace(_sliceHyper, pos, rot, hs * 2f, mat);
                }
            }

            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 pos = Vector3.zero;
                    Quaternion rot = Quaternion.identity;
                    if (axis == 0) { pos = new Vector3(sign * hs2, 0f, 0f); rot = Quaternion.Euler(0f, sign > 0 ? 90f : -90f, 0f); }
                    else if (axis == 1) { pos = new Vector3(0f, sign * hs2, 0f); rot = Quaternion.Euler(sign > 0 ? -90f : 90f, 0f, 0f); }
                    else { pos = new Vector3(0f, 0f, sign * hs2); rot = sign > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f); }
                    var innerMat = PlanetApi.MakeMat(new Color(0.5f, 0.22f, 0.9f, 0.4f));
                    AddSliceMat(innerMat, new Color(0.5f, 0.22f, 0.9f, 0.4f));
                    AddCubeFace(_sliceHyper, pos, rot, hs2 * 2f, innerMat);
                }
            }

            AddCubeEdges(_sliceHyper, hs, purple, 0.12f * _sliceU);
            AddCubeEdges(_sliceHyper, hs2, purpleDim, 0.08f * _sliceU);

            for (int i = 0; i < 8; i++)
            {
                Vector3 d = new Vector3(((i & 1) == 0) ? -1f : 1f, ((i & 2) == 0) ? -1f : 1f, ((i & 4) == 0) ? -1f : 1f);
                AddSliceEdge(MakeLocalLine(_sliceHyper, d * hs, d * hs2, purpleDim, 0.07f * _sliceU), purpleDim);
            }

            _sliceHyperBuilt = true;
            ModMain.Instance?.LoggerInstance.Msg("[4D] snapshot " + (snapOk ? "ok" : "failed"));
        }
        catch { }
    }

    private void UpdateSliceHyper(float kFade, float spinMul)
    {
        try
        {
            if (_sliceHyper == null) return;
            _sliceHyper.Rotate(new Vector3(22f * spinMul * Time.deltaTime, 34f * spinMul * Time.deltaTime, 12f * spinMul * Time.deltaTime), Space.Self);
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 4f);
            float shrink = Mathf.Lerp(1f, 0.15f, kFade);
            _sliceRoot.position = _sliceCenter;
            _sliceRoot.localScale = new Vector3(pulse * shrink, pulse * shrink, pulse * shrink);

            float alpha = 1f - kFade;
            for (int i = 0; i < _sliceMats.Count; i++)
            {
                var m = _sliceMats[i];
                if (m == null) continue;
                var c = _sliceMatColors[i];
                c.a *= alpha;
                try { m.color = c; } catch { }
                try { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); } catch { }
            }
            for (int i = 0; i < _sliceEdges.Count; i++)
            {
                var lr = _sliceEdges[i];
                if (lr == null) continue;
                var c = _sliceEdgeColors[i];
                c.a *= (0.55f + 0.45f * Mathf.Sin(Time.time * 8f + i)) * alpha;
                try { lr.startColor = c; lr.endColor = c; } catch { }
            }
        }
        catch { }
    }

    private void HideSlicePlanetRenderers()
    {
        try
        {
            foreach (var rr in _sliceHiddenRenderers)
            {
                if (rr == null) continue;
                try { rr.enabled = false; } catch { }
            }
        }
        catch { }
    }

    private void RestoreSlicePlanet()
    {
        try
        {
            foreach (var rr in _sliceHiddenRenderers)
            {
                if (rr == null) continue;
                try { rr.enabled = true; } catch { }
            }
            if (_sliceSaved)
            {
                for (int i = 0; i < _sliceTargets.Count; i++)
                {
                    var tr = _sliceTargets[i];
                    if (tr == null) continue;
                    try { tr.localScale = _sliceOrigScales[i]; } catch { }
                    try { tr.rotation = _sliceOrigRots[i]; } catch { }
                }
            }
        }
        catch { }
        _sliceHiddenRenderers.Clear();
        _sliceTargets.Clear();
        _sliceOrigScales.Clear();
        _sliceOrigRots.Clear();
        _sliceSaved = false;
    }

    private void UpdateSlice4D(float dt)
    {
        if (_sliceState == 0) return;
        switch (_sliceState)
        {
            case 1:
                _sliceT += dt;
                _sliceCutTick -= dt;
                if (_sliceCutTick <= 0f && _sliceCutIndex < _sliceCutDirs.Length)
                {
                    _sliceCutTick = 0.09f;
                    if (_sliceCutDirs != null && _sliceCutIndex < _sliceCutDirs.Length)
                        SpawnSliceCut(_sliceCutDirs[_sliceCutIndex]);
                    _sliceCutIndex++;
                }
                Status = $"4D Slice: cutting {_sliceCutIndex}/{(_sliceCutDirs != null ? _sliceCutDirs.Length : 0)}";
                if (_sliceT >= 1.75f)
                {
                    _sliceState = 2;
                    _sliceT = 0f;
                    StartSnapshot(_sliceCenter, _sliceR);
                    Status = "4D Slice: entering 4D space...";
                }
                break;
            case 2:
                _sliceT += dt;
                TickSnapshot();
                if (!_sliceHyperBuilt && (_snapState == 2 || _snapState == 3))
                {
                    CreateSliceHypercube();
                    HideSlicePlanetRenderers();
                    SpawnFlash(_sliceCenter, _sliceR * 2.2f, new Color(0.65f, 0.35f, 1f, 0.7f), 0.8f);
                }
                if (_sliceHyperBuilt)
                {
                    UpdateSliceHyper(0f, 1f);
                    _sliceSparkT -= dt;
                    if (_sliceSparkT <= 0f)
                    {
                        _sliceSparkT = 0.09f;
                        Vector3 p = _sliceCenter + UnityEngine.Random.insideUnitSphere * (_sliceR * 1.1f);
                        SpawnFlash(p, _sliceR * 0.22f, new Color(0.72f, 0.38f, 1f, 0.8f), 0.4f);
                    }
                }
                Status = "4D Slice: planet in 4D space";
                if (_sliceT >= 2.2f)
                {
                    _sliceState = 3;
                    _sliceT = 0f;
                    _sliceFadeT = 0f;
                }
                break;
            case 3:
                _sliceT += dt;
                _sliceFadeT = Mathf.Clamp01(_sliceT / 2.4f);
                UpdateSliceHyper(_sliceFadeT, 1.8f);
                _sliceSparkT -= dt;
                if (_sliceSparkT <= 0f && _sliceFadeT < 0.95f)
                {
                    _sliceSparkT = 0.08f;
                    Vector3 p = _sliceCenter + UnityEngine.Random.insideUnitSphere * (_sliceR * 1.2f * (1f - _sliceFadeT * 0.8f));
                    SpawnFlash(p, _sliceR * 0.26f, new Color(0.72f, 0.38f, 1f, 0.85f), 0.45f);
                }
                Status = $"4D Slice: fading {Mathf.RoundToInt(_sliceFadeT * 100f)}%";
                if (_sliceFadeT >= 1f)
                {
                    var c = _sliceCenter;
                    var r = _sliceR;
                    SpawnFlash(c, r * 3.0f, new Color(0.7f, 0.4f, 1f, 0.8f), 1.0f);
                    for (int i = 0; i < 10; i++)
                        PlanetApi.Damage(c + UnityEngine.Random.insideUnitSphere * (r * 0.6f), r * 1.2f, 1f, 4f, true);
                    PlanetApi.Damage(c, r * 3.2f, 1f, 6f, true);
                    ReleaseSnapshot();
                    if (_sliceRoot != null) PlanetApi.Destroy(_sliceRoot.gameObject);
                    _sliceRoot = null;
                    _sliceHyper = null;
                    _sliceMats.Clear();
                    _sliceMatColors.Clear();
                    _sliceEdges.Clear();
                    _sliceEdgeColors.Clear();
                    _sliceHyperBuilt = false;
                    _sliceState = 0;
                    Status = "4D Slice: planet vanished into 4D";
                }
                break;
        }
    }

    private void CleanupSlice4D(bool restorePlanet)
    {
        if (restorePlanet) RestoreSlicePlanet();
        try
        {
            if (_sliceRoot != null) PlanetApi.Destroy(_sliceRoot.gameObject);
        }
        catch { }
        ReleaseSnapshot();
        _sliceRoot = null;
        _sliceHyper = null;
        _sliceMats.Clear();
        _sliceMatColors.Clear();
        _sliceEdges.Clear();
        _sliceEdgeColors.Clear();
        _sliceHyperBuilt = false;
        _sliceState = 0;
        _sliceT = 0f;
        _sliceCutIndex = 0;
        _sliceCutDirs = null;
    }

    // ================================================================ 8. MAGIC SPELLS

    private int _spellState; // 0 idle, 1 casting
    private float _spellT;
    private float _spellDur;
    private Vector3 _spellPos, _spellCenter, _spellNormal;
    private float _spellR, _spellU = 1f;
    private GameObject _spellProj;
    private LineRenderer _spellRing, _spellRing2, _spellRing3;
    private readonly List<LineRenderer> _spellRays = new List<LineRenderer>();
    private GameObject _spellDiscGo;
    private Material _spellDiscMat;
    private readonly List<GameObject> _spellPillars = new List<GameObject>();
    private readonly List<Vector3> _spellPillarBase = new List<Vector3>();
    private GameObject[] _meteorGos;
    private Vector3[] _meteorFrom;
    private Vector3[] _meteorTo;
    private float[] _meteorT;
    private bool[] _meteorHit;
    private GameObject[] _shardGos;
    private Vector3[] _shardFrom;
    private Vector3[] _shardTo;
    private float[] _shardT;
    private bool[] _shardHit;
    private Vector3[] _chainPts;
    private float _spellTick;
    private int _spellIndex;
    private int _spellTotal;
    private float _massAtStart = -1f;

    private int _boltKind; // 1 pyroblast, 2 chaos, 3 shadow, 4 lava, 5 smite
    private Vector3 _boltFrom, _boltTo;
    private float _boltDur;
    private Color _boltColor, _boltTrailColor, _boltExplColor;
    private float _boltSize, _boltRadius, _boltDmg;
    private bool _boltHit;
    private float _boltTick;
    private Vector3 _boltPrev;

    private void CleanupSpell()
    {
        if (_spellState != 0 && IsCast && ActiveSpell != MagicSpell.None)
        {
            try
            {
                float m = PlanetApi.GetMass();
                ModMain.Instance?.LoggerInstance.Msg($"[Spell] {ActiveSpell} end mass={m:F3} start={_massAtStart:F3}");
            }
            catch { }
        }
        try { if (_spellProj != null) PlanetApi.Destroy(_spellProj); } catch { }
        _spellProj = null;
        try { if (_spellRing != null) PlanetApi.Destroy(_spellRing.gameObject); } catch { }
        try { if (_spellRing2 != null) PlanetApi.Destroy(_spellRing2.gameObject); } catch { }
        try { if (_spellRing3 != null) PlanetApi.Destroy(_spellRing3.gameObject); } catch { }
        _spellRing = null;
        _spellRing2 = null;
        _spellRing3 = null;
        try { foreach (var lr in _spellRays) if (lr != null) PlanetApi.Destroy(lr.gameObject); } catch { }
        _spellRays.Clear();
        try { if (_spellDiscGo != null) PlanetApi.Destroy(_spellDiscGo); } catch { }
        _spellDiscGo = null;
        _spellDiscMat = null;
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
        if (_shardGos != null)
        {
            for (int i = 0; i < _shardGos.Length; i++)
                try { if (_shardGos[i] != null) PlanetApi.Destroy(_shardGos[i]); } catch { }
        }
        _shardGos = null;
        _shardFrom = null;
        _shardTo = null;
        _shardT = null;
        _shardHit = null;
        _chainPts = null;
        _boltKind = 0;
        _boltHit = false;
        CleanupVolcano();
        _drainActive = false;
        _drainHits = 0;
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
            _massAtStart = PlanetApi.GetMass();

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
                case MagicSpell.FrostNova: StartFrostNova(); break;
                case MagicSpell.Blizzard: StartBlizzard(); break;
                case MagicSpell.ArcaneExplosion: StartArcaneExplosion(); break;
                case MagicSpell.Pyroblast: StartPyroblast(); break;
                case MagicSpell.Hellfire: StartHellfire(); break;
                case MagicSpell.ChaosBolt: StartChaosBolt(); break;
                case MagicSpell.HolyNova: StartHolyNova(); break;
                case MagicSpell.Smite: StartSmite(); break;
                case MagicSpell.Consecration: StartConsecration(); break;
                case MagicSpell.LavaBurst: StartLavaBurst(); break;
                case MagicSpell.Thunderstorm: StartThunderstorm(); break;
                case MagicSpell.ShadowBolt: StartShadowBolt(); break;
                case MagicSpell.MagicArrow: StartMagicArrow(); break;
                case MagicSpell.IceBolt: StartIceBolt(); break;
                case MagicSpell.Implosion: StartImplosion(); break;
                case MagicSpell.DarkFire: StartDarkFire(); break;
                case MagicSpell.Starburst: StartStarburst(); break;
                case MagicSpell.DragonBreath: StartDragonBreath(); break;
                case MagicSpell.RockBlast: StartRockBlast(); break;
                case MagicSpell.AcidBurst: StartAcidBurst(); break;
                case MagicSpell.PoisonCloud: StartPoisonCloud(); break;
                case MagicSpell.Sunray: StartSunray(); break;
                case MagicSpell.DeathBlossom: StartDeathBlossom(); break;
                case MagicSpell.MassDistortion: StartMassDistortion(); break;
                case MagicSpell.FrozenOrb: StartFrozenOrb(); break;
                case MagicSpell.Nova: StartNova(); break;
                case MagicSpell.FireWall: StartFireWall(); break;
                case MagicSpell.ChargedBolt: StartChargedBolt(); break;
                case MagicSpell.GlacialSpike: StartGlacialSpike(); break;
                case MagicSpell.PoisonNova: StartPoisonNova(); break;
                case MagicSpell.BoneSpear: StartBoneSpear(); break;
                case MagicSpell.BlessedHammer: StartBlessedHammer(); break;
                case MagicSpell.FistOfHeavens: StartFistOfHeavens(); break;
                case MagicSpell.Volcano: StartVolcano(); break;
                case MagicSpell.Tornado: StartTornado(); break;
                case MagicSpell.ArcaneTorrent: StartArcaneTorrent(); break;
                case MagicSpell.BlackHole: StartBlackHole(); break;
                case MagicSpell.HeavensFury: StartHeavensFury(); break;
                case MagicSpell.BallLightning: StartBallLightning(); break;
                case MagicSpell.BoneStorm: StartBoneStorm(); break;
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
            Ptn.Zigzag(_spellCenter, _spellR, _spellNormal, 1.05f, 0.07f, 0.15f, 2);
            Status = "Lightning Bolt!";
        }
        catch { }
    }

    private void StartChainLightning()
    {
        try
        {
            int n = 24;
            _spellDur = n * 0.05f + 0.8f;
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
            Ptn.Zigzag(_spellCenter, _spellR, _spellNormal, 0.55f, 0.065f, 0.11f, 1);
            _spellIndex = 1;
            _spellTick = 0.05f;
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
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 6; i++)
            {
                var orb = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _spellPos, new Vector3(0.34f, 0.34f, 0.34f) * _spellU, (i % 2 == 0) ? new Color(1f, 0.5f, 0.12f, 0.95f) : new Color(1f, 0.78f, 0.3f, 0.95f));
                if (orb != null) { _spellPillars.Add(orb); _spellPillarBase.Add(_spellPos); }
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
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 8; i++)
            {
                var shard = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, planeCenter, new Vector3(0.12f, 0.12f, 0.42f) * _spellU, new Color(0.78f, 0.95f, 1f, 0.95f));
                if (shard != null) { _spellPillars.Add(shard); _spellPillarBase.Add(planeCenter); }
            }
            SpawnFlash(_spellPos, _spellR * 0.5f, new Color(0.7f, 0.94f, 1f, 0.8f), 0.4f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.15f, 8, 0.065f, 2.0f);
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
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 6; i++)
            {
                var orb = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, planeCenter, new Vector3(0.3f, 0.3f, 0.3f) * _spellU, new Color(0.24f, 0.06f, 0.42f, 0.9f));
                if (orb != null) { _spellPillars.Add(orb); _spellPillarBase.Add(planeCenter); }
            }
            SpawnFlash(_spellPos, _spellR * 0.55f, new Color(0.5f, 0.2f, 0.85f, 0.75f), 0.5f);
            Ptn.DoubleRing(_spellCenter, _spellR, _spellNormal, 0.17f, 0.31f, 10, 0.08f, 2.4f);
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

    private void StartDrain(float targetMass, float brush, float amp)
    {
        _drainActive = true;
        _drainTarget = targetMass;
        _drainT = 0f;
        _drainTick = 0f;
        _drainBrush = brush;
        _drainAmp = amp;
        _drainHits = 0;
        _drainLastMass = PlanetApi.GetMass();
        _drainStallT = 0f;
    }

    private bool UpdateDrain(float dt)
    {
        _drainT += dt;
        _drainTick -= dt;
        float m = PlanetApi.GetMass();
        if (m >= 0f && m <= _drainTarget) return true;
        if (_drainT > 7f) return true;
        if (m >= 0f && _drainLastMass >= 0f && m < _drainLastMass - 0.5f)
        {
            _drainLastMass = m;
            _drainStallT = 0f;
        }
        else if (_drainHits > 8)
        {
            _drainStallT += dt;
            if (_drainStallT > 2.6f) return true;
        }
        if (_drainTick <= 0f)
        {
            _drainTick = 0.06f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                Vector3 p = _spellCenter + d * (_spellR * 0.97f);
                Ptn.Hit(p, _spellR, _drainBrush, 1f, _drainAmp, true);
                _drainHits++;
            }
        }
        return false;
    }

    private void FinishArmageddon()
    {
        _drainActive = false;
        Ptn.Global(_spellCenter, _spellR, 5, 0.1f, 2.4f);
        float target = _massAtStart > 0f ? _massAtStart * 0.7f : -1f;
        ModMain.Instance?.LoggerInstance.Msg($"[Spell] Armageddon final mass={PlanetApi.GetMass():F3} target={target:F3} hits={_drainHits}");
        CleanupSpell();
        Status = SpellIntro(ActiveSpell);
    }

    private void FinishThunderstorm()
    {
        _drainActive = false;
        Ptn.Global(_spellCenter, _spellR, 5, 0.1f, 2.4f);
        float target = _massAtStart > 0f ? _massAtStart * 0.7f : -1f;
        ModMain.Instance?.LoggerInstance.Msg($"[Spell] Thunderstorm final mass={PlanetApi.GetMass():F3} target={target:F3} hits={_drainHits}");
        CleanupSpell();
        Status = SpellIntro(ActiveSpell);
    }

    private void SetRingAround(LineRenderer lr, Vector3 center, Vector3 axis, Vector3 refDir, float radius, Color color, float width)
    {
        if (lr == null) return;
        try
        {
            PlanetApi.SetRingPositions(lr, center, axis, refDir, radius, 48);
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = width;
            lr.endWidth = width;
        }
        catch { }
    }

    private void UpdateSpell(float dt)
    {
        if (_spellState == 0) return;
        bool sphereOk = PlanetApi.GetPlanetSphere(out var c, out var r);
        if (ActiveSpell == MagicSpell.BlackHole)
        {
            if (!sphereOk || PlanetApi.FindVoxel() == null) { c = _spellCenter; r = _spellR; }
        }
        else if (!sphereOk) { CleanupSpell(); return; }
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
            case MagicSpell.FrostNova: UpdateFrostNova(dt); break;
            case MagicSpell.Blizzard: UpdateBlizzard(dt); break;
            case MagicSpell.ArcaneExplosion: UpdateArcaneExplosion(dt); break;
            case MagicSpell.Pyroblast: UpdateBoltSpell(dt); break;
            case MagicSpell.Hellfire: UpdateHellfire(dt); break;
            case MagicSpell.ChaosBolt: UpdateBoltSpell(dt); break;
            case MagicSpell.HolyNova: UpdateHolyNova(dt); break;
            case MagicSpell.Smite: UpdateBoltSpell(dt); break;
            case MagicSpell.Consecration: UpdateConsecration(dt); break;
            case MagicSpell.LavaBurst: UpdateBoltSpell(dt); break;
            case MagicSpell.Thunderstorm: UpdateThunderstorm(dt); break;
            case MagicSpell.ShadowBolt: UpdateBoltSpell(dt); break;
            case MagicSpell.MagicArrow: UpdateBoltSpell(dt); break;
            case MagicSpell.IceBolt: UpdateBoltSpell(dt); break;
            case MagicSpell.Implosion: UpdateImplosion(dt); break;
            case MagicSpell.DarkFire: UpdateDarkFire(dt); break;
            case MagicSpell.Starburst: UpdateStarburst(dt); break;
            case MagicSpell.DragonBreath: UpdateDragonBreath(dt); break;
            case MagicSpell.RockBlast: UpdateRockBlast(dt); break;
            case MagicSpell.AcidBurst: UpdateAcidBurst(dt); break;
            case MagicSpell.PoisonCloud: UpdatePoisonCloud(dt); break;
            case MagicSpell.Sunray: UpdateSunray(dt); break;
            case MagicSpell.DeathBlossom: UpdateDeathBlossom(dt); break;
            case MagicSpell.MassDistortion: UpdateMassDistortion(dt); break;
            case MagicSpell.FrozenOrb: UpdateFrozenOrb(dt); break;
            case MagicSpell.Nova: UpdateNova(dt); break;
            case MagicSpell.FireWall: UpdateFireWall(dt); break;
            case MagicSpell.ChargedBolt: UpdateChargedBolt(dt); break;
            case MagicSpell.GlacialSpike: UpdateGlacialSpike(dt); break;
            case MagicSpell.PoisonNova: UpdatePoisonNova(dt); break;
            case MagicSpell.BoneSpear: UpdateBoneSpear(dt); break;
            case MagicSpell.BlessedHammer: UpdateBlessedHammer(dt); break;
            case MagicSpell.FistOfHeavens: UpdateFistOfHeavens(dt); break;
            case MagicSpell.Volcano: UpdateVolcano(dt); break;
            case MagicSpell.Tornado: UpdateTornado(dt); break;
            case MagicSpell.ArcaneTorrent: UpdateArcaneTorrent(dt); break;
            case MagicSpell.BlackHole: UpdateBlackHole(dt); break;
            case MagicSpell.HeavensFury: UpdateHeavensFury(dt); break;
            case MagicSpell.BallLightning: UpdateBallLightning(dt); break;
            case MagicSpell.BoneStorm: UpdateBoneStorm(dt); break;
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
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.25f);
            Ptn.Scatter(_spellCenter, _spellR, _spellNormal, 0.34f, 5, 0.085f, 2.3f);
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
                _spellTick = 0.05f;
                Vector3 a = _chainPts[_spellIndex - 1];
                Vector3 b = _chainPts[_spellIndex];
                SpawnLine(BuildJagged(a, b, 6, _spellR * 0.14f), new Color(0.75f, 0.92f, 1f, 1f), 0.18f * _spellU, 0.32f, true);
                SpawnLine(BuildJagged(a, b, 4, _spellR * 0.22f), new Color(0.5f, 0.75f, 1f, 0.6f), 0.36f * _spellU, 0.24f, true);
                SpawnFlash(b, _spellR * 0.38f, new Color(0.8f, 0.95f, 1f, 0.85f), 0.3f);
                {
                    Vector3 bn = b - _spellCenter;
                    if (bn.sqrMagnitude < 1e-4f) bn = _spellNormal;
                    Ptn.Zigzag(_spellCenter, _spellR, bn.normalized, 0.5f, 0.065f, 0.11f, 0, true, 2.8f);
                }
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
                    {
                        Vector3 mn = hp - _spellCenter;
                        if (mn.sqrMagnitude < 1e-4f) mn = UnityEngine.Random.onUnitSphere;
                        Ptn.Crater(_spellCenter, _spellR, mn.normalized, 0.85f);
                    }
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
            Vector3 tangent0 = Vector3.Cross(_spellNormal, refDir).normalized;
            float prog = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_spellT / 1.2f));
            for (int i = 0; i < _spellPillars.Count; i++)
            {
                var p = _spellPillars[i];
                if (p == null) continue;
                float a = i / (float)_spellPillars.Count * Mathf.PI * 2f + prog * 1.8f;
                float rr = Mathf.Lerp(0.08f, 0.78f, prog) + 0.04f * Mathf.Sin(_spellT * 9f + i);
                Vector3 dirR = refDir * Mathf.Cos(a) + tangent0 * Mathf.Sin(a);
                Vector3 pos = _spellCenter + (_spellNormal + dirR * rr).normalized * (_spellR * 1.02f + 0.12f * _spellU);
                p.transform.position = pos;
                float ss = (0.62f + 0.3f * Mathf.Sin(_spellT * 20f + i * 1.3f)) * _spellU * (1f - prog * 0.45f);
                p.transform.localScale = new Vector3(0.34f * ss, 0.34f * ss, 0.34f * ss);
            }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.10f;
            Vector3 tangent = Vector3.Cross(_spellNormal, refDir).normalized;
            _spellIndex++;
            float a = (_spellIndex % 14) / 14f * Mathf.PI * 2f + Mathf.Floor(_spellIndex / 14f) * 0.45f;
            Vector3 p = _spellPos + (refDir * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (p - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.26f, new Color(1f, 0.5f, 0.15f, 0.75f), 0.5f);
            Ptn.Hit(onSphere, _spellR, 0.09f, 0.95f, 2.6f, true);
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
        if (_spellPillars.Count > 0)
        {
            Vector3 side2 = Vector3.Cross(_spellNormal, refDir).normalized;
            int pn = _spellPillars.Count;
            for (int i = 0; i < pn; i++)
            {
                var p = _spellPillars[i];
                if (p == null) continue;
                float ang = i / (float)pn * Mathf.PI * 2f + _spellT * (frost ? 2.2f : 1.1f);
                Vector3 dirR = refDir * Mathf.Cos(ang) + side2 * Mathf.Sin(ang);
                if (frost)
                {
                    p.transform.position = planeCenter + dirR * rad;
                    p.transform.rotation = PlanetApi.LookRot(dirR, _spellNormal);
                    float ss = (0.55f + 0.45f * Mathf.Sin(_spellT * 9f + i)) * _spellU;
                    p.transform.localScale = new Vector3(0.12f * _spellU, 0.12f * _spellU, 0.44f * ss);
                }
                else
                {
                    float rise = Mathf.Sin(k * Mathf.PI) * _spellR * 0.18f;
                    p.transform.position = planeCenter + dirR * rad + _spellNormal * rise;
                    float ss = (0.6f + 0.5f * Mathf.Sin(k * Mathf.PI)) * _spellU;
                    p.transform.localScale = new Vector3(0.3f * ss, 0.3f * ss, 0.3f * ss);
                }
            }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.95f)
        {
            _spellTick = 0.12f;
            Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
            int segs = frost ? 4 : 3;
            for (int i = 0; i < segs; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = planeCenter + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
                Vector3 onSphere = _spellCenter + (p - _spellCenter).normalized * _spellR;
                if (frost) Ptn.IceHit(onSphere, _spellR, 0.09f, 0.95f, 2.6f, true);
                else Ptn.Hit(onSphere, _spellR, 0.1f, 0.9f, 2.6f, true);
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
                {
                    Vector3 an = p - _spellCenter;
                    if (an.sqrMagnitude < 1e-4f) an = UnityEngine.Random.onUnitSphere;
                    Ptn.Crater(_spellCenter, _spellR, an.normalized, 1.15f);
                }
                SpawnLine(BuildJagged(SkyAbove(p, _spellR * 2.6f, 0f), p, 8, _spellR * 0.15f), new Color(1f, 0.6f, 0.25f, 0.9f), 0.16f * _spellU, 0.3f, true);
            }
            else
            {
                Vector3 top = SkyAbove(p, _spellR * 2.6f, 0f);
                SpawnLine(BuildJagged(top, p, 10, _spellR * 0.16f), new Color(0.8f, 0.94f, 1f, 1f), 0.2f * _spellU, 0.35f, true);
                SpawnFlash(p, _spellR * 0.55f, new Color(0.8f, 0.95f, 1f, 0.9f), 0.4f);
                {
                    Vector3 an = p - _spellCenter;
                    if (an.sqrMagnitude < 1e-4f) an = UnityEngine.Random.onUnitSphere;
                    Ptn.Zigzag(_spellCenter, _spellR, an.normalized, 0.62f, 0.065f, 0.12f, 1);
                }
            }
        }
        if (!_drainActive) Status = $"Armageddon! ({Mathf.Min(_spellIndex, _spellTotal)}/{_spellTotal})";
        if (!_drainActive && _spellT >= _spellDur)
        {
            float target = _massAtStart > 0f ? _massAtStart * 0.7f : -1f;
            float cur = PlanetApi.GetMass();
            if (target > 0f && cur > target * 1.02f)
            {
                SpawnFlash(_spellCenter, _spellR * 2.0f, new Color(1f, 0.7f, 0.3f, 0.6f), 0.9f);
                StartDrain(target, 0.3f, 6.0f);
            }
            else FinishArmageddon();
        }
        if (_drainActive && UpdateDrain(dt)) FinishArmageddon();
    }

    // ---------------------------------------------------------------- WoW-inspired spells

    private LineRenderer CreateSpellRing(string name, Color color, float width)
    {
        try { return PlanetApi.CreateRing(FxRoot, name, color, width, 48); }
        catch { return null; }
    }

    private void SetSpellRing(LineRenderer lr, float radius, Color color, float width)
    {
        if (lr == null) return;
        try
        {
            var cam = Camera.main;
            Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
            Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
            PlanetApi.SetRingPositions(lr, planeCenter, _spellNormal, refDir, radius, 48);
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = width;
            lr.endWidth = width;
        }
        catch { }
    }

    private void SetSpellRingAxis(LineRenderer lr, float radius, Vector3 axis, Vector3 refDir, Color color, float width)
    {
        if (lr == null) return;
        try
        {
            Vector3 n = axis.sqrMagnitude > 1e-4f ? axis.normalized : _spellNormal;
            Vector3 rd = refDir - n * Vector3.Dot(refDir, n);
            if (rd.sqrMagnitude < 1e-4f) rd = Vector3.Cross(n, Vector3.up);
            if (rd.sqrMagnitude < 1e-4f) rd = Vector3.Cross(n, Vector3.right);
            rd = rd.normalized;
            Vector3 pc = _spellCenter + n * (_spellR * 0.98f);
            PlanetApi.SetRingPositions(lr, pc, n, rd, radius, 48);
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = width;
            lr.endWidth = width;
        }
        catch { }
    }

    private void StartBoltSpell(int kind, Vector3 from, Vector3 to, float dur, Color color, Color trailColor, Color explColor, float size, float radius, float dmg)
    {
        try
        {
            _boltKind = kind;
            _boltFrom = from;
            _boltTo = to;
            _boltDur = Mathf.Max(0.15f, dur);
            _boltColor = color;
            _boltTrailColor = trailColor;
            _boltExplColor = explColor;
            _boltSize = size;
            _boltRadius = radius;
            _boltDmg = dmg;
            _boltHit = false;
            _boltTick = 0f;
            _boltPrev = from;
            _spellDur = _boltDur + 0.9f;
            Vector3 dir = to - from;
            if (dir.sqrMagnitude < 1e-5f) dir = Vector3.up;
            dir = dir.normalized;
            float u = _spellU;
            bool arrow = kind == 6 || kind == 7 || kind == 2 || kind == 3;
            if (arrow)
            {
                float len = kind == 6 ? 1.25f : (kind == 7 ? 1.35f : 1.5f);
                _spellProj = PlanetApi.CreateArrow(FxRoot, color, len * u);
            }
            else if (kind == 5)
                _spellProj = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, from, new Vector3(size * 0.7f, size * 0.7f, size * 0.7f) * u, color);
            else
                _spellProj = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, from, new Vector3(size, size, size) * u, color);
            if (_spellProj != null)
            {
                _spellProj.transform.position = from;
                if (arrow)
                {
                    try { _spellProj.transform.rotation = PlanetApi.LookRot(dir, Vector3.up); } catch { }
                }
            }
        }
        catch { }
    }

    private void UpdateBoltSpell(float dt)
    {
        if (_boltKind == 0) { CleanupSpell(); return; }
        if (!_boltHit)
        {
            float k = Mathf.Clamp01(_spellT / _boltDur);
            Vector3 pos = Vector3.Lerp(_boltFrom, _boltTo, k * k);
            if (_boltKind == 2)
            {
                Vector3 d0 = (_boltTo - _boltFrom).normalized;
                Vector3 s1 = Vector3.Cross(d0, Vector3.up);
                if (s1.sqrMagnitude < 1e-4f) s1 = Vector3.Cross(d0, Vector3.right);
                s1 = s1.normalized;
                Vector3 s2 = Vector3.Cross(d0, s1).normalized;
                float amp = _spellR * 0.32f * Mathf.Sin(k * Mathf.PI);
                pos += s1 * (Mathf.Sin(_spellT * 26f) * amp) + s2 * (Mathf.Cos(_spellT * 21f) * amp * 0.7f);
            }
            else if (_boltKind == 4)
            {
                Vector3 up = Camera.main != null ? Camera.main.transform.up : Vector3.up;
                pos += up * (Mathf.Sin(k * Mathf.PI) * _spellR * 0.6f);
            }
            if (_spellProj != null)
            {
                _spellProj.transform.position = pos;
                if (_boltKind == 6 || _boltKind == 7 || _boltKind == 2 || _boltKind == 3)
                {
                    Vector3 vel = pos - _boltPrev;
                    if (vel.sqrMagnitude > 1e-8f)
                    {
                        try { _spellProj.transform.rotation = PlanetApi.LookRot(vel.normalized, Vector3.up); } catch { }
                    }
                    _boltPrev = pos;
                }
                else if (_boltKind != 5)
                {
                    float s = _boltSize * _spellU * (1f + 0.12f * Mathf.Sin(Time.time * 28f));
                    _spellProj.transform.localScale = new Vector3(s, s, s);
                }
            }
            _boltTick -= dt;
            if (_boltTick <= 0f)
            {
                if (_boltKind == 5)
                {
                    _boltTick = 0.03f;
                    Vector3 top = SkyAbove(pos, _spellR * 2.8f, 0f);
                    SpawnLine(new[] { top, pos }, new Color(1f, 0.92f, 0.6f, 0.95f), 0.36f * _spellU, 0.16f, true);
                    SpawnLine(new[] { top, pos }, new Color(1f, 1f, 0.92f, 0.95f), 0.12f * _spellU, 0.16f, false);
                    SpawnFlash(pos, _boltRadius * 0.35f, _boltTrailColor, 0.3f);
                }
                else if (_boltKind == 6)
                {
                    _boltTick = 0.02f;
                    SpawnFlash(pos, _boltRadius * 0.5f, _boltTrailColor, 0.25f);
                }
                else if (_boltKind == 1)
                {
                    _boltTick = 0.035f;
                    SpawnFlash(pos, _boltRadius * 0.55f, _boltTrailColor, 0.45f);
                    SpawnFlash(pos + UnityEngine.Random.insideUnitSphere * (_boltRadius * 0.4f), _boltRadius * 0.35f, new Color(1f, 0.8f, 0.3f, 0.8f), 0.4f);
                }
                else if (_boltKind == 3)
                {
                    _boltTick = 0.05f;
                    SpawnFlash(pos, _boltRadius * 0.45f, new Color(0.22f, 0.06f, 0.4f, 0.85f), 0.5f);
                }
                else if (_boltKind == 7)
                {
                    _boltTick = 0.03f;
                    SpawnFlash(pos, _boltRadius * 0.35f, new Color(0.85f, 0.96f, 1f, 0.8f), 0.3f);
                }
                else
                {
                    _boltTick = 0.04f;
                    SpawnFlash(pos, _boltRadius * 0.35f, _boltTrailColor, 0.35f);
                }
            }
            if (k >= 1f)
            {
                _boltHit = true;
                if (_spellProj != null) { PlanetApi.Destroy(_spellProj); _spellProj = null; }
                BoltExplode();
            }
            return;
        }
        if (_spellT >= _spellDur)
        {
            CleanupSpell();
            Status = SpellIntro(ActiveSpell);
        }
    }

    private void BoltExplode()
    {
        try
        {
            Vector3 p = _boltTo;
            float r = _boltRadius;
            float u = _spellU;
            SpawnFlash(p, r * 1.8f, _boltExplColor, 0.75f);
            SpawnFlash(p, r * 0.9f, new Color(1f, 1f, 1f, 0.85f), 0.45f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 off = UnityEngine.Random.insideUnitSphere * (r * 0.45f);
                SpawnFlash(p + off, r * UnityEngine.Random.Range(0.5f, 1.0f), _boltExplColor, UnityEngine.Random.Range(0.5f, 0.9f));
            }
            Vector3 bn = (p - _spellCenter);
            if (bn.sqrMagnitude < 1e-4f) bn = _spellNormal;
            bn = bn.normalized;
            switch (_boltKind)
            {
                case 1:
                    Ptn.Crater(_spellCenter, _spellR, bn, 1.5f);
                    Ptn.Star(_spellCenter, _spellR, bn, 5, 0.55f, 0.075f, 3.0f, false);
                    break;
                case 2:
                    Ptn.Scatter(_spellCenter, _spellR, bn, 0.24f, 6, 0.075f, 2.8f);
                    Ptn.Ring(_spellCenter, _spellR, bn, 0.3f, 7, 0.07f, 2.6f);
                    break;
                case 3:
                    Ptn.Band(_spellCenter, _spellR, bn, 0.55f, 8, 0.07f, 3.0f, 0.05f);
                    Ptn.Scatter(_spellCenter, _spellR, bn, 0.1f, 3, 0.07f, 2.8f);
                    break;
                case 4:
                    Ptn.Crater(_spellCenter, _spellR, bn, 1.05f);
                    Ptn.Ring(_spellCenter, _spellR, bn, 0.42f, 8, 0.08f, 2.8f);
                    break;
                case 5:
                    Ptn.Cross(_spellCenter, _spellR, bn, 0.62f, 0.075f, 3.2f);
                    break;
                case 6:
                    Ptn.Band(_spellCenter, _spellR, bn, 0.82f, 12, 0.042f, 2.6f, 0.0f);
                    Ptn.Hit(p, _spellR, 0.14f, 1f, 4.5f, true);
                    break;
                case 7:
                    Ptn.Crater(_spellCenter, _spellR, bn, 0.8f, true, true);
                    Ptn.Star(_spellCenter, _spellR, bn, 4, 0.36f, 0.07f, 2.6f, false, true, true);
                    break;
                default:
                    PlanetApi.Damage(p, r, 1f, 3.2f, true);
                    break;
            }
            if (_boltKind == 1)
            {
                SpawnFlash(p, r * 2.4f, new Color(1f, 0.45f, 0.1f, 0.7f), 1.3f);
                for (int i = 0; i < 6; i++)
                    SpawnFlash(p + UnityEngine.Random.insideUnitSphere * (r * 0.6f), r * 0.5f, new Color(1f, 0.55f, 0.15f, 0.7f), 1.0f + i * 0.12f);
            }
            else if (_boltKind == 2)
            {
                SpawnFlash(p, r * 1.3f, new Color(0.45f, 1f, 0.4f, 0.75f), 0.8f);
                SpawnFlash(p, r * 1.1f, new Color(0.7f, 0.3f, 1f, 0.7f), 0.9f);
            }
            else if (_boltKind == 3)
            {
                SpawnFlash(p, r * 1.2f, new Color(0.35f, 0.1f, 0.55f, 0.85f), 0.9f);
            }
            else if (_boltKind == 4)
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector3 off = UnityEngine.Random.onUnitSphere * (r * UnityEngine.Random.Range(0.4f, 1.0f));
                    SpawnFlash(p + off, r * 0.35f, new Color(1f, 0.5f, 0.1f, 0.8f), 0.6f);
                }
            }
            else if (_boltKind == 5)
            {
                Vector3 top = SkyAbove(p, _spellR * 2.8f, 0f);
                SpawnLine(new[] { top, p }, new Color(1f, 0.9f, 0.55f, 1f), 0.5f * u, 0.5f, true);
                SpawnLine(new[] { top, p }, new Color(1f, 1f, 0.9f, 1f), 0.18f * u, 0.4f, false);
                SpawnFlash(p, r * 1.6f, new Color(1f, 0.9f, 0.5f, 0.8f), 0.7f);
            }
            else if (_boltKind == 6)
            {
                for (int i = 0; i < 5; i++)
                    SpawnFlash(p + UnityEngine.Random.insideUnitSphere * (r * 0.3f), r * 0.3f, new Color(1f, 0.72f, 0.95f, 0.85f), 0.35f + i * 0.05f);
            }
            else if (_boltKind == 7)
            {
                for (int i = 0; i < 8; i++)
                    SpawnFlash(p + UnityEngine.Random.onUnitSphere * (r * UnityEngine.Random.Range(0.2f, 0.7f)), r * 0.32f, new Color(0.65f, 0.9f, 1f, 0.85f), 0.45f + i * 0.04f);
                SpawnFlash(p, r * 1.4f, new Color(0.8f, 0.95f, 1f, 0.75f), 0.6f);
            }
            Status = "BOOM!";
        }
        catch { }
    }

    private void StartPyroblast()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.6f, -_spellR * 1.2f);
            StartBoltSpell(1, from, _spellPos, 0.75f, new Color(1f, 0.5f, 0.15f, 1f), new Color(1f, 0.6f, 0.2f, 0.85f), new Color(1f, 0.55f, 0.15f, 0.85f), 0.9f, _spellR * 0.55f, 4f);
            Status = "Pyroblast!";
        }
        catch { }
    }

    private void StartChaosBolt()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.4f, _spellR * 0.8f);
            StartBoltSpell(2, from, _spellPos, 0.55f, new Color(0.5f, 1f, 0.4f, 1f), new Color(0.45f, 0.95f, 0.4f, 0.85f), new Color(0.55f, 1f, 0.45f, 0.85f), 0.6f, _spellR * 0.42f, 3.4f);
            Status = "Chaos Bolt!";
        }
        catch { }
    }

    private void StartShadowBolt()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.4f, -_spellR * 0.8f);
            StartBoltSpell(3, from, _spellPos, 0.5f, new Color(0.45f, 0.2f, 0.75f, 1f), new Color(0.5f, 0.25f, 0.85f, 0.85f), new Color(0.4f, 0.15f, 0.7f, 0.9f), 0.55f, _spellR * 0.38f, 3.0f);
            Status = "Shadow Bolt!";
        }
        catch { }
    }

    private void StartLavaBurst()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.4f, _spellR * 0.5f);
            StartBoltSpell(4, from, _spellPos, 0.55f, new Color(1f, 0.45f, 0.1f, 1f), new Color(1f, 0.5f, 0.15f, 0.85f), new Color(1f, 0.5f, 0.12f, 0.85f), 0.65f, _spellR * 0.42f, 3.4f);
            Status = "Lava Burst!";
        }
        catch { }
    }

    private void StartSmite()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.8f, 0f);
            StartBoltSpell(5, from, _spellPos, 0.4f, new Color(1f, 0.92f, 0.6f, 1f), new Color(1f, 0.9f, 0.5f, 0.85f), new Color(1f, 0.92f, 0.55f, 0.85f), 0.7f, _spellR * 0.42f, 3.6f);
            Status = "Smite!";
        }
        catch { }
    }

    private void StartFrostNova()
    {
        try
        {
            _spellDur = 1.25f;
            _spellRing = CreateSpellRing("Mod_FrostNovaRing", new Color(0.65f, 0.92f, 1f, 0.95f), 0.3f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_FrostNovaRing2", new Color(0.9f, 0.98f, 1f, 0.85f), 0.14f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.12f, new Color(0.65f, 0.92f, 1f, 0.95f), 0.3f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.08f, new Color(0.9f, 0.98f, 1f, 0.85f), 0.14f * _spellU);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion spikeRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                Vector3 off = (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * (_spellR * 0.45f);
                Vector3 basePos = _spellPos + off;
                var spike = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.16f, 0.5f, 0.16f) * _spellU, new Color(0.75f, 0.94f, 1f, 0.95f));
                if (spike != null)
                {
                    spike.transform.position = basePos;
                    spike.transform.rotation = spikeRot;
                    _spellPillars.Add(spike);
                    _spellPillarBase.Add(basePos);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.55f, new Color(0.72f, 0.94f, 1f, 0.85f), 0.45f);
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.0f, true, true);
            Ptn.Star(_spellCenter, _spellR, _spellNormal, 6, 0.46f, 0.075f, 2.8f, true, true, true);
            Status = "Frost Nova!";
        }
        catch { }
    }

    private void UpdateFrostNova(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.12f, 1.08f, Mathf.SmoothStep(0f, 1f, k));
        SetSpellRing(_spellRing, rad, new Color(0.65f, 0.92f, 1f, 0.95f * (1f - k * 0.8f)), 0.3f * _spellU * (1f - k * 0.5f));
        SetSpellRing(_spellRing2, rad * 0.7f, new Color(0.9f, 0.98f, 1f, 0.85f * (1f - k * 0.8f)), 0.14f * _spellU * (1f - k * 0.5f));
        float pk = Mathf.Sin(Mathf.Clamp01(_spellT / 0.6f) * Mathf.PI);
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float h = (0.2f + pk * 1.1f) * _spellU;
            p.transform.localScale = new Vector3(0.16f * _spellU, h, 0.16f * _spellU);
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            p.transform.position = b + _spellNormal * h;
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.14f;
            var cam = Camera.main;
            Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
            Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 pt = _spellCenter + _spellNormal * _spellR + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (pt - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.24f, new Color(0.72f, 0.94f, 1f, 0.75f), 0.4f);
            Ptn.IceHit(onSphere, _spellR, 0.07f, 0.95f, 2.2f, true);
        }
        Status = "Frost Nova!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartBlizzard()
    {
        try
        {
            int n = 68;
            _spellDur = n * 0.055f + 1.1f;
            _shardGos = new GameObject[n];
            _shardFrom = new Vector3[n];
            _shardTo = new Vector3[n];
            _shardT = new float[n];
            _shardHit = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                _shardTo[i] = _spellCenter + d * (_spellR * 0.99f);
                Vector3 tan = Vector3.Cross(d, UnityEngine.Random.onUnitSphere).normalized;
                if (tan.sqrMagnitude < 0.01f) tan = Vector3.right;
                _shardFrom[i] = _shardTo[i] + d * (_spellR * UnityEngine.Random.Range(0.45f, 0.85f)) + tan * (UnityEngine.Random.Range(-0.3f, 0.3f) * _spellR);
                _shardT[i] = -i * 0.055f;
            }
            SpawnFlash(_spellPos, _spellR * 0.5f, new Color(0.7f, 0.92f, 1f, 0.75f), 0.5f);
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.0f, true, true);
            Status = "Blizzard!";
        }
        catch { }
    }

    private void UpdateBlizzard(float dt)
    {
        if (_shardGos == null) { CleanupSpell(); return; }
        int n = _shardGos.Length;
        for (int i = 0; i < n; i++)
        {
            _shardT[i] += dt;
            if (_shardT[i] < 0f || _shardHit[i]) continue;
            float k = Mathf.Clamp01(_shardT[i] / 0.75f);
            if (_shardGos[i] == null)
            {
                float sz = UnityEngine.Random.Range(0.55f, 1.0f) * _spellU;
                var go = PlanetApi.CreateTexturedQuad(FxRoot, "Mod_Snowflake", IconGen.SnowflakeTexture(), new Color(0.9f, 0.97f, 1f, 0.96f), _shardFrom[i], sz);
                _shardGos[i] = go;
            }
            if (_shardGos[i] != null)
            {
                Vector3 p = Vector3.Lerp(_shardFrom[i], _shardTo[i], k);
                float wob = Mathf.Sin(_shardT[i] * 5.5f + i * 1.7f) * 0.3f;
                Vector3 side = Vector3.Cross((_shardTo[i] - _shardFrom[i]).normalized, Vector3.up);
                if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                p += side.normalized * (wob * _spellR * 0.12f);
                _shardGos[i].transform.position = p;
                var cam = Camera.main;
                float spin = _shardT[i] * 90f * ((i % 2 == 0) ? 1f : -1f);
                if (cam != null) { try { _shardGos[i].transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, spin); } catch { } }
            }
            if (k >= 1f)
            {
                _shardHit[i] = true;
                if (_shardGos[i] != null) { PlanetApi.Destroy(_shardGos[i]); _shardGos[i] = null; }
                Vector3 hp = _shardTo[i];
                SpawnFlash(hp, _spellR * 0.35f, new Color(0.75f, 0.94f, 1f, 0.85f), 0.4f);
                Ptn.IceHit(hp, _spellR, 0.1f, 0.95f, 3.0f, true);
            }
        }
        Status = "Blizzard!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartArcaneExplosion()
    {
        try
        {
            _spellDur = 1.2f;
            _spellRing = CreateSpellRing("Mod_ArcaneRing", new Color(0.85f, 0.4f, 1f, 0.95f), 0.3f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_ArcaneRing2", new Color(0.65f, 0.3f, 1f, 0.85f), 0.2f * _spellU);
            _spellRing3 = CreateSpellRing("Mod_ArcaneRing3", new Color(1f, 0.6f, 1f, 0.85f), 0.14f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.1f, new Color(0.85f, 0.4f, 1f, 0.95f), 0.3f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.08f, new Color(0.65f, 0.3f, 1f, 0.85f), 0.2f * _spellU);
            SetSpellRing(_spellRing3, _spellR * 0.06f, new Color(1f, 0.6f, 1f, 0.85f), 0.14f * _spellU);
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(0.85f, 0.45f, 1f, 0.85f), 0.55f);
            SpawnFlash(_spellPos, _spellR * 0.4f, new Color(1f, 0.8f, 1f, 0.9f), 0.4f);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 6; i++)
            {
                var mote = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _spellPos, new Vector3(0.26f, 0.26f, 0.26f) * _spellU, (i % 2 == 0) ? new Color(0.9f, 0.5f, 1f, 0.95f) : new Color(1f, 0.78f, 1f, 0.95f));
                if (mote != null) { _spellPillars.Add(mote); _spellPillarBase.Add(_spellPos); }
            }
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.0f);
            Ptn.Spiral(_spellCenter, _spellR, _spellNormal, 2.0f, 0.5f, 14, 0.07f, 2.8f);
            Status = "Arcane Explosion!";
        }
        catch { }
    }

    private void UpdateArcaneExplosion(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.1f, 1.1f, Mathf.SmoothStep(0f, 1f, k));
        {
            var cam0 = Camera.main;
            Vector3 rd0 = cam0 != null ? cam0.transform.right : Vector3.right;
            Vector3 sd0 = Vector3.Cross(_spellNormal, rd0).normalized;
            float spin = _spellT * 140f;
            Vector3 a1 = _spellNormal;
            Vector3 a2 = Quaternion.AngleAxis(62f + spin, rd0) * _spellNormal;
            Vector3 a3 = Quaternion.AngleAxis(62f - spin, sd0) * _spellNormal;
            SetSpellRingAxis(_spellRing, rad, a1, rd0, new Color(0.85f, 0.4f, 1f, 0.95f * (1f - k * 0.85f)), 0.3f * _spellU * (1f - k * 0.5f));
            SetSpellRingAxis(_spellRing2, rad * 0.86f, a2, rd0, new Color(0.65f, 0.3f, 1f, 0.85f * (1f - k * 0.85f)), 0.2f * _spellU * (1f - k * 0.5f));
            SetSpellRingAxis(_spellRing3, rad * 0.72f, a3, rd0, new Color(1f, 0.6f, 1f, 0.85f * (1f - k * 0.85f)), 0.14f * _spellU * (1f - k * 0.5f));
        }
        if (_spellPillars.Count > 0)
        {
            var cam = Camera.main;
            Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
            Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
            Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
            int pn = _spellPillars.Count;
            for (int i = 0; i < pn; i++)
            {
                var p = _spellPillars[i];
                if (p == null) continue;
                float ang = i / (float)pn * Mathf.PI * 2f + _spellT * 3.4f;
                float rr = rad * (0.55f + 0.35f * (i % 2));
                p.transform.position = planeCenter + (refDir * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * rr;
                float ss = (0.75f + 0.35f * Mathf.Sin(_spellT * 14f + i * 1.3f)) * _spellU * (1f - k * 0.5f);
                p.transform.localScale = new Vector3(0.26f * ss, 0.26f * ss, 0.26f * ss);
            }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.85f)
        {
            _spellTick = 0.14f;
            var cam = Camera.main;
            Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
            Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 pt = _spellCenter + _spellNormal * _spellR + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (pt - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.26f, new Color(0.85f, 0.45f, 1f, 0.75f), 0.4f);
            Ptn.Hit(onSphere, _spellR, 0.07f, 0.95f, 2.2f, true);
        }
        Status = "Arcane Explosion!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartHellfire()
    {
        try
        {
            _spellDur = 1.8f;
            _spellRing = PlanetApi.CreateRing(FxRoot, "Mod_HellfireRing", new Color(0.35f, 1f, 0.3f, 0.9f), 0.4f * _spellU, 48);
            if (_spellRing != null)
            {
                var cam = Camera.main;
                Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
                PlanetApi.SetRingPositions(_spellRing, _spellPos + _spellNormal * (0.05f * _spellR), _spellNormal, refDir, _spellR * 0.2f, 48);
            }
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam2 = Camera.main;
            Vector3 right = cam2 != null ? cam2.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion pillarRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                float rr = (i % 2 == 0) ? 0.26f : 0.56f;
                Vector3 basePos = _spellCenter + (_spellNormal + (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * rr).normalized * _spellR;
                Color col = (i % 2 == 0) ? new Color(0.35f, 1f, 0.3f, 0.9f) : new Color(0.55f, 1f, 0.2f, 0.85f);
                var p = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.2f, 0.05f, 0.2f) * _spellU, col);
                if (p != null)
                {
                    p.transform.position = basePos;
                    p.transform.rotation = pillarRot;
                    _spellPillars.Add(p);
                    _spellPillarBase.Add(basePos);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.85f, new Color(0.35f, 1f, 0.3f, 0.8f), 0.55f);
            Ptn.Grid(_spellCenter, _spellR, _spellNormal, 3, 3, 0.24f, 0.085f, 2.6f);
            Status = "Hellfire!";
        }
        catch { }
    }

    private void UpdateHellfire(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.2f, 1.05f, Mathf.SmoothStep(0f, 1f, k));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 planeCenter = _spellPos + _spellNormal * (0.08f * _spellR);
        if (_spellRing != null)
        {
            PlanetApi.SetRingPositions(_spellRing, planeCenter, _spellNormal, refDir, rad, 48);
            var c1 = new Color(0.35f, 1f, 0.3f, 0.9f * (1f - k * 0.8f));
            try { _spellRing.startColor = c1; _spellRing.endColor = c1; _spellRing.startWidth = 0.4f * _spellU * (1f - k * 0.5f); _spellRing.endWidth = _spellRing.startWidth; } catch { }
        }
        if (_spellPillars.Count > 0)
        {
            float env = 0.55f + 0.45f * Mathf.Sin(Mathf.Clamp01(k * 1.1f) * Mathf.PI);
            for (int i = 0; i < _spellPillars.Count; i++)
            {
                var p = _spellPillars[i];
                if (p == null) continue;
                float wave = 0.45f + 0.55f * Mathf.Sin(_spellT * 3.4f - i * 0.6f);
                float h = (0.1f + 1.05f * wave * env) * _spellU;
                p.transform.localScale = new Vector3(0.22f * _spellU, h, 0.22f * _spellU);
                Vector3 basePos = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
                p.transform.position = basePos + _spellNormal * h;
            }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.11f;
            Vector3 tangent = Vector3.Cross(_spellNormal, refDir).normalized;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 p = _spellPos + (refDir * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * (rad * UnityEngine.Random.Range(0.6f, 1.0f));
            Vector3 onSphere = _spellCenter + (p - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.3f, new Color(0.35f, 1f, 0.3f, 0.75f), 0.5f);
            Ptn.Hit(onSphere, _spellR, 0.08f, 0.95f, 2.6f, true);
        }
        Status = "Hellfire!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartHolyNova()
    {
        try
        {
            _spellDur = 1.25f;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            _spellRays.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion beamRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 bp = _spellCenter + (_spellNormal + (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * 0.42f).normalized * _spellR;
                var beam = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.1f, 0.05f, 0.1f) * _spellU, new Color(1f, 0.95f, 0.7f, 0.9f));
                if (beam != null)
                {
                    beam.transform.position = bp;
                    beam.transform.rotation = beamRot;
                    _spellPillars.Add(beam);
                    _spellPillarBase.Add(bp);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                var lr = PlanetApi.CreateBeam(FxRoot, "Mod_HolyRay", new Color(1f, 0.94f, 0.62f, 0.95f), 0.16f * _spellU);
                if (lr == null) continue;
                try { lr.positionCount = 2; lr.useWorldSpace = true; } catch { }
                _spellRays.Add(lr);
            }
            SpawnFlash(_spellPos, _spellR * 0.8f, new Color(1f, 0.92f, 0.55f, 0.9f), 0.55f);
            SpawnFlash(_spellPos, _spellR * 0.45f, new Color(1f, 1f, 0.92f, 0.95f), 0.4f);
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.0f);
            Ptn.Cross(_spellCenter, _spellR, _spellNormal, 0.5f, 0.075f, 2.8f);
            Status = "Holy Nova!";
        }
        catch { }
    }

    private void UpdateHolyNova(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.12f, 1.05f, Mathf.SmoothStep(0f, 1f, k));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        Vector3 origin = _spellCenter + _spellNormal * (_spellR * 1.01f);
        float fade = 1f - Mathf.Clamp01(k * 0.9f);
        for (int i = 0; i < _spellRays.Count; i++)
        {
            var lr = _spellRays[i];
            if (lr == null) continue;
            float a = i / (float)_spellRays.Count * Mathf.PI * 2f + _spellT * 0.9f;
            Vector3 dirR = (refDir * Mathf.Cos(a) + side * Mathf.Sin(a));
            Vector3 p0 = origin + dirR * (rad * 0.08f);
            Vector3 p1 = _spellCenter + (_spellNormal + dirR * (rad / _spellR)).normalized * (_spellR * 1.03f);
            try { lr.SetPosition(0, p0); lr.SetPosition(1, p1); } catch { }
            var col = new Color(1f, 0.94f, 0.62f, 0.9f * fade);
            try { lr.startColor = col; lr.endColor = col; lr.startWidth = 0.2f * _spellU * (0.5f + 0.5f * fade); lr.endWidth = 0.06f * _spellU; } catch { }
        }
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float pk = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI);
            float h = (0.1f + pk * 1.0f) * _spellU;
            p.transform.localScale = new Vector3(0.1f * _spellU, h, 0.1f * _spellU);
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            p.transform.position = b + _spellNormal * h;
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.85f)
        {
            _spellTick = 0.14f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 pt = _spellCenter + _spellNormal * _spellR + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (pt - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.24f, new Color(1f, 0.92f, 0.6f, 0.75f), 0.4f);
            Ptn.Hit(onSphere, _spellR, 0.07f, 0.95f, 2.2f, true);
        }
        Status = "Holy Nova!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartConsecration()
    {
        try
        {
            _spellDur = 3.2f;
            _spellRing = CreateSpellRing("Mod_ConsecrationRing", new Color(1f, 0.88f, 0.45f, 0.95f), 0.28f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.9f, new Color(1f, 0.88f, 0.45f, 0.5f), 0.28f * _spellU);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion pillarRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 bp = _spellCenter + (_spellNormal + (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * 0.5f).normalized * _spellR;
                var pil = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f) * _spellU, new Color(1f, 0.9f, 0.55f, 0.9f));
                if (pil != null)
                {
                    pil.transform.position = bp;
                    pil.transform.rotation = pillarRot;
                    _spellPillars.Add(pil);
                    _spellPillarBase.Add(bp);
                }
            }
            try
            {
                var go = new GameObject("Mod_ConsecDisc");
                if (FxRoot != null) go.transform.SetParent(FxRoot, true);
                var mesh = PlanetApi.BuildDiscMesh(48);
                if (mesh != null) { var mf = go.AddComponent<MeshFilter>(); mf.mesh = mesh; }
                var mr = go.AddComponent<MeshRenderer>();
                try { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
                try { mr.receiveShadows = false; } catch { }
                var mat = PlanetApi.MakeMat(new Color(1f, 0.86f, 0.42f, 0.22f), true);
                if (mat != null) mr.material = mat;
                Vector3 up = cam != null ? cam.transform.up : Vector3.up;
                go.transform.position = _spellCenter + _spellNormal * (_spellR * 1.012f);
                go.transform.rotation = PlanetApi.LookRot(_spellNormal, up);
                float s0 = _spellR * 0.9f;
                go.transform.localScale = new Vector3(s0, s0, s0);
                _spellDiscGo = go;
                _spellDiscMat = mat;
            }
            catch { }
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.0f);
            _spellIndex = 0;
            _spellTick = 0f;
            Status = "Consecration!";
        }
        catch { }
    }

    private void UpdateConsecration(float dt)
    {
        float total = _spellDur;
        float fade = 1f - Mathf.Clamp01(_spellT / total);
        float pulse = 0.55f + 0.45f * Mathf.Sin(_spellT * 4.4f - 1.2f);
        float rad = _spellR * (0.88f + 0.04f * pulse);
        SetSpellRing(_spellRing, rad, new Color(1f, 0.88f, 0.45f, 0.9f * fade * (0.6f + 0.4f * pulse)), 0.3f * _spellU * (0.7f + 0.3f * pulse));
        if (_spellDiscGo != null)
        {
            float s = _spellR * (0.88f + 0.04f * pulse);
            _spellDiscGo.transform.localScale = new Vector3(s, s, s);
            if (_spellDiscMat != null)
            {
                var col = new Color(1f, 0.86f, 0.42f, (0.10f + 0.20f * pulse) * fade);
                try { _spellDiscMat.color = col; } catch { }
                try { if (_spellDiscMat.HasProperty("_BaseColor")) _spellDiscMat.SetColor("_BaseColor", col); } catch { }
            }
        }
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float w = 0.5f + 0.5f * Mathf.Sin(_spellT * 5f - i * 0.7f);
            float h = (0.2f + 0.6f * w * fade) * _spellU;
            p.transform.localScale = new Vector3(0.14f * _spellU, h, 0.14f * _spellU);
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            p.transform.position = b + _spellNormal * h;
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && _spellT < total - 0.2f)
        {
            _spellTick = 1.3f;
            Ptn.Web(_spellCenter, _spellR, _spellNormal, 0.55f, 0.07f, 2.4f);
            SpawnFlash(_spellPos, _spellR * 0.3f, new Color(1f, 0.88f, 0.5f, 0.8f), 0.5f);
        }
        Status = "Consecration!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartThunderstorm()
    {
        try
        {
            _spellTotal = 24;
            _spellDur = 24 * 0.09f + 0.6f;
            _spellIndex = 0;
            _spellTick = 0f;
            Status = "Thunderstorm!";
        }
        catch { }
    }

    private void UpdateThunderstorm(float dt)
    {
        _spellTick -= dt;
        if (_spellIndex < _spellTotal && _spellTick <= 0f)
        {
            _spellTick = 0.09f;
            _spellIndex++;
            Vector3 d = UnityEngine.Random.onUnitSphere;
            Vector3 p = _spellCenter + d * (_spellR * 0.97f);
            Vector3 top = SkyAbove(p, _spellR * 2.6f, UnityEngine.Random.Range(-0.6f, 0.6f) * _spellR);
            SpawnLine(BuildJagged(top, p, 12, _spellR * 0.16f), new Color(0.85f, 0.94f, 1f, 1f), 0.26f * _spellU, 0.42f, true);
            SpawnLine(BuildJagged(top, p, 10, _spellR * 0.1f), new Color(0.55f, 0.75f, 1f, 0.8f), 0.5f * _spellU, 0.34f, true);
            for (int f = 0; f < 3; f++)
            {
                float fk = UnityEngine.Random.Range(0.35f, 0.8f);
                Vector3 mid = Vector3.Lerp(top, p, fk);
                Vector3 side = Vector3.Cross((p - top).normalized, UnityEngine.Random.onUnitSphere).normalized;
                Vector3 tip = mid + (side * 0.7f + (p - top).normalized * 0.35f).normalized * (_spellR * UnityEngine.Random.Range(0.35f, 0.7f));
                SpawnLine(BuildJagged(mid, tip, 5, _spellR * 0.08f), new Color(0.8f, 0.92f, 1f, 0.85f), 0.12f * _spellU, 0.28f, true);
            }
            SpawnFlash(p, _spellR * 0.6f, new Color(0.8f, 0.92f, 1f, 0.85f), 0.4f);
            SpawnFlash(top, _spellR * 0.5f, new Color(0.75f, 0.88f, 1f, 0.5f), 0.3f);
            {
                Vector3 tn = d;
                if (tn.sqrMagnitude < 1e-4f) tn = _spellNormal;
                Ptn.Zigzag(_spellCenter, _spellR, tn.normalized, 0.5f, 0.055f, 0.1f, 1, true, 2.4f);
            }
        }
        if (!_drainActive) Status = $"Thunderstorm! ({Mathf.Min(_spellIndex, _spellTotal)}/{_spellTotal})";
        if (!_drainActive && _spellT >= _spellDur)
        {
            float target = _massAtStart > 0f ? _massAtStart * 0.7f : -1f;
            float cur = PlanetApi.GetMass();
            if (target > 0f && cur > target * 1.02f)
            {
                SpawnFlash(_spellCenter, _spellR * 2.0f, new Color(0.75f, 0.9f, 1f, 0.6f), 0.8f);
                StartDrain(target, 0.3f, 6.0f);
            }
            else FinishThunderstorm();
        }
        if (_drainActive && UpdateDrain(dt)) FinishThunderstorm();
    }

    // ---------------------------------------------------------------- extra spells (HOMM3 / Might and Magic 6-9 inspired)

    private void StartMagicArrow()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.2f, _spellR * 0.8f);
            StartBoltSpell(6, from, _spellPos, 0.35f, new Color(1f, 0.72f, 0.95f, 1f), new Color(1f, 0.8f, 1f, 0.85f), new Color(1f, 0.65f, 0.9f, 0.85f), 0.35f, _spellR * 0.24f, 1.9f);
            Status = "Magic Arrow!";
        }
        catch { }
    }

    private void StartIceBolt()
    {
        try
        {
            Vector3 from = SkyAbove(_spellPos, _spellR * 2.4f, -_spellR * 0.7f);
            StartBoltSpell(7, from, _spellPos, 0.42f, new Color(0.55f, 0.85f, 1f, 1f), new Color(0.7f, 0.92f, 1f, 0.85f), new Color(0.6f, 0.88f, 1f, 0.85f), 0.55f, _spellR * 0.4f, 3.2f);
            Status = "Ice Bolt!";
        }
        catch { }
    }

    private void StartImplosion()
    {
        try
        {
            _spellDur = 1.5f;
            _spellIndex = 0;
            _spellRing = CreateSpellRing("Mod_ImplodeRing", new Color(0.45f, 0.1f, 0.75f, 0.95f), 0.32f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_ImplodeRing2", new Color(0.75f, 0.3f, 1f, 0.9f), 0.2f * _spellU);
            _spellRing3 = CreateSpellRing("Mod_ImplodeRing3", new Color(0.25f, 0.05f, 0.4f, 0.9f), 0.14f * _spellU);
            SetSpellRing(_spellRing, _spellR * 1.2f, new Color(0.45f, 0.1f, 0.75f, 0.95f), 0.32f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.95f, new Color(0.75f, 0.3f, 1f, 0.9f), 0.2f * _spellU);
            SetSpellRing(_spellRing3, _spellR * 0.7f, new Color(0.25f, 0.05f, 0.4f, 0.9f), 0.14f * _spellU);
            Status = "Implosion!";
        }
        catch { }
    }

    private void UpdateImplosion(float dt)
    {
        if (_spellIndex == 0)
        {
            float k = Mathf.Clamp01(_spellT / 1.15f);
            float sk = Mathf.SmoothStep(0f, 1f, k);
            float rad = _spellR * Mathf.Lerp(1.25f, 0.04f, sk);
            float a = 0.55f + 0.45f * k;
            SetSpellRing(_spellRing, rad, new Color(0.45f, 0.1f, 0.75f, 0.95f * a), 0.32f * _spellU * (0.6f + 0.6f * k));
            SetSpellRing(_spellRing2, rad * 0.8f, new Color(0.75f, 0.3f, 1f, 0.9f * a), 0.2f * _spellU * (0.6f + 0.6f * k));
            SetSpellRing(_spellRing3, rad * 0.6f, new Color(0.25f, 0.05f, 0.4f, 0.9f * a), 0.14f * _spellU * (0.6f + 0.6f * k));
            _spellTick -= dt;
            if (_spellTick <= 0f)
            {
                _spellTick = 0.05f;
                var cam = Camera.main;
                Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
                Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = _spellCenter + _spellNormal * _spellR + (refDir * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * (rad * 1.15f + _spellR * 0.08f);
                SpawnFlash(p, _spellR * 0.22f, new Color(0.65f, 0.3f, 1f, 0.85f), 0.35f);
            }
            if (k >= 1f)
            {
                _spellIndex = 1;
                SpawnFlash(_spellPos, _spellR * 1.6f, new Color(0.8f, 0.5f, 1f, 0.9f), 0.6f);
                SpawnFlash(_spellPos, _spellR * 0.8f, new Color(1f, 1f, 1f, 0.95f), 0.4f);
                Ptn.Spiral(_spellCenter, _spellR, _spellNormal, 1.4f, 0.32f, 12, 0.085f, 3.0f);
                Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.1f);
                Status = "Implosion: BOOM!";
            }
        }
        else
        {
            float k = Mathf.Clamp01((_spellT - 1.15f) / 0.35f);
            float rad = _spellR * Mathf.Lerp(0.06f, 1.15f, Mathf.SmoothStep(0f, 1f, k));
            float a = 1f - k;
            SetSpellRing(_spellRing, rad, new Color(0.75f, 0.45f, 1f, 0.9f * a), 0.3f * _spellU);
            SetSpellRing(_spellRing2, rad * 0.75f, new Color(1f, 0.85f, 1f, 0.85f * a), 0.16f * _spellU);
            SetSpellRing(_spellRing3, rad * 0.5f, new Color(0.45f, 0.15f, 0.75f, 0.8f * a), 0.12f * _spellU);
        }
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartDarkFire()
    {
        try
        {
            _spellDur = 2.0f;
            _spellIndex = 0;
            _spellRing = CreateSpellRing("Mod_DarkFireRing", new Color(0.6f, 0.08f, 0.12f, 0.95f), 0.36f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_DarkFireRing2", new Color(1f, 0.25f, 0.12f, 0.85f), 0.16f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.05f, new Color(0.6f, 0.08f, 0.12f, 0.01f), 0.36f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.04f, new Color(1f, 0.25f, 0.12f, 0.01f), 0.16f * _spellU);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                Vector3 startPos = SkyAbove(_spellPos, _spellR * (1.9f + 0.25f * i), 0f) + (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * (_spellR * 0.9f);
                var orb = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, startPos, new Vector3(0.42f, 0.42f, 0.42f) * _spellU, (i % 2 == 0) ? new Color(0.35f, 0.03f, 0.06f, 0.98f) : new Color(0.95f, 0.16f, 0.1f, 0.95f));
                if (orb != null)
                {
                    orb.transform.position = startPos;
                    _spellPillars.Add(orb);
                    _spellPillarBase.Add(startPos);
                }
            }
            Status = "Dark Fire!";
        }
        catch { }
    }

    private void UpdateDarkFire(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        float fall = Mathf.Clamp01(_spellT / 0.78f);
        if (_spellIndex == 0)
        {
            float fs = Mathf.SmoothStep(0f, 1f, fall);
            for (int i = 0; i < _spellPillars.Count; i++)
            {
                var p = _spellPillars[i];
                if (p == null) continue;
                Vector3 from = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
                float ang = i / 5f * Mathf.PI * 2f + fs * 2.6f;
                float rr = Mathf.Lerp(0.75f, 0.12f, fs);
                Vector3 dst = _spellCenter + (_spellNormal + (refDir * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * rr).normalized * (_spellR * 1.02f);
                Vector3 pos = Vector3.Lerp(from, dst, fs * fs);
                p.transform.position = pos;
                float ss = (1f - 0.35f * fs) * _spellU * (1f + 0.1f * Mathf.Sin(_spellT * 24f + i));
                p.transform.localScale = new Vector3(0.42f * ss, 0.42f * ss, 0.42f * ss);
            }
            _spellTick -= dt;
            if (_spellTick <= 0f && fall < 0.95f)
            {
                _spellTick = 0.06f;
                for (int i = 0; i < _spellPillars.Count; i++)
                {
                    var p = _spellPillars[i];
                    if (p != null) SpawnFlash(p.transform.position, _spellR * 0.22f, new Color(0.75f, 0.08f, 0.1f, 0.7f), 0.3f);
                }
            }
            if (fall >= 1f)
            {
                _spellIndex = 1;
                _spellTick = 0f;
                for (int i = 0; i < _spellPillars.Count; i++)
                    if (_spellPillars[i] != null) { PlanetApi.Destroy(_spellPillars[i]); _spellPillars[i] = null; }
                SpawnFlash(_spellPos, _spellR * 1.0f, new Color(0.75f, 0.1f, 0.1f, 0.9f), 0.55f);
                SpawnFlash(_spellPos, _spellR * 0.5f, new Color(1f, 0.55f, 0.25f, 0.9f), 0.4f);
                Ptn.Crater(_spellCenter, _spellR, _spellNormal, 0.85f);
                Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.34f, 10, 0.085f, 2.8f);
            }
            Status = "Dark Fire: descending...";
        }
        else
        {
            float k2 = Mathf.Clamp01((_spellT - 0.78f) / 1.22f);
            float rad = _spellR * Mathf.Lerp(0.15f, 0.95f, Mathf.SmoothStep(0f, 1f, k2));
            float fade = 1f - Mathf.Clamp01((k2 - 0.55f) / 0.45f);
            SetSpellRing(_spellRing, rad, new Color(0.6f, 0.08f, 0.12f, 0.95f * fade), 0.36f * _spellU * (1f - k2 * 0.4f));
            SetSpellRing(_spellRing2, rad * 0.7f, new Color(1f, 0.25f, 0.12f, 0.85f * fade), 0.16f * _spellU * (1f - k2 * 0.4f));
            _spellTick -= dt;
            if (_spellTick <= 0f && k2 < 0.8f)
            {
                _spellTick = 0.14f;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = _spellPos + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * (rad * UnityEngine.Random.Range(0.4f, 1.0f));
                Vector3 onSphere = _spellCenter + (p - _spellCenter).normalized * _spellR;
                SpawnFlash(onSphere, _spellR * 0.3f, (UnityEngine.Random.value > 0.5f) ? new Color(0.6f, 0.08f, 0.12f, 0.85f) : new Color(1f, 0.3f, 0.12f, 0.8f), 0.5f);
                Ptn.Hit(onSphere, _spellR, 0.08f, 0.95f, 2.6f, true);
            }
            Status = "Dark Fire!";
        }
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartStarburst()
    {
        try
        {
            _spellDur = 1.1f;
            _spellIndex = 0;
            SpawnFlash(_spellPos, _spellR * 0.9f, new Color(0.85f, 0.93f, 1f, 0.9f), 0.5f);
            SpawnFlash(_spellPos, _spellR * 0.45f, new Color(1f, 1f, 1f, 0.95f), 0.35f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                SpawnFlash(_spellCenter + d * (_spellR * 0.99f), _spellR * 0.42f, new Color(0.78f, 0.9f, 1f, 0.9f), UnityEngine.Random.Range(0.5f, 0.9f));
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                Vector3 a = _spellPos - d * (_spellR * 0.25f);
                Vector3 b = _spellPos + d * (_spellR * 1.5f);
                SpawnLine(new[] { a, b }, new Color(0.85f, 0.94f, 1f, 0.95f), 0.16f * _spellU, 0.45f, true);
                SpawnLine(new[] { a, b }, new Color(1f, 1f, 1f, 0.9f), 0.06f * _spellU, 0.35f, false);
            }
            Ptn.Star(_spellCenter, _spellR, _spellNormal, 8, 0.56f, 0.1f, 14f);
            Ptn.Global(_spellCenter, _spellR, 12, 0.08f, 10f);
            Status = "Starburst!";
        }
        catch { }
    }

    private void UpdateStarburst(float dt)
    {
        if (_spellIndex == 0 && _spellT >= 0.35f)
        {
            _spellIndex = 1;
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                SpawnFlash(_spellCenter + d * (_spellR * 0.99f), _spellR * 0.5f, new Color(0.9f, 0.96f, 1f, 0.85f), 0.55f);
            }
            Ptn.Global(_spellCenter, _spellR, 8, 0.085f, 10f);
        }
        Status = "Starburst!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartDragonBreath()
    {
        try
        {
            int n = 12;
            _spellDur = n * 0.09f + 0.8f;
            _shardGos = new GameObject[n];
            _shardFrom = new Vector3[n];
            _shardTo = new Vector3[n];
            _shardT = new float[n];
            _shardHit = new bool[n];
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            for (int i = 0; i < n; i++)
            {
                float u = (n <= 1) ? 0.5f : i / (float)(n - 1);
                Vector3 target = _spellPos + tangent * Mathf.Lerp(-0.75f, 0.75f, u) * _spellR;
                target = _spellCenter + (target - _spellCenter).normalized * (_spellR * 0.99f);
                _shardTo[i] = target;
                _shardFrom[i] = SkyAbove(target, _spellR * 1.8f, (u - 0.5f) * _spellR * 0.9f);
                _shardT[i] = -i * 0.09f;
            }
            SpawnFlash(_spellPos, _spellR * 0.6f, new Color(1f, 0.45f, 0.12f, 0.85f), 0.5f);
            Status = "Dragon Breath!";
        }
        catch { }
    }

    private void UpdateDragonBreath(float dt)
    {
        if (_shardGos == null) { CleanupSpell(); return; }
        int n = _shardGos.Length;
        for (int i = 0; i < n; i++)
        {
            _shardT[i] += dt;
            if (_shardT[i] < 0f || _shardHit[i]) continue;
            float k = Mathf.Clamp01(_shardT[i] / 0.36f);
            if (_shardGos[i] == null)
            {
                var go = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _shardFrom[i], new Vector3(0.3f, 0.3f, 0.55f) * _spellU, new Color(1f, 0.42f, 0.1f, 1f));
                _shardGos[i] = go;
                if (go != null)
                {
                    Vector3 dir = (_shardTo[i] - _shardFrom[i]).normalized;
                    go.transform.rotation = PlanetApi.LookRot(dir, Vector3.up);
                }
            }
            if (_shardGos[i] != null)
            {
                Vector3 p = Vector3.Lerp(_shardFrom[i], _shardTo[i], k * k);
                _shardGos[i].transform.position = p;
                float s = _spellU * (0.9f + 0.2f * Mathf.Sin(Time.time * 24f + i));
                _shardGos[i].transform.localScale = new Vector3(0.3f * s, 0.3f * s, 0.55f * s);
            }
            if (k >= 1f)
            {
                _shardHit[i] = true;
                if (_shardGos[i] != null) { PlanetApi.Destroy(_shardGos[i]); _shardGos[i] = null; }
                Vector3 hp = _shardTo[i];
                SpawnFlash(hp, _spellR * 0.42f, new Color(1f, 0.5f, 0.15f, 0.85f), 0.45f);
                SpawnFlash(hp, _spellR * 0.24f, new Color(1f, 0.85f, 0.4f, 0.9f), 0.3f);
                {
                    Vector3 dn = hp - _spellCenter;
                    if (dn.sqrMagnitude < 1e-4f) dn = _spellNormal;
                    Ptn.Scatter(_spellCenter, _spellR, dn.normalized, 0.07f, 2, 0.06f, 2.3f);
                }
                Ptn.Hit(hp, _spellR, 0.14f, 0.95f, 4.5f, true);
            }
        }
        Status = "Dragon Breath!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartRockBlast()
    {
        try
        {
            int n = 7;
            _spellDur = n * 0.18f + 0.9f;
            _shardGos = new GameObject[n];
            _shardFrom = new Vector3[n];
            _shardTo = new Vector3[n];
            _shardT = new float[n];
            _shardHit = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere;
                _shardTo[i] = _spellCenter + d * (_spellR * 0.99f);
                _shardFrom[i] = SkyAbove(_shardTo[i], _spellR * 2.6f, UnityEngine.Random.Range(-1.2f, 1.2f) * _spellR);
                _shardT[i] = -i * 0.18f;
            }
            Status = "Rock Blast!";
        }
        catch { }
    }

    private void UpdateRockBlast(float dt)
    {
        if (_shardGos == null) { CleanupSpell(); return; }
        int n = _shardGos.Length;
        for (int i = 0; i < n; i++)
        {
            _shardT[i] += dt;
            if (_shardT[i] < 0f || _shardHit[i]) continue;
            float k = Mathf.Clamp01(_shardT[i] / 0.5f);
            if (_shardGos[i] == null)
            {
                var go = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, _shardFrom[i], new Vector3(0.34f, 0.28f, 0.4f) * _spellU, new Color(0.44f, 0.34f, 0.26f, 1f));
                _shardGos[i] = go;
                if (go != null) go.transform.rotation = UnityEngine.Random.rotation;
            }
            if (_shardGos[i] != null)
            {
                Vector3 p = Vector3.Lerp(_shardFrom[i], _shardTo[i], k * k);
                _shardGos[i].transform.position = p;
                _shardGos[i].transform.Rotate(new Vector3(220f, 160f, 120f) * dt, Space.Self);
            }
            if (k >= 1f)
            {
                _shardHit[i] = true;
                if (_shardGos[i] != null) { PlanetApi.Destroy(_shardGos[i]); _shardGos[i] = null; }
                Vector3 hp = _shardTo[i];
                SpawnFlash(hp, _spellR * 0.42f, new Color(0.6f, 0.48f, 0.36f, 0.85f), 0.5f);
                SpawnFlash(hp, _spellR * 0.22f, new Color(0.85f, 0.72f, 0.55f, 0.8f), 0.35f);
                {
                    Vector3 rn = hp - _spellCenter;
                    if (rn.sqrMagnitude < 1e-4f) rn = _spellNormal;
                    Ptn.Scatter(_spellCenter, _spellR, rn.normalized, 0.16f, 4, 0.08f, 2.8f);
                }
                for (int j = 0; j < 2; j++)
                    SpawnFlash(hp + UnityEngine.Random.insideUnitSphere * (_spellR * 0.2f), _spellR * 0.2f, new Color(0.5f, 0.4f, 0.3f, 0.8f), 0.5f);
            }
        }
        Status = "Rock Blast!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartAcidBurst()
    {
        try
        {
            _spellDur = 1.35f;
            SpawnFlash(_spellPos, _spellR * 0.6f, new Color(0.6f, 1f, 0.3f, 0.85f), 0.45f);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            Ptn.Basis(_spellNormal, out var at1, out var at2);
            for (int i = 0; i < 6; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rr = UnityEngine.Random.Range(0.05f, 0.22f);
                Vector3 bp = _spellCenter + (_spellNormal + at1 * (Mathf.Cos(a) * rr) + at2 * (Mathf.Sin(a) * rr)).normalized * _spellR;
                var bub = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, bp, new Vector3(0.2f, 0.2f, 0.2f) * _spellU, new Color(0.55f, 1f, 0.3f, 0.9f));
                if (bub != null) { _spellPillars.Add(bub); _spellPillarBase.Add(bp); }
            }
            int n = 12;
            _shardGos = new GameObject[n];
            _shardFrom = new Vector3[n];
            _shardTo = new Vector3[n];
            _shardT = new float[n];
            _shardHit = new bool[n];
            Vector3 from = _spellCenter + _spellNormal * (_spellR * 1.01f);
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rr = Mathf.Sqrt(UnityEngine.Random.value) * 0.46f;
                _shardTo[i] = _spellCenter + (_spellNormal + at1 * (Mathf.Cos(a) * rr) + at2 * (Mathf.Sin(a) * rr)).normalized * (_spellR * 0.99f);
                _shardFrom[i] = from;
                _shardT[i] = -i * 0.025f;
            }
            Ptn.Scatter(_spellCenter, _spellR, _spellNormal, 0.4f, 14, 0.07f, 1.9f);
            Status = "Acid Burst!";
        }
        catch { }
    }

    private void UpdateAcidBurst(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float fade = 1f - Mathf.Clamp01((_spellT - 0.85f) / 0.5f);
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            float up = 0.05f + 0.14f * (0.5f + 0.5f * Mathf.Sin(_spellT * 6f + i * 1.4f));
            p.transform.position = b + _spellNormal * (up * _spellR * 0.5f);
            float ss = (0.5f + 0.4f * Mathf.Abs(Mathf.Sin(_spellT * 7f + i * 0.9f))) * fade * _spellU;
            p.transform.localScale = new Vector3(0.22f * ss, 0.22f * ss, 0.22f * ss);
        }
        if (_shardGos != null)
        {
            int n = _shardGos.Length;
            for (int i = 0; i < n; i++)
            {
                _shardT[i] += dt;
                if (_shardT[i] < 0f || _shardHit[i]) continue;
                float sk = Mathf.Clamp01(_shardT[i] / 0.42f);
                if (_shardGos[i] == null)
                {
                    _shardGos[i] = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _shardFrom[i], new Vector3(0.17f, 0.17f, 0.17f) * _spellU, new Color(0.6f, 1f, 0.3f, 1f));
                }
                if (_shardGos[i] != null)
                {
                    Vector3 pos = Vector3.Lerp(_shardFrom[i], _shardTo[i], sk);
                    pos += _spellNormal * (Mathf.Sin(sk * Mathf.PI) * _spellR * 0.09f);
                    _shardGos[i].transform.position = pos;
                }
                if (sk >= 1f)
                {
                    _shardHit[i] = true;
                    if (_shardGos[i] != null) { PlanetApi.Destroy(_shardGos[i]); _shardGos[i] = null; }
                    Vector3 hp = _shardTo[i];
                    SpawnFlash(hp, _spellR * 0.24f, new Color(0.65f, 1f, 0.3f, 0.8f), 0.35f);
                    Ptn.Hit(hp, _spellR, 0.06f, 0.95f, 2.6f, true);
                }
            }
        }
        Status = "Acid Burst!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartPoisonCloud()
    {
        try
        {
            int n = 12;
            _spellDur = 2.6f;
            _shardGos = new GameObject[n];
            _shardFrom = new Vector3[n];
            _shardTo = new Vector3[n];
            _shardT = new float[n];
            _shardHit = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 off = UnityEngine.Random.insideUnitSphere * (_spellR * 0.35f);
                Vector3 basePos = _spellCenter + ((_spellPos + off) - _spellCenter).normalized * (_spellR * 1.02f);
                _shardFrom[i] = basePos;
                _shardTo[i] = (basePos - _spellCenter).normalized;
                float s = UnityEngine.Random.Range(0.45f, 0.85f) * _spellU;
                var go = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, basePos, new Vector3(s, s, s), new Color(0.32f, 0.85f, 0.25f, 0.55f));
                _shardGos[i] = go;
                _shardT[i] = 0f;
            }
            SpawnFlash(_spellPos, _spellR * 0.65f, new Color(0.4f, 0.9f, 0.3f, 0.75f), 0.6f);
            Ptn.Scatter(_spellCenter, _spellR, _spellNormal, 0.45f, 12, 0.06f, 1.6f);
            Status = "Poison Cloud!";
        }
        catch { }
    }

    private void UpdatePoisonCloud(float dt)
    {
        if (_shardGos == null) { CleanupSpell(); return; }
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float fade = 1f - Mathf.Clamp01((_spellT - 1.8f) / 0.8f);
        for (int i = 0; i < _shardGos.Length; i++)
        {
            var go = _shardGos[i];
            if (go == null) continue;
            float drift = 0.1f * Mathf.Sin(_spellT * 2.4f + i * 1.3f);
            go.transform.position = _shardFrom[i] + _shardTo[i] * (drift * _spellR * 0.15f);
            float s = (0.55f + 0.35f * Mathf.Sin(Time.time * 3f + i * 0.9f) + 0.4f * k) * _spellU;
            go.transform.localScale = new Vector3(s, s, s);
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && _spellT < _spellDur - 0.3f)
        {
            _spellTick = 0.24f;
            Vector3 p = _spellCenter + UnityEngine.Random.onUnitSphere * (_spellR * 0.98f);
            SpawnFlash(p, _spellR * 0.36f, new Color(0.4f, 0.92f, 0.3f, 0.75f * fade), 0.55f);
            Ptn.Hit(p, _spellR, 0.07f, 0.95f, 2.6f, true);
        }
        Status = "Poison Cloud!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartSunray()
    {
        try
        {
            _spellDur = 1.6f;
            _spellIndex = 0;
            _spellTick = 0f;
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(1f, 0.95f, 0.65f, 0.9f), 0.5f);
            Status = "Sunray!";
        }
        catch { }
    }

    private void UpdateSunray(float dt)
    {
        float k = Mathf.Clamp01(_spellT / 1.5f);
        var cam = Camera.main;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        Vector3 up = cam != null ? cam.transform.up : Vector3.up;
        Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 sweep = (right * Mathf.Lerp(-0.9f, 0.9f, k) + up * 0.18f - fwd * 0.85f).normalized;
        Vector3 p = _spellCenter + sweep * (_spellR * 1.0f);
        _spellTick -= dt;
        if (_spellTick <= 0f && _spellT < _spellDur - 0.15f)
        {
            _spellTick = 0.07f;
            Vector3 top = SkyAbove(p, _spellR * 2.6f, 0f);
            SpawnLine(new[] { top, p }, new Color(1f, 0.92f, 0.6f, 0.95f), 0.34f * _spellU, 0.22f, true);
            SpawnLine(new[] { top, p }, new Color(1f, 1f, 0.95f, 0.95f), 0.12f * _spellU, 0.22f, false);
            SpawnFlash(p, _spellR * 0.42f, new Color(1f, 0.95f, 0.65f, 0.85f), 0.3f);
            Ptn.Hit(p, _spellR, 0.085f, 0.95f, 2.8f, true);
        }
        Status = "Sunray!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartDeathBlossom()
    {
        try
        {
            _spellDur = 1.6f;
            _spellIndex = 0;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 12; i++)
            {
                var petal = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, _spellPos, new Vector3(0.2f, 0.2f, 0.5f) * _spellU, (i % 2 == 0) ? new Color(0.85f, 0.08f, 0.14f, 0.95f) : new Color(0.35f, 0.02f, 0.06f, 0.95f));
                if (petal != null)
                {
                    petal.transform.position = _spellPos;
                    _spellPillars.Add(petal);
                    _spellPillarBase.Add(_spellPos);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(0.8f, 0.1f, 0.15f, 0.85f), 0.5f);
            SpawnFlash(_spellPos, _spellR * 0.35f, new Color(1f, 0.5f, 0.4f, 0.85f), 0.35f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.2f, 10, 0.075f, 2.6f);
            Status = "Death Blossom!";
        }
        catch { }
    }

    private void UpdateDeathBlossom(float dt)
    {
        float fade = 1f - Mathf.Clamp01((_spellT - 1.05f) / 0.55f);
        float prog = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_spellT / 1.1f));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i / (float)_spellPillars.Count * Mathf.PI * 2f + prog * 2.4f;
            float rr = Mathf.Lerp(0.06f, 0.72f, prog);
            Vector3 dirR = refDir * Mathf.Cos(a) + side * Mathf.Sin(a);
            Vector3 pos = _spellCenter + (_spellNormal + dirR * rr).normalized * (_spellR * 1.03f);
            p.transform.position = pos;
            try { p.transform.rotation = PlanetApi.LookRot(dirR, _spellNormal); } catch { }
            float len = (0.35f + 0.85f * prog) * _spellU * (0.35f + 0.65f * fade);
            p.transform.localScale = new Vector3(0.2f * _spellU, 0.2f * _spellU, Mathf.Max(0.05f, len));
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && _spellT < _spellDur - 0.3f)
        {
            _spellTick = 0.14f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float rr = Mathf.Lerp(0.15f, 0.8f, prog);
            Vector3 p = _spellCenter + (_spellNormal + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rr).normalized * _spellR;
            SpawnFlash(p, _spellR * 0.28f, new Color(0.75f, 0.1f, 0.15f, 0.8f * fade), 0.4f);
            Ptn.Hit(p, _spellR, 0.085f, 0.95f, 2.6f, true);
        }
        Status = "Death Blossom!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartMassDistortion()
    {
        try
        {
            _spellDur = 2.0f;
            _spellIndex = 0;
            _spellProj = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _spellPos, new Vector3(0.2f, 0.2f, 0.2f) * _spellU, new Color(0.02f, 0.01f, 0.04f, 1f));
            _spellRing = CreateSpellRing("Mod_DistortRing", new Color(0.6f, 0.25f, 1f, 0.9f), 0.3f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_DistortRing2", new Color(0.9f, 0.6f, 1f, 0.8f), 0.14f * _spellU);
            SetSpellRing(_spellRing, _spellR * 1.2f, new Color(0.6f, 0.25f, 1f, 0.9f), 0.3f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.9f, new Color(0.9f, 0.6f, 1f, 0.8f), 0.14f * _spellU);
            SpawnFlash(_spellPos, _spellR * 0.5f, new Color(0.35f, 0.1f, 0.6f, 0.85f), 0.5f);
            Status = "Mass Distortion!";
        }
        catch { }
    }

    private void UpdateMassDistortion(float dt)
    {
        if (_spellIndex == 0)
        {
            float k = Mathf.Clamp01(_spellT / 1.35f);
            float sk = Mathf.SmoothStep(0f, 1f, k);
            if (_spellProj != null)
            {
                float s = (0.2f + 0.85f * k) * _spellU * (1f + 0.08f * Mathf.Sin(Time.time * 20f));
                _spellProj.transform.position = _spellPos + _spellNormal * (0.05f * _spellR);
                _spellProj.transform.localScale = new Vector3(s, s, s);
            }
            float rad = _spellR * Mathf.Lerp(1.2f, 0.12f, sk);
            SetSpellRing(_spellRing, rad, new Color(0.6f, 0.25f, 1f, 0.9f), 0.3f * _spellU * (0.6f + 0.5f * k));
            SetSpellRing(_spellRing2, rad * 0.7f, new Color(0.9f, 0.6f, 1f, 0.8f), 0.14f * _spellU * (0.6f + 0.5f * k));
            _spellTick -= dt;
            if (_spellTick <= 0f)
            {
                _spellTick = 0.06f;
                var cam = Camera.main;
                Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
                Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = _spellCenter + _spellNormal * _spellR + (refDir * Mathf.Cos(ang) + side * Mathf.Sin(ang)) * (rad * 1.1f + _spellR * 0.06f);
                SpawnFlash(p, _spellR * 0.2f, new Color(0.55f, 0.2f, 0.95f, 0.85f), 0.35f);
            }
            if (k >= 1f)
            {
                _spellIndex = 1;
                if (_spellProj != null) { PlanetApi.Destroy(_spellProj); _spellProj = null; }
                SpawnFlash(_spellPos, _spellR * 2.0f, new Color(0.45f, 0.15f, 0.85f, 0.9f), 0.75f);
                SpawnFlash(_spellPos, _spellR * 0.9f, new Color(1f, 0.85f, 1f, 0.9f), 0.45f);
                Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.5f);
                Ptn.Spiral(_spellCenter, _spellR, _spellNormal, 1.6f, 0.45f, 14, 0.09f, 3.0f);
                Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.52f, 8, 0.075f, 2.6f);
                Status = "Mass Distortion: BOOM!";
            }
        }
        else
        {
            float k = Mathf.Clamp01((_spellT - 1.35f) / 0.45f);
            float rad = _spellR * Mathf.Lerp(0.1f, 1.2f, Mathf.SmoothStep(0f, 1f, k));
            float a = 1f - k;
            SetSpellRing(_spellRing, rad, new Color(0.6f, 0.25f, 1f, 0.9f * a), 0.3f * _spellU);
            SetSpellRing(_spellRing2, rad * 0.72f, new Color(0.9f, 0.6f, 1f, 0.8f * a), 0.14f * _spellU);
        }
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    // ---------------------------------------------------------------- Diablo-inspired spells (D2 / D3 / D4)

    private void StartFrozenOrb()
    {
        try
        {
            _spellDur = 1.7f;
            _spellIndex = 0;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            _spellProj = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, SkyAbove(_spellPos, _spellR * 2.2f, -_spellR * 0.8f), new Vector3(0.7f, 0.7f, 0.7f) * _spellU, new Color(0.72f, 0.95f, 1f, 1f));
            Status = "Frozen Orb!";
        }
        catch { }
    }

    private void UpdateFrozenOrb(float dt)
    {
        float fly = 0.55f;
        if (_spellIndex == 0)
        {
            float k = Mathf.Clamp01(_spellT / fly);
            if (_spellProj != null)
            {
                Vector3 from = SkyAbove(_spellPos, _spellR * 2.2f, -_spellR * 0.8f);
                Vector3 p = Vector3.Lerp(from, _spellPos, k * k);
                _spellProj.transform.position = p;
                float s = (0.7f + 0.12f * Mathf.Sin(Time.time * 30f)) * _spellU;
                _spellProj.transform.localScale = new Vector3(s, s, s);
                _spellTick -= dt;
                if (_spellTick <= 0f)
                {
                    _spellTick = 0.04f;
                    SpawnFlash(p, _spellR * 0.3f, new Color(0.75f, 0.95f, 1f, 0.8f), 0.3f);
                }
            }
            if (k >= 1f)
            {
                _spellIndex = 1;
                if (_spellProj != null) { PlanetApi.Destroy(_spellProj); _spellProj = null; }
                SpawnFlash(_spellPos, _spellR * 0.8f, new Color(0.7f, 0.94f, 1f, 0.9f), 0.5f);
                SpawnFlash(_spellPos, _spellR * 0.4f, new Color(1f, 1f, 1f, 0.9f), 0.35f);
                Ptn.Crater(_spellCenter, _spellR, _spellNormal, 0.95f, true, true);
                Ptn.Star(_spellCenter, _spellR, _spellNormal, 8, 0.52f, 0.09f, 3.2f, false, true, true);
                Ptn.Basis(_spellNormal, out var t1, out var t2);
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f;
                    Vector3 dir = t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a);
                    Vector3 bp = _spellCenter + (_spellNormal + dir * 0.55f).normalized * (_spellR * 1.01f);
                    var shard = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, bp, new Vector3(0.14f, 0.14f, 0.6f) * _spellU, new Color(0.78f, 0.96f, 1f, 0.95f));
                    if (shard != null)
                    {
                        shard.transform.position = bp;
                        try { shard.transform.rotation = PlanetApi.LookRot(dir, _spellNormal); } catch { }
                        _spellPillars.Add(shard);
                        _spellPillarBase.Add(bp);
                    }
                }
            }
            Status = "Frozen Orb!";
            return;
        }
        float k2 = Mathf.Clamp01((_spellT - fly) / 1.1f);
        Ptn.Basis(_spellNormal, out var o1, out var o2);
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i / 12f * Mathf.PI * 2f;
            Vector3 dir = o1 * Mathf.Cos(a) + o2 * Mathf.Sin(a);
            float rr = Mathf.Lerp(0.55f, 0.95f, Mathf.SmoothStep(0f, 1f, k2));
            Vector3 pos = _spellCenter + (_spellNormal + dir * rr).normalized * (_spellR * 1.02f);
            p.transform.position = pos;
            float sc = Mathf.Max(0.05f, 1f - k2);
            p.transform.localScale = new Vector3(0.14f * _spellU * sc, 0.14f * _spellU * sc, 0.6f * _spellU * sc);
        }
        Status = "Frozen Orb!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartNova()
    {
        try
        {
            _spellDur = 1.1f;
            _spellRing = CreateSpellRing("Mod_NovaRing", new Color(0.72f, 0.88f, 1f, 0.95f), 0.34f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_NovaRing2", new Color(0.95f, 0.98f, 1f, 0.85f), 0.16f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.1f, new Color(0.72f, 0.88f, 1f, 0.95f), 0.34f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.08f, new Color(0.95f, 0.98f, 1f, 0.85f), 0.16f * _spellU);
            _spellRays.Clear();
            for (int i = 0; i < 10; i++)
            {
                var lr = PlanetApi.CreateBeam(FxRoot, "Mod_NovaBolt", new Color(0.8f, 0.92f, 1f, 0.95f), 0.18f * _spellU);
                if (lr == null) continue;
                try { lr.positionCount = 2; lr.useWorldSpace = true; } catch { }
                _spellRays.Add(lr);
            }
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(0.78f, 0.92f, 1f, 0.9f), 0.45f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.5f, 10, 0.15f, 20f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.78f, 12, 0.14f, 18f);
            Status = "Nova!";
        }
        catch { }
    }

    private void UpdateNova(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.1f, 1.15f, Mathf.SmoothStep(0f, 1f, k));
        float fade = 1f - k * 0.8f;
        SetSpellRing(_spellRing, rad, new Color(0.72f, 0.88f, 1f, 0.95f * fade), 0.34f * _spellU * (1f - k * 0.4f));
        SetSpellRing(_spellRing2, rad * 0.82f, new Color(0.95f, 0.98f, 1f, 0.85f * fade), 0.16f * _spellU * (1f - k * 0.4f));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        Vector3 origin = _spellCenter + _spellNormal * (_spellR * 1.01f);
        for (int i = 0; i < _spellRays.Count; i++)
        {
            var lr = _spellRays[i];
            if (lr == null) continue;
            float a = i / (float)_spellRays.Count * Mathf.PI * 2f + _spellT * 1.6f;
            Vector3 dirR = refDir * Mathf.Cos(a) + side * Mathf.Sin(a);
            Vector3 p1 = _spellCenter + (_spellNormal + dirR * (rad / _spellR)).normalized * (_spellR * 1.02f);
            try { lr.SetPosition(0, origin); lr.SetPosition(1, p1); } catch { }
            var col = new Color(0.8f, 0.92f, 1f, 0.9f * fade);
            try { lr.startColor = col; lr.endColor = col; lr.startWidth = 0.16f * _spellU; lr.endWidth = 0.05f * _spellU; } catch { }
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.85f)
        {
            _spellTick = 0.12f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 pt = _spellCenter + _spellNormal * _spellR + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (pt - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.26f, new Color(0.78f, 0.92f, 1f, 0.8f), 0.35f);
            Ptn.Hit(onSphere, _spellR, 0.15f, 1f, 21f, true);
        }
        Status = "Nova!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartFireWall()
    {
        try
        {
            _spellDur = 2.0f;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion pillarRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < 10; i++)
            {
                float u = (i / 9f - 0.5f) * 1.5f;
                Vector3 bp = _spellCenter + (_spellNormal + tangent * u).normalized * _spellR;
                Color col = (i % 2 == 0) ? new Color(1f, 0.45f, 0.12f, 0.95f) : new Color(1f, 0.78f, 0.3f, 0.95f);
                var p = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.22f, 0.05f, 0.22f) * _spellU, col);
                if (p != null)
                {
                    p.transform.position = bp;
                    p.transform.rotation = pillarRot;
                    _spellPillars.Add(p);
                    _spellPillarBase.Add(bp);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.6f, new Color(1f, 0.5f, 0.15f, 0.85f), 0.5f);
            Ptn.Band(_spellCenter, _spellR, _spellNormal, 1.5f, 14, 0.14f, 4.5f, 0.04f);
            Status = "Fire Wall!";
        }
        catch { }
    }

    private void UpdateFireWall(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float env = 0.5f + 0.5f * Mathf.Sin(Mathf.Clamp01(k * 1.05f) * Mathf.PI);
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float wave = 0.5f + 0.5f * Mathf.Sin(_spellT * 7f - i * 0.8f);
            float h = (0.12f + 1.0f * wave * env) * _spellU;
            p.transform.localScale = new Vector3(0.22f * _spellU, h, 0.22f * _spellU);
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            p.transform.position = b + _spellNormal * h;
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.85f)
        {
            _spellTick = 0.2f;
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            float u = UnityEngine.Random.Range(-0.75f, 0.75f);
            Vector3 p = _spellCenter + (_spellNormal + tangent * u).normalized * _spellR;
            SpawnFlash(p, _spellR * 0.3f, new Color(1f, 0.55f, 0.15f, 0.8f), 0.4f);
            Ptn.Hit(p, _spellR, 0.14f, 0.95f, 4.2f, true);
        }
        Status = "Fire Wall!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartChargedBolt()
    {
        try
        {
            int n = 12;
            _spellDur = n * 0.06f + 0.8f;
            _shardGos = new GameObject[n];
            _shardFrom = new Vector3[n];
            _shardTo = new Vector3[n];
            _shardT = new float[n];
            _shardHit = new bool[n];
            Ptn.Basis(_spellNormal, out var t1, out var t2);
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rr = Mathf.Sqrt(UnityEngine.Random.value) * 0.55f;
                Vector3 to = _spellCenter + (_spellNormal + t1 * (Mathf.Cos(a) * rr) + t2 * (Mathf.Sin(a) * rr)).normalized * (_spellR * 0.99f);
                _shardTo[i] = to;
                _shardFrom[i] = SkyAbove(to, _spellR * 2.4f, UnityEngine.Random.Range(-0.5f, 0.5f) * _spellR);
                _shardT[i] = -i * 0.06f;
            }
            Status = "Charged Bolt!";
        }
        catch { }
    }

    private void UpdateChargedBolt(float dt)
    {
        if (_shardGos == null) { CleanupSpell(); return; }
        int n = _shardGos.Length;
        for (int i = 0; i < n; i++)
        {
            _shardT[i] += dt;
            if (_shardT[i] < 0f || _shardHit[i]) continue;
            float k = Mathf.Clamp01(_shardT[i] / 0.3f);
            if (_shardGos[i] == null)
            {
                _shardGos[i] = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _shardFrom[i], new Vector3(0.2f, 0.2f, 0.2f) * _spellU, new Color(0.7f, 0.9f, 1f, 1f));
            }
            if (_shardGos[i] != null)
            {
                Vector3 p = Vector3.Lerp(_shardFrom[i], _shardTo[i], k * k);
                _shardGos[i].transform.position = p;
            }
            if (k >= 1f)
            {
                _shardHit[i] = true;
                if (_shardGos[i] != null) { PlanetApi.Destroy(_shardGos[i]); _shardGos[i] = null; }
                Vector3 hp = _shardTo[i];
                SpawnLine(BuildJagged(SkyAbove(hp, _spellR * 2.2f, 0f), hp, 6, _spellR * 0.12f), new Color(0.75f, 0.9f, 1f, 0.95f), 0.14f * _spellU, 0.25f, true);
                SpawnFlash(hp, _spellR * 0.3f, new Color(0.8f, 0.94f, 1f, 0.85f), 0.3f);
                Ptn.Hit(hp, _spellR, 0.15f, 1f, 20f, true);
            }
        }
        Status = "Charged Bolt!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartGlacialSpike()
    {
        try
        {
            _spellDur = 1.4f;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                float rr = (i == 0) ? 0f : 0.32f;
                Vector3 bp = _spellCenter + (_spellNormal + (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * rr).normalized * _spellR;
                var sp = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.2f, 0.05f, 0.2f) * _spellU, (i == 0) ? new Color(0.85f, 0.97f, 1f, 0.95f) : new Color(0.6f, 0.88f, 1f, 0.95f));
                if (sp != null)
                {
                    sp.transform.position = bp;
                    sp.transform.rotation = rot;
                    _spellPillars.Add(sp);
                    _spellPillarBase.Add(bp);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(0.72f, 0.94f, 1f, 0.85f), 0.5f);
            Ptn.Crater(_spellCenter, _spellR, _spellNormal, 0.95f, true, true);
            Ptn.Star(_spellCenter, _spellR, _spellNormal, 6, 0.46f, 0.085f, 3.2f, false, true, true);
            Ptn.IceHit(_spellPos, _spellR, 0.16f, 1f, 3.4f, true);
            Status = "Glacial Spike!";
        }
        catch { }
    }

    private void UpdateGlacialSpike(float dt)
    {
        float grow = Mathf.Sin(Mathf.Clamp01(_spellT / 0.45f) * Mathf.PI * 0.5f);
        float fade = 1f - Mathf.Clamp01((_spellT - 0.9f) / 0.5f);
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float h = ((i == 0 ? 1.35f : 0.8f) * grow * (0.35f + 0.65f * fade)) * _spellU;
            float w = (i == 0 ? 0.26f : 0.16f) * _spellU;
            p.transform.localScale = new Vector3(w, h, w);
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            p.transform.position = b + _spellNormal * h;
        }
        Status = "Glacial Spike!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartPoisonNova()
    {
        try
        {
            _spellDur = 1.6f;
            _spellRing = CreateSpellRing("Mod_PoisonNovaRing", new Color(0.42f, 0.95f, 0.3f, 0.95f), 0.34f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_PoisonNovaRing2", new Color(0.72f, 1f, 0.45f, 0.85f), 0.16f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.1f, new Color(0.42f, 0.95f, 0.3f, 0.95f), 0.34f * _spellU);
            SetSpellRing(_spellRing2, _spellR * 0.08f, new Color(0.72f, 1f, 0.45f, 0.85f), 0.16f * _spellU);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            Ptn.Basis(_spellNormal, out var t1, out var t2);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 bp = _spellCenter + (_spellNormal + (t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a)) * 0.4f).normalized * _spellR;
                var bub = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, bp, new Vector3(0.26f, 0.26f, 0.26f) * _spellU, new Color(0.4f, 0.9f, 0.28f, 0.75f));
                if (bub != null) { _spellPillars.Add(bub); _spellPillarBase.Add(bp); }
            }
            SpawnFlash(_spellPos, _spellR * 0.6f, new Color(0.4f, 0.95f, 0.3f, 0.8f), 0.5f);
            Ptn.DoubleRing(_spellCenter, _spellR, _spellNormal, 0.3f, 0.62f, 10, 0.12f, 3.6f);
            Status = "Poison Nova!";
        }
        catch { }
    }

    private void UpdatePoisonNova(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float rad = _spellR * Mathf.Lerp(0.1f, 1.12f, Mathf.SmoothStep(0f, 1f, k));
        float fade = 1f - k * 0.8f;
        SetSpellRing(_spellRing, rad, new Color(0.42f, 0.95f, 0.3f, 0.95f * fade), 0.34f * _spellU * (1f - k * 0.4f));
        SetSpellRing(_spellRing2, rad * 0.76f, new Color(0.72f, 1f, 0.45f, 0.85f * fade), 0.16f * _spellU * (1f - k * 0.4f));
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i / (float)_spellPillars.Count * Mathf.PI * 2f + _spellT * 1.2f;
            Vector3 pos = planeCenter + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad * 0.86f;
            pos = _spellCenter + (pos - _spellCenter).normalized * (_spellR * 1.02f);
            p.transform.position = pos;
            float s = (0.5f + 0.45f * Mathf.Abs(Mathf.Sin(_spellT * 5f + i)) * fade) * _spellU;
            p.transform.localScale = new Vector3(0.28f * s, 0.28f * s, 0.28f * s);
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.85f)
        {
            _spellTick = 0.16f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 pt = planeCenter + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (pt - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.26f, new Color(0.42f, 0.95f, 0.3f, 0.8f), 0.4f);
            Ptn.Hit(onSphere, _spellR, 0.13f, 0.95f, 4.0f, true);
        }
        Status = "Poison Nova!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartBoneSpear()
    {
        try
        {
            _spellDur = 1.35f;
            _spellIndex = 0;
            _spellTick = 0f;
            var cam = Camera.main;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            Vector3 from = _spellPos + camUp * (_spellR * 2.8f);
            Vector3 dir = (_spellPos - from).normalized;
            _spellProj = PlanetApi.CreateArrow(FxRoot, new Color(0.94f, 0.92f, 0.84f, 1f), 2.2f * _spellU);
            if (_spellProj != null)
            {
                _spellProj.transform.position = from;
                try { _spellProj.transform.rotation = PlanetApi.LookRot(dir, camUp); } catch { }
            }
            SpawnFlash(from, _spellR * 0.4f, new Color(0.95f, 0.93f, 0.8f, 0.8f), 0.4f);
            Status = "Bone Spear!";
        }
        catch { }
    }

    private void UpdateBoneSpear(float dt)
    {
        var cam = Camera.main;
        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
        Vector3 from = _spellPos + camUp * (_spellR * 2.8f);
        if (_spellIndex == 0)
        {
            float k = Mathf.Clamp01(_spellT / 0.32f);
            Vector3 dir = (_spellPos - from).normalized;
            if (_spellProj != null)
            {
                Vector3 p = Vector3.Lerp(from, _spellPos, k * k);
                _spellProj.transform.position = p;
                try { _spellProj.transform.rotation = PlanetApi.LookRot(dir, camUp); } catch { }
                float s = _spellU * (1f + 0.08f * Mathf.Sin(Time.time * 30f));
                _spellProj.transform.localScale = new Vector3(s, s, s);
            }
            _spellTick -= dt;
            if (_spellTick <= 0f)
            {
                _spellTick = 0.03f;
                Vector3 p = Vector3.Lerp(from, _spellPos, k * k);
                SpawnFlash(p - dir * (_spellR * 0.35f), _spellR * 0.22f, new Color(0.95f, 0.93f, 0.8f, 0.7f), 0.25f);
            }
            if (k >= 1f)
            {
                _spellIndex = 1;
                if (_spellProj != null) { PlanetApi.Destroy(_spellProj); _spellProj = null; }
                SpawnFlash(_spellPos, _spellR * 0.85f, new Color(0.95f, 0.93f, 0.8f, 0.9f), 0.5f);
                SpawnFlash(_spellPos, _spellR * 0.4f, new Color(1f, 1f, 0.94f, 0.95f), 0.35f);
                Ptn.Crater(_spellCenter, _spellR, _spellNormal, 1.15f);
                Ptn.Cross(_spellCenter, _spellR, _spellNormal, 0.62f, 0.11f, 4.2f);
                Ptn.Band(_spellCenter, _spellR, _spellNormal, 0.9f, 8, 0.13f, 4.4f, 0.0f);
                Ptn.Star(_spellCenter, _spellR, _spellNormal, 4, 0.4f, 0.085f, 3.0f, false);
                Ptn.Hit(_spellPos, _spellR, 0.16f, 1f, 4.8f, true);
            }
            Status = "Bone Spear!";
            return;
        }
        Status = "Bone Spear!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartBlessedHammer()
    {
        try
        {
            _spellDur = 2.0f;
            _spellRing = CreateSpellRing("Mod_HammerRing", new Color(1f, 0.86f, 0.4f, 0.9f), 0.24f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.36f, new Color(1f, 0.86f, 0.4f, 0.9f), 0.24f * _spellU);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 6; i++)
            {
                var ham = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, _spellPos, new Vector3(0.34f, 0.2f, 0.2f) * _spellU, (i % 2 == 0) ? new Color(1f, 0.88f, 0.42f, 0.95f) : new Color(1f, 0.96f, 0.72f, 0.95f));
                if (ham != null) { _spellPillars.Add(ham); _spellPillarBase.Add(_spellPos); }
            }
            SpawnFlash(_spellPos, _spellR * 0.6f, new Color(1f, 0.9f, 0.5f, 0.85f), 0.45f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.36f, 10, 0.13f, 4.0f);
            Status = "Blessed Hammer!";
        }
        catch { }
    }

    private void UpdateBlessedHammer(float dt)
    {
        float fade = 1f - Mathf.Clamp01((_spellT - 1.3f) / 0.7f);
        float rad = _spellR * (0.36f + 0.05f * Mathf.Sin(_spellT * 5f));
        SetSpellRing(_spellRing, rad, new Color(1f, 0.86f, 0.4f, 0.9f * fade), 0.24f * _spellU);
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        Vector3 planeCenter = _spellCenter + _spellNormal * _spellR;
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i / (float)_spellPillars.Count * Mathf.PI * 2f + _spellT * 6f;
            Vector3 pos = planeCenter + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            pos = _spellCenter + (pos - _spellCenter).normalized * (_spellR * 1.02f);
            p.transform.position = pos;
            try { p.transform.Rotate(new Vector3(0f, 0f, 520f * dt), Space.Self); } catch { }
            float s = _spellU * (0.6f + 0.4f * fade);
            p.transform.localScale = new Vector3(0.34f * s, 0.2f * s, 0.2f * s);
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && _spellT < _spellDur - 0.25f)
        {
            _spellTick = 0.22f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 pt = planeCenter + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rad;
            Vector3 onSphere = _spellCenter + (pt - _spellCenter).normalized * _spellR;
            SpawnFlash(onSphere, _spellR * 0.26f, new Color(1f, 0.9f, 0.5f, 0.8f), 0.4f);
            Ptn.Hit(onSphere, _spellR, 0.13f, 0.95f, 4.0f, true);
        }
        Status = "Blessed Hammer!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartFistOfHeavens()
    {
        try
        {
            _spellDur = 1.7f;
            Vector3 top = SkyAbove(_spellPos, _spellR * 2.6f, 0f);
            SpawnLine(BuildJagged(top, _spellPos, 12, _spellR * 0.16f), new Color(1f, 0.95f, 0.65f, 1f), 0.26f * _spellU, 0.45f, true);
            SpawnLine(BuildJagged(top, _spellPos, 10, _spellR * 0.1f), new Color(1f, 1f, 0.92f, 0.9f), 0.1f * _spellU, 0.4f, false);
            SpawnFlash(_spellPos, _spellR * 0.9f, new Color(1f, 0.92f, 0.55f, 0.9f), 0.55f);
            SpawnFlash(_spellPos, _spellR * 0.45f, new Color(1f, 1f, 0.95f, 0.95f), 0.4f);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            Ptn.Basis(_spellNormal, out var t1, out var t2);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 bp = _spellCenter + (_spellNormal + (t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a)) * 0.5f).normalized * _spellR;
                var orb = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, bp, new Vector3(0.24f, 0.24f, 0.24f) * _spellU, new Color(1f, 0.95f, 0.6f, 0.95f));
                if (orb != null) { _spellPillars.Add(orb); _spellPillarBase.Add(bp); }
            }
            Ptn.Cross(_spellCenter, _spellR, _spellNormal, 0.5f, 0.11f, 4.0f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.5f, 8, 0.12f, 3.6f);
            Status = "Fist of the Heavens!";
        }
        catch { }
    }

    private void UpdateFistOfHeavens(float dt)
    {
        float fade = 1f - Mathf.Clamp01((_spellT - 1.0f) / 0.7f);
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i / (float)_spellPillars.Count * Mathf.PI * 2f;
            float rr = Mathf.Lerp(0.5f, 0.95f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_spellT / 1.0f)));
            Vector3 pos = _spellCenter + (_spellNormal + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rr).normalized * (_spellR * 1.03f);
            p.transform.position = pos;
            float s = (0.7f + 0.3f * Mathf.Sin(_spellT * 12f + i)) * fade * _spellU;
            p.transform.localScale = new Vector3(0.24f * s, 0.24f * s, 0.24f * s);
        }
        Status = "Fist of the Heavens!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private readonly List<Transform> _volCone = new List<Transform>();
    private readonly List<Transform> _volLava = new List<Transform>();
    private readonly List<Transform> _volSmoke = new List<Transform>();
    private readonly List<Vector3> _volSmokeVel = new List<Vector3>();
    private readonly List<float> _volSmokeT = new List<float>();
    private readonly List<float> _volSmokeDur = new List<float>();
    private readonly List<Transform> _volBombs = new List<Transform>();
    private readonly List<Vector3> _volBombVel = new List<Vector3>();
    private readonly List<float> _volBombT = new List<float>();
    private Vector3 _volCraterPos;
    private float _volCraterY;

    private void CleanupVolcano()
    {
        try
        {
            foreach (var t in _volCone) if (t != null) PlanetApi.Destroy(t.gameObject);
            foreach (var t in _volLava) if (t != null) PlanetApi.Destroy(t.gameObject);
            foreach (var t in _volSmoke) if (t != null) PlanetApi.Destroy(t.gameObject);
            foreach (var t in _volBombs) if (t != null) PlanetApi.Destroy(t.gameObject);
        }
        catch { }
        _volCone.Clear();
        _volLava.Clear();
        _volSmoke.Clear();
        _volSmokeVel.Clear();
        _volSmokeT.Clear();
        _volSmokeDur.Clear();
        _volBombs.Clear();
        _volBombVel.Clear();
        _volBombT.Clear();
    }

    private void StartVolcano()
    {
        try
        {
            _spellDur = 3.6f;
            _spellIndex = 0;
            _spellTick = 0f;
            _spellSmokeTick = 0f;
            CleanupVolcano();
            Vector3 n = _spellNormal;
            Vector3 basePos = _spellPos - n * (0.22f * _spellR);
            float u = _spellU;
            float[] radii = { 0.7f, 0.55f, 0.42f, 0.3f, 0.19f };
            float[] heights = { 0.19f, 0.17f, 0.15f, 0.135f, 0.12f };
            Color[] rockCols =
            {
                new Color(0.26f, 0.19f, 0.14f, 1f), new Color(0.32f, 0.23f, 0.16f, 1f),
                new Color(0.38f, 0.26f, 0.17f, 1f), new Color(0.31f, 0.2f, 0.13f, 1f),
                new Color(0.46f, 0.22f, 0.1f, 1f),
            };
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, n);
            float y = 0f;
            for (int i = 0; i < radii.Length; i++)
            {
                float fullH = heights[i] * u;
                float halfH = fullH * 0.5f;
                float diam = radii[i] * 2f * u;
                var layer = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(diam, halfH, diam), rockCols[i]);
                if (layer != null)
                {
                    layer.transform.position = basePos + n * (y + halfH);
                    layer.transform.rotation = rot;
                    _volCone.Add(layer.transform);
                }
                y += fullH;
            }
            _volCraterY = y;
            _volCraterPos = basePos + n * (y + 0.04f * u);
            var crater = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.22f * u, 0.06f * u, 0.22f * u), new Color(1f, 0.5f, 0.08f, 1f));
            if (crater != null)
            {
                crater.transform.position = _volCraterPos;
                crater.transform.rotation = rot;
                _volCone.Add(crater.transform);
            }
            Ptn.Basis(n, out var t1, out var t2);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.4f;
                Vector3 dirR = t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a);
                var flow = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, Vector3.zero, new Vector3(0.08f, 0.035f, 0.46f) * u, new Color(1f, 0.45f, 0.08f, 1f));
                if (flow != null)
                {
                    Vector3 slope = (dirR * 0.9f - n * 0.42f).normalized;
                    Vector3 pos = basePos + n * (y * 0.55f) + dirR * (0.36f * u);
                    flow.transform.position = pos;
                    flow.transform.rotation = PlanetApi.LookRot(slope, n);
                    _volLava.Add(flow.transform);
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.8f, new Color(1f, 0.45f, 0.12f, 0.9f), 0.55f);
            Ptn.Crater(_spellCenter, _spellR, n, 1.25f);
            Ptn.Ring(_spellCenter, _spellR, n, 0.46f, 8, 0.13f, 4.0f);
            ModMain.Instance?.LoggerInstance.Msg($"[Volcano] cone built layers={radii.Length} height={y:F2}");
            Status = "Volcano!";
        }
        catch { }
    }

    private float _spellSmokeTick;
    private bool _drainActive;
    private float _drainTarget;
    private float _drainT;
    private float _drainTick;
    private float _drainBrush;
    private float _drainAmp;
    private float _drainLastMass;
    private float _drainStallT;
    private int _drainHits;

    private void UpdateVolcano(float dt)
    {
        Vector3 n = _spellNormal;
        float u = _spellU;
        float fade = 1f - Mathf.Clamp01((_spellT - 2.9f) / 0.65f);
        if (_volLava.Count > 0)
        {
            float pulse = 0.7f + 0.3f * Mathf.Sin(_spellT * 11f);
            for (int i = 0; i < _volLava.Count; i++)
            {
                var t = _volLava[i];
                if (t == null) continue;
                t.localScale = new Vector3(0.08f, 0.035f, 0.46f) * u * (0.55f + 0.55f * pulse) * Mathf.Max(0.05f, fade);
            }
        }

        _spellTick -= dt;
        if (_spellTick <= 0f && _spellT < _spellDur - 0.9f && _spellT > 0.15f)
        {
            _spellTick = 0.11f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 sideDir = (Vector3.Cross(n, UnityEngine.Random.onUnitSphere)).normalized;
            if (sideDir.sqrMagnitude < 0.01f) sideDir = Vector3.right;
            float sp = UnityEngine.Random.Range(1.6f, 2.9f) * u;
            Vector3 vel = (n * sp + sideDir * UnityEngine.Random.Range(0.3f, 1.1f) * u);
            var bomb = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _volCraterPos, new Vector3(0.11f, 0.11f, 0.11f) * u, (UnityEngine.Random.value > 0.4f) ? new Color(1f, 0.5f, 0.1f, 1f) : new Color(1f, 0.8f, 0.3f, 1f));
            if (bomb != null)
            {
                bomb.transform.position = _volCraterPos;
                _volBombs.Add(bomb.transform);
                _volBombVel.Add(vel);
                _volBombT.Add(0f);
            }
            SpawnFlash(_volCraterPos, _spellR * 0.34f, new Color(1f, 0.55f, 0.15f, 0.85f), 0.3f);
        }

        for (int i = _volBombs.Count - 1; i >= 0; i--)
        {
            var t = _volBombs[i];
            if (t == null) { _volBombs.RemoveAt(i); _volBombVel.RemoveAt(i); _volBombT.RemoveAt(i); continue; }
            _volBombT[i] += dt;
            Vector3 vel = _volBombVel[i];
            vel += (-n) * (9.5f * dt);
            Vector3 pos = t.position + vel * dt;
            t.position = pos;
            _volBombVel[i] = vel;
            float bs = Mathf.Max(0.05f, (1f - _volBombT[i] * 0.35f)) * u;
            t.localScale = new Vector3(0.11f * bs, 0.11f * bs, 0.11f * bs);
            Vector3 rel = pos - _spellCenter;
            bool hit = rel.magnitude <= _spellR * 1.01f || _volBombT[i] > 2.2f;
            if (hit)
            {
                if (rel.magnitude <= _spellR * 1.06f)
                {
                    Vector3 dn = rel.sqrMagnitude > 1e-4f ? rel.normalized : n;
                    SpawnFlash(pos, _spellR * 0.42f, new Color(1f, 0.5f, 0.15f, 0.85f), 0.4f);
                    SpawnFlash(pos, _spellR * 0.24f, new Color(1f, 0.9f, 0.5f, 0.9f), 0.3f);
                    Ptn.Hit(pos, _spellR, 0.12f, 0.95f, 4.0f, true);
                }
                PlanetApi.Destroy(t.gameObject);
                _volBombs.RemoveAt(i);
                _volBombVel.RemoveAt(i);
                _volBombT.RemoveAt(i);
            }
        }

        _spellSmokeTick -= dt;
        if (_spellSmokeTick <= 0f && _spellT < _spellDur - 1.0f)
        {
            _spellSmokeTick = 0.16f;
            float u2 = u;
            var puff = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _volCraterPos + n * (0.1f * u2), new Vector3(0.14f, 0.14f, 0.14f) * u2, new Color(0.3f, 0.27f, 0.25f, 1f));
            if (puff != null)
            {
                _volSmoke.Add(puff.transform);
                Vector3 hs = (Vector3.Cross(n, UnityEngine.Random.onUnitSphere)).normalized;
                if (hs.sqrMagnitude < 0.01f) hs = Vector3.right;
                _volSmokeVel.Add(n * UnityEngine.Random.Range(0.7f, 1.3f) * u2 + hs * UnityEngine.Random.Range(-0.2f, 0.2f) * u2);
                _volSmokeT.Add(0f);
                _volSmokeDur.Add(UnityEngine.Random.Range(1.1f, 1.7f));
            }
        }
        for (int i = _volSmoke.Count - 1; i >= 0; i--)
        {
            var t = _volSmoke[i];
            if (t == null) { _volSmoke.RemoveAt(i); _volSmokeVel.RemoveAt(i); _volSmokeT.RemoveAt(i); _volSmokeDur.RemoveAt(i); continue; }
            _volSmokeT[i] += dt;
            float k = Mathf.Clamp01(_volSmokeT[i] / Mathf.Max(0.1f, _volSmokeDur[i]));
            Vector3 vel = _volSmokeVel[i];
            t.position += vel * dt;
            float ss = Mathf.Lerp(0.14f, 0.42f, k) * u * (1f - Mathf.Clamp01((k - 0.6f) / 0.4f) * 0.85f);
            t.localScale = new Vector3(ss, ss, ss);
            if (k >= 1f)
            {
                PlanetApi.Destroy(t.gameObject);
                _volSmoke.RemoveAt(i);
                _volSmokeVel.RemoveAt(i);
                _volSmokeT.RemoveAt(i);
                _volSmokeDur.RemoveAt(i);
            }
        }

        Status = "Volcano!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartTornado()
    {
        try
        {
            _spellDur = 2.2f;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            _spellRing = CreateSpellRing("Mod_TornadoRing", new Color(0.82f, 0.9f, 1f, 0.85f), 0.2f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.3f, new Color(0.82f, 0.9f, 1f, 0.85f), 0.2f * _spellU);
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    float t = j / 5f;
                    var seg = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, _spellPos, new Vector3(0.34f - 0.1f * t, 0.1f, 0.34f - 0.1f * t) * _spellU, (j % 2 == 0) ? new Color(0.78f, 0.86f, 0.98f, 0.85f) : new Color(0.6f, 0.72f, 0.9f, 0.8f));
                    if (seg != null) { _spellPillars.Add(seg); _spellPillarBase.Add(new Vector3(i, j, 0f)); }
                }
            }
            SpawnFlash(_spellPos, _spellR * 0.55f, new Color(0.82f, 0.9f, 1f, 0.8f), 0.45f);
            Status = "Tornado!";
        }
        catch { }
    }

    private void UpdateTornado(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float fade = 1f - Mathf.Clamp01((_spellT - 1.8f) / 0.4f);
        var cam = Camera.main;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
        Quaternion rot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            Vector3 meta = i < _spellPillarBase.Count ? _spellPillarBase[i] : Vector3.zero;
            int tw = (int)meta.x, seg = (int)meta.y;
            float sweep = Mathf.Sin(_spellT * 1.1f + tw * 2.1f) * 0.55f + (tw - 1) * 0.18f;
            Vector3 basePos = _spellCenter + (_spellNormal + tangent * sweep).normalized * _spellR;
            float h = 0.3f * _spellU * fade;
            p.transform.position = basePos + _spellNormal * (seg * 0.28f * _spellU * fade + h);
            p.transform.rotation = rot;
            float w = (0.36f - 0.06f * seg) * _spellU;
            p.transform.localScale = new Vector3(w, h, w);
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.2f;
            for (int tw = 0; tw < 3; tw++)
            {
                float sweep = Mathf.Sin(_spellT * 1.1f + tw * 2.1f) * 0.55f + (tw - 1) * 0.18f;
                Vector3 pos = _spellCenter + (_spellNormal + tangent * sweep).normalized * _spellR;
                SpawnFlash(pos, _spellR * 0.24f, new Color(0.82f, 0.9f, 1f, 0.7f), 0.3f);
                Ptn.Hit(pos, _spellR, 0.13f, 0.95f, 4.0f, true);
            }
        }
        Status = "Tornado!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartArcaneTorrent()
    {
        try
        {
            int n = 10;
            _spellDur = n * 0.14f + 0.9f;
            _meteorGos = new GameObject[n];
            _meteorFrom = new Vector3[n];
            _meteorTo = new Vector3[n];
            _meteorT = new float[n];
            _meteorHit = new bool[n];
            Ptn.Basis(_spellNormal, out var t1, out var t2);
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rr = Mathf.Sqrt(UnityEngine.Random.value) * 0.5f;
                _meteorTo[i] = _spellCenter + (_spellNormal + t1 * (Mathf.Cos(a) * rr) + t2 * (Mathf.Sin(a) * rr)).normalized * (_spellR * 0.99f);
                _meteorFrom[i] = SkyAbove(_meteorTo[i], _spellR * 2.8f, UnityEngine.Random.Range(-0.8f, 0.8f) * _spellR);
                _meteorT[i] = -i * 0.14f;
            }
            _spellIndex = 0;
            Status = "Arcane Torrent!";
        }
        catch { }
    }

    private void UpdateArcaneTorrent(float dt)
    {
        if (_meteorGos == null) { CleanupSpell(); return; }
        int n = _meteorGos.Length;
        for (int i = 0; i < n; i++)
        {
            _meteorT[i] += dt;
            if (_meteorT[i] < 0f || _meteorHit[i]) continue;
            float k = Mathf.Clamp01(_meteorT[i] / 0.45f);
            if (_meteorGos[i] == null)
            {
                _meteorGos[i] = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _meteorFrom[i], new Vector3(0.34f, 0.34f, 0.34f) * _spellU, new Color(0.78f, 0.42f, 1f, 1f));
            }
            if (_meteorGos[i] != null)
            {
                Vector3 p = Vector3.Lerp(_meteorFrom[i], _meteorTo[i], k * k);
                _meteorGos[i].transform.position = p;
                float s = (0.34f + 0.08f * Mathf.Sin(Time.time * 28f + i)) * _spellU;
                _meteorGos[i].transform.localScale = new Vector3(s, s, s);
                _spellTick -= dt;
                if (_spellTick <= 0f)
                {
                    _spellTick = 0.04f;
                    SpawnFlash(p, _spellR * 0.24f, new Color(0.8f, 0.5f, 1f, 0.7f), 0.28f);
                }
            }
            if (k >= 1f)
            {
                _meteorHit[i] = true;
                if (_meteorGos[i] != null) { PlanetApi.Destroy(_meteorGos[i]); _meteorGos[i] = null; }
                Vector3 hp = _meteorTo[i];
                SpawnFlash(hp, _spellR * 0.45f, new Color(0.78f, 0.45f, 1f, 0.85f), 0.4f);
                SpawnFlash(hp, _spellR * 0.24f, new Color(1f, 0.85f, 1f, 0.9f), 0.3f);
                Vector3 hn = hp - _spellCenter;
                if (hn.sqrMagnitude < 1e-4f) hn = _spellNormal;
                Ptn.Hit(hp, _spellR, 0.13f, 0.95f, 4.2f, true);
                Ptn.Scatter(_spellCenter, _spellR, hn.normalized, 0.12f, 1, 0.11f, 2.8f);
            }
        }
        Status = "Arcane Torrent!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private bool _bhSwallowed;

    private void StartBlackHole()
    {
        try
        {
            _spellDur = 4.0f;
            _spellIndex = 0;
            _spellTick = 0f;
            _bhSwallowed = false;
            _spellProj = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, _spellPos, new Vector3(0.25f, 0.25f, 0.25f) * _spellU, new Color(0.004f, 0f, 0.008f, 1f));
            _spellRing = CreateSpellRing("Mod_BlackHoleRing", new Color(0.62f, 0.28f, 1f, 0.95f), 0.34f * _spellU);
            _spellRing2 = CreateSpellRing("Mod_BlackHoleRing2", new Color(0.95f, 0.75f, 1f, 0.9f), 0.2f * _spellU);
            _spellRing3 = CreateSpellRing("Mod_BlackHoleRing3", new Color(0.45f, 0.15f, 0.85f, 0.75f), 0.5f * _spellU);
            SpawnFlash(_spellPos, _spellR * 0.5f, new Color(0.4f, 0.12f, 0.8f, 0.8f), 0.5f);
            Status = "Black Hole!";
        }
        catch { }
    }

    private void UpdateBlackHole(float dt)
    {
        var cam = Camera.main;
        Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
        Vector3 center = _spellCenter;
        float R = _spellR;
        Vector3 bhPos = center - camFwd * (R * 1.25f);
        float d = cam != null ? Vector3.Distance(cam.transform.position, bhPos) : R * 6f;
        float halfV = cam != null ? cam.fieldOfView * 0.5f * Mathf.Deg2Rad : 0.52f;
        float tanV = Mathf.Tan(halfV);
        float aspect = (float)Screen.width / Mathf.Max(1f, Screen.height);
        float tanH = tanV * aspect;
        float diag = Mathf.Atan(Mathf.Sqrt(tanV * tanV + tanH * tanH));
        float rCover = Mathf.Max(R * 1.6f, d * Mathf.Sin(diag) * 1.08f);

        if (_spellIndex == 0)
        {
            float growDur = 1.9f;
            float k = Mathf.Clamp01(_spellT / growDur);
            float sk = Mathf.SmoothStep(0f, 1f, k);
            float rad = Mathf.Lerp(0.12f * _spellU, rCover, sk);
            if (_spellProj != null)
            {
                _spellProj.transform.position = bhPos;
                _spellProj.transform.localScale = new Vector3(rad * 2f, rad * 2f, rad * 2f);
            }
            float ringR = rad * 1.08f + 0.06f * R;
            float rk = 0.45f + 0.55f * sk;
            SetRingAround(_spellRing, bhPos, camFwd, camRight, ringR, new Color(0.62f, 0.28f, 1f, 0.95f), 0.36f * _spellU * rk);
            SetRingAround(_spellRing2, bhPos, camFwd, camRight, ringR * 0.92f, new Color(0.95f, 0.75f, 1f, 0.9f), 0.2f * _spellU * rk);
            SetRingAround(_spellRing3, bhPos, camFwd, camRight, ringR * 1.16f, new Color(0.45f, 0.15f, 0.85f, 0.7f), 0.55f * _spellU * (0.4f + 0.6f * sk));
            _spellTick -= dt;
            if (_spellTick <= 0f)
            {
                _spellTick = 0.1f;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 p = bhPos + (camRight * Mathf.Cos(ang) + camUp * Mathf.Sin(ang)) * (ringR * UnityEngine.Random.Range(0.98f, 1.14f));
                SpawnFlash(p, R * UnityEngine.Random.Range(0.12f, 0.26f), new Color(0.65f, 0.32f, 1f, 0.85f), 0.35f);
                if (k > 0.6f)
                {
                    Vector3 dd = UnityEngine.Random.onUnitSphere;
                    PlanetApi.Damage(center + dd * (R * 0.97f), R * 0.18f, 1f, 3.0f, true);
                }
            }
            Status = "Black Hole: devouring...";
            if (k >= 1f)
            {
                _spellIndex = 1;
                _spellTick = 0f;
                SpawnFlash(bhPos, rCover * 1.3f, new Color(0.55f, 0.2f, 1f, 0.85f), 0.9f);
                Status = "Black Hole: swallowing the planet!";
            }
        }
        else if (_spellIndex == 1)
        {
            if (!_bhSwallowed)
            {
                _bhSwallowed = true;
                for (int i = 0; i < 3; i++)
                    PlanetApi.Damage(center + camUp * (R * (0.4f * (i - 1))), R * 3.6f, 1f, 9f, false);
                PlanetApi.Damage(center, R * 4.0f, 1f, 10f, false);
                SpawnFlash(center, R * 3.0f, new Color(0.5f, 0.18f, 0.95f, 0.9f), 0.8f);
                ModMain.Instance?.LoggerInstance.Msg($"[BlackHole] swallowed mass={PlanetApi.GetMass():F3} rCover={rCover:F2}");
            }
            if (_spellProj != null)
            {
                _spellProj.transform.position = bhPos;
                _spellProj.transform.localScale = new Vector3(rCover * 2.02f, rCover * 2.02f, rCover * 2.02f);
            }
            float ringR = rCover * 1.05f;
            SetRingAround(_spellRing, bhPos, camFwd, camRight, ringR, new Color(0.62f, 0.28f, 1f, 0.95f), 0.5f * _spellU);
            SetRingAround(_spellRing2, bhPos, camFwd, camRight, ringR * 0.94f, new Color(0.95f, 0.75f, 1f, 0.9f), 0.28f * _spellU);
            SetRingAround(_spellRing3, bhPos, camFwd, camRight, ringR * 1.1f, new Color(0.45f, 0.15f, 0.85f, 0.7f), 0.7f * _spellU);
            Status = "Black Hole: swallowing the planet!";
            if (_spellT >= 3.1f)
            {
                _spellIndex = 2;
                _spellTick = 0f;
            }
        }
        else
        {
            float k = Mathf.Clamp01((_spellT - 3.1f) / 0.8f);
            float fade = 1f - k;
            float rad = rCover * Mathf.Max(0.001f, 1f - k * k);
            if (_spellProj != null)
            {
                _spellProj.transform.position = bhPos;
                _spellProj.transform.localScale = new Vector3(rad * 2f, rad * 2f, rad * 2f);
            }
            float ringR = rad * 1.06f + 0.05f * R;
            SetRingAround(_spellRing, bhPos, camFwd, camRight, ringR, new Color(0.62f, 0.28f, 1f, 0.95f * fade), 0.4f * _spellU * fade);
            SetRingAround(_spellRing2, bhPos, camFwd, camRight, ringR * 0.92f, new Color(0.95f, 0.75f, 1f, 0.9f * fade), 0.24f * _spellU * fade);
            SetRingAround(_spellRing3, bhPos, camFwd, camRight, ringR * 1.15f, new Color(0.45f, 0.15f, 0.85f, 0.7f * fade), 0.5f * _spellU * fade);
            Status = "Black Hole: closing";
            if (k >= 1f)
            {
                CleanupSpell();
                Status = SpellIntro(ActiveSpell);
                return;
            }
        }
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartHeavensFury()
    {
        try
        {
            _spellDur = 1.8f;
            _spellIndex = 0;
            _spellTotal = 6;
            _spellTick = 0f;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            _spellRays.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            Quaternion beamRot = Quaternion.FromToRotation(Vector3.up, _spellNormal);
            for (int i = 0; i < _spellTotal; i++)
            {
                float a = i / (float)_spellTotal * Mathf.PI * 2f;
                Vector3 bp = _spellCenter + (_spellNormal + (right * Mathf.Cos(a) + tangent * Mathf.Sin(a)) * 0.45f).normalized * _spellR;
                var beam = PlanetApi.CreatePrimitive(PrimitiveType.Cylinder, FxRoot, Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f) * _spellU, new Color(1f, 0.95f, 0.6f, 0.9f));
                if (beam != null)
                {
                    beam.transform.position = bp;
                    beam.transform.rotation = beamRot;
                    _spellPillars.Add(beam);
                    _spellPillarBase.Add(bp);
                }
                var lr = PlanetApi.CreateBeam(FxRoot, "Mod_FuryBeam", new Color(1f, 0.94f, 0.6f, 0.95f), 0.22f * _spellU);
                if (lr != null) { try { lr.positionCount = 2; lr.useWorldSpace = true; } catch { } _spellRays.Add(lr); }
            }
            Status = "Heaven's Fury!";
        }
        catch { }
    }

    private void UpdateHeavensFury(float dt)
    {
        _spellTick -= dt;
        if (_spellIndex < _spellTotal && _spellTick <= 0f)
        {
            _spellTick = 0.2f;
            int i = _spellIndex;
            _spellIndex++;
            Vector3 bp = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            Vector3 top = SkyAbove(bp, _spellR * 2.6f, 0f);
            if (i < _spellRays.Count && _spellRays[i] != null)
            {
                try { _spellRays[i].SetPosition(0, top); _spellRays[i].SetPosition(1, bp); } catch { }
            }
            SpawnLine(BuildJagged(top, bp, 8, _spellR * 0.12f), new Color(1f, 0.95f, 0.65f, 0.95f), 0.16f * _spellU, 0.3f, true);
            SpawnFlash(bp, _spellR * 0.6f, new Color(1f, 0.93f, 0.55f, 0.9f), 0.45f);
            SpawnFlash(bp, _spellR * 0.3f, new Color(1f, 1f, 0.92f, 0.95f), 0.3f);
            Vector3 bn = bp - _spellCenter;
            if (bn.sqrMagnitude < 1e-4f) bn = _spellNormal;
            bn = bn.normalized;
            Ptn.Hit(bp, _spellR, 0.13f, 0.95f, 4.5f, true);
            Ptn.Ring(_spellCenter, _spellR, bn, 0.16f, 5, 0.105f, 3.6f);
        }
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            bool lit = i < _spellIndex;
            float h = lit ? 0.9f * _spellU * Mathf.Max(0.05f, 1f - (_spellT - i * 0.2f) / 0.6f) : 0.02f * _spellU;
            p.transform.localScale = new Vector3(0.14f * _spellU, Mathf.Max(0.02f * _spellU, h), 0.14f * _spellU);
            Vector3 b = i < _spellPillarBase.Count ? _spellPillarBase[i] : _spellPos;
            p.transform.position = b + _spellNormal * h;
        }
        for (int i = 0; i < _spellRays.Count; i++)
        {
            var lr = _spellRays[i];
            if (lr == null) continue;
            float life = i < _spellIndex ? Mathf.Clamp01(1f - (_spellT - i * 0.2f) / 0.7f) : 0f;
            var col = new Color(1f, 0.94f, 0.6f, 0.95f * life);
            try { lr.startColor = col; lr.endColor = col; } catch { }
        }
        Status = $"Heaven's Fury! ({Mathf.Min(_spellIndex, _spellTotal)}/{_spellTotal})";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartBallLightning()
    {
        try
        {
            _spellDur = 2.4f;
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            var cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 tangent = Vector3.Cross(_spellNormal, right).normalized;
            for (int i = 0; i < 3; i++)
            {
                Vector3 bp = _spellCenter + (_spellNormal + (right * Mathf.Cos(i * 2.094f) + tangent * Mathf.Sin(i * 2.094f)) * 0.45f).normalized * (_spellR * 1.05f);
                var orb = PlanetApi.CreatePrimitive(PrimitiveType.Sphere, FxRoot, bp, new Vector3(0.42f, 0.42f, 0.42f) * _spellU, new Color(0.6f, 0.85f, 1f, 0.95f));
                if (orb != null) { _spellPillars.Add(orb); _spellPillarBase.Add(bp); }
            }
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(0.7f, 0.9f, 1f, 0.85f), 0.5f);
            Status = "Ball Lightning!";
        }
        catch { }
    }

    private void UpdateBallLightning(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float fade = 1f - Mathf.Clamp01((_spellT - 1.9f) / 0.5f);
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i * 2.094f + _spellT * (1.6f + 0.4f * i);
            float rr = Mathf.Lerp(0.45f, 0.2f, k) + 0.06f * Mathf.Sin(_spellT * 4f + i);
            Vector3 pos = _spellCenter + (_spellNormal + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rr).normalized * (_spellR * 1.04f);
            p.transform.position = pos;
            float s = (0.9f + 0.25f * Mathf.Sin(_spellT * 22f + i * 1.7f)) * fade * _spellU;
            p.transform.localScale = new Vector3(0.42f * s, 0.42f * s, 0.42f * s);
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.22f;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.094f + _spellT * (1.6f + 0.4f * i);
                float rr = Mathf.Lerp(0.45f, 0.2f, k);
                Vector3 pos = _spellCenter + (_spellNormal + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rr).normalized * _spellR;
                SpawnFlash(pos, _spellR * 0.24f, new Color(0.7f, 0.9f, 1f, 0.8f), 0.3f);
                Ptn.Hit(pos, _spellR, 0.13f, 0.95f, 4.0f, true);
            }
        }
        Status = "Ball Lightning!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    private void StartBoneStorm()
    {
        try
        {
            _spellDur = 2.2f;
            _spellRing = CreateSpellRing("Mod_BoneStormRing", new Color(0.92f, 0.9f, 0.8f, 0.9f), 0.22f * _spellU);
            SetSpellRing(_spellRing, _spellR * 0.5f, new Color(0.92f, 0.9f, 0.8f, 0.9f), 0.22f * _spellU);
            _spellPillars.Clear();
            _spellPillarBase.Clear();
            for (int i = 0; i < 16; i++)
            {
                var shard = PlanetApi.CreatePrimitive(PrimitiveType.Cube, FxRoot, _spellPos, new Vector3(0.12f, 0.12f, 0.5f) * _spellU, (i % 2 == 0) ? new Color(0.95f, 0.93f, 0.84f, 0.95f) : new Color(0.78f, 0.75f, 0.66f, 0.95f));
                if (shard != null) { _spellPillars.Add(shard); _spellPillarBase.Add(_spellPos); }
            }
            SpawnFlash(_spellPos, _spellR * 0.7f, new Color(0.92f, 0.9f, 0.8f, 0.85f), 0.5f);
            Ptn.Spiral(_spellCenter, _spellR, _spellNormal, 1.5f, 0.42f, 12, 0.12f, 4.0f);
            Ptn.Ring(_spellCenter, _spellR, _spellNormal, 0.3f, 8, 0.125f, 3.6f);
            Status = "Bone Storm!";
        }
        catch { }
    }

    private void UpdateBoneStorm(float dt)
    {
        float k = Mathf.Clamp01(_spellT / _spellDur);
        float fade = 1f - Mathf.Clamp01((_spellT - 1.8f) / 0.4f);
        var cam = Camera.main;
        Vector3 refDir = cam != null ? cam.transform.right : Vector3.right;
        Vector3 side = Vector3.Cross(_spellNormal, refDir).normalized;
        for (int i = 0; i < _spellPillars.Count; i++)
        {
            var p = _spellPillars[i];
            if (p == null) continue;
            float a = i / (float)_spellPillars.Count * Mathf.PI * 2f + _spellT * 7f;
            float rr = 0.25f + 0.25f * Mathf.Sin(_spellT * 3f + i * 0.8f);
            Vector3 dir = refDir * Mathf.Cos(a) + side * Mathf.Sin(a);
            Vector3 pos = _spellCenter + (_spellNormal + dir * rr).normalized * (_spellR * 1.03f);
            p.transform.position = pos;
            try { p.transform.rotation = PlanetApi.LookRot(dir, _spellNormal); } catch { }
            float s = _spellU * fade;
            p.transform.localScale = new Vector3(0.12f * s, 0.12f * s, 0.5f * s);
        }
        _spellTick -= dt;
        if (_spellTick <= 0f && k < 0.9f)
        {
            _spellTick = 0.2f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float rr = UnityEngine.Random.Range(0.1f, 0.4f);
            Vector3 pos = _spellCenter + (_spellNormal + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * rr).normalized * _spellR;
            SpawnFlash(pos, _spellR * 0.24f, new Color(0.92f, 0.9f, 0.8f, 0.8f), 0.3f);
            Ptn.Hit(pos, _spellR, 0.13f, 0.95f, 4.0f, true);
        }
        Status = "Bone Storm!";
        if (_spellT >= _spellDur) { CleanupSpell(); Status = SpellIntro(ActiveSpell); }
    }

    // ================================================================ 8. PURPLE LASER

    private int _plState; // 0 none, 1 countdown, 2 firing, 3 fading
    private float _plT;
    private Vector3 _plPos, _plCenter;
    private float _plR, _plU = 1f;
    private LineRenderer _plChargeLine, _plChargeRing, _plBeam, _plBeamCore, _plBeamGlow, _plRing;
    private bool _plStruck;

    private void StartPurpleLaser(Vector3 hitPos)
    {
        try
        {
            if (!PlanetApi.GetPlanetSphere(out var c, out var r)) return;
            _plCenter = c;
            _plR = r;
            _plU = Mathf.Max(0.5f, r / 5f);
            _plPos = hitPos;
            _plState = 1;
            _plT = 0f;
            _plStruck = false;
            var cam = Camera.main;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;
            Vector3 top = c + up * (r * 6f);
            _plChargeLine = PlanetApi.CreateBeam(FxRoot, "Mod_PurpleCharge", new Color(0.72f, 0.4f, 1f, 0.55f), 0.12f * _plU);
            _plChargeRing = PlanetApi.CreateRing(FxRoot, "Mod_PurpleTarget", new Color(0.78f, 0.45f, 1f, 0.85f), 0.2f * _plU, 48);
            if (_plChargeLine != null)
            {
                _plChargeLine.SetPosition(0, top);
                _plChargeLine.SetPosition(1, hitPos);
            }
            ModMain.Instance?.LoggerInstance.Msg("[PurpleLaser] armed; 10s countdown");
            Status = "Purple Laser: charging 10.0 s";
        }
        catch { }
    }

    private void UpdatePurpleLaser(float dt)
    {
        bool sphereOk = PlanetApi.GetPlanetSphere(out var c, out var r);
        if (_plStruck)
        {
            if (!sphereOk || PlanetApi.FindVoxel() == null) { c = _plCenter; r = _plR; }
        }
        else if (!sphereOk) { CleanupPurpleLaser(); return; }
        _plCenter = c;
        _plR = r;
        var cam = Camera.main;
        Vector3 up = cam != null ? cam.transform.up : Vector3.up;
        Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
        Vector3 axisOffset = -camFwd * (r * 1.35f);
        _plT += dt;

        switch (_plState)
        {
            case 1:
            {
                float left = Mathf.Max(0f, 10f - _plT);
                float k = Mathf.Clamp01(_plT / 10f);
                Vector3 top = c + up * (r * 6f) + axisOffset;
                Vector3 surface = c + ((_plPos - c).sqrMagnitude > 1e-4f ? (_plPos - c).normalized : up) * (r * 1.0f);
                if (_plChargeLine != null)
                {
                    _plChargeLine.enabled = true;
                    float w = Mathf.Lerp(0.05f, 0.22f, k) * _plU * (1f + 0.25f * Mathf.Sin(Time.time * 16f));
                    var col = new Color(0.72f, 0.4f, 1f, Mathf.Lerp(0.25f, 0.8f, k));
                    try { _plChargeLine.startColor = col; _plChargeLine.endColor = col; _plChargeLine.startWidth = w; _plChargeLine.endWidth = w * 0.6f; } catch { }
                    _plChargeLine.SetPosition(0, top);
                    _plChargeLine.SetPosition(1, surface);
                }
                if (_plChargeRing != null)
                {
                    Vector3 n = (surface - c).normalized;
                    float rr = r * Mathf.Lerp(0.25f, 0.62f, k) * (0.92f + 0.08f * Mathf.Sin(Time.time * 6f));
                    PlanetApi.SetRingPositions(_plChargeRing, c + n * (r * 1.01f), n, camRight, rr, 48);
                    var rc = new Color(0.82f, 0.5f, 1f, 0.9f);
                    try { _plChargeRing.startColor = rc; _plChargeRing.endColor = rc; _plChargeRing.startWidth = 0.22f * _plU; _plChargeRing.endWidth = 0.22f * _plU; } catch { }
                }
                int sec = Mathf.CeilToInt(left);
                if (sec != _plLastSec)
                {
                    _plLastSec = sec;
                    ModMain.Instance?.LoggerInstance.Msg($"[PurpleLaser] countdown {left:F1}s mass={PlanetApi.GetMass():F3}");
                }
                Status = $"Purple Laser: charging {left:F1} s";
                if (_plT >= 10f)
                {
                    _plState = 2;
                    _plT = 0f;
                    _plStruck = false;
                    if (_plChargeLine != null) { PlanetApi.Destroy(_plChargeLine.gameObject); _plChargeLine = null; }
                    if (_plChargeRing != null) { PlanetApi.Destroy(_plChargeRing.gameObject); _plChargeRing = null; }
                    _plBeam = PlanetApi.CreateBeam(FxRoot, "Mod_PurpleBeamGlow", new Color(0.55f, 0.2f, 1f, 0.4f), 2.1f * r);
                    _plBeamCore = PlanetApi.CreateBeam(FxRoot, "Mod_PurpleBeam", new Color(0.72f, 0.38f, 1f, 0.95f), 1.72f * r);
                    _plBeamGlow = PlanetApi.CreateBeam(FxRoot, "Mod_PurpleBeamCore", new Color(0.98f, 0.9f, 1f, 1f), 0.72f * r);
                    _plRing = PlanetApi.CreateRing(FxRoot, "Mod_PurpleShock", new Color(0.85f, 0.55f, 1f, 0.95f), 0.4f * _plU, 48);
                    ModMain.Instance?.LoggerInstance.Msg("[PurpleLaser] firing");
                    Status = "Purple Laser: FIRING!";
                }
                break;
            }
            case 2:
            {
                float drop = Mathf.Clamp01(_plT / 0.3f);
                Vector3 top = c + up * (r * 6f) + axisOffset;
                Vector3 bottom = c - up * (r * 6f) + axisOffset;
                Vector3 end = Vector3.Lerp(top, bottom, drop * drop);
                float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 40f);
                SetBeam(_plBeam, top, end, 2.1f * r * pulse);
                SetBeam(_plBeamCore, top, end, 1.72f * r * pulse);
                SetBeam(_plBeamGlow, top, end, 0.72f * r * pulse);
                if (_plRing != null)
                {
                    float rk = Mathf.Clamp01(_plT / 1.1f);
                    float rr = r * Mathf.Lerp(0.7f, 2.2f, Mathf.SmoothStep(0f, 1f, rk));
                    PlanetApi.SetRingPositions(_plRing, c, up, camRight, rr, 48);
                    var rc = new Color(0.85f, 0.55f, 1f, 0.95f * (1f - rk));
                    try { _plRing.startColor = rc; _plRing.endColor = rc; _plRing.startWidth = 0.5f * _plU * (1f - rk * 0.5f); _plRing.endWidth = _plRing.startWidth; } catch { }
                }
                if (!_plStruck && drop >= 1f)
                {
                    _plStruck = true;
                    SpawnFlash(c, r * 4.5f, new Color(0.72f, 0.38f, 1f, 0.95f), 1.0f);
                    SpawnFlash(c, r * 2.4f, new Color(1f, 0.95f, 1f, 1f), 0.6f);
                    for (int i = 0; i < 10; i++)
                    {
                        Vector3 d = UnityEngine.Random.onUnitSphere;
                        SpawnFlash(c + d * (r * UnityEngine.Random.Range(0.3f, 1.3f)), r * UnityEngine.Random.Range(0.5f, 1.1f), new Color(0.75f, 0.42f, 1f, 0.9f), UnityEngine.Random.Range(0.5f, 1.0f));
                    }
                    for (int i = 0; i < 3; i++)
                        PlanetApi.Damage(c + up * (r * (0.4f * (i - 1))), r * 3.6f, 1f, 9f, false);
                    PlanetApi.Damage(c, r * 4.0f, 1f, 10f, false);
                    ModMain.Instance?.LoggerInstance.Msg($"[PurpleLaser] strike mass={PlanetApi.GetMass():F3}");
                }
                Status = "Purple Laser: annihilating!";
                if (_plT >= 1.9f)
                {
                    _plState = 3;
                    _plT = 0f;
                }
                break;
            }
            case 3:
            {
                float k = Mathf.Clamp01(_plT / 0.7f);
                float fade = 1f - k;
                Vector3 top = c + up * (r * 6f) + axisOffset;
                Vector3 bottom = c - up * (r * 6f) + axisOffset;
                SetBeamFade(_plBeam, top, bottom, 2.1f * r * fade, fade);
                SetBeamFade(_plBeamCore, top, bottom, 1.72f * r * fade, fade);
                SetBeamFade(_plBeamGlow, top, bottom, 0.72f * r * fade, fade);
                Status = "Purple Laser: fading";
                if (k >= 1f) CleanupPurpleLaser();
                break;
            }
        }
    }

    private int _plLastSec = -1;

    private void SetBeam(LineRenderer lr, Vector3 a, Vector3 b, float width)
    {
        if (lr == null) return;
        try
        {
            lr.enabled = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
        }
        catch { }
    }

    private void SetBeamFade(LineRenderer lr, Vector3 a, Vector3 b, float width, float alpha)
    {
        if (lr == null) return;
        try
        {
            lr.enabled = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            var c0 = lr.startColor; c0.a *= alpha;
            var c1 = lr.endColor; c1.a *= alpha;
            lr.startColor = c0;
            lr.endColor = c1;
        }
        catch { }
    }

    private void CleanupPurpleLaser()
    {
        try
        {
            if (_plChargeLine != null) PlanetApi.Destroy(_plChargeLine.gameObject);
            if (_plChargeRing != null) PlanetApi.Destroy(_plChargeRing.gameObject);
            if (_plBeam != null) PlanetApi.Destroy(_plBeam.gameObject);
            if (_plBeamCore != null) PlanetApi.Destroy(_plBeamCore.gameObject);
            if (_plBeamGlow != null) PlanetApi.Destroy(_plBeamGlow.gameObject);
            if (_plRing != null) PlanetApi.Destroy(_plRing.gameObject);
        }
        catch { }
        _plChargeLine = null;
        _plChargeRing = null;
        _plBeam = null;
        _plBeamCore = null;
        _plBeamGlow = null;
        _plRing = null;
        _plState = 0;
        _plT = 0f;
        _plStruck = false;
        _plLastSec = -1;
    }

}

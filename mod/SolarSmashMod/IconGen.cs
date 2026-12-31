using System;
using System.Collections.Generic;
using UnityEngine;

namespace SolarSmashMod;

internal static class IconGen
{
    public enum Glyph
    {
        Beam = 0,
        Drop = 1,
        Whale = 2,
        Card = 3,
        Ring = 4,
        Spike = 5,
        Cube = 6,
        Burst = 7,
        Snow = 8,
        Flame = 9,
        Star = 10,
        Orb = 11,
        Grid = 12,
        Magic = 13,
    }

    private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

    private static Sprite Cached(string key, Func<Sprite> build)
    {
        if (_cache.TryGetValue(key, out var sp) && sp != null) return sp;
        var made = build();
        if (made != null) _cache[key] = made;
        return made;
    }

    private static Sprite Make(Color bgA, Color bgB, Color fg, Glyph glyph)
    {
        const int N = 96;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f;
                float v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                // rounded square background
                float d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                float edge = 0.86f - 0.14f * Mathf.Pow(Mathf.Max(0f, 1f - r * 1.4f), 2f);
                float alpha = Mathf.Clamp01((edge - d) / 0.06f);
                if (alpha <= 0.001f) { px[y * N + x] = new Color(0f, 0f, 0f, 0f); continue; }
                float grad = Mathf.Clamp01((v + 1f) * 0.5f);
                Color c = Color.Lerp(bgB, bgA, grad);
                float glow = Mathf.Clamp01(1f - r);
                c = Color.Lerp(c, fg, 0.18f * glow * glow);
                // border
                float border = Mathf.Clamp01((d - (edge - 0.07f)) / 0.03f);
                c = Color.Lerp(c, new Color(1f, 1f, 1f, 1f), border * 0.55f);
                float g = GlyphMask(glyph, u, v);
                c = Color.Lerp(c, fg, g);
                c.a = alpha;
                px[y * N + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        try { tex.filterMode = FilterMode.Bilinear; } catch { }
        try { tex.wrapMode = TextureWrapMode.Clamp; } catch { }
        return Sprite.Create(tex, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float GlyphMask(Glyph g, float u, float v)
    {
        switch (g)
        {
            case Glyph.Beam:
            {
                float d = Mathf.Abs(u * 0.6f - v * 0.8f);
                float seg = Mathf.Abs(u * 0.8f + v * 0.6f);
                return d < 0.075f && seg < 0.62f ? 1f : 0f;
            }
            case Glyph.Drop:
            {
                float body = Mathf.Sqrt(u * u + (v + 0.12f) * (v + 0.12f));
                bool inBody = body < 0.34f;
                bool inTail = v > 0.05f && Mathf.Abs(u) < (0.72f - v) * 0.55f && v < 0.72f;
                return (inBody || inTail) ? 1f : 0f;
            }
            case Glyph.Whale:
            {
                float ex = u / 0.55f, ey = (v + 0.08f) / 0.3f;
                bool body = ex * ex + ey * ey < 1f;
                bool tail = v > 0.05f && v < 0.55f && u > 0.35f && u < 0.78f && Mathf.Abs(v - 0.35f) < (0.8f - u) * 0.75f;
                bool eye = Mathf.Sqrt((u + 0.3f) * (u + 0.3f) + (v - 0.02f) * (v - 0.02f)) < 0.06f;
                if (eye) return 0f;
                return (body || tail) ? 1f : 0f;
            }
            case Glyph.Card:
            {
                float d = Mathf.Abs(u) + Mathf.Abs(v);
                bool outer = d < 0.6f && d > 0.12f;
                return outer ? 1f : 0f;
            }
            case Glyph.Ring:
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return (r < 0.6f && r > 0.36f) ? 1f : (r < 0.16f ? 1f : 0f);
            }
            case Glyph.Spike:
            {
                bool shaft = Mathf.Abs(u) < 0.1f && v > -0.62f && v < 0.3f;
                bool head = v >= 0.3f && v < 0.72f && Mathf.Abs(u) < (0.72f - v) * 0.6f;
                return (shaft || head) ? 1f : 0f;
            }
            case Glyph.Cube:
            {
                float a = Mathf.Abs(u), b = Mathf.Abs(v);
                bool inner = a + b < 0.62f && a + b > 0.48f;
                bool cross = (a < 0.05f && b < 0.42f) || (b < 0.05f && a < 0.42f);
                bool corner = Mathf.Abs(a - b) < 0.05f && a + b > 0.5f && a + b < 0.9f;
                return (inner || cross || corner) ? 1f : 0f;
            }
            case Glyph.Burst:
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r < 0.2f) return 1f;
                float ang = Mathf.Atan2(v, u);
                float ray = Mathf.Cos(ang * 8f);
                if (ray > 0.82f && r > 0.24f && r < 0.68f) return 1f;
                return 0f;
            }
            case Glyph.Snow:
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 0.66f) return 0f;
                bool l1 = Mathf.Abs(v) < 0.06f && Mathf.Abs(u) < 0.62f;
                bool l2 = Mathf.Abs(u * 0.866f - v * 0.5f) < 0.06f && Mathf.Abs(u) < 0.62f && Mathf.Abs(v) < 0.55f;
                bool l3 = Mathf.Abs(u * 0.866f + v * 0.5f) < 0.06f && Mathf.Abs(u) < 0.62f && Mathf.Abs(v) < 0.55f;
                return (l1 || l2 || l3) ? 1f : 0f;
            }
            case Glyph.Flame:
            {
                float w = 0.34f * (1f - Mathf.Clamp01((v + 0.55f) / 1.2f));
                bool body = v > -0.55f && v < 0.5f && Mathf.Abs(u) < w;
                bool tip = v >= 0.5f && v < 0.75f && Mathf.Abs(u) < (0.75f - v) * 0.9f;
                return (body || tip) ? 1f : 0f;
            }
            case Glyph.Star:
            {
                float a = Mathf.Abs(u), b = Mathf.Abs(v);
                float r = Mathf.Sqrt(u * u + v * v);
                bool spikeH = b < 0.09f && a < 0.62f;
                bool spikeV = a < 0.09f && b < 0.62f;
                bool core = r < 0.22f;
                return (spikeH || spikeV || core) ? 1f : 0f;
            }
            case Glyph.Grid:
            {
                float ax = Mathf.Abs(u), ay = Mathf.Abs(v);
                bool q = ax > 0.16f && ax < 0.58f && ay > 0.16f && ay < 0.58f;
                return q ? 1f : 0f;
            }
            case Glyph.Magic:
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(v, u);
                float star = 0.22f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f)), 2.2f);
                if (r < star) return 1f;
                bool d1 = Mathf.Sqrt((u - 0.62f) * (u - 0.62f) + (v - 0.58f) * (v - 0.58f)) < 0.09f;
                bool d2 = Mathf.Sqrt((u + 0.6f) * (u + 0.6f) + (v + 0.56f) * (v + 0.56f)) < 0.07f;
                bool d3 = Mathf.Sqrt((u - 0.56f) * (u - 0.56f) + (v + 0.62f) * (v + 0.62f)) < 0.06f;
                return (d1 || d2 || d3) ? 1f : 0f;
            }
            default:
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return r < 0.38f ? 1f : 0f;
            }
        }
    }

    private static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

    private static Texture2D _planetTex;

    public static Texture2D PlanetTexture()
    {
        if (_planetTex != null) return _planetTex;
        const int N = 256;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f;
                float v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float n1 = Mathf.Sin(u * 5.1f + v * 2.3f) * 0.5f + Mathf.Sin(u * 2.1f - v * 4.7f + 1.3f) * 0.5f;
                float n2 = Mathf.Sin(u * 9.7f + v * 7.3f + 0.7f) * 0.5f + Mathf.Sin(u * 13.1f - v * 11.9f) * 0.5f;
                float land = n1 * 0.7f + n2 * 0.3f;
                Color ocean = Color.Lerp(new Color(0.04f, 0.14f, 0.34f, 1f), new Color(0.12f, 0.35f, 0.62f, 1f), Mathf.Clamp01(1f - r * 0.8f));
                Color ground = Color.Lerp(new Color(0.18f, 0.36f, 0.16f, 1f), new Color(0.48f, 0.4f, 0.24f, 1f), Mathf.Clamp01(n2 * 0.5f + 0.5f));
                Color c = land > 0.28f ? Color.Lerp(ocean, ground, Mathf.Clamp01((land - 0.28f) * 4f)) : ocean;
                float cloud = Mathf.Sin(u * 7.3f + v * 5.9f + n1 * 2.2f) * 0.5f + Mathf.Sin(u * 15.7f - v * 9.3f) * 0.5f;
                if (cloud > 0.55f) c = Color.Lerp(c, new Color(0.95f, 0.97f, 1f, 1f), Mathf.Clamp01((cloud - 0.55f) * 2.2f) * 0.75f);
                float shade = Mathf.Clamp01(1.1f - r * 0.55f);
                c.r *= shade; c.g *= shade; c.b *= shade;
                c.a = 1f;
                px[y * N + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        try { tex.wrapMode = TextureWrapMode.Clamp; } catch { }
        _planetTex = tex;
        return tex;
    }

    public static Sprite ForExpand(bool magic)
    {
        return Cached(magic ? "expand_magic" : "expand_weapon", () =>
        {
            if (magic)
                return Make(C(0.72f, 0.5f, 1f), C(0.24f, 0.08f, 0.45f), C(1f, 0.95f, 0.8f), Glyph.Magic);
            return Make(C(0.45f, 0.72f, 1f), C(0.08f, 0.2f, 0.42f), C(0.95f, 0.98f, 1f), Glyph.Grid);
        });
    }

    private static Sprite _frameIdle;
    private static Sprite _frameSel;

    public static Sprite Frame(bool selected)
    {
        if (selected && _frameSel != null) return _frameSel;
        if (!selected && _frameIdle != null) return _frameIdle;
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var px = new Color[N * N];
        Color border = selected ? new Color(1f, 0.86f, 0.25f, 1f) : new Color(0.55f, 0.7f, 0.82f, 1f);
        Color fill = selected ? new Color(0.22f, 0.26f, 0.36f, 0.97f) : new Color(0.09f, 0.12f, 0.2f, 0.95f);
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f;
                float v = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                float alpha = Mathf.Clamp01((0.94f - d) / 0.04f);
                if (alpha <= 0.001f) { px[y * N + x] = new Color(0f, 0f, 0f, 0f); continue; }
                float b = Mathf.Clamp01((d - 0.78f) / 0.05f);
                Color c = Color.Lerp(fill, border, b);
                c.a *= alpha;
                px[y * N + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        try { tex.filterMode = FilterMode.Bilinear; } catch { }
        try { tex.wrapMode = TextureWrapMode.Clamp; } catch { }
        var sp = Sprite.Create(tex, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), 100f);
        if (selected) _frameSel = sp; else _frameIdle = sp;
        return sp;
    }

    public static Sprite ForWeapon(CustomWeapon w)
    {
        return Cached("w_" + (int)w, () => BuildWeapon(w));
    }

    private static Sprite BuildWeapon(CustomWeapon w)
    {
        switch (w)
        {
            case CustomWeapon.IceRay: return Make(C(0.35f, 0.75f, 1f), C(0.05f, 0.22f, 0.5f), C(0.85f, 0.97f, 1f), Glyph.Beam);
            case CustomWeapon.Whale: return Make(C(0.28f, 0.48f, 0.72f), C(0.06f, 0.15f, 0.32f), C(0.9f, 0.96f, 1f), Glyph.Whale);
            case CustomWeapon.Foil: return Make(C(1f, 0.82f, 0.32f), C(0.42f, 0.26f, 0.05f), C(1f, 0.98f, 0.85f), Glyph.Card);
            case CustomWeapon.Droplet: return Make(C(0.35f, 0.85f, 0.95f), C(0.05f, 0.25f, 0.42f), C(0.9f, 1f, 1f), Glyph.Drop);
            case CustomWeapon.DeathStar: return Make(C(0.35f, 0.42f, 0.35f), C(0.08f, 0.1f, 0.08f), C(1f, 0.3f, 0.25f), Glyph.Ring);
            case CustomWeapon.Spike: return Make(C(0.95f, 0.45f, 0.08f), C(0.12f, 0.08f, 0.06f), C(1f, 0.65f, 0.2f), Glyph.Spike);
            case CustomWeapon.Slice4D: return Make(C(0.72f, 0.38f, 1f), C(0.2f, 0.06f, 0.42f), C(0.95f, 0.88f, 1f), Glyph.Cube);
            default: return Make(C(0.5f, 0.5f, 0.5f), C(0.2f, 0.2f, 0.2f), C(0.9f, 0.9f, 0.9f), Glyph.Orb);
        }
    }

    public static Sprite ForSpell(MagicSpell s)
    {
        return Cached("s_" + (int)s, () => BuildSpell(s));
    }

    private static Sprite BuildSpell(MagicSpell s)
    {
        switch (s)
        {
            case MagicSpell.Fireball: return Make(C(1f, 0.55f, 0.18f), C(0.45f, 0.12f, 0.02f), C(1f, 0.92f, 0.6f), Glyph.Orb);
            case MagicSpell.Lightning: return Make(C(0.55f, 0.75f, 1f), C(0.1f, 0.15f, 0.42f), C(1f, 0.98f, 0.75f), Glyph.Beam);
            case MagicSpell.ChainLightning: return Make(C(0.45f, 0.7f, 1f), C(0.12f, 0.1f, 0.45f), C(0.85f, 0.95f, 1f), Glyph.Star);
            case MagicSpell.MeteorShower: return Make(C(0.95f, 0.4f, 0.15f), C(0.28f, 0.08f, 0.04f), C(1f, 0.8f, 0.45f), Glyph.Drop);
            case MagicSpell.Inferno: return Make(C(1f, 0.42f, 0.1f), C(0.42f, 0.05f, 0.02f), C(1f, 0.85f, 0.4f), Glyph.Flame);
            case MagicSpell.FrostRing: return Make(C(0.55f, 0.88f, 1f), C(0.08f, 0.28f, 0.45f), C(0.92f, 0.99f, 1f), Glyph.Snow);
            case MagicSpell.DeathRipple: return Make(C(0.6f, 0.25f, 0.85f), C(0.16f, 0.04f, 0.28f), C(0.9f, 0.7f, 1f), Glyph.Ring);
            case MagicSpell.Armageddon: return Make(C(1f, 0.35f, 0.2f), C(0.32f, 0.04f, 0.04f), C(1f, 0.9f, 0.55f), Glyph.Burst);
            case MagicSpell.Pyroblast: return Make(C(1f, 0.5f, 0.12f), C(0.5f, 0.12f, 0.02f), C(1f, 0.9f, 0.5f), Glyph.Flame);
            case MagicSpell.ChaosBolt: return Make(C(0.5f, 1f, 0.42f), C(0.12f, 0.35f, 0.08f), C(0.9f, 1f, 0.6f), Glyph.Beam);
            case MagicSpell.ShadowBolt: return Make(C(0.42f, 0.22f, 0.72f), C(0.1f, 0.04f, 0.22f), C(0.78f, 0.62f, 1f), Glyph.Orb);
            case MagicSpell.LavaBurst: return Make(C(1f, 0.45f, 0.1f), C(0.4f, 0.1f, 0.02f), C(1f, 0.75f, 0.25f), Glyph.Burst);
            case MagicSpell.Smite: return Make(C(1f, 0.9f, 0.5f), C(0.45f, 0.32f, 0.05f), C(1f, 1f, 0.88f), Glyph.Beam);
            case MagicSpell.FrostNova: return Make(C(0.62f, 0.92f, 1f), C(0.1f, 0.32f, 0.5f), C(0.95f, 1f, 1f), Glyph.Snow);
            case MagicSpell.Blizzard: return Make(C(0.72f, 0.9f, 1f), C(0.14f, 0.3f, 0.52f), C(0.98f, 1f, 1f), Glyph.Drop);
            case MagicSpell.ArcaneExplosion: return Make(C(0.85f, 0.45f, 1f), C(0.25f, 0.05f, 0.42f), C(1f, 0.82f, 1f), Glyph.Burst);
            case MagicSpell.Hellfire: return Make(C(0.4f, 1f, 0.32f), C(0.08f, 0.32f, 0.06f), C(0.82f, 1f, 0.6f), Glyph.Flame);
            case MagicSpell.HolyNova: return Make(C(1f, 0.95f, 0.62f), C(0.42f, 0.32f, 0.08f), C(1f, 1f, 0.92f), Glyph.Star);
            case MagicSpell.Consecration: return Make(C(1f, 0.85f, 0.42f), C(0.4f, 0.25f, 0.04f), C(1f, 0.97f, 0.75f), Glyph.Ring);
            case MagicSpell.Thunderstorm: return Make(C(0.65f, 0.8f, 1f), C(0.1f, 0.14f, 0.38f), C(0.95f, 0.98f, 1f), Glyph.Star);
            case MagicSpell.MagicArrow: return Make(C(1f, 0.75f, 0.95f), C(0.38f, 0.12f, 0.35f), C(1f, 0.95f, 1f), Glyph.Beam);
            case MagicSpell.IceBolt: return Make(C(0.55f, 0.85f, 1f), C(0.08f, 0.24f, 0.45f), C(0.9f, 0.98f, 1f), Glyph.Spike);
            case MagicSpell.Implosion: return Make(C(0.5f, 0.15f, 0.8f), C(0.1f, 0.02f, 0.22f), C(0.85f, 0.6f, 1f), Glyph.Ring);
            case MagicSpell.DarkFire: return Make(C(0.7f, 0.1f, 0.12f), C(0.15f, 0.01f, 0.02f), C(1f, 0.4f, 0.3f), Glyph.Flame);
            case MagicSpell.Starburst: return Make(C(0.85f, 0.92f, 1f), C(0.18f, 0.24f, 0.45f), C(1f, 1f, 1f), Glyph.Star);
            case MagicSpell.DragonBreath: return Make(C(1f, 0.42f, 0.12f), C(0.42f, 0.08f, 0.02f), C(1f, 0.85f, 0.35f), Glyph.Beam);
            case MagicSpell.RockBlast: return Make(C(0.62f, 0.5f, 0.38f), C(0.2f, 0.15f, 0.1f), C(0.88f, 0.78f, 0.62f), Glyph.Cube);
            case MagicSpell.AcidBurst: return Make(C(0.62f, 1f, 0.28f), C(0.14f, 0.32f, 0.04f), C(0.9f, 1f, 0.6f), Glyph.Drop);
            case MagicSpell.PoisonCloud: return Make(C(0.35f, 0.85f, 0.28f), C(0.06f, 0.25f, 0.08f), C(0.75f, 1f, 0.55f), Glyph.Orb);
            case MagicSpell.Sunray: return Make(C(1f, 0.92f, 0.55f), C(0.45f, 0.3f, 0.05f), C(1f, 1f, 0.9f), Glyph.Beam);
            case MagicSpell.DeathBlossom: return Make(C(0.85f, 0.12f, 0.18f), C(0.25f, 0.02f, 0.05f), C(1f, 0.5f, 0.45f), Glyph.Burst);
            case MagicSpell.MassDistortion: return Make(C(0.45f, 0.2f, 0.85f), C(0.05f, 0.01f, 0.14f), C(0.8f, 0.55f, 1f), Glyph.Ring);
            case MagicSpell.FrozenOrb: return Make(C(0.55f, 0.85f, 1f), C(0.06f, 0.2f, 0.42f), C(0.9f, 0.98f, 1f), Glyph.Snow);
            case MagicSpell.Nova: return Make(C(0.62f, 0.82f, 1f), C(0.08f, 0.12f, 0.4f), C(0.95f, 0.98f, 1f), Glyph.Burst);
            case MagicSpell.FireWall: return Make(C(1f, 0.48f, 0.12f), C(0.35f, 0.06f, 0.02f), C(1f, 0.82f, 0.4f), Glyph.Grid);
            case MagicSpell.ChargedBolt: return Make(C(0.75f, 0.88f, 1f), C(0.1f, 0.14f, 0.45f), C(1f, 0.98f, 0.8f), Glyph.Star);
            case MagicSpell.GlacialSpike: return Make(C(0.62f, 0.92f, 1f), C(0.06f, 0.24f, 0.45f), C(0.95f, 1f, 1f), Glyph.Spike);
            case MagicSpell.PoisonNova: return Make(C(0.45f, 0.95f, 0.35f), C(0.06f, 0.28f, 0.06f), C(0.82f, 1f, 0.6f), Glyph.Ring);
            case MagicSpell.BoneSpear: return Make(C(0.86f, 0.83f, 0.72f), C(0.24f, 0.22f, 0.18f), C(1f, 0.98f, 0.9f), Glyph.Spike);
            case MagicSpell.BlessedHammer: return Make(C(1f, 0.9f, 0.5f), C(0.42f, 0.3f, 0.06f), C(1f, 1f, 0.85f), Glyph.Orb);
            case MagicSpell.FistOfHeavens: return Make(C(1f, 0.95f, 0.62f), C(0.4f, 0.3f, 0.06f), C(1f, 1f, 0.9f), Glyph.Beam);
            case MagicSpell.Volcano: return Make(C(1f, 0.35f, 0.1f), C(0.22f, 0.06f, 0.03f), C(1f, 0.78f, 0.32f), Glyph.Flame);
            case MagicSpell.Tornado: return Make(C(0.82f, 0.9f, 1f), C(0.22f, 0.28f, 0.42f), C(0.96f, 0.98f, 1f), Glyph.Ring);
            case MagicSpell.ArcaneTorrent: return Make(C(0.78f, 0.45f, 1f), C(0.22f, 0.05f, 0.42f), C(1f, 0.86f, 1f), Glyph.Drop);
            case MagicSpell.BlackHole: return Make(C(0.35f, 0.12f, 0.6f), C(0.02f, 0f, 0.06f), C(0.85f, 0.6f, 1f), Glyph.Orb);
            case MagicSpell.HeavensFury: return Make(C(1f, 0.9f, 0.45f), C(0.42f, 0.28f, 0.04f), C(1f, 1f, 0.85f), Glyph.Star);
            case MagicSpell.BallLightning: return Make(C(0.65f, 0.88f, 1f), C(0.08f, 0.18f, 0.48f), C(1f, 1f, 0.9f), Glyph.Orb);
            case MagicSpell.BoneStorm: return Make(C(0.88f, 0.85f, 0.75f), C(0.22f, 0.2f, 0.16f), C(1f, 0.98f, 0.9f), Glyph.Cube);
            default: return Make(C(0.6f, 0.6f, 0.8f), C(0.2f, 0.2f, 0.35f), C(0.95f, 0.95f, 1f), Glyph.Orb);
        }
    }
}

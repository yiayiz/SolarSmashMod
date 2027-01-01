using UnityEngine;

namespace SolarSmashMod;

internal static class Ptn
{
    public const float MinBrush = 0.22f;

    public static void Basis(Vector3 normal, out Vector3 t1, out Vector3 t2)
    {
        var cam = Camera.main;
        Vector3 r = cam != null ? cam.transform.right : Vector3.right;
        r -= normal * Vector3.Dot(r, normal);
        if (r.sqrMagnitude < 1e-4f) r = Vector3.Cross(normal, Vector3.up);
        if (r.sqrMagnitude < 1e-4f) r = Vector3.Cross(normal, Vector3.right);
        t1 = r.normalized;
        t2 = Vector3.Cross(normal, t1).normalized;
    }

    public static Vector3 Pt(Vector3 c, float R, Vector3 n, Vector3 t1, Vector3 t2, float u, float v, float depth = 0.985f)
    {
        Vector3 d = n + t1 * u + t2 * v;
        if (d.sqrMagnitude < 1e-6f) d = n;
        return c + d.normalized * (R * depth);
    }

    private static float BoostBrush(float brushRel, ref float amp)
    {
        float b = brushRel;
        if (b < MinBrush)
        {
            b = MinBrush + (b - MinBrush) * 0.22f;
            amp *= 1.3f;
        }
        return b;
    }

    public static void Hit(Vector3 p, float R, float brushRel, float intensity, float amp, bool debris)
    {
        float a = amp;
        float b = BoostBrush(brushRel, ref a);
        PlanetApi.Damage(p, R * b, intensity, a, debris);
    }

    public static void IceHit(Vector3 p, float R, float brushRel, float intensity, float amp, bool debris)
    {
        float a = amp;
        float b = BoostBrush(brushRel, ref a);
        PlanetApi.IceDamage(p, R * b, intensity, a, debris);
    }

    private static void Do(bool ice, Vector3 p, float R, float brushRel, float intensity, float amp, bool debris)
    {
        if (ice) IceHit(p, R, brushRel, intensity, amp, debris);
        else Hit(p, R, brushRel, intensity, amp, debris);
    }

    public static void Crater(Vector3 c, float R, Vector3 n, float k = 1f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        Do(ice, Pt(c, R, n, t1, t2, 0f, 0f, 0.97f), R, 0.28f * k, 1f, 3.6f, debris);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
            float rr = 0.36f * k * UnityEngine.Random.Range(0.9f, 1.15f);
            Do(ice, Pt(c, R, n, t1, t2, Mathf.Cos(a) * rr, Mathf.Sin(a) * rr), R, 0.12f * k, 0.95f, 2.2f, debris);
        }
    }

    public static void Zigzag(Vector3 c, float R, Vector3 n, float len = 0.9f, float brush = 0.075f, float width = 0.14f, int branches = 0, bool debris = true, float amp = 3.0f, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        int steps = 9;
        float dirA = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float ax = Mathf.Cos(dirA), ay = Mathf.Sin(dirA);
        float px = -ay, py = ax;
        for (int i = 0; i < steps; i++)
        {
            float f = i / (float)(steps - 1);
            float s = (f - 0.5f) * len;
            float taper = 1f - Mathf.Abs(f - 0.5f) * 1.4f;
            float z = ((i % 2 == 0) ? 1f : -1f) * width * UnityEngine.Random.Range(0.55f, 1.1f) * taper;
            float b = brush * (0.75f + 0.45f * (1f - f));
            Do(ice, Pt(c, R, n, t1, t2, ax * s + px * z, ay * s + py * z), R, b, 1f, amp, debris);
        }
        for (int k = 0; k < branches; k++)
        {
            float ba = dirA + UnityEngine.Random.Range(0.5f, 1.15f) * (UnityEngine.Random.value > 0.5f ? 1f : -1f);
            float bx = Mathf.Cos(ba), by = Mathf.Sin(ba);
            int bs = 4;
            for (int i = 1; i <= bs; i++)
            {
                float s = (i / (float)bs) * len * 0.42f;
                float zz = ((i % 2 == 0) ? 1f : -1f) * width * 0.5f;
                Do(ice, Pt(c, R, n, t1, t2, bx * s - by * zz, by * s + bx * zz), R, brush * 0.72f, 0.95f, amp * 0.8f, debris);
            }
        }
    }

    public static void Ring(Vector3 c, float R, Vector3 n, float radius, int count, float brush, float amp = 2.4f, bool debris = true, float phase = -1f, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = phase >= 0f ? phase : UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            float a = off + i / (float)count * Mathf.PI * 2f;
            Do(ice, Pt(c, R, n, t1, t2, Mathf.Cos(a) * radius, Mathf.Sin(a) * radius), R, brush, 0.95f, amp, debris);
        }
    }

    public static void DoubleRing(Vector3 c, float R, Vector3 n, float r1, float r2, int count, float brush, float amp = 2.4f, bool debris = true, bool ice = false)
    {
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Ring(c, R, n, r1, count, brush, amp, debris, off, ice);
        Ring(c, R, n, r2, count, brush * 0.85f, amp, debris, off + Mathf.PI / count, ice);
    }

    public static void Scatter(Vector3 c, float R, Vector3 n, float spread, int count, float brush, float amp = 2.2f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        for (int i = 0; i < count; i++)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float rr = Mathf.Sqrt(UnityEngine.Random.value) * spread;
            float b = brush * UnityEngine.Random.Range(0.8f, 1.25f);
            Do(ice, Pt(c, R, n, t1, t2, Mathf.Cos(a) * rr, Mathf.Sin(a) * rr), R, b, 0.95f, amp, debris);
        }
    }

    public static void Global(Vector3 c, float R, int count, float brush, float amp = 2.2f, bool debris = true, bool ice = false)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 d = UnityEngine.Random.onUnitSphere;
            float b = brush * UnityEngine.Random.Range(0.8f, 1.2f);
            Do(ice, c + d * (R * 0.985f), R, b, 0.95f, amp, debris);
        }
    }

    public static void Star(Vector3 c, float R, Vector3 n, int arms, float len, float brush, float amp = 3.0f, bool withCenter = true, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        if (withCenter) Do(ice, Pt(c, R, n, t1, t2, 0f, 0f, 0.97f), R, brush * 1.5f, 1f, amp + 0.6f, debris);
        int per = 4;
        for (int a = 0; a < arms; a++)
        {
            float ang = off + a / (float)arms * Mathf.PI * 2f;
            float ax = Mathf.Cos(ang), ay = Mathf.Sin(ang);
            for (int i = 1; i <= per; i++)
            {
                float f = i / (float)per;
                float s = f * len;
                float b = brush * (1f - 0.5f * f);
                Do(ice, Pt(c, R, n, t1, t2, ax * s, ay * s), R, b, 0.95f, amp, debris);
            }
        }
    }

    public static void Spiral(Vector3 c, float R, Vector3 n, float turns, float maxR, int count, float brush, float amp = 2.6f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            float f = count <= 1 ? 0f : i / (float)(count - 1);
            float ang = off + f * turns * Mathf.PI * 2f;
            float rr = maxR * (0.08f + 0.92f * f);
            float b = brush * (1.15f - 0.45f * f);
            Do(ice, Pt(c, R, n, t1, t2, Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr), R, b, 0.95f, amp, debris);
        }
    }

    public static void Grid(Vector3 c, float R, Vector3 n, int nx, int ny, float spacing, float brush, float amp = 2.4f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float ax = Mathf.Cos(off), ay = Mathf.Sin(off);
        float px = -ay, py = ax;
        for (int x = 0; x < nx; x++)
        {
            for (int y = 0; y < ny; y++)
            {
                float u = (x - (nx - 1) * 0.5f) * spacing;
                float v = (y - (ny - 1) * 0.5f) * spacing;
                Do(ice, Pt(c, R, n, t1, t2, ax * u + px * v, ay * u + py * v), R, brush, 0.95f, amp, debris);
            }
        }
    }

    public static void Band(Vector3 c, float R, Vector3 n, float len, int count, float brush, float amp = 2.6f, float jitter = 0.035f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float ax = Mathf.Cos(off), ay = Mathf.Sin(off);
        for (int i = 0; i < count; i++)
        {
            float f = count <= 1 ? 0.5f : i / (float)(count - 1);
            float s = (f - 0.5f) * len;
            float j = UnityEngine.Random.Range(-jitter, jitter);
            float b = brush * (0.8f + 0.4f * Mathf.Sin(f * Mathf.PI));
            Do(ice, Pt(c, R, n, t1, t2, ax * s - ay * j, ay * s + ax * j), R, b, 0.95f, amp, debris);
        }
    }

    public static void Cross(Vector3 c, float R, Vector3 n, float len, float brush, float amp = 3.0f, bool withCenter = true, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        for (int k = 0; k < 2; k++)
        {
            float ang = off + k * Mathf.PI * 0.5f;
            float ax = Mathf.Cos(ang), ay = Mathf.Sin(ang);
            for (int i = -4; i <= 4; i++)
            {
                if (i == 0) continue;
                float s = (i / 4f) * len;
                float b = brush * (1f - 0.45f * Mathf.Abs(i) / 4f);
                Do(ice, Pt(c, R, n, t1, t2, ax * s, ay * s), R, b, 0.95f, amp, debris);
            }
        }
        if (withCenter) Do(ice, Pt(c, R, n, t1, t2, 0f, 0f, 0.97f), R, brush * 1.7f, 1f, amp + 0.6f, debris);
    }

    public static void Web(Vector3 c, float R, Vector3 n, float len, float brush, float amp = 2.6f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        for (int k = 0; k < 4; k++)
        {
            float ang = off + k * Mathf.PI * 0.25f;
            float ax = Mathf.Cos(ang), ay = Mathf.Sin(ang);
            for (int i = -3; i <= 3; i++)
            {
                if (i == 0) continue;
                float s = (i / 3f) * len;
                Do(ice, Pt(c, R, n, t1, t2, ax * s, ay * s), R, brush * (1f - 0.4f * Mathf.Abs(i) / 3f), 0.95f, amp, debris);
            }
        }
        Do(ice, Pt(c, R, n, t1, t2, 0f, 0f, 0.97f), R, brush * 1.5f, 1f, amp + 0.4f, debris);
    }

    public static void BiteArc(Vector3 c, float R, Vector3 n, int teeth, float span, float brush, float amp = 2.8f, bool debris = true, bool ice = false)
    {
        Basis(n, out var t1, out var t2);
        float off = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float ax = Mathf.Cos(off), ay = Mathf.Sin(off);
        for (int i = 0; i < teeth; i++)
        {
            float f = teeth <= 1 ? 0.5f : i / (float)(teeth - 1);
            float s = (f - 0.5f) * span;
            float arc = 0.06f * Mathf.Sin(f * Mathf.PI);
            Do(ice, Pt(c, R, n, t1, t2, ax * s + (-ay) * arc, ay * s + ax * arc), R, brush, 0.95f, amp, debris);
        }
    }
}

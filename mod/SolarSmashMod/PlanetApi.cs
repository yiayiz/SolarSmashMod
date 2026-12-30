using System;
using System.Collections.Generic;
using UnityEngine;
using Il2CppParadyme.PlanetSmash;
using Il2CppParadyme.PlanetSmash.Controllers;

namespace SolarSmashMod;

internal static class PlanetApi
{
    private static VoxelBase _cachedVoxel;

    public static void ClearCache()
    {
        _cachedVoxel = null;
    }

    public static VoxelBase FindVoxel()
    {
        try { if (_cachedVoxel != null) return _cachedVoxel; } catch { _cachedVoxel = null; }
        VoxelBase found = null;
        try
        {
            var vp = PlanetController.voxelParent;
            if (vp != null)
            {
                var v = vp.GetComponentInChildren<Voxel>();
                if (v != null) found = v;
                else
                {
                    var g = vp.GetComponentInChildren<VoxelGasGiant>();
                    if (g != null) found = g;
                }
            }
        }
        catch { }
        if (found == null) { try { var v = UnityEngine.Object.FindObjectOfType<Voxel>(); if (v != null) found = v; } catch { } }
        if (found == null) { try { var g = UnityEngine.Object.FindObjectOfType<VoxelGasGiant>(); if (g != null) found = g; } catch { } }
        _cachedVoxel = found;
        return found;
    }

    public static bool GetPlanetSphere(out Vector3 center, out float radius)
    {
        center = Vector3.zero;
        radius = 5f;
        bool found = false;
        try
        {
            var vox = FindVoxel();
            if (vox != null)
            {
                Collider col = null;
                try { col = vox.GetComponent<Collider>(); } catch { }
                if (col == null) { try { col = vox.GetComponentInChildren<Collider>(); } catch { } }
                if (col != null)
                {
                    var b = col.bounds;
                    center = b.center;
                    float r = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z));
                    if (r > 0.05f) { radius = r; found = true; }
                }
                if (!found) { center = vox.transform.position; found = true; }
            }
        }
        catch { }
        if (!found)
        {
            try
            {
                var gen = Il2CppParadyme.PlanetSmash.WorldGenerator.generator;
                if (gen != null && gen._gridBox != null)
                {
                    var d = gen.voxelGridDimensions;
                    var s = gen._gridBox.lossyScale;
                    float cell = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
                    float r = Mathf.Max(d.x, Mathf.Max(d.y, d.z)) * cell * 0.5f;
                    if (r > 0.05f) { radius = r; center = gen._gridBox.position; found = true; }
                }
            }
            catch { }
        }
        if (!found)
        {
            try
            {
                center = PlanetController.planetCentre;
                var po = PlanetController.currentPlanetStatic;
                if (po != null && po.scale > 0.1f) radius = po.scale;
                found = true;
            }
            catch { }
        }
        return found;
    }

    public static bool Damage(Vector3 pos, float range, float intensity, float amplitude, bool debris = true)
    {
        try
        {
            var vox = FindVoxel();
            if (vox == null) return false;
            return vox.RemoveTerrain(pos, range, intensity, amplitude, debris, true);
        }
        catch { return false; }
    }

    public static float GetMass()
    {
        try { return PlanetController.GetPlanetMass(); } catch { return -1f; }
    }

    public static bool PlanetAlive()
    {
        try
        {
            var vox = FindVoxel();
            if (vox == null) return false;
            float m = GetMass();
            if (m >= 0f)
            {
                float full = -1f;
                try { full = PlanetController.fullMass; } catch { }
                if (full > 0f)
                {
                    if (m <= 0.25f * full) return false;
                }
                else if (m <= 0.05f) return false;
            }
            return true;
        }
        catch { return false; }
    }

    public static bool IsPlanetDestroyed()
    {
        try
        {
            float m = GetMass();
            if (m >= 0f)
            {
                float full = -1f;
                try { full = PlanetController.fullMass; } catch { }
                if (full > 0f)
                {
                    if (m <= 0.25f * full) return true;
                }
                else if (m <= 0.05f) return true;
            }
            if (FindVoxel() == null) return true;
        }
        catch { }
        return false;
    }

    public static Transform GetPlanetRoot(VoxelBase vox)
    {
        try
        {
            var vp = PlanetController.voxelParent;
            if (vp != null) return vp.transform;
        }
        catch { }
        if (vox != null) return vox.transform;
        return null;
    }

    private static bool IsDescendantOf(Transform t, Transform ancestor)
    {
        try
        {
            var p = t;
            for (int i = 0; i < 64 && p != null; i++)
            {
                if (p == ancestor) return true;
                p = p.parent;
            }
        }
        catch { }
        return false;
    }

    public static List<Transform> GetPlanetVisualTargets(VoxelBase vox)
    {
        var list = new List<Transform>();
        try
        {
            var vp = PlanetController.voxelParent;
            if (vp != null) list.Add(vp.transform);
            if (vox != null) list.Add(vox.transform);
            var earth = PlanetController.planetShell;
            if (earth != null)
            {
                list.Add(earth.transform);
                try { if (earth.rend != null) list.Add(earth.rend.transform); } catch { }
                try { if (earth.clouds != null) list.Add(earth.clouds.transform); } catch { }
                try { if (earth.atmosphere != null) list.Add(earth.atmosphere.transform); } catch { }
            }
        }
        catch { }
        var roots = new List<Transform>();
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[i];
            if (t == null) continue;
            bool dup = false;
            for (int j = 0; j < list.Count; j++)
            {
                if (i == j) continue;
                var o = list[j];
                if (o == null) continue;
                if (o == t) { if (j < i) { dup = true; break; } continue; }
                if (IsDescendantOf(t, o)) { dup = true; break; }
            }
            if (!dup && !roots.Contains(t)) roots.Add(t);
        }
        return roots;
    }

    public static List<Renderer> GetPlanetRenderers(List<Transform> targets)
    {
        var res = new List<Renderer>();
        try
        {
            if (targets != null)
            {
                foreach (var t in targets)
                {
                    if (t == null) continue;
                    try
                    {
                        var rs = t.GetComponentsInChildren<Renderer>(true);
                        if (rs != null)
                        {
                            foreach (var r in rs)
                            {
                                if (r != null && !res.Contains(r)) res.Add(r);
                            }
                        }
                    }
                    catch { }
                }
            }
            var earth = PlanetController.planetShell;
            if (earth != null)
            {
                try { if (earth.rend != null && !res.Contains(earth.rend)) res.Add(earth.rend); } catch { }
                try { if (earth.clouds != null) AddRenderers(earth.clouds.transform, res); } catch { }
                try { if (earth.atmosphere != null) AddRenderers(earth.atmosphere.transform, res); } catch { }
            }
        }
        catch { }
        return res;
    }

    private static void AddRenderers(Transform t, List<Renderer> res)
    {
        try
        {
            if (t == null) return;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs == null) return;
            foreach (var r in rs) if (r != null && !res.Contains(r)) res.Add(r);
        }
        catch { }
    }

    public static int GetPlanetLayerMask()
    {
        int mask = 0;
        try
        {
            var vox = FindVoxel();
            if (vox != null)
            {
                mask |= 1 << vox.gameObject.layer;
                try
                {
                    var rends = vox.GetComponentsInChildren<Renderer>(true);
                    if (rends != null)
                    {
                        for (int i = 0; i < rends.Length && i < 4096; i++)
                        {
                            var r = rends[i];
                            if (r != null) mask |= 1 << r.gameObject.layer;
                        }
                    }
                }
                catch { }
            }
            try
            {
                var vp = PlanetController.voxelParent;
                if (vp != null)
                {
                    mask |= 1 << vp.layer;
                    var rends = vp.GetComponentsInChildren<Renderer>(true);
                    if (rends != null)
                    {
                        for (int i = 0; i < rends.Length && i < 4096; i++)
                        {
                            var r = rends[i];
                            if (r != null) mask |= 1 << r.gameObject.layer;
                        }
                    }
                }
            }
            catch { }
        }
        catch { }
        if (mask == 0) mask = ~0;
        return mask;
    }

    public static Shader FindShader(params string[] names)
    {
        foreach (var n in names)
        {
            try
            {
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            catch { }
        }
        return null;
    }

    public static Material MakeMat(Color c, bool additive = false)
    {
        try
        {
            Shader sh = null;
            if (additive)
                sh = FindShader("Legacy Shaders/Particles/Additive", "Mobile/Particles/Additive", "Sprites/Default", "UI/Default");
            if (sh == null)
                sh = FindShader("Sprites/Default", "UI/Default", "Unlit/Color", "Universal Render Pipeline/Lit", "Standard", "Legacy Shaders/Diffuse", "Mobile/Diffuse");
            if (sh == null) return null;
            var m = new Material(sh);
            try { m.color = c; } catch { }
            try { m.SetColor("_TintColor", c); } catch { }
            try { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); } catch { }
            return m;
        }
        catch { return null; }
    }

    public static Material MakeLitMat(Color c, Texture tex = null, float smoothness = 0.35f, float metallic = 0.2f)
    {
        try
        {
            Shader sh = FindShader("Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Standard", "Legacy Shaders/Diffuse", "Mobile/Diffuse", "Sprites/Default");
            if (sh == null) return MakeMat(c);
            var m = new Material(sh);
            try { m.color = c; } catch { }
            try { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); } catch { }
            try { if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness); } catch { }
            try { if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic); } catch { }
            if (tex != null)
            {
                try { m.mainTexture = tex; } catch { }
                try { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); } catch { }
                try { if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex); } catch { }
                try { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white); } catch { }
                try { m.color = Color.white; } catch { }
            }
            return m;
        }
        catch { return MakeMat(c); }
    }

    public static Material MakeTexturedMat(Color tint, Texture tex)
    {
        try
        {
            Shader sh = FindShader("Unlit/Transparent", "Sprites/Default", "UI/Default", "Universal Render Pipeline/Unlit", "Unlit/Texture", "Universal Render Pipeline/Lit", "Standard");
            if (sh == null) return MakeMat(tint);
            var m = new Material(sh);
            if (tex != null)
            {
                try { m.mainTexture = tex; } catch { }
                try { if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); } catch { }
                try { if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex); } catch { }
            }
            try { m.color = tint; } catch { }
            try { if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint); } catch { }
            try { if (m.HasProperty("_RendererColor")) m.SetColor("_RendererColor", Color.white); } catch { }
            try { if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint); } catch { }
            return m;
        }
        catch { return MakeMat(tint); }
    }

    public static GameObject CreatePrimitive(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
    {
        GameObject go = null;
        try
        {
            go = GameObject.CreatePrimitive(type);
            if (go == null) return null;
            try
            {
                var col = go.GetComponent<Collider>();
                if (col != null) { col.enabled = false; UnityEngine.Object.Destroy(col); }
            }
            catch { }
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var m = MakeMat(color);
                if (m != null) r.material = m;
            }
        }
        catch { }
        return go;
    }

    public static LineRenderer CreateBeam(Transform parent, string name, Color color, float width)
    {
        try
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = color;
            lr.endColor = color;
            try { lr.alignment = LineAlignment.View; } catch { }
            try { lr.textureMode = LineTextureMode.Stretch; } catch { }
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            try { lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
            lr.receiveShadows = false;
            var m = MakeMat(color, true);
            if (m != null) lr.material = m;
            return lr;
        }
        catch { return null; }
    }

    public static LineRenderer CreateRing(Transform parent, string name, Color color, float width, int segments = 48)
    {
        try
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = segments;
            lr.loop = true;
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = color;
            lr.endColor = color;
            try { lr.alignment = LineAlignment.View; } catch { }
            lr.numCornerVertices = 2;
            try { lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
            lr.receiveShadows = false;
            var m = MakeMat(color, true);
            if (m != null) lr.material = m;
            return lr;
        }
        catch { return null; }
    }

    public static void SetRingPositions(LineRenderer lr, Vector3 center, Vector3 axis, Vector3 refDir, float radius, int segments)
    {
        if (lr == null) return;
        try
        {
            axis = axis.sqrMagnitude < 1e-6f ? Vector3.forward : axis.normalized;
            refDir = refDir - axis * Vector3.Dot(refDir, axis);
            if (refDir.sqrMagnitude < 1e-6f) refDir = Vector3.Cross(axis, Vector3.up);
            if (refDir.sqrMagnitude < 1e-6f) refDir = Vector3.Cross(axis, Vector3.right);
            refDir = refDir.normalized;
            Vector3 side = Vector3.Cross(axis, refDir).normalized;
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 p = center + (refDir * Mathf.Cos(a) + side * Mathf.Sin(a)) * radius;
                lr.SetPosition(i, p);
            }
        }
        catch { }
    }

    public static Mesh BuildDiscMesh(int segments = 48)
    {
        try
        {
            var verts = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(a);
                float y = Mathf.Sin(a);
                verts[i + 1] = new Vector3(x, y, 0f);
                uvs[i + 1] = new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f);
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = ((i + 1) % segments) + 1;
            }
            var cols = new Color[segments + 1];
            for (int i = 0; i <= segments; i++) cols[i] = Color.white;
            var mesh = new Mesh();
            mesh.name = "SolarSmashMod_Disc";
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        catch { return null; }
    }

    public static Mesh BuildQuadMesh()
    {
        try
        {
            var verts = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
            };
            var uvs = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            var cols = new[] { Color.white, Color.white, Color.white, Color.white };
            var tris = new[] { 0, 2, 1, 2, 3, 1 };
            var mesh = new Mesh();
            mesh.name = "SolarSmashMod_Quad";
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        catch { return null; }
    }

    public static Quaternion LookRot(Vector3 forward, Vector3 up)
    {
        try
        {
            if (forward.sqrMagnitude < 1e-6f) return Quaternion.identity;
            forward = forward.normalized;
            if (up.sqrMagnitude < 1e-6f) up = Vector3.up;
            up = up.normalized;
            if (Mathf.Abs(Vector3.Dot(forward, up)) > 0.95f)
                up = Mathf.Abs(forward.y) > 0.9f ? Vector3.right : Vector3.up;
            return Quaternion.LookRotation(forward, up);
        }
        catch { return Quaternion.identity; }
    }

    public static void Destroy(UnityEngine.Object o)
    {
        if (o == null) return;
        try { UnityEngine.Object.Destroy(o); } catch { }
    }
}

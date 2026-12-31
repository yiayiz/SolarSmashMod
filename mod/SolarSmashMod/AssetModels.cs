using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SolarSmashMod;

internal static class AssetModels
{
    private sealed class MeshData
    {
        public int VertexCount;
        public int IndexCount;
        public int SubmeshCount;
        public int[] IndexStart;
        public int[] IndexLength;
        public Color[] Colors;
        public Vector3[] Positions;
        public Vector3[] Normals;
        public Vector2[] Uvs;
        public int[] Indices;
    }

    private static MeshData _whaleMesh;
    private static MeshData _deathStarMesh;
    private static Texture2D _whaleTex;
    private static bool _whaleTexTried;

    private static byte[] ReadResource(string name)
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (var gz = new GZipStream(s, CompressionMode.Decompress))
                using (var ms = new MemoryStream())
                {
                    gz.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
        catch { return null; }
    }

    private static byte[] ReadResourceRaw(string name)
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
        catch { return null; }
    }

    private static MeshData LoadMesh(string resourceName)
    {
        try
        {
            var data = ReadResource(resourceName);
            if (data == null || data.Length < 24) return null;
            int p = 0;
            if (data[0] != 'S' || data[1] != 'M' || data[2] != 'O' || data[3] != 'D') return null;
            p = 4;
            int version = BitConverter.ToInt32(data, p); p += 4;
            int vc = BitConverter.ToInt32(data, p); p += 4;
            int ic = BitConverter.ToInt32(data, p); p += 4;
            int sc = BitConverter.ToInt32(data, p); p += 4;
            if (version != 1 || vc <= 0 || ic <= 0 || sc <= 0 || sc > 64) return null;
            var md = new MeshData { VertexCount = vc, IndexCount = ic, SubmeshCount = sc };
            md.IndexStart = new int[sc];
            md.IndexLength = new int[sc];
            md.Colors = new Color[sc];
            for (int i = 0; i < sc; i++)
            {
                md.IndexStart[i] = BitConverter.ToInt32(data, p); p += 4;
                md.IndexLength[i] = BitConverter.ToInt32(data, p); p += 4;
                float r = BitConverter.ToSingle(data, p); p += 4;
                float g = BitConverter.ToSingle(data, p); p += 4;
                float b = BitConverter.ToSingle(data, p); p += 4;
                float a = BitConverter.ToSingle(data, p); p += 4;
                md.Colors[i] = new Color(r, g, b, a);
            }
            md.Positions = new Vector3[vc];
            for (int i = 0; i < vc; i++)
            {
                float x = BitConverter.ToSingle(data, p); p += 4;
                float y = BitConverter.ToSingle(data, p); p += 4;
                float z = BitConverter.ToSingle(data, p); p += 4;
                md.Positions[i] = new Vector3(x, y, z);
            }
            md.Normals = new Vector3[vc];
            for (int i = 0; i < vc; i++)
            {
                float x = BitConverter.ToSingle(data, p); p += 4;
                float y = BitConverter.ToSingle(data, p); p += 4;
                float z = BitConverter.ToSingle(data, p); p += 4;
                md.Normals[i] = new Vector3(x, y, z);
            }
            md.Uvs = new Vector2[vc];
            for (int i = 0; i < vc; i++)
            {
                float x = BitConverter.ToSingle(data, p); p += 4;
                float y = BitConverter.ToSingle(data, p); p += 4;
                md.Uvs[i] = new Vector2(x, y);
            }
            md.Indices = new int[ic];
            for (int i = 0; i < ic; i++)
            {
                md.Indices[i] = BitConverter.ToInt32(data, p); p += 4;
            }
            return md;
        }
        catch { return null; }
    }

    private static Texture2D LoadWhaleTexture()
    {
        if (_whaleTexTried) return _whaleTex;
        _whaleTexTried = true;
        try
        {
            var bytes = ReadResourceRaw("SolarSmashMod.Assets.whale_tex.jpg");
            if (bytes == null || bytes.Length == 0) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var ok = UnityEngine.ImageConversion.LoadImage(tex, new Il2CppStructArray<byte>(bytes));
            if (!ok) return null;
            try { tex.wrapMode = TextureWrapMode.Clamp; } catch { }
            try { tex.filterMode = FilterMode.Bilinear; } catch { }
            _whaleTex = tex;
        }
        catch { _whaleTex = null; }
        return _whaleTex;
    }

    private static GameObject BuildFromMesh(string name, MeshData md, Transform parent, float scale, Material[] mats)
    {
        try
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(scale, scale, scale);

            var mesh = new Mesh();
            mesh.name = name + "_Mesh";
            try { if (md.VertexCount > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; } catch { }
            mesh.vertices = md.Positions;
            mesh.normals = md.Normals;
            mesh.uv = md.Uvs;
            mesh.subMeshCount = md.SubmeshCount;
            for (int i = 0; i < md.SubmeshCount; i++)
            {
                int len = md.IndexLength[i];
                if (len <= 0) continue;
                var tri = new int[len];
                Array.Copy(md.Indices, md.IndexStart[i], tri, 0, len);
                mesh.SetTriangles(new Il2CppStructArray<int>(tri), i, false);
            }
            try { mesh.RecalculateBounds(); } catch { }

            var mf = go.AddComponent<MeshFilter>();
            mf.mesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mats != null && mats.Length > 0)
            {
                try { mr.materials = mats; } catch { }
                try { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
                try { mr.receiveShadows = false; } catch { }
            }
            return go;
        }
        catch { return null; }
    }

    private const float WhaleJawSplitZ = 0.42f;
    private const float WhaleJawThick = 0.085f;

    private static float WhaleBottomY(float z)
    {
        return Mathf.Lerp(-0.17f, 0.067f, Mathf.InverseLerp(WhaleJawSplitZ, 1.0f, z));
    }

    private static Mesh BuildWhaleSplitMesh(MeshData md, bool wantJaw, Vector3 offset)
    {
        try
        {
            var mesh = new Mesh();
            mesh.name = wantJaw ? "Mod_WhaleJawMesh" : "Mod_WhaleBodyMesh";
            try { if (md.VertexCount > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; } catch { }
            var verts = new Vector3[md.VertexCount];
            for (int i = 0; i < md.VertexCount; i++) verts[i] = md.Positions[i] - offset;
            mesh.vertices = verts;
            mesh.normals = md.Normals;
            mesh.uv = md.Uvs;
            mesh.subMeshCount = 1;
            var tris = new List<int>(md.IndexCount);
            for (int i = 0; i < md.IndexCount; i += 3)
            {
                int ia = md.Indices[i], ib = md.Indices[i + 1], ic = md.Indices[i + 2];
                var a = md.Positions[ia];
                var b = md.Positions[ib];
                var c = md.Positions[ic];
                float cz = (a.z + b.z + c.z) / 3f;
                float cy = (a.y + b.y + c.y) / 3f;
                bool isJaw = cz > WhaleJawSplitZ && cy < WhaleBottomY(cz) + WhaleJawThick;
                if (isJaw != wantJaw) continue;
                tris.Add(ia); tris.Add(ib); tris.Add(ic);
            }
            mesh.SetTriangles(new Il2CppStructArray<int>(tris.ToArray()), 0, false);
            try { mesh.RecalculateBounds(); } catch { }
            return mesh;
        }
        catch { return null; }
    }

    private static GameObject AttachMeshObject(string name, Mesh mesh, Transform parent, float scale, Material[] mats)
    {
        try
        {
            if (mesh == null) return null;
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(scale, scale, scale);
            var mf = go.AddComponent<MeshFilter>();
            mf.mesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mats != null && mats.Length > 0)
            {
                try { mr.materials = mats; } catch { }
                try { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } catch { }
                try { mr.receiveShadows = false; } catch { }
            }
            return go;
        }
        catch { return null; }
    }

    public static GameObject BuildWhale(Transform parent, float scale, out Transform jawPivot)
    {
        jawPivot = null;
        try
        {
            if (_whaleMesh == null) _whaleMesh = LoadMesh("SolarSmashMod.Assets.whale.mesh.gz");
            if (_whaleMesh == null) return null;
            var tex = LoadWhaleTexture();
            var mat = PlanetApi.MakeLitMat(Color.white, tex, 0.25f, 0.0f);
            if (mat == null) mat = PlanetApi.MakeTexturedMat(Color.white, tex);
            var mats = new[] { mat };

            var rootGo = new GameObject("Mod_WhaleModel");
            if (parent != null) rootGo.transform.SetParent(parent, false);
            rootGo.transform.localPosition = Vector3.zero;
            rootGo.transform.localRotation = Quaternion.identity;
            rootGo.transform.localScale = Vector3.one;

            var hinge = new Vector3(0f, WhaleBottomY(WhaleJawSplitZ) + 0.045f, WhaleJawSplitZ);
            var bodyMesh = BuildWhaleSplitMesh(_whaleMesh, false, Vector3.zero);
            var jawMesh = BuildWhaleSplitMesh(_whaleMesh, true, hinge);
            var bodyGo = AttachMeshObject("Mod_WhaleBody", bodyMesh, rootGo.transform, scale, mats);
            if (bodyGo == null) return null;

            var pivotGo = new GameObject("Mod_WhaleJawPivot");
            pivotGo.transform.SetParent(rootGo.transform, false);
            pivotGo.transform.localPosition = hinge * scale;
            pivotGo.transform.localRotation = Quaternion.identity;
            pivotGo.transform.localScale = Vector3.one;
            jawPivot = pivotGo.transform;
            AttachMeshObject("Mod_WhaleJaw", jawMesh, pivotGo.transform, scale, mats);

            var mouthColor = new Color(0.16f, 0.03f, 0.05f, 1f);
            PlanetApi.CreatePrimitive(PrimitiveType.Sphere, rootGo.transform, new Vector3(0f, -0.01f, 0.62f) * scale, new Vector3(0.30f, 0.15f, 0.44f) * scale, mouthColor);
            PlanetApi.CreatePrimitive(PrimitiveType.Sphere, rootGo.transform, new Vector3(0f, 0.045f, 0.88f) * scale, new Vector3(0.16f, 0.085f, 0.24f) * scale, mouthColor);
            return bodyGo;
        }
        catch { return null; }
    }

    public static GameObject BuildDeathStar(Transform parent, float scale)
    {
        try
        {
            if (_deathStarMesh == null) _deathStarMesh = LoadMesh("SolarSmashMod.Assets.deathstar.mesh.gz");
            if (_deathStarMesh == null) return null;
            var mats = new Material[_deathStarMesh.SubmeshCount];
            for (int i = 0; i < mats.Length; i++)
            {
                var c = _deathStarMesh.Colors[i];
                bool lightBlue = c.b > 0.8f && c.r < 0.7f;
                if (!lightBlue)
                {
                    c = new Color(Mathf.Clamp01(c.r * 1.35f + 0.14f), Mathf.Clamp01(c.g * 1.35f + 0.15f), Mathf.Clamp01(c.b * 1.35f + 0.17f), 1f);
                }
                mats[i] = PlanetApi.MakeLitMat(c, null, 0.3f, 0.35f);
            }
            return BuildFromMesh("Mod_DeathStarMesh", _deathStarMesh, parent, scale, mats);
        }
        catch { return null; }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>Small meshes shared by effects.</summary>
    static class Shapes
    {
        static Mesh quad, cone;
        /// <summary>Unit quad in XZ facing up, +Z is the top of the texture.</summary>
        public static Mesh Ground { get { if (quad) return quad; quad = new Mesh { name = "FxQuad" }; quad.vertices = new Vector3[] { new(-.5f, 0, -.5f), new(-.5f, 0, .5f), new(.5f, 0, .5f), new(.5f, 0, -.5f) }; quad.uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) }; quad.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; quad.colors = new[] { Color.white, Color.white, Color.white, Color.white }; quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; return quad; } }
        /// <summary>Light cone along +Z, unit length, end radius .5; uv.y runs along it.</summary>
        public static Mesh Cone
        {
            get
            {
                if (cone) return cone; const int n = 28, r = 8; var v = new List<Vector3>(); var nn = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
                for (int j = 0; j <= r; j++) for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n, z = j / (float)r; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); v.Add(d * (.012f + .488f * z) + Vector3.forward * z); nn.Add((d - Vector3.forward * .45f).normalized); u.Add(new Vector2(i / (float)n, z)); c.Add(Color.white); }
                for (int j = 0; j < r; j++) for (int i = 0; i < n; i++) { int a = j * (n + 1) + i; t.AddRange(new[] { a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2 }); }
                cone = new Mesh { name = "FxCone" }; cone.SetVertices(v); cone.SetNormals(nn); cone.SetUVs(0, u); cone.SetColors(c); cone.SetTriangles(t, 0); return cone;
            }
        }
        static Mesh blob;
        /// <summary>Soft round shadow of unit diameter: the falloff is in the vertex colours.</summary>
        public static Mesh Blob
        {
            get
            {
                if (blob) return blob; const int n = 32, r = 8; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                for (int j = 0; j <= r; j++) for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n, q = j / (float)r; v.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (q * .5f)); c.Add(new Color(1, 1, 1, Mathf.SmoothStep(1, 0, q))); if (i == n || j == r) continue; int b = j * (n + 1) + i; t.AddRange(new[] { b, b + n + 1, b + n + 2, b, b + n + 2, b + 1 }); }
                blob = new Mesh { name = "FxBlob" }; blob.SetVertices(v); blob.SetColors(c); blob.SetUVs(0, new Vector2[v.Count]); blob.SetNormals(new List<Vector3>(System.Linq.Enumerable.Repeat(Vector3.up, v.Count))); blob.SetTriangles(t, 0); return blob;
            }
        }
        static Mesh ring;
        /// <summary>Thin ground ring of unit diameter with a pointer towards +Z.</summary>
        public static Mesh Ring
        {
            get
            {
                if (ring) return ring; const int n = 48; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v.Add(d * .46f); v.Add(d * .5f); c.Add(Color.white); c.Add(Color.white); if (i == n) break; int b = i * 2; t.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
                int k = v.Count; v.Add(new Vector3(-.09f, 0, .53f)); v.Add(new Vector3(0, 0, .66f)); v.Add(new Vector3(.09f, 0, .53f)); for (int i = 0; i < 3; i++) c.Add(Color.white); t.AddRange(new[] { k, k + 1, k + 2 }); ring = new Mesh { name = "FxRing" }; ring.SetVertices(v); ring.SetColors(c); ring.SetUVs(0, new Vector2[v.Count]); ring.SetNormals(new List<Vector3>(System.Linq.Enumerable.Repeat(Vector3.up, v.Count))); ring.SetTriangles(t, 0); return ring;
            }
        }
        static Mesh hoop;
        /// <summary>Plain ring of unit diameter, visible from both sides.</summary>
        public static Mesh Hoop
        {
            get
            {
                if (hoop) return hoop; const int n = 40; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
                for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v.Add(d * .44f); v.Add(d * .5f); c.Add(new Color(1, 1, 1, .15f)); c.Add(Color.white); if (i == n) break; int b = i * 2; t.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2, b, b + 3, b + 1, b, b + 2, b + 3 }); }
                hoop = new Mesh { name = "FxHoop" }; hoop.SetVertices(v); hoop.SetColors(c); hoop.SetUVs(0, new Vector2[v.Count]); hoop.SetNormals(new List<Vector3>(System.Linq.Enumerable.Repeat(Vector3.up, v.Count))); hoop.SetTriangles(t, 0); return hoop;
            }
        }
        public static MeshRenderer Make(string name, Mesh mesh, Material m, Transform parent)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        public static void Tint(this Renderer r, MaterialPropertyBlock b, Color c) { b.SetColor("_Color", c); r.SetPropertyBlock(b); }
    }
}

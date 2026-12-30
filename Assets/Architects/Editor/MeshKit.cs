using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Architects.Editor
{
    /// <summary>Collects simple architectural geometry per material, with UVs in metres, and bakes it into one mesh asset.</summary>
    sealed class MeshKit
    {
        sealed class Part { public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector2> U = new(); public readonly List<int> T = new(); }
        readonly Dictionary<Material, Part> parts = new(); public Matrix4x4 M = Matrix4x4.identity;
        public static Object Container;   // mesh assets are stored as children of one asset
        public bool Empty => parts.Count == 0;
        Part P(Material m) { if (!parts.TryGetValue(m, out var p)) parts[m] = p = new Part(); return p; }

        static Vector2 PlanarUv(Vector3 v, Vector3 n) { n = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)); return n.y > n.x && n.y > n.z ? new Vector2(v.x, v.z) : n.x > n.z ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y); }

        /// <summary>a,b,c,d clockwise as seen from outside.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material m, Vector2[] uv = null)
        {
            var p = P(m); int i = p.V.Count; var n = Vector3.Cross(b - a, c - a).normalized; if (n == Vector3.zero) n = Vector3.Cross(c - a, d - a).normalized; var wn = M.MultiplyVector(n).normalized; var q = new[] { a, b, c, d };
            for (int k = 0; k < 4; k++) { p.V.Add(M.MultiplyPoint3x4(q[k])); p.N.Add(wn); p.U.Add(uv != null ? uv[k] : PlanarUv(q[k], n)); }
            p.T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Material m) { var p = P(m); int i = p.V.Count; var n = Vector3.Cross(b - a, c - a).normalized; foreach (var v in new[] { a, b, c }) { p.V.Add(M.MultiplyPoint3x4(v)); p.N.Add(M.MultiplyVector(n).normalized); p.U.Add(PlanarUv(v, n)); } p.T.AddRange(new[] { i, i + 1, i + 2 }); }

        /// <summary>Axis-aligned box. Null faces are skipped. Order: -X +X -Y +Y -Z +Z.</summary>
        public void Box(Vector3 lo, Vector3 hi, Material nx, Material px, Material ny, Material py, Material nz, Material pz)
        {
            Vector3 V(int x, int y, int z) => new(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
            if (nx) Quad(V(0, 0, 1), V(0, 1, 1), V(0, 1, 0), V(0, 0, 0), nx); if (px) Quad(V(1, 0, 0), V(1, 1, 0), V(1, 1, 1), V(1, 0, 1), px);
            if (ny) Quad(V(0, 0, 1), V(0, 0, 0), V(1, 0, 0), V(1, 0, 1), ny); if (py) Quad(V(0, 1, 0), V(0, 1, 1), V(1, 1, 1), V(1, 1, 0), py);
            if (nz) Quad(V(0, 0, 0), V(0, 1, 0), V(1, 1, 0), V(1, 0, 0), nz); if (pz) Quad(V(1, 0, 1), V(1, 1, 1), V(0, 1, 1), V(0, 0, 1), pz);
        }
        public void Box(Vector3 lo, Vector3 hi, Material m) => Box(lo, hi, m, m, m, m, m, m);
        public void BoxAt(Vector3 c, Vector3 size, Material m) => Box(c - size / 2, c + size / 2, m);

        /// <summary>Box with softened edges, so highlights catch them.</summary>
        public void Soft(Vector3 c, Vector3 size, float r, Material m, int seg = 3) => Grid(6, m, (f, u, v) => { var d = CubePoint(f, u, v); var inner = size / 2 - Vector3.one * r; var core = Vector3.Scale(d, size / 2); var q = new Vector3(Mathf.Clamp(core.x, -inner.x, inner.x), Mathf.Clamp(core.y, -inner.y, inner.y), Mathf.Clamp(core.z, -inner.z, inner.z)); var n = (core - q).normalized; return (c + q + n * r, n); }, Steps(size, r, seg));
        static float[] Steps(Vector3 s, float r, int seg) { float m = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); float e = Mathf.Clamp(r / m * 2, .02f, .9f); var l = new List<float>(); for (int i = 0; i <= seg; i++) l.Add(-1 + e * i / seg); for (int i = 0; i <= seg; i++) l.Add(1 - e + e * i / seg); return l.ToArray(); }
        static Vector3 CubePoint(int f, float u, float v) => f switch { 0 => new(1, v, u), 1 => new(-1, v, -u), 2 => new(u, 1, v), 3 => new(-u, -1, v), 4 => new(-u, v, 1), _ => new(u, v, -1) };

        void Grid(int faces, Material m, System.Func<int, float, float, (Vector3 p, Vector3 n)> f, float[] s)
        {
            var p = P(m); int w = s.Length;
            for (int k = 0; k < faces; k++)
            {
                int i0 = p.V.Count; foreach (float v in s) foreach (float u in s) { var (q, n) = f(k, u, v); p.V.Add(M.MultiplyPoint3x4(q)); p.N.Add(M.MultiplyVector(n).normalized); p.U.Add(PlanarUv(q, n)); }
                for (int y = 0; y < w - 1; y++) for (int x = 0; x < w - 1; x++) Wind(p, i0 + y * w + x, i0 + y * w + x + 1, i0 + (y + 1) * w + x + 1, i0 + (y + 1) * w + x);
            }
        }
        /// <summary>A curved skin through rows of points, shaded smoothly. The material is chosen per panel (row, column); inside is any point the surface faces away from.</summary>
        public void Skin(Vector3[][] g, System.Func<int, int, Material> mat, Vector3 inside)
        {
            int h = g.Length, w = g[0].Length; bool loop = (g[0][0] - g[0][w - 1]).sqrMagnitude < 1e-6f; var n = new Vector3[h, w];
            for (int i = 0; i < h - 1; i++) for (int j = 0; j < w - 1; j++) { var a = g[i][j]; var c = Vector3.Cross(g[i + 1][j + 1] - a, g[i + 1][j] - g[i][j + 1]); if (Vector3.Dot(c, (a + g[i + 1][j + 1]) / 2 - inside) < 0) c = -c; n[i, j] += c; n[i + 1, j] += c; n[i, j + 1] += c; n[i + 1, j + 1] += c; }
            if (loop) for (int i = 0; i < h; i++) n[i, 0] = n[i, w - 1] = n[i, 0] + n[i, w - 1];
            for (int i = 0; i < h - 1; i++) for (int j = 0; j < w - 1; j++) { var p = P(mat(i, j)); int o = p.V.Count; foreach (var (a, b) in new[] { (i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j) }) { p.V.Add(M.MultiplyPoint3x4(g[a][b])); p.N.Add(M.MultiplyVector(n[a, b]).normalized); p.U.Add(PlanarUv(g[a][b], n[a, b].normalized)); } Wind(p, o, o + 1, o + 2, o + 3); }
        }
        static void Wind(Part p, int a, int b, int c, int d)
        {
            var n = Vector3.Cross(p.V[b] - p.V[a], p.V[c] - p.V[a]) + Vector3.Cross(p.V[c] - p.V[a], p.V[d] - p.V[a]); if (Vector3.Dot(n, p.N[a] + p.N[b] + p.N[c] + p.N[d]) < 0) (b, d) = (d, b);
            p.T.AddRange(new[] { a, b, c, a, c, d });
        }

        /// <summary>Surface of revolution around Y. Profile runs bottom to top as (radius, height); a sharp angle splits the normals.</summary>
        public void Lathe(Vector3 at, Material m, int seg, params Vector2[] prof) => Ring(at, m, seg, prof, (a, r) => new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
        /// <summary>Stacked superellipse rings: bathtubs, basins, anything moulded. half = (x, z) radii scale.</summary>
        public void Moulded(Vector3 at, Material m, Vector2 half, float power, int seg, params Vector2[] prof) => Ring(at, m, seg, prof, (a, r) => { float c = Mathf.Cos(a), s = Mathf.Sin(a), e = 2 / power; return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * half.x * r, 0, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * half.y * r); });
        void Ring(Vector3 at, Material m, int seg, Vector2[] prof, System.Func<float, float, Vector3> f)
        {
            var p = P(m);
            for (int k = 0; k < prof.Length - 1; k++)
            {
                int i0 = p.V.Count; Vector2 t = prof[k + 1] - prof[k]; if (t.sqrMagnitude < 1e-8f) continue; var n2 = new Vector2(t.y, -t.x).normalized;
                Vector2 Nm(int j) { if (j <= 0 || j >= prof.Length - 1) return n2; var a = (prof[j] - prof[j - 1]).normalized; var b = (prof[j + 1] - prof[j]).normalized; if (Vector2.Dot(a, b) < .7f) return n2; var q = (a + b).normalized; return new Vector2(q.y, -q.x); }
                for (int j = 0; j < 2; j++) { var pr = prof[k + j]; var nn = Nm(k + j); for (int s = 0; s <= seg; s++) { float a = s * Mathf.PI * 2 / seg; var o = f(a, pr.x); var dir = f(a + .01f, 1) - f(a - .01f, 1); var outN = new Vector3(dir.z, 0, -dir.x).normalized; p.V.Add(M.MultiplyPoint3x4(at + o + Vector3.up * pr.y)); p.N.Add(M.MultiplyVector(outN * nn.x + Vector3.up * nn.y).normalized); p.U.Add(new Vector2(s * .35f * Mathf.Max(.1f, prof[0].x) * 6 / seg, pr.y + pr.x)); } }
                for (int s = 0; s < seg; s++) Wind(p, i0 + s, i0 + s + 1, i0 + seg + 2 + s, i0 + seg + 1 + s);
            }
        }
        public void Rod(Vector3 a, Vector3 b, float r, Material m, int seg = 8) { var old = M; var d = b - a; M = old * Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one); Lathe(Vector3.zero, m, seg, new(0, 0), new(r, 0), new(r, d.magnitude), new(0, d.magnitude)); M = old; }

        /// <summary>Single-sided textured card given by centre, half-right and half-up vectors.</summary>
        /// <summary>One bent blade of grass, lit like the ground it stands on.</summary>
        public void Blade(Vector3 at, Vector3 side, Vector3 lean, float h, Material m)
        {
            var p = P(m); int i = p.V.Count; var mid = at + Vector3.up * h * .6f + lean * .35f; foreach (var v in new[] { at - side, at + side, mid - side * .7f, mid + side * .7f, at + Vector3.up * h + lean }) { p.V.Add(M.MultiplyPoint3x4(v)); p.N.Add((Vector3.up + lean * .6f).normalized); p.U.Add(Vector2.zero); }
            p.T.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3, i + 2, i + 4, i + 3 });
        }
        public void Card(Vector3 c, Vector3 r, Vector3 u, Material m, Vector3? normal = null)
        {
            var p = P(m); int i = p.V.Count; var n = normal ?? Vector3.Cross(u, r).normalized; var q = new[] { c - r - u, c - r + u, c + r + u, c + r - u }; var uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            for (int k = 0; k < 4; k++) { p.V.Add(M.MultiplyPoint3x4(q[k])); p.N.Add(M.MultiplyVector(n).normalized); p.U.Add(uv[k]); } p.T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        public Mesh Bake(string name, out Material[] mats)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var ml = new List<Material>(); var tris = new List<int[]>();
            foreach (var (m, p) in parts) { int o = v.Count; v.AddRange(p.V); n.AddRange(p.N); u.AddRange(p.U); ml.Add(m); var t = p.T.ToArray(); for (int i = 0; i < t.Length; i++) t[i] += o; tris.Add(t); }
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.subMeshCount = tris.Count; for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i); mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            if (Container) AssetDatabase.AddObjectToAsset(mesh, Container); mats = ml.ToArray(); return mesh;
        }
        public GameObject Make(string name, Transform parent, Vector3 pos = default)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; if (Empty) return go;
            go.AddComponent<MeshFilter>().sharedMesh = Bake(name, out var mats); go.AddComponent<MeshRenderer>().sharedMaterials = mats; return go;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Architects.Game;
using Architects.World;
using UnityEditor;
using UnityEngine;
using L = Architects.Editor.ArtLibrary;

namespace Architects.Editor
{
    /// <summary>Punches the illustrated tokens out of card: one mesh per figure from its cut outline, with front, back and edge as separate parts.</summary>
    public static class TokenBuilder
    {
        const string Art = L.Root + "Art/Tokens/"; const float Thick = .026f;
        [Serializable] sealed class Outline { public float width = 1, height = 1, foot = .4f; public float[] points = Array.Empty<float>(); }

        public static List<Token> Build(string output)
        {
            var list = new List<Token>(); if (!Directory.Exists(Art)) return list; string store = output + "TokenMeshes.asset"; AssetDatabase.DeleteAsset(store); var holder = ScriptableObject.CreateInstance<MeshContainer>(); AssetDatabase.CreateAsset(holder, store);
            foreach (var f in Directory.GetFiles(Art, "*_outline.json").OrderBy(x => x, StringComparer.Ordinal))
            {
                string n = Path.GetFileName(f).Replace("_outline.json", ""); var o = JsonUtility.FromJson<Outline>(File.ReadAllText(f)); var pts = new List<Vector2>(); for (int i = 0; i + 1 < o.points.Length; i += 2) pts.Add(new Vector2(o.points[i], o.points[i + 1])); if (pts.Count < 3) { Debug.LogWarning("No outline for token " + n); continue; }
                var m = Card(pts, o.width, o.height); m.name = "Token_" + n; AssetDatabase.AddObjectToAsset(m, store);
                Texture2D T(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}{n}_{s}.png"); list.Add(new Token { Name = n, Front = T("front"), Back = T("back"), Portrait = T("portrait"), Mesh = m, Foot = o.foot, Height = o.height });
            }
            AssetDatabase.SaveAssets(); return list;
        }

        /// <summary>Points are in metres, x to the right of the front picture, y up from the ground. The figure looks along +Z, so picture right is world -X.</summary>
        static Mesh Card(List<Vector2> p, float w, float h)
        {
            if (Area(p) < 0) p.Reverse(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); List<int> front = new(), back = new(), edge = new(); var tri = Ears(p); int c = p.Count;
            foreach (var q in p) { v.Add(new Vector3(-q.x, q.y, Thick / 2)); n.Add(Vector3.forward); uv.Add(new Vector2(q.x / w + .5f, q.y / h)); } foreach (var q in p) { v.Add(new Vector3(-q.x, q.y, -Thick / 2)); n.Add(Vector3.back); uv.Add(new Vector2(.5f - q.x / w, q.y / h)); }
            for (int i = 0; i < tri.Count; i += 3) { front.AddRange(new[] { tri[i], tri[i + 2], tri[i + 1] }); back.AddRange(new[] { c + tri[i], c + tri[i + 1], c + tri[i + 2] }); }
            float run = 0; Vector2 Out(int i) { var d = (p[(i + 1) % c] - p[i % c]).normalized; return new Vector2(d.y, -d.x); }
            for (int i = 0; i < c; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % c], o = Out(i), oa = Out(i + c - 1), ob = Out(i + 1); Vector2 na = Vector2.Dot(o, oa) > .7f ? (o + oa).normalized : o, nb = Vector2.Dot(o, ob) > .7f ? (o + ob).normalized : o; float len = (b - a).magnitude; int k = v.Count;
                foreach (var (q, m, r) in new[] { (a, na, run), (b, nb, run + len) }) foreach (float z in new[] { Thick / 2, -Thick / 2 }) { v.Add(new Vector3(-q.x, q.y, z)); n.Add(new Vector3(-m.x, m.y, 0)); uv.Add(new Vector2(r, z > 0 ? 1 : 0)); }
                edge.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); run += len;
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = 3; mesh.SetTriangles(front, 0); mesh.SetTriangles(back, 1); mesh.SetTriangles(edge, 2); mesh.RecalculateBounds(); return mesh;
        }
        static float Area(List<Vector2> p) { float a = 0; for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.x * r.y - r.x * q.y; } return a / 2; }
        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        /// <summary>Ear clipping, taking the roundest ear first so the card has no needles in it.</summary>
        static List<int> Ears(List<Vector2> p)
        {
            var ix = Enumerable.Range(0, p.Count).ToList(); var t = new List<int>();
            while (ix.Count > 3)
            {
                int best = -1; float bs = float.MinValue;
                for (int i = 0; i < ix.Count; i++)
                {
                    int ia = ix[(i + ix.Count - 1) % ix.Count], ib = ix[i], ic = ix[(i + 1) % ix.Count]; Vector2 a = p[ia], b = p[ib], c = p[ic]; float ar = Cross(a, b, c); if (ar <= 1e-9f) continue; float s = ar / ((b - a).sqrMagnitude + (c - b).sqrMagnitude + (a - c).sqrMagnitude); if (s <= bs) continue; bool clear = true;
                    foreach (var k in ix) { if (k == ia || k == ib || k == ic) continue; var q = p[k]; if (Cross(a, b, q) >= 0 && Cross(b, c, q) >= 0 && Cross(c, a, q) >= 0) { clear = false; break; } } if (clear) { bs = s; best = i; }
                }
                if (best < 0) { ix.RemoveAt(0); continue; } t.Add(ix[(best + ix.Count - 1) % ix.Count]); t.Add(ix[best]); t.Add(ix[(best + 1) % ix.Count]); ix.RemoveAt(best);
            }
            t.AddRange(ix); return t;
        }
    }
}

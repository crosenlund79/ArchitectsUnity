using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>Movement range by AP cost, the path under the cursor, and the facing preview.</summary>
    public sealed class Overlay : MonoBehaviour
    {
        Mesh range, path, cone, blast, lamp, signs, pull; MeshRenderer lampR; readonly List<Vector3> v = new(); readonly List<Color> c = new(); readonly List<int> t = new();
        static readonly Color[] Band = { new(.36f, .74f, .78f), new(.36f, .74f, .78f), new(.86f, .68f, .34f), new(.8f, .36f, .28f) };

        public static Overlay Make(ViewAssets a, Transform parent)
        {
            var g = new GameObject("Overlay"); g.transform.SetParent(parent, false); var o = g.AddComponent<Overlay>(); var m = a.FxMat(null, Color.white, false, offset: -3); MeshRenderer R(string n, out Mesh mesh) { mesh = new Mesh { name = n }; mesh.MarkDynamic(); return Shapes.Make(n, mesh, m, g.transform); }
            R("Range", out o.range); R("Path", out o.path); R("Facing", out o.cone); R("Blast", out o.blast); R("Signs", out o.signs); R("Pull", out o.pull); o.lampR = R("Lamp", out o.lamp); o.lampR.sharedMaterial = a.FxMat(null, Color.white, true, true); return o;
        }
        void Begin() { v.Clear(); c.Clear(); t.Clear(); }
        void End(Mesh m) { m.Clear(); m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); }
        void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color k) { int i = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); for (int j = 0; j < 4; j++) c.Add(k); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
        void Flat(Vector3 p, float x0, float z0, float x1, float z1, Color k) => Quad(p + new Vector3(x0, 0, z0), p + new Vector3(x0, 0, z1), p + new Vector3(x1, 0, z1), p + new Vector3(x1, 0, z0), k);

        public void Range(Mission m, Hunter h, TacticalMap.Field f, HouseView house)
        {
            Begin();
            if (f != null) foreach (var (cell, cost) in f.Cost)
            {
                char r = Layout.RoomAt(cell.X, cell.Z, cell.L); if (cell == h.Cell || r == 's' || m.Occupied(cell, h) || !house.Visible(cell.L, Layout.IsShed(r), Layout.IsOutdoors(r))) continue; int ap = Mathf.Clamp(m.MoveCost(h, cost), 0, 3); var k = Band[ap]; var p = Layout.World(cell) + Vector3.up * .035f; k.a = .03f; Flat(p, -.485f, -.485f, .485f, .485f, k); k.a = .5f;
                bool Edge(int dx, int dz) { var n = cell.Step(dx, dz); return !f.Cost.TryGetValue(n, out float cn) || Mathf.Max(1, m.MoveCost(h, cn)) != Mathf.Max(1, ap) || m.Map.Edge(cell, dx, dz) is EdgeKind.Wall or EdgeKind.Rail or EdgeKind.Fence or EdgeKind.Window; }
                if (Edge(1, 0)) Flat(p, .455f, -.5f, .485f, .5f, k); if (Edge(-1, 0)) Flat(p, -.485f, -.5f, -.455f, .5f, k); if (Edge(0, 1)) Flat(p, -.5f, .455f, .5f, .485f, k); if (Edge(0, -1)) Flat(p, -.5f, -.485f, .5f, -.455f, k);
            }
            End(range);
        }
        public void Path(Cell from, List<Cell> cells, int ap)
        {
            Begin(); if (cells != null && cells.Count > 0)
            {
                var k = Band[Mathf.Clamp(ap, 0, 3)] * 1.3f; k.a = .9f; var a = Layout.World(from) + Vector3.up * .06f; foreach (var cell in cells) { var b = Layout.World(cell) + Vector3.up * .06f; var d = (b - a).normalized; var s = Vector3.Cross(Vector3.up, d).normalized * .028f; Quad(a - s, b - s, b + s, a + s, k); a = b; }
                for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0); Quad(a + q * new Vector3(-.4f, 0, .4f), a + q * new Vector3(-.4f, 0, .44f), a + q * new Vector3(-.15f, 0, .44f), a + q * new Vector3(-.15f, 0, .4f), k); Quad(a + q * new Vector3(-.44f, 0, .15f), a + q * new Vector3(-.44f, 0, .44f), a + q * new Vector3(-.4f, 0, .44f), a + q * new Vector3(-.4f, 0, .15f), k); }
            }
            End(path);
        }
        public void Facing(Vector3 at, float yaw, float half, float range, bool on)
        {
            Begin(); if (on) { var p = at + Vector3.up * .07f; const int n = 14; for (int i = 0; i < n; i++) { Vector3 D(int j) => Quaternion.Euler(0, yaw + Mathf.Lerp(-half, half, j / (float)n), 0) * Vector3.forward; int b = v.Count; v.Add(p + D(i) * .6f); v.Add(p + D(i) * range); v.Add(p + D(i + 1) * range); v.Add(p + D(i + 1) * .6f); var near = new Color(1, .86f, .5f, .3f); var far = new Color(1, .86f, .5f, 0); c.Add(near); c.Add(far); c.Add(far); c.Add(near); t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); } }
            End(cone);
        }
        /// <summary>Every tile a flashbang would reach, with whoever is standing in it ringed; dim when it cannot be thrown there.</summary>
        public void Blast(Mission.Blast b)
        {
            Begin(); if (b != null)
            {
                bool ok = b.Why == null; var k = ok ? new Color(1, .78f, .34f, .3f) : new Color(.6f, .6f, .6f, .14f); var rim = k; rim.a = ok ? .95f : .4f; foreach (var cell in b.Cells)
                {
                    var p = Layout.World(cell) + Vector3.up * .05f; Flat(p, -.5f, -.5f, .5f, .5f, k); if (!b.Cells.Contains(cell.Step(1, 0))) Flat(p, .45f, -.5f, .5f, .5f, rim); if (!b.Cells.Contains(cell.Step(-1, 0))) Flat(p, -.5f, -.5f, -.45f, .5f, rim); if (!b.Cells.Contains(cell.Step(0, 1))) Flat(p, -.5f, .45f, .5f, .5f, rim); if (!b.Cells.Contains(cell.Step(0, -1))) Flat(p, -.5f, -.5f, .5f, -.45f, rim);
                }
                foreach (var h in b.Caught) Ring(Layout.World(h.Cell) + Vector3.up * .07f, .36f, .47f, new Color(1, .3f, .2f, .95f)); Ring(Layout.World(b.At) + Vector3.up * .07f, .1f, .2f, rim);
            }
            End(blast);
        }
        void Ring(Vector3 p, float r0, float r1, Color k) { for (int i = 0; i < 24; i++) { Vector3 D(int j) => Quaternion.Euler(0, j * 15, 0) * Vector3.forward; Quad(p + D(i) * r0, p + D(i) * r1, p + D(i + 1) * r1, p + D(i + 1) * r0, k); } }
        void Arc(Vector3 p, float r0, float r1, Color k, int n, bool broken) { for (int i = 0; i < n; i++) { if (broken && i % 3 == 2) continue; Vector3 D(int j) => Quaternion.Euler(0, j * 360f / n, 0) * Vector3.forward; Quad(p + D(i) * r0, p + D(i) * r1, p + D(i + 1) * r1, p + D(i + 1) * r0, k); } }
        /// <summary>What the team has worked out about a ghost's room. A broken ring is a suspicion, a closed double one is certain, a cross is only where it was last seen.</summary>
        public void Signs(Haunted h, Sighting l, Cell? heard)
        {
            Begin(); if (h != null) { bool sure = h.State == Haunting.Confirmed; var p = Layout.World(h.Cell) + Vector3.up * .055f; var k = new Color(.20f, .60f, .54f, sure ? .9f : .75f); Arc(p, 1.02f, 1.12f, k, 48, !sure); if (sure) Arc(p, 1.24f, 1.28f, k, 48, false); k.a = .10f; if (sure) Arc(p, 0, 1.02f, k, 32, false); }
            if (heard is { } c0) { var k = new Color(.9f, .78f, .5f, .75f); var p = Layout.World(c0) + Vector3.up * .055f; Arc(p, .5f, .55f, k, 24, true); Arc(p, .9f, .95f, k, 36, true); }
            if (l != null) { var p = Layout.World(l.Cell) + Vector3.up * .06f; var k = new Color(.78f, .84f, .96f, .85f); foreach (float a in new[] { 45f, 135f }) { var q = Quaternion.Euler(0, a, 0); Quad(p + q * new Vector3(-.035f, 0, -.34f), p + q * new Vector3(-.035f, 0, .34f), p + q * new Vector3(.035f, 0, .34f), p + q * new Vector3(.035f, 0, -.34f), k); } }
            End(signs);
        }
        /// <summary>Chevrons beside whoever holds the meter, one for each step of the needle, pointing roughly at the disturbance; a ring when it is right here.</summary>
        public void Pull(Vector3 at, Needle? needle)
        {
            if (needle is not { Level: > 0 } n) { if (pull.vertexCount > 0) { Begin(); End(pull); } return; } Begin(); var k = new Color(.22f, .60f, .80f, .62f); var p = at + Vector3.up * .075f; if (n.Here || n.Way == default) Arc(p, .56f, .62f, k, 36, !n.Here);
            else { var q = Quaternion.Euler(0, Mathf.Atan2(n.Way.x, n.Way.y) * Mathf.Rad2Deg, 0); for (int i = 0; i < n.Level; i++) { float z = .80f + i * .30f; foreach (int s in new[] { -1, 1 }) { Vector3 a = q * new Vector3(0, 0, z + .24f), b = q * new Vector3(s * .30f, 0, z), w = q * new Vector3(0, 0, .11f); if (s > 0) Quad(p + a - w, p + a, p + b, p + b - w, k); else Quad(p + b - w, p + b, p + a, p + a - w, k); } } }
            End(pull);
        }
        /// <summary>A line from a switch to the lamp it works, and a ring around the lamp.</summary>
        public void Lamp(Vector3? at, Vector3 from)
        {
            if (at == null && lamp.vertexCount == 0) return; Begin(); if (at is { } l)
            {
                var k = new Color(1, .74f, .34f, .85f); var cam = Camera.main; var face = cam ? cam.transform.rotation : Quaternion.identity; for (int i = 0; i < 32; i++) { Vector3 D(int j, float r) => l + face * (Quaternion.Euler(0, 0, j * 11.25f) * Vector3.up * r); Quad(D(i, .42f), D(i, .5f), D(i + 1, .5f), D(i + 1, .42f), k); Quad(D(i, 0), D(i, .42f), D(i + 1, .42f), D(i + 1, 0), new Color(1, .74f, .34f, .16f)); }
                var d = l - from; float len = d.magnitude - .5f; d.Normalize(); var side = Vector3.Cross(d, face * Vector3.forward).normalized * .018f; for (float t = .25f; t < len; t += .28f) { var a = from + d * t; var b = from + d * Mathf.Min(len, t + .16f); Quad(a - side, b - side, b + side, a + side, k); }
            }
            End(lamp);
        }
        public void Clear() { Begin(); End(range); End(path); End(cone); End(blast); End(signs); End(pull); Lamp(null, default); }
    }
}

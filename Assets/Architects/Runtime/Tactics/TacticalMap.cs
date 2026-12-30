using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    public sealed class Door { public int Id; public Cell A, B; public bool Open, Garage; /// <summary>Boarded up: nothing gets through until somebody pulls the boards off.</summary>
        public bool Nailed; public string Name; }

    public sealed class Lamp
    {
        public int Id; public string Name; public Cell Cell, Switch; public float Radius; public int Strain; public bool On, Blown, Outdoor; /// <summary>The mains are out.</summary>
        public bool Dead;
        public bool Shines => On && !Blown && !Dead;
    }

    /// <summary>The grid: what can be walked, crossed and seen through, and how well each cell is lit. Pure data, no scene.</summary>
    public sealed class TacticalMap
    {
        public const int W = Layout.W, H = Layout.H, Levels = Layout.Levels;
        readonly bool[,,] walk = new bool[Levels, W, H], opaque = new bool[Levels, W, H];
        readonly EdgeKind[,,,] edge = new EdgeKind[2, Levels, W, H];   // [0] east side, [1] north side
        readonly int[,,,] doorAt = new int[2, Levels, W, H];
        public readonly char[,,] Room = new char[Levels, W, H];
        public readonly List<Door> Doors = new();
        public readonly List<Lamp> Lamps = new();
        readonly byte[,,] lampLight = new byte[Levels, W, H];
        static readonly (int x, int z)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        public TacticalMap(MapData data)
        {
            for (int l = 0; l < Levels; l++) for (int x = 0; x < W; x++) for (int z = 0; z < H; z++)
            {
                char r = Layout.RoomAt(x, z, l); Room[l, x, z] = r;
                walk[l, x, z] = Layout.CanStand(r); doorAt[0, l, x, z] = doorAt[1, l, x, z] = -1;
                if (data != null && MapData.Index(x, z, l) < data.Flags.Length) { byte f = data.Flags[MapData.Index(x, z, l)]; if ((f & MapData.Blocked) != 0) walk[l, x, z] = false; if ((f & MapData.Opaque) != 0) opaque[l, x, z] = true; }
            }
            for (int l = 0; l < Levels; l++) for (int x = 0; x < W; x++) for (int z = 0; z < H; z++) for (int d = 0; d < 2; d++)
                edge[d, l, x, z] = Layout.BaseEdge(x, z, l, d);
            foreach (var d in Layout.Doors)
            {
                var door = new Door { Id = Doors.Count, A = d.A, B = d.A.Step(d.Dx, d.Dz), Open = d.Open, Name = d.Name, Garage = d.Garage };
                Doors.Add(door); Set(door.A, d.Dx, d.Dz, EdgeKind.Door, door.Id);
            }
            foreach (var w in Layout.Windows) Set(w.A, w.Dx, w.Dz, w.Climb ? EdgeKind.ClimbWindow : EdgeKind.Window, -1);
            foreach (var p in Layout.Lamps) Lamps.Add(new Lamp { Id = Lamps.Count, Name = p.Name, Cell = p.Cell, Switch = p.Switch, Radius = p.Radius, On = p.On, Outdoor = p.Outdoor });
            RelightLamps();
        }

        public static bool In(Cell c) => c.X >= 0 && c.Z >= 0 && c.X < W && c.Z < H && c.L >= 0 && c.L < Levels;
        public bool Walkable(Cell c) => In(c) && walk[c.L, c.X, c.Z];
        /// <summary>Something set down for this mission, a coffin or a chest, now stands here.</summary>
        public void Block(Cell c) { if (In(c)) walk[c.L, c.X, c.Z] = false; }
        /// <summary>Ground that what was set down has closed in stops being ground, so nothing can appear where nobody can get to.</summary>
        public void Seal(Cell from)
        {
            var shut = Doors.Where(d => !d.Open).ToList(); foreach (var d in shut) d.Open = true; var open = Reach(from, 9999).Cost; foreach (var d in shut) d.Open = false;
            for (int l = 0; l < Levels; l++) for (int x = 0; x < W; x++) for (int z = 0; z < H; z++) if (walk[l, x, z] && !open.ContainsKey(new Cell(x, z, l))) walk[l, x, z] = false;
        }
        public bool Opaque(Cell c) => !In(c) || opaque[c.L, c.X, c.Z];
        public char RoomOf(Cell c) => In(c) ? Room[c.L, c.X, c.Z] : ' ';
        public bool Outdoors(Cell c) => Layout.IsOutdoors(RoomOf(c));
        public static bool IsStair(Cell c) => Layout.RoomAt(c.X, c.Z, c.L) == 's';

        static void Norm(ref Cell c, int dx, int dz, out int d) { if (dx != 0) { d = 0; if (dx < 0) c = c.Step(-1, 0); } else { d = 1; if (dz < 0) c = c.Step(0, -1); } }
        void Set(Cell c, int dx, int dz, EdgeKind k, int id) { Norm(ref c, dx, dz, out int d); edge[d, c.L, c.X, c.Z] = k; doorAt[d, c.L, c.X, c.Z] = id; }
        public EdgeKind Edge(Cell c, int dx, int dz) { Norm(ref c, dx, dz, out int d); return In(c) ? edge[d, c.L, c.X, c.Z] : EdgeKind.Wall; }
        public Door DoorBetween(Cell a, Cell b)
        {
            if (a.L != b.L || Mathf.Abs(a.X - b.X) + Mathf.Abs(a.Z - b.Z) != 1) return null;
            int dx = b.X - a.X, dz = b.Z - a.Z; Norm(ref a, dx, dz, out int d); if (!In(a)) return null;
            int i = doorAt[d, a.L, a.X, a.Z]; return i < 0 ? null : Doors[i];
        }

        bool Passes(Cell c, int dx, int dz, out float extra)
        {
            extra = 0;
            switch (Edge(c, dx, dz)) { case EdgeKind.Open: return true; case EdgeKind.Door: return !DoorBetween(c, c.Step(dx, dz)).Nailed; case EdgeKind.ClimbWindow: extra = 3; return true; default: return false; }
        }
        bool OpenFor(Cell c, int dx, int dz) => Edge(c, dx, dz) == EdgeKind.Open && Walkable(c.Step(dx, dz));

        /// <summary>Can someone here touch someone there? No walls, closed doors or rails in between.</summary>
        public bool Touching(Cell a, Cell b)
        {
            if (a == b) return true;
            if (StairLink(a) == b || StairLink(b) == a) return true;
            if (a.L != b.L) return false;
            int dx = b.X - a.X, dz = b.Z - a.Z; if (Mathf.Abs(dx) > 1 || Mathf.Abs(dz) > 1) return false;
            if (dx == 0 || dz == 0) return Clear(a, dx, dz);
            return (Clear(a, dx, 0) && Clear(a.Step(dx, 0), 0, dz)) || (Clear(a, 0, dz) && Clear(a.Step(0, dz), dx, 0));
        }
        bool Clear(Cell a, int dx, int dz)
        {
            var k = Edge(a, dx, dz); if (k == EdgeKind.Open || k == EdgeKind.ClimbWindow) return true;
            return k == EdgeKind.Door && DoorBetween(a, a.Step(dx, dz)).Open;
        }

        public static Cell? StairLink(Cell c) => Layout.Link(c);

        public sealed class Field
        {
            public readonly Dictionary<Cell, float> Cost = new(); public readonly Dictionary<Cell, Cell> From = new(); public Cell Start;
            public List<Cell> PathTo(Cell c)
            {
                var p = new List<Cell>(); if (!Cost.ContainsKey(c)) return p;
                while (c != Start) { p.Add(c); c = From[c]; }
                p.Reverse(); return p;
            }
        }

        /// <summary>Dijkstra out to <paramref name="max"/> metres. <paramref name="extra"/> adds a cost for entering a cell; infinity forbids it.</summary>
        public Field Reach(Cell start, float max, Func<Cell, float> extra = null)
        {
            var f = new Field { Start = start }; f.Cost[start] = 0;
            var open = new PriorityQueue(); open.Push(start, 0); var done = new HashSet<Cell>();
            while (open.Pop(out var c))
            {
                if (!done.Add(c)) continue; float baseCost = f.Cost[c];
                void Try(Cell n, float step)
                {
                    if (!Walkable(n) || done.Contains(n)) return;
                    float k = baseCost + step + (extra?.Invoke(n) ?? 0); if (k > max + .001f) return;
                    if (f.Cost.TryGetValue(n, out float old) && old <= k) return;
                    f.Cost[n] = k; f.From[n] = c; open.Push(n, k);
                }
                foreach (var (dx, dz) in Dirs)
                {
                    if (dx != 0 && dz != 0) { if (OpenFor(c, dx, 0) && OpenFor(c, 0, dz) && OpenFor(c.Step(dx, 0), 0, dz) && OpenFor(c.Step(0, dz), dx, 0)) Try(c.Step(dx, dz), 1.5f); }
                    else if (Passes(c, dx, dz, out float e)) Try(c.Step(dx, dz), 1 + e);
                }
                if (StairLink(c) is { } s) Try(s, Layout.IsLadder(c) ? 2.5f : 1);
            }
            return f;
        }

        sealed class PriorityQueue
        {
            readonly List<(float k, Cell c)> h = new();
            public void Push(Cell c, float k) { h.Add((k, c)); int i = h.Count - 1; while (i > 0 && h[(i - 1) / 2].k > h[i].k) { (h[i], h[(i - 1) / 2]) = (h[(i - 1) / 2], h[i]); i = (i - 1) / 2; } }
            public bool Pop(out Cell c)
            {
                if (h.Count == 0) { c = default; return false; }
                c = h[0].c; h[0] = h[^1]; h.RemoveAt(h.Count - 1); int i = 0;
                while (true) { int s = i, l = 2 * i + 1; if (l < h.Count && h[l].k < h[s].k) s = l; if (l + 1 < h.Count && h[l + 1].k < h[s].k) s = l + 1; if (s == i) break; (h[i], h[s]) = (h[s], h[i]); i = s; }
                return true;
            }
        }

        // ---- sight ---------------------------------------------------------------------------------------------

        /// <summary>The lip of a bench hides what is behind it: across a cliff, whoever is above has to be standing near the edge.</summary>
        static bool OverRim(Cell c, Cell n, Cell from, Cell to)
        {
            if (Layout.Site.Rise == null || c.L != 0) return true; float d = Layout.Rise(n.X, n.Z) - Layout.Rise(c.X, c.Z); if (Mathf.Abs(d) <= .75f) return true;
            return d > 0 ? to.Flat(n) <= 2.3f : from.Flat(c) <= 2.3f;
        }

        bool SeesThrough(Cell c, int dx, int dz)
        {
            switch (Edge(c, dx, dz)) { case EdgeKind.Wall: return false; case EdgeKind.Door: return DoorBetween(c, c.Step(dx, dz)).Open; default: return true; }
        }

        /// <summary>Someone near the top of a flight has their head on the storey above: over the well, or in the doorway it comes up through.</summary>
        static Cell? Up(Cell c, int level) { if (!IsStair(c) || Layout.StairAt(c) is not { } t || t.Exit.L != level) return null; int n = t.Step(c); return t.Open ? n >= 3 ? new Cell(c.X, c.Z, level) : null : n >= 4 ? t.Exit : null; }

        public bool Sight(Cell a, Cell b)
        {
            if (a.L != b.L)
            {   // the open stairwell joins the storeys: whoever stands on the upper steps can see and be seen from the landing
                if (Up(a, b.L) is { } ua) a = ua; else if (Up(b, a.L) is { } ub) b = ub; else return false; if (a == b) return true;
            }
            var first = a; int dx = b.X - a.X, dz = b.Z - a.Z, sx = Math.Sign(dx), sz = Math.Sign(dz), nx = Math.Abs(dx), nz = Math.Abs(dz); var c = a;
            for (int ix = 0, iz = 0; ix < nx || iz < nz;)
            {
                int cmp = (1 + 2 * ix) * nz - (1 + 2 * iz) * nx;
                if (cmp == 0 && ix < nx && iz < nz)
                {   // through a corner: either way round will do
                    bool v1 = SeesThrough(c, sx, 0) && SeesThrough(c.Step(sx, 0), 0, sz) && !Opaque(c.Step(sx, 0));
                    bool v2 = SeesThrough(c, 0, sz) && SeesThrough(c.Step(0, sz), sx, 0) && !Opaque(c.Step(0, sz));
                    if (!v1 && !v2 || !OverRim(c, c.Step(sx, sz), first, b)) return false; c = c.Step(sx, sz); ix++; iz++;
                }
                else if (cmp < 0 || iz >= nz) { if (!SeesThrough(c, sx, 0) || !OverRim(c, c.Step(sx, 0), first, b)) return false; c = c.Step(sx, 0); ix++; }
                else { if (!SeesThrough(c, 0, sz) || !OverRim(c, c.Step(0, sz), first, b)) return false; c = c.Step(0, sz); iz++; }
                if (c != b && Opaque(c)) return false;
            }
            return true;
        }

        // ---- light ---------------------------------------------------------------------------------------------

        public void RelightLamps()
        {
            Array.Clear(lampLight, 0, lampLight.Length);
            foreach (var p in Lamps) if (p.Shines) Flood(p.Cell, p.Radius, lampLight);
        }

        public void Flood(Cell from, float radius, byte[,,] into)
        {
            int r = Mathf.CeilToInt(radius);
            for (int x = from.X - r; x <= from.X + r; x++) for (int z = from.Z - r; z <= from.Z + r; z++)
            {
                var c = new Cell(x, z, from.L); if (!In(c)) continue; float d = c.Flat(from); if (d > radius || !Sight(from, c)) continue;
                byte v = (byte)(d <= radius * .72f ? 2 : 1); if (into[c.L, x, z] < v) into[c.L, x, z] = v;
            }
        }

        public Light3 LampLight(Cell c) => (Light3)Math.Max(lampLight[c.L, c.X, c.Z], Outdoors(c) ? (byte)1 : (byte)0);
    }
}

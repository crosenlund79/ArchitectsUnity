using Architects.Tactics;
using UnityEngine;

namespace Architects.World
{
    /// <summary>
    /// The property being played, shared by the rules, the view and the scene builder. The data lives in <see cref="Site"/>; this is the one place that says which site is current.
    /// House cells are given relative to its south-west corner.
    /// </summary>
    public static class Layout
    {
        public const int W = 46, H = 42;
        public const float Storey = 3f;
        /// <summary>The storey under the ground: cellars, crypts, tunnels. Upstairs is 1.</summary>
        public const int Below = 2, Levels = 3;
        public static Site Site { get; private set; } = Sites.Farmhouse;
        public static void Use(Site s) { s ??= Sites.Farmhouse; if (s == Site && links != null) return; Site = s; links = new(); foreach (var t in s.Stairs) { links[t.Top] = t.Exit; links[t.Exit] = t.Top; } foreach (var (_, a, b) in s.Ladders) { links[a] = b; links[b] = a; } }
        static System.Collections.Generic.Dictionary<Cell, Cell> links;
        /// <summary>Where a flight of stairs or a ladder leads from here, if there is one.</summary>
        public static Cell? Link(Cell c) { if (links == null) Use(Site); return links.TryGetValue(c, out var to) ? to : null; }
        public static StairSpec StairAt(Cell c) { foreach (var t in Site.Stairs) if (t.Has(c)) return t; return null; }
        public static bool IsLadder(Cell c) { foreach (var (_, a, b) in Site.Ladders) if (a == c || b == c) return true; return false; }
        /// <summary>How the storeys lie on top of each other: -1 below, 0, 1.</summary>
        public static int Height(int l) => l == Below ? -1 : l;
        public static bool IsShed(char r) { foreach (var s in Site.Sheds) if (s.Room == r) return true; return false; }
        /// <summary>How far the ground is raised here. Only the quarry has any to speak of.</summary>
        public static float Rise(int x, int z) => Site.Rise == null ? 0 : Site.Rise(Mathf.Clamp(x, 0, W - 1), Mathf.Clamp(z, 0, H - 1));

        public static int HX => Site.HX; public static int HZ => Site.HZ; public static int HouseW => Site.HouseW; public static int HouseD => Site.HouseD;
        public static RectInt Porch => Site.Porch; public static RectInt Extraction => Site.Extraction;
        public static DoorSpec[] Doors => Site.Doors; public static WindowSpec[] Windows => Site.Windows; public static LampSpec[] Lamps => Site.Lamps;
        public static Slot[] KeepsakeSlots => Site.KeepsakeSlots; public static WallMark[] SigilSpots => Site.SigilSpots; public static NoteSpec[] Notes => Site.Notes; public static HideSpec[] Hides => Site.Hides;
        public static CacheSpec[] Caches => Site.Caches; public static CoffinSpec[] CoffinSites => Site.CoffinSites; public static Cell[] Starts => Site.Starts; public static Cell[] Remains => Site.Remains;
        /// <summary>Rooms with somewhere for a ghost to stand; where an occupant likes to be while the team works.</summary>
        public static Cell[] HauntRooms => Site.HauntRooms; public static Cell[] Haunts => Site.Haunts;
        /// <summary>Where the occupant waits to greet the team, in front of the door; and where they stop once inside.</summary>
        public static Cell Doorstep => Site.Doorstep; public static Cell Hallway => Site.Hallway;
        /// <summary>Where the dead stand and watch the building before they come for anyone.</summary>
        public static Cell GraveSide => Site.GraveSide;

        public static Cell C(int x, int z, int l = 0) => new(HX + x, HZ + z, l);

        /// <summary>'.' is open ground, 'P' porch, 'W' the annex, 'R' road, '~' water, ' ' nothing to stand on.</summary>
        public static char RoomAt(int x, int z, int l)
        {
            var s = Site; int hx = x - s.HX, hz = z - s.HZ;
            if (l == Below) { int bx = x - s.BX, bz = z - s.BZ; return s.Cellar == null || bx < 0 || bz < 0 || bz >= s.Cellar.Length || bx >= s.Cellar[0].Length ? ' ' : s.Cellar[s.Cellar.Length - 1 - bz][bx]; }
            if (hx >= 0 && hz >= 0 && hx < s.HouseW && hz < s.HouseD) return l == 0 ? s.Ground[s.HouseD - 1 - hz][hx] : s.Upper == null ? ' ' : s.Upper[s.HouseD - 1 - hz][hx];
            if (l != 0 || x < 1 || z < 0 || x >= W - 1 || z >= H - 1) return ' ';
            var p = new Vector2Int(x, z);
            foreach (var b in s.Sheds) if (b.At.Contains(p)) return b.Room;
            return s.Porch.Contains(p) ? 'P' : s.Water.Contains(p) ? '~' : z < 3 ? 'R' : '.';
        }
        public static bool IsOutdoors(char r) => r is '.' or 'P' or 'R' or '~';
        public static bool CanStand(char r) => r is not ' ' and not 'v' and not '~';
        public static string NameOf(Cell c)
        {
            char r = RoomAt(c.X, c.Z, c.L); if (Site.Names.TryGetValue(r, out var n)) return n;
            return Site.Plot.Contains(new Vector2Int(c.X, c.Z)) ? Site.PlotName : Site.Outside(c);
        }

        public static float FloorY(Cell c)
        {
            char r = RoomAt(c.X, c.Z, c.L);
            if (r == 's' && StairAt(c) is { } t) return .3f + Height(c.L) * Storey + (t.Step(c) - .5f) / 5f * Storey;
            return Height(c.L) * Storey + (c.L != 0 ? .3f : IsOutdoors(r) ? r == 'P' ? .18f : Rise(c.X, c.Z) : IsShed(r) ? .05f + Rise(c.X, c.Z) : .3f);
        }
        public static Vector3 World(Cell c) => new(c.X + .5f, FloorY(c), c.Z + .5f);

        // ---- edges -------------------------------------------------------------------------------------------

        public static EdgeKind BaseEdge(int x, int z, int l, int dir)
        {
            int x2 = x + (dir == 0 ? 1 : 0), z2 = z + (dir == 1 ? 1 : 0);
            char a = RoomAt(x, z, l), b = RoomAt(x2, z2, l);
            if ((a == 'v') ^ (b == 'v'))
            {   // the well is railed off from the landing it comes up on, and walled everywhere else
                char o = a == 'v' ? b : a; foreach (var t in Site.Stairs) if (t.Exit.L == l && RoomAt(t.Exit.X, t.Exit.Z, l) == o) return EdgeKind.Rail; return EdgeKind.Wall;
            }
            if (a == 's' || b == 's')
            {
                var sa = a == 's' ? StairAt(new Cell(x, z, l)) : null; var sb = b == 's' ? StairAt(new Cell(x2, z2, l)) : null; if (a == b) return sa == sb ? EdgeKind.Open : EdgeKind.Wall;
                var t = sa ?? sb; if (t == null) return EdgeKind.Wall; var other = sa != null ? new Cell(x2, z2, l) : new Cell(x, z, l); if (other == t.Foot) return (sa != null ? new Cell(x, z, l) : new Cell(x2, z2, l)) == t.Foot.Step(t.Dx, t.Dz) ? EdgeKind.Open : EdgeKind.Rail;
                return (sa != null ? b : a) == RoomAt(t.Foot.X, t.Foot.Z, l) ? EdgeKind.Rail : EdgeKind.Wall;
            }
            if (l != 0 && (a == ' ') && (b == ' ')) return EdgeKind.Open;
            foreach (var o in Site.Arches) if (o.l == l && o.x == x && o.z == z && o.dir == dir) return EdgeKind.Open;
            if (l == 0 && Site.Fence(x, z, dir)) return EdgeKind.Fence;
            if (a == b || (IsOutdoors(a) && IsOutdoors(b)))
            {   // the porch rail: you step on and off in front of the door
                if (Site.PorchRail && (a == 'P' ^ b == 'P')) { bool steps = dir == 1 && z2 == Porch.yMin && x >= Site.StepsFrom && x <= Site.StepsTo; return steps ? EdgeKind.Open : EdgeKind.Rail; }
                return l == 0 && IsOutdoors(a) && Mathf.Abs(Rise(x, z) - Rise(x2, z2)) > .75f ? EdgeKind.Cliff : EdgeKind.Open;
            }
            return EdgeKind.Wall;
        }

        // ---- what a site is made of ----------------------------------------------------------------------------

        /// <summary>A straight flight of five steps from <paramref name="Foot"/> up to <paramref name="Exit"/> on the storey above.</summary>
        public sealed record StairSpec(string Name, Cell Foot, int Dx, int Dz, Cell Exit, string Mouth = null)
        {
            public Cell Top => new(Foot.X + Dx * 5, Foot.Z + Dz * 5, Foot.L);
            /// <summary>1 to 5 from the bottom, 0 when the cell is not on it.</summary>
            public int Step(Cell c) { for (int i = 1; i <= 5; i++) if (c.L == Foot.L && c.X == Foot.X + Dx * i && c.Z == Foot.Z + Dz * i) return i; return 0; }
            public bool Has(Cell c) => Step(c) > 0;
            /// <summary>Is there an open well above it, with a landing looking down?</summary>
            public bool Open => RoomAt(Foot.X + Dx * 5, Foot.Z + Dz * 5, Exit.L) == 'v';
        }
        /// <summary>A separate single-storey building: its room letter, where it stands, and how its roof is made.</summary>
        public sealed record ShedSpec(char Room, RectInt At, float Pitch = 1.7f, bool AlongX = true, bool Flat = false);
        public sealed record DoorSpec(string Name, Cell A, int Dx, int Dz, bool Open = false, bool Garage = false);
        public sealed record WindowSpec(Cell A, int Dx, int Dz, bool Climb = false);
        public enum Fixture { Pendant, Bulb, TableLamp, DeskLamp, Wall, Chandelier, Industrial, Night, Neon }
        public sealed record LampSpec(string Name, Fixture Kind, Cell Cell, Vector3 At, Cell Switch, float Radius, bool On, bool Outdoor = false);
        public sealed record Slot(Cell Cell, Vector3 At, float Yaw, string Where);
        public sealed record WallMark(Cell Cell, Vector3 At, Vector3 Normal);
        public sealed record NoteSpec(string Id, Cell Cell, Vector3 At, Vector3 Normal, float Yaw, string Title, string Text);
        public sealed record HideSpec(Cell Cell, string Name);
        /// <summary>A place a coffin fits: the cells it covers, its centre and yaw, where that is in words, and where earth would be tracked to.</summary>
        public sealed record CoffinSpec(Cell[] cells, Vector3 at, float yaw, char room, string where, string toward);
        public sealed record CacheSpec(string Name, string Model, Cell Cell, Vector3 At, float Yaw, string Where);

        /// <summary>Is this woodland, rather than ground somebody keeps clear?</summary>
        public static bool ClearGround(float x, float z)
        {
            if (z <= 4) return false; foreach (var r in Site.Clear) if (r.Contains(new Vector2(x, z))) return false; return true;
        }
    }
}

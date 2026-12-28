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
        public static Site Site { get; private set; } = Sites.Farmhouse;
        public static void Use(Site s) => Site = s ?? Sites.Farmhouse;

        public static int HX => Site.HX; public static int HZ => Site.HZ; public static int HouseW => Site.HouseW; public static int HouseD => Site.HouseD;
        public static RectInt Garage => Site.Annex; public static RectInt Porch => Site.Porch; public static RectInt Extraction => Site.Extraction;
        public static Cell StairFoot => Site.StairFoot; public static Cell StairTop => Site.StairTop; public static Cell StairExit => Site.StairExit;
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
            if (hx >= 0 && hz >= 0 && hx < s.HouseW && hz < s.HouseD) return (l == 0 ? s.Ground : s.Upper)[s.HouseD - 1 - hz][hx];
            if (l != 0 || x < 1 || z < 0 || x >= W - 1 || z >= H - 1) return ' ';
            var p = new Vector2Int(x, z);
            return s.Annex.Contains(p) ? 'W' : s.Porch.Contains(p) ? 'P' : s.Water.Contains(p) ? '~' : z < 3 ? 'R' : '.';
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
            if (r == 's') return .3f + (c.Z - StairFoot.Z - .5f) / 5f * Storey;
            return c.L * Storey + (IsOutdoors(r) ? r == 'P' ? .18f : 0 : r == 'W' ? .05f : .3f);
        }
        public static Vector3 World(Cell c) => new(c.X + .5f, FloorY(c), c.Z + .5f);

        // ---- edges -------------------------------------------------------------------------------------------

        public static EdgeKind BaseEdge(int x, int z, int l, int dir)
        {
            int x2 = x + (dir == 0 ? 1 : 0), z2 = z + (dir == 1 ? 1 : 0);
            char a = RoomAt(x, z, l), b = RoomAt(x2, z2, l);
            if (l == 1 && ((a == 'v') ^ (b == 'v')))
            {
                char o = a == 'v' ? b : a; if (o != 'N') return EdgeKind.Wall;
                return EdgeKind.Rail;
            }
            if (a == 's' || b == 's')
            {
                if (a == b) return EdgeKind.Open;
                char o = a == 's' ? b : a; if (o != 'H') return EdgeKind.Wall;
                return dir == 1 && z == StairFoot.Z ? EdgeKind.Open : EdgeKind.Rail;
            }
            if (l == 1 && (a == ' ') && (b == ' ')) return EdgeKind.Open;
            foreach (var o in Site.Arches) if (o.l == l && o.x == x && o.z == z && o.dir == dir) return EdgeKind.Open;
            if (l == 0 && Site.Fence(x, z, dir)) return EdgeKind.Fence;
            if (a == b || (IsOutdoors(a) && IsOutdoors(b)))
            {   // the porch rail: you step on and off in front of the door
                if (Site.PorchRail && (a == 'P' ^ b == 'P')) { bool steps = dir == 1 && z2 == Porch.yMin && x >= Site.StepsFrom && x <= Site.StepsTo; return steps ? EdgeKind.Open : EdgeKind.Rail; }
                return EdgeKind.Open;
            }
            return EdgeKind.Wall;
        }

        // ---- what a site is made of ----------------------------------------------------------------------------

        public sealed record DoorSpec(string Name, Cell A, int Dx, int Dz, bool Open = false, bool Garage = false);
        public sealed record WindowSpec(Cell A, int Dx, int Dz, bool Climb = false);
        public enum Fixture { Pendant, Bulb, TableLamp, DeskLamp, Wall, Chandelier, Industrial, Night }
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

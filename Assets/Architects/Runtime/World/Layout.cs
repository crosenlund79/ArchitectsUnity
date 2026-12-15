using System.Collections.Generic;
using Architects.Tactics;
using UnityEngine;

namespace Architects.World
{
    /// <summary>
    /// The farmhouse property, authored once and shared by the rules and the scene builder.
    /// X runs east, Z runs north, one cell is one metre. House cells are given relative to its south-west corner.
    /// </summary>
    public static class Layout
    {
        public const int W = 46, H = 42, HX = 15, HZ = 15, HouseW = 13, HouseD = 10;
        public const float Storey = 3f;

        // North at the top. L living, H hall, s stairs, D dining, S study, U utility, K kitchen
        static readonly string[] Ground =
        {
            "SSSSSUUUKKKKK", "SSSSSUUUKKKKK", "SSSSSUUUKKKKK", "SSSSSUUUKKKKK", "SSSSSHHsKKKKK",
            "LLLLLHHsDDDDD", "LLLLLHHsDDDDD", "LLLLLHHsDDDDD", "LLLLLHHsDDDDD", "LLLLLHHHDDDDD",
        };
        // E daughter, B bathroom, O son, N landing, M master, G guest room, v stairwell
        static readonly string[] Upper =
        {
            "EEEEEBBBOOOOO", "EEEEEBBBOOOOO", "EEEEENNNOOOOO", "EEEEENNNOOOOO", "EEEEENNvOOOOO",
            "MMMMMNNvGGGGG", "MMMMMNNvGGGGG", "MMMMMNNvGGGGG", "MMMMMNNvGGGGG", "MMMMMNNNGGGGG",
        };
        public static readonly RectInt Garage = new(34, 19, 7, 8), Porch = new(HX + 3, HZ - 2, 6, 2), GardenPlot = new(3, 27, 9, 9), Extraction = new(19, 2, 11, 6);
        public static readonly Cell StairFoot = C(7, 0), StairTop = C(7, 5), StairExit = C(7, 6, 1);

        public static Cell C(int x, int z, int l = 0) => new(HX + x, HZ + z, l);

        /// <summary>'.' is open ground, 'P' porch, 'W' workshop, 'R' road, ' ' nothing to stand on.</summary>
        public static char RoomAt(int x, int z, int l)
        {
            int hx = x - HX, hz = z - HZ;
            if (hx >= 0 && hz >= 0 && hx < HouseW && hz < HouseD) return (l == 0 ? Ground : Upper)[HouseD - 1 - hz][hx];
            if (l != 0 || x < 1 || z < 0 || x >= W - 1 || z >= H - 1) return ' ';
            var p = new Vector2Int(x, z);
            return Garage.Contains(p) ? 'W' : Porch.Contains(p) ? 'P' : z < 3 ? 'R' : '.';
        }
        public static bool IsOutdoors(char r) => r is '.' or 'P' or 'R';
        static readonly Dictionary<char, string> names = new()
        {
            ['L'] = "living room", ['H'] = "hall", ['s'] = "stairs", ['D'] = "dining room", ['S'] = "study", ['U'] = "utility room", ['K'] = "kitchen", ['E'] = "girl's room", ['B'] = "bathroom",
            ['O'] = "boy's room", ['N'] = "landing", ['M'] = "main bedroom", ['G'] = "guest room", ['W'] = "workshop", ['P'] = "porch", ['R'] = "road",
        };
        public static string NameOf(Cell c)
        {
            char r = RoomAt(c.X, c.Z, c.L); if (names.TryGetValue(r, out var n)) return n;
            if (GardenPlot.Contains(new Vector2Int(c.X, c.Z))) return "garden";
            return c.Z >= HZ + HouseD ? "back yard" : c.X < HX - 3 ? "west woods" : c.Z > 8 ? "front yard" : "driveway";
        }

        public static float FloorY(Cell c)
        {
            char r = RoomAt(c.X, c.Z, c.L);
            if (r == 's') return .3f + (c.Z - HZ - .5f) / 5f * Storey;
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
            foreach (var o in Arches) if (o.l == l && o.x == x && o.z == z && o.dir == dir) return EdgeKind.Open;
            if (FenceAt(x, z, l, dir)) return EdgeKind.Fence;
            if (a == b || (IsOutdoors(a) && IsOutdoors(b)))
            {   // the porch rail: you step on and off in front of the door
                if (a == 'P' ^ b == 'P') { bool steps = dir == 1 && z2 == Porch.yMin && x >= HX + 5 && x <= HX + 7; return steps ? EdgeKind.Open : EdgeKind.Rail; }
                return EdgeKind.Open;
            }
            return EdgeKind.Wall;
        }
        static readonly (int x, int z, int l, int dir)[] Arches = { (HX + 4, HZ + 2, 0, 0), (HX + 4, HZ + 3, 0, 0), (HX + 10, HZ + 4, 0, 1), (HX + 11, HZ + 4, 0, 1) };

        static bool FenceAt(int x, int z, int l, int dir)
        {
            if (l != 0) return false; var g = GardenPlot;
            if (dir == 0 && z >= g.yMin && z < g.yMax && (x == g.xMin - 1 || x == g.xMax - 1)) return !(x == g.xMax - 1 && (z == 30 || z == 31));
            if (dir == 1 && x >= g.xMin && x < g.xMax && (z == g.yMin - 1 || z == g.yMax - 1)) return !(z == g.yMin - 1 && x == 5);
            if (dir == 1 && z == 8) return !(x >= 20 && x <= 22) && !(x >= 35 && x <= 39) && x != 6 && x != 7 && x > 3 && x < 43;   // front fence with path, drive and a gap
            return false;
        }

        // ---- doors, windows, lamps ---------------------------------------------------------------------------

        public sealed record DoorSpec(string Name, Cell A, int Dx, int Dz, bool Open = false, bool Garage = false);
        public static readonly DoorSpec[] Doors =
        {
            new("front door", C(6, 0), 0, -1), new("back door", C(6, 9), 0, 1), new("kitchen door", C(12, 7), 1, 0, true),
            new("study door", C(4, 5), 1, 0), new("utility door", C(5, 5), 0, 1, true), new("kitchen passage", C(7, 7), 1, 0), new("dining room door", C(7, 0), 1, 0, true),
            new("living room door", C(2, 4), 0, 1),
            new("main bedroom door", C(4, 2, 1), 1, 0), new("girl's door", C(4, 6, 1), 1, 0, true), new("bathroom door", C(6, 7, 1), 0, 1), new("guest room door", C(7, 0, 1), 1, 0),
            new("boy's door", C(7, 6, 1), 1, 0), new("connecting door", C(1, 4, 1), 0, 1), new("cupboard door", C(11, 4, 1), 0, 1),
            new("workshop door", new Cell(34, 24), -1, 0), new("workshop gate", new Cell(36, 19), 0, -1, true, true), new("workshop gate", new Cell(37, 19), 0, -1, true, true), new("workshop gate", new Cell(38, 19), 0, -1, true, true),
        };
        public sealed record WindowSpec(Cell A, int Dx, int Dz, bool Climb = false);
        public static readonly WindowSpec[] Windows =
        {
            new(C(1, 0), 0, -1), new(C(3, 0), 0, -1), new(C(0, 2), -1, 0), new(C(10, 0), 0, -1), new(C(11, 0), 0, -1), new(C(12, 2), 1, 0), new(C(12, 5), 1, 0), new(C(10, 9), 0, 1), new(C(11, 9), 0, 1),
            new(C(0, 7), -1, 0, true), new(C(2, 9), 0, 1), new(C(1, 0, 1), 0, -1), new(C(3, 0, 1), 0, -1), new(C(0, 2, 1), -1, 0), new(C(0, 7, 1), -1, 0), new(C(2, 9, 1), 0, 1), new(C(6, 9, 1), 0, 1), new(C(6, 0, 1), 0, -1),
            new(C(10, 0, 1), 0, -1), new(C(12, 2, 1), 1, 0), new(C(12, 7, 1), 1, 0), new(C(10, 9, 1), 0, 1), new(new Cell(40, 22), 1, 0), new(new Cell(40, 23), 1, 0), new(new Cell(37, 26), 0, 1),
        };

        public enum Fixture { Pendant, Bulb, TableLamp, DeskLamp, Wall, Chandelier, Industrial, Night }
        public sealed record LampSpec(string Name, Fixture Kind, Cell Cell, Vector3 At, Cell Switch, float Radius, bool On, bool Outdoor = false);
        static Vector3 V(float x, float y, float z, int l = 0) => new(HX + x, y + l * Storey + .3f, HZ + z);
        public static readonly LampSpec[] Lamps =
        {
            new("living room lamp", Fixture.TableLamp, C(0, 4), V(.42f, .56f, 4.5f), C(4, 3), 5.2f, false),
            new("hall light", Fixture.Pendant, C(5, 2), V(6f, 2.6f, 2.5f), C(6, 0), 5.5f, true),
            new("dining room lights", Fixture.Chandelier, C(10, 2), V(10.5f, 2.6f, 2.5f), C(8, 0), 5f, true),
            new("study lamp", Fixture.DeskLamp, C(1, 8), V(2.1f, .79f, 9.6f), C(4, 5), 4.6f, false),
            new("utility bulb", Fixture.Bulb, C(6, 7), V(6.5f, 2.6f, 7.6f), C(5, 6), 4.5f, false),
            new("kitchen light", Fixture.Pendant, C(10, 7), V(10.4f, 2.6f, 7.2f), C(8, 7), 5.5f, true),
            new("porch light", Fixture.Wall, new Cell(HX + 7, HZ - 1), new Vector3(HX + 7.4f, 2.25f, HZ - .12f), C(5, 0), 5f, true, true),
            new("back door light", Fixture.Wall, new Cell(HX + 7, HZ + 10), new Vector3(HX + 7.5f, 2.25f, HZ + 10.12f), C(6, 9), 5f, false, true),
            new("landing light", Fixture.Pendant, C(6, 6, 1), V(6f, 2.5f, 6.5f, 1), C(6, 6, 1), 5f, true),
            new("bedside lamp", Fixture.TableLamp, C(0, 3, 1), V(.4f, .62f, 3.85f, 1), C(4, 2, 1), 4.6f, false),
            new("night light", Fixture.Night, C(3, 9, 1), V(3.75f, .7f, 9.65f, 1), C(4, 6, 1), 3.4f, true),
            new("bathroom light", Fixture.Bulb, C(6, 8, 1), V(6.5f, 2.5f, 9f, 1), C(6, 8, 1), 4f, false),
            new("guest room lamp", Fixture.TableLamp, C(12, 1, 1), V(12.55f, .7f, 1.1f, 1), C(8, 0, 1), 4.8f, false),
            new("boy's desk lamp", Fixture.DeskLamp, C(8, 9, 1), V(8.8f, .88f, 9.6f, 1), C(8, 6, 1), 4.4f, false),
            new("workshop light", Fixture.Industrial, new Cell(37, 23), new Vector3(37.5f, 3.1f, 23f), new Cell(34, 24), 6f, false),
        };

        // ---- mission content slots ---------------------------------------------------------------------------

        public sealed record Slot(Cell Cell, Vector3 At, float Yaw, string Where);
        /// <summary>Surfaces where a keepsake can stand.</summary>
        public static readonly Slot[] KeepsakeSlots =
        {
            new(C(2, 2), V(2.3f, .52f, 2.35f), 200, "on the coffee table"), new(C(9, 4), V(8.75f, 1.18f, 4.62f), 180, "on the painted cabinet"), new(C(1, 9), V(1.75f, .79f, 9.3f), 170, "on the desk"),
            new(C(10, 6), V(10.2f, .96f, 6.9f), 180, "on the kitchen table"), new(C(6, 9), V(5.55f, .93f, 9.5f), 120, "on the utility counter"), new(C(3, 0, 1), V(2.0f, 1.09f, .6f, 1), 10, "on the dresser"),
            new(C(0, 9, 1), V(.35f, 1.13f, 9.55f, 1), 150, "on the toy shelf"), new(C(9, 9, 1), V(9.25f, .88f, 9.5f, 1), 180, "on the school desk"), new(C(8, 4, 1), V(8.5f, .7f, 4.6f, 1), 160, "on the nightstand"),
            new(new Cell(39, 25), new Vector3(39.6f, .85f, 25.9f), 200, "on the workbench"), new(new Cell(14, 29), new Vector3(14.4f, .75f, 29.2f), 90, "on the picnic table"),
        };

        public sealed record WallMark(Cell Cell, Vector3 At, Vector3 Normal);
        public static readonly WallMark[] SigilSpots =
        {
            new(C(5, 4), V(5.08f, 1.5f, 4.3f), Vector3.right), new(C(7, 9), V(7.1f, 1.5f, 9.92f), Vector3.back), new(C(3, 5), V(3.4f, 1.5f, 5.08f), Vector3.forward), new(C(8, 6), V(8.08f, 1.5f, 6.4f), Vector3.right),
            new(C(5, 7, 1), V(5.08f, 1.5f, 7.45f, 1), Vector3.right), new(C(3, 4, 1), V(3.6f, 1.5f, 4.92f, 1), Vector3.back), new(C(8, 2, 1), V(8.08f, 1.5f, 2.9f, 1), Vector3.right), new(C(9, 5, 1), V(9.6f, 1.5f, 5.08f, 1), Vector3.forward),
            new(new Cell(40, 20), new Vector3(40.92f, 1.5f, 20.4f), Vector3.left), new(new Cell(18, 25), new Vector3(18.3f, 1.6f, 25.1f), Vector3.forward),
        };

        /// <summary>Where the family tried salt, iron and flame against it, in element order.</summary>
        public static readonly Slot[] TraceSites =
        {
            new(C(12, 7), V(12.45f, .012f, 7.5f), 90, "kitchen threshold"), new(new Cell(36, 25), new Vector3(36.2f, .86f, 25.85f), 0, "workbench"), new(C(10, 1), V(10.5f, .89f, 2.0f), 0, "dining table"),
        };
        public sealed record NoteSpec(string Id, Cell Cell, Vector3 At, Vector3 Normal, float Yaw, string Title, string Text);
        public static readonly NoteSpec[] Notes =
        {
            new("note_fridge", C(8, 8), V(8.78f, 1.35f, 8.5f), Vector3.right, 0, "Note on the refrigerator", "\"You can't throw a guest out. You sit it down with what it brought, and you refuse it. Three times, then once more.\""),
            new("note_diary", C(1, 3, 1), V(.62f, .635f, 3.55f, 1), Vector3.up, 70, "Page from a diary", "\"She set five again. Nobody laughed. It does not move when we all look at it. So we take turns.\""),
            new("note_radio", C(1, 8), V(1.25f, .80f, 8.95f), Vector3.up, 190, "Radio log", "\"Carrier every 23 minutes, eleven pulses. The kitchen bell rang back. Same count.\" It comes when it is called."),
            new("child_drawing", C(1, 6, 1), V(.08f, 1.35f, 6.2f, 1), Vector3.right, 0, "Child's drawing", "Four people in crayon and a fifth, much too tall, with no face. The four are holding hands. Nobody is holding the fifth's."),
        };
        public sealed record HideSpec(Cell Cell, string Name);
        public static readonly HideSpec[] Hides = { new(C(4, 0, 1), "wardrobe"), new(C(12, 9, 1), "under the bed"), new(C(5, 8), "utility cupboard"), new(new Cell(35, 25), "behind the covered car"), new(new Cell(4, 29), "behind the bean rows") };

        public static readonly Cell[] Starts = { new(21, 6), new(23, 6), new(22, 7), new(24, 7) };

        // ---- M002: occupants, entities, caches -------------------------------------------------------------------

        /// <summary>Where the occupant waits to greet the team, on the porch in front of the door.</summary>
        public static readonly Cell Doorstep = new(HX + 6, HZ - 1), Hallway = C(6, 2);
        /// <summary>Where the dead stand and watch the house before they come for anyone.</summary>
        public static readonly Cell GraveSide = new(25, 33);
        /// <summary>Two places a coffin fits: the workshop behind the car, and the guest room upstairs. Cells it covers, then its centre and yaw.</summary>
        public static readonly (Cell[] cells, Vector3 at, float yaw, char room)[] CoffinSites =
        {
            (new[] { new Cell(36, 24), new Cell(37, 24) }, new Vector3(37.0f, .05f, 24.55f), 90, 'W'),
            (new[] { C(10, 0, 1), C(10, 1, 1) }, V(10.55f, 0, 1.3f, 1), 0, 'G'),
        };
        public sealed record CacheSpec(string Name, string Model, Cell Cell, Vector3 At, float Yaw, string Where);
        public static readonly CacheSpec[] Caches =
        {
            new("Locked trunk", "treasure_chest", C(2, 7), V(2.55f, 0, 7.05f), 180, "in the study"),
            new("Blanket chest", "treasure_chest", C(3, 1, 1), V(3.35f, 0, 1.55f, 1), 270, "in the main bedroom"),
            new("Army crate", "wooden_military_crate", new Cell(39, 20), new Vector3(39.4f, .05f, 20.15f), 180, "in the workshop"),
            new("Old suitcase", "vintage_suitcase", C(12, 6, 1), V(12.45f, 0, 6.4f, 1), 270, "in the boy's room"),
        };
        /// <summary>Open ground where something was killed and left.</summary>
        public static readonly Cell[] Remains = { new(6, 25), new(30, 31), new(41, 29), new(11, 21) };
        public static readonly Vector3 BloodVials = V(11.35f, .93f, 9.55f);
        public static readonly Cell BloodVialsCell = C(11, 9);
        /// <summary>Rooms with somewhere for a ghost to stand, and their centres.</summary>
        public static readonly Cell[] HauntRooms = { C(2, 7, 1), C(10, 7, 1), C(2, 2, 1), C(10, 2, 1), C(2, 2), C(2, 7), C(10, 2) };
        /// <summary>Where an occupant likes to be while the team works.</summary>
        public static readonly Cell[] Haunts = { C(10, 6), C(2, 2), C(10, 2), C(6, 3), C(9, 7), C(6, 6, 1) };
        public static readonly Cell[] GuestStarts = { C(10, 2, 1), C(2, 8, 1), C(2, 1, 1), C(3, 7), new(39, 21), C(6, 9, 1) };
        /// <summary>Steady electrical fields that have nothing to do with it.</summary>
        public static readonly (Cell cell, float strength, string name)[] Decoys = { (C(7, 8), 3.2f, "fuse box"), (C(1, 8), 2.4f, "radio set"), (C(4, 4), 2.2f, "television") };

        // ---- trees -------------------------------------------------------------------------------------------

        public static bool ClearGround(float x, float z)
        {
            if (z < 9 && x > 14 && x < 42) return false;                                                  // turning area
            if (x > HX - 5 && x < 43 && z > 8 && z < HZ + HouseD + 8) return false;                        // yard
            if (x > 1.5f && x < 15 && z > 24 && z < 38) return false;                                      // garden
            return z > 4;
        }
    }
}

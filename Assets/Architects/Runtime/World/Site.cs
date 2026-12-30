using System;
using System.Collections.Generic;
using Architects.Tactics;
using UnityEngine;

namespace Architects.World
{
    /// <summary>
    /// One property a team can be sent to: its floor plans, openings, furniture-dependent spots and the words that belong to it. Authored once in Sites*.cs
    /// and read by the rules, the view and the scene builder alike through <see cref="Layout"/>. X runs east, Z runs north, one cell is one metre.
    ///
    /// Every site shares one structural kit, so everything downstream works everywhere: a main building of one or two storeys, whatever lies under the ground, any number of
    /// straight stairs ('s' where you climb, the well 'v' above) and ladders between them, separate sheds, ground that may rise in benches, a road to the south, and doors[0] as the front door.
    /// </summary>
    public sealed class Site
    {
        public string Key, Place, Noun; public int HX, HZ; public string[] Ground, Upper; public int HouseW => Ground[0].Length; public int HouseD => Ground.Length;
        /// <summary>The plan below ground, north at the top, with its south-west corner at BX, BZ.</summary>
        public string[] Cellar; public int BX, BZ; public Layout.StairSpec[] Stairs = Array.Empty<Layout.StairSpec>(); public (string name, Cell a, Cell b)[] Ladders = Array.Empty<(string, Cell, Cell)>(); public Layout.ShedSpec[] Sheds = Array.Empty<Layout.ShedSpec>(); public Func<int, int, float> Rise;
        public RectInt Porch, Plot, Water, Extraction; public string PlotName; public int StepsFrom, StepsTo; public bool PorchRail = true;
        public Dictionary<char, string> Names; public Func<Cell, string> Outside; public (int x, int z, int l, int dir)[] Arches; public Func<int, int, int, bool> Fence;
        public Layout.DoorSpec[] Doors; public Layout.WindowSpec[] Windows; public Layout.LampSpec[] Lamps;
        public Layout.Slot[] KeepsakeSlots; public Layout.WallMark[] SigilSpots; public Layout.NoteSpec[] Notes = Array.Empty<Layout.NoteSpec>(); public Layout.HideSpec[] Hides; public Layout.CacheSpec[] Caches; public Layout.CoffinSpec[] CoffinSites;
        /// <summary>Other ways a team can come in when nobody is waiting at the door; the van, and the way out, stay on the road.</summary>
        public (string how, Cell[] cells)[] Approaches = Array.Empty<(string, Cell[])>(); /// <summary>Doors that may turn out to be nailed shut. Whatever is behind them always has another way in.</summary>
        public string[] MayBeShut = Array.Empty<string>(); /// <summary>The fuse box: with the mains out, no lamp works until somebody has been here.</summary>
        public Layout.WallMark Fuse; public Cell[] Starts, Remains, HauntRooms, Haunts; public Cell Doorstep, Hallway, GraveSide, TrailFrom;
        /// <summary>Rooms by what the rules use them for. Stone or tiled floors sound harder underfoot.</summary>
        /// <summary>Where a werewolf beds down: one of these each night.</summary>
        public (char room, int level, string hint)[] Lairs; public string TrailDoor, HardFloors = "KUBHW"; public (char room, int level)[] Nests; public char[] Wet, Stained, TrailTo; public char HostLair;
        /// <summary>Draws a floor plan from rectangles, later ones over earlier ones; anything untouched is nothing.</summary>
        public static string[] Plan(int w, int d, params (char c, int x, int z, int w, int d)[] rooms)
        {
            var rows = new char[d][]; for (int i = 0; i < d; i++) { rows[i] = new char[w]; Array.Fill(rows[i], ' '); } foreach (var r in rooms) for (int z = r.z; z < r.z + r.d; z++) for (int x = r.x; x < r.x + r.w; x++) rows[d - 1 - z][x] = r.c; return Array.ConvertAll(rows, r => new string(r));
        }
        // the ground around it, for the scene builder and the woods
        public Rect[] Clear, Trod; public Patch[] Gravel, Mud; public float Firs = .1f; public SiteStory Story;
        public readonly struct Patch { public readonly float X0, Z0, X1, Z1, Wobble, Soft; public Patch(float x0, float z0, float x1, float z1, float wobble, float soft) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Wobble = wobble; Soft = soft; } }
    }

    /// <summary>The words that belong to a place: who lives there, what the neighbours saw, what is said at the door. {0} is the family name.</summary>
    public sealed class SiteStory
    {
        public string Title, Widow, Nobody, Unlatched, Mind; public (string name, string line) Man, Woman, Guest; public string[] Small, WolfTells; public Dictionary<EntityKind, string[]> Witness;
    }
}

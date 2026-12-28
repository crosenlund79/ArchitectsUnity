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
    /// Every site shares one structural kit, so everything downstream works everywhere: a main building of one or two storeys with a straight stair
    /// ('s' on the ground floor, the well 'v' above it) from a room 'H' up to a room 'N', an annex 'W' of its own, a road to the south, and doors[0] as the front door.
    /// </summary>
    public sealed class Site
    {
        public string Key, Place, Noun; public int HX, HZ; public string[] Ground, Upper; public int HouseW => Ground[0].Length; public int HouseD => Ground.Length;
        public RectInt Annex, Porch, Plot, Water, Extraction; public string PlotName; public int StepsFrom, StepsTo; public bool PorchRail = true; public Cell StairFoot;
        public Cell StairTop => new(StairFoot.X, StairFoot.Z + 5); public Cell StairExit => new(StairFoot.X, StairFoot.Z + 6, 1);
        public Dictionary<char, string> Names; public Func<Cell, string> Outside; public (int x, int z, int l, int dir)[] Arches; public Func<int, int, int, bool> Fence;
        public Layout.DoorSpec[] Doors; public Layout.WindowSpec[] Windows; public Layout.LampSpec[] Lamps;
        public Layout.Slot[] KeepsakeSlots; public Layout.WallMark[] SigilSpots; public Layout.NoteSpec[] Notes = Array.Empty<Layout.NoteSpec>(); public Layout.HideSpec[] Hides; public Layout.CacheSpec[] Caches; public Layout.CoffinSpec[] CoffinSites;
        public Cell[] Starts, Remains, HauntRooms, Haunts; public Cell Doorstep, Hallway, GraveSide, TrailFrom;
        /// <summary>Rooms by what the rules use them for. Stone or tiled floors sound harder underfoot.</summary>
        public string LairHint, TrailDoor, HardFloors = "KUBHW"; public (char room, int level)[] Nests; public char[] Wet, Stained, TrailTo; public char HostLair;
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

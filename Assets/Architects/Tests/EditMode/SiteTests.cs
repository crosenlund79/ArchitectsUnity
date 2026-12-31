using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;

namespace Architects.Tests
{
    /// <summary>Every property is playable: everything the rules can place there is reachable, and a night can be played through on it.</summary>
    public sealed class SiteTests
    {
        static readonly string[] Keys = { "Farmhouse", "Chapel", "Mill", "Hospital", "Transmitter", "Quarry", "Motel", "Estate" };
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        public static MapData Data(string key) => AssetDatabase.LoadAssetAtPath<MapData>($"Assets/Architects/Settings/{key}Map.asset");
        public static Mission New(string key, int seed, EntityKind? kind = null, int team = 4) => new(Cfg(), Data(key), Setup.Quick(Case.Make(seed, kind, Sites.Get(key)), Profile.Fresh(), team));
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void EveryPlaceTheRulesUseIsReachable([ValueSource(nameof(Keys))] string key)
        {
            Assert.IsNotNull(Data(key), "the scene builder has not measured this site"); var m = New(key, 1); var h = m.Hunters[0]; var f = m.Map.Reach(h.Cell, 999); var bad = new List<string>();
            void Check(string what, Cell c) { if (!f.Cost.Keys.Any(k => { h.Cell = k; return m.Near(h, c); })) bad.Add($"{what} {c.X - Layout.HX},{c.Z - Layout.HZ},{c.L}"); }
            foreach (var s in Layout.KeepsakeSlots) Check(s.Where, s.Cell); foreach (var s in Layout.SigilSpots) Check("wall mark", s.Cell); foreach (var c in Layout.Caches) Check(c.Name, c.Cell); foreach (var s in Layout.CoffinSites) foreach (var c in s.cells) Check("coffin", c);
            foreach (var l in Layout.Lamps) Check(l.Name, l.Switch); foreach (var x in Layout.Hides) Check(x.Name, x.Cell); foreach (var r in Layout.Remains) Check("remains", r); foreach (var s in Layout.Starts) Check("start", s); Check("grave side", Layout.GraveSide); Check("trail", Layout.Site.TrailFrom);
            foreach (var c in Layout.HauntRooms.Concat(Layout.Haunts)) if (!f.Cost.Keys.Any(k => k.L == c.L && k.Flat(c) < 2 && m.Map.RoomOf(k) == m.Map.RoomOf(c))) bad.Add($"haunt {c.X - Layout.HX},{c.Z - Layout.HZ},{c.L}");
            foreach (var d in Layout.Doors) { Check(d.Name, d.A); Check(d.Name + " (far side)", new Cell(d.A.X + d.Dx, d.A.Z + d.Dz, d.A.L)); }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test] public void NothingSetDownClosesAPocket([ValueSource(nameof(Keys))] string key)
        {
            var bad = new HashSet<string>();
            for (int seed = 1; seed <= 25; seed++)
            {
                var m = New(key, seed, EntityKind.Vampire); var h = m.Hunters[0]; foreach (var d in m.Map.Doors) d.Open = true; var f = m.Map.Reach(h.Cell, 9999).Cost;
                for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { var c = new Cell(x, z, l); if (m.Map.Walkable(c) && !f.ContainsKey(c)) bad.Add($"pocket {c}"); }
                foreach (var (what, at) in m.Evidence.Where(e => !e.OnOccupant).Select(e => (e.Kind.ToString(), e.Cell)).Concat(m.Caches.Select(c => (c.Name, c.Cell)))) if (!f.Keys.Any(k => { h.Cell = k; return m.Near(h, at); })) bad.Add($"{what} {at} on seed {seed}");
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test] public void RoomsTheRulesNameExist([ValueSource(nameof(Keys))] string key)
        {
            Layout.Use(Sites.Get(key)); var s = Layout.Site; var rooms = new HashSet<(char, int)>(); for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) rooms.Add((Layout.RoomAt(x, z, l), l));
            foreach (var n in s.Nests) Assert.Contains(n, rooms.ToList()); foreach (var c in s.Wet.Concat(s.Stained).Concat(s.TrailTo)) Assert.IsTrue(rooms.Contains((c, 0)), $"{key} has no ground floor room {c}"); Assert.IsTrue(rooms.Any(r => r.Item1 == s.HostLair)); foreach (var (r, l, _) in s.Lairs) Assert.IsTrue(rooms.Contains((r, l)), $"{key} has no lair {r}");
            foreach (var (r, _) in rooms) if (r is not (' ' or '.' or 'v')) Assert.IsTrue(s.Names.ContainsKey(r), $"{key}: room {r} has no name"); Assert.AreEqual(0, s.Doors[0].A.L); foreach (EntityKind k in System.Enum.GetValues(typeof(EntityKind))) Assert.GreaterOrEqual(s.Story.Witness[k].Length, 3);
        }

        [Test] public void ANightCanBePlayedThere([Values("Chapel", "Mill", "Hospital", "Transmitter", "Quarry", "Motel", "Estate")] string key, [Values] EntityKind kind)
        {
            for (int seed = 11; seed <= 12; seed++) { var m = New(key, seed, kind); new Bot(m).Play(60); Assert.IsTrue(m.Over || m.Turn > 5, $"{key} {kind} {seed} stalled on turn {m.Turn}"); Assert.Greater(m.EvidenceCount.found + m.Findings.Count, 0, $"{key} {kind} {seed}: nothing was ever read or tested"); }
        }
    }
}

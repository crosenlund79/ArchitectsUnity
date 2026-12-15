using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    public sealed class MissionTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static MapData Data() => AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset");
        static Mission New(int seed, EntityKind? kind = null, int team = 4) { var c = Case.Make(seed, kind); var s = Setup.Quick(c, Profile.Fresh()); s.Team.RemoveRange(team, s.Team.Count - team); return new Mission(Cfg(), Data(), s); }
        static void Put(Mission m, Hunter h, Cell c, float yaw) { h.Cell = c; h.Facing = yaw; m.RelightTorches(); }
        static void LightsOn(Mission m) { foreach (var p in m.Map.Lamps) p.On = true; m.Map.RelightLamps(); }

        [Test] public void EverySlotSpotAndCacheIsReachable()
        {
            var m = New(1); var f = m.Map.Reach(m.Hunters[0].Cell, 999); var bad = new List<string>();
            void Check(string what, Cell c) { if (!f.Cost.Keys.Any(k => { m.Hunters[0].Cell = k; return m.Near(m.Hunters[0], c); })) bad.Add($"{what} {c}"); }
            foreach (var s in Layout.KeepsakeSlots) Check(s.Where, s.Cell); foreach (var s in Layout.SigilSpots) Check("wall mark", s.Cell); foreach (var c in Layout.Caches) Check(c.Name, c.Cell); foreach (var s in Layout.CoffinSites) Check("coffin", s.cells[0]);
            foreach (var l in Layout.Lamps) Check(l.Name, l.Switch); foreach (var h in Layout.Hides) Check(h.Name, h.Cell); foreach (var r in Layout.Remains) Check("remains", r);
            foreach (var c in Layout.HauntRooms.Concat(Layout.Haunts)) if (!f.Cost.Keys.Any(k => k.L == c.L && k.Flat(c) < 2 && m.Map.RoomOf(k) == m.Map.RoomOf(c))) bad.Add("haunt " + c);
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test] public void WalkingSpendsStrideAndKeepsTheRest()
        {
            var m = New(2); m.Arrive(); var h = m.Hunters[0]; var f = m.ReachOf(h); var to = f.Cost.First(k => k.Value is > 3 and < 5 && !m.Occupied(k.Key)).Key; Assert.IsTrue(m.Move(h, to));
            Assert.AreEqual(m.Cfg.ActionPoints - 1, h.Ap); Assert.Greater(h.Stride, .9f); Assert.AreEqual(0, m.MoveCost(h, h.Stride));
        }

        [Test] public void ResearchNarrowsButNeverRulesOutTheTruth()
        {
            for (int s = 1; s < 60; s++) { var c = Case.Make(s); c.ResearchBudget = 9; foreach (var l in c.Leads) c.Investigate(l); Assert.AreEqual(Catalog.Bit(c.Truth), c.Candidates, $"case {s}"); Assert.Contains(c.Truth, c.Suspects); }
            var d = Case.Make(5); foreach (var l in d.Leads) d.Investigate(l); Assert.AreEqual(2, d.Leads.Count(l => l.Done), "research is limited");
        }

        [Test] public void EvidenceIsReadOnlyByTheRightExpertise()
        {
            var m = New(3, EntityKind.Werewolf); m.Arrive(); LightsOn(m); var fur = m.Evidence.First(e => e.Kind == EvidenceKind.Fur);
            var ruth = m.Hunters.First(h => h.Who.Skill == Expertise.Physician); var tomas = m.Hunters.First(h => h.Who.Skill == Expertise.Naturalist);
            foreach (var o in m.Hunters) Put(m, o, Layout.Starts[o.Id], 0);
            var near = m.Map.Reach(fur.Cell, 3).Cost.Keys.First(c => c != fur.Cell && c.Flat(fur.Cell) >= 1 && m.Map.Sight(c, fur.Cell) && !m.Occupied(c));
            Put(m, ruth, near, Mathf.Atan2(fur.Cell.X - near.X, fur.Cell.Z - near.Z) * Mathf.Rad2Deg); m.Face(ruth, ruth.Facing); Assert.IsFalse(fur.Found, "a physician cannot read fur"); Assert.IsTrue(fur.Hinted, "but says someone else could");
            ruth.Cell = Layout.Starts[0]; Put(m, tomas, near, ruth.Facing); m.Face(tomas, tomas.Facing); Assert.IsTrue(fur.Found, "the naturalist reads it without being told");
            Assert.AreEqual(0, m.Hunters.Sum(h => m.Cfg.ActionPoints - h.Ap), "reading evidence costs nothing");
        }

        [Test] public void IdentificationDoesNotProvokeHostility()
        {
            var m = New(4, EntityKind.Vampire); m.Arrive(); foreach (var e in m.Evidence.Where(x => !x.OnOccupant)) { var by = m.Hunters[0]; typeof(Mission).GetMethod("Found", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(m, new object[] { e, by }); }
            Assert.AreEqual(EntityKind.Vampire, m.Identified); Assert.IsFalse(m.Entity.Hostile); Assert.Less(m.Aggression, 100);
        }

        [Test] public void LargerTeamsWearOnItFaster()
        {
            float After(int n) { var m = New(5, EntityKind.Ghost, n); m.Arrive(); foreach (var h in m.Hunters) h.TorchOn = false; for (int t = 0; t < 4; t++) m.EndTurn(); return m.Aggression; }
            Assert.Greater(After(4), After(2) + 3);
        }

        [Test] public void TooMuchAggressionMakesItStrikeEarly()
        {
            var m = New(6, EntityKind.Werewolf); m.Arrive(); var h = m.Hunters[1]; Put(m, h, m.Map.Reach(Layout.Hallway, 4).Cost.Keys.First(c => !m.Occupied(c) && !m.Map.Outdoors(c)), 0); m.Aggression = 92; h.Ap = 3; var p = m.Options(h).First(i => i.Key == "provoke"); Assert.IsTrue(p.Ok, p.Why); p.Do();
            Assert.IsTrue(m.Entity.Hostile); Assert.IsTrue(m.Entity.Revealed); Assert.AreEqual(EntityKind.Werewolf, m.Identified);
        }

        [Test] public void ExorcismLoosensTheGripVerseByVerse()
        {
            var m = New(7, EntityKind.Possession); m.Arrive(); LightsOn(m); var h = m.Hunters.First(x => x.Find(ItemKind.RiteBook) != null); var o = m.Occupant;
            var spot = m.Map.Reach(o.Cell, 4).Cost.Keys.First(c => c.Flat(o.Cell) is > 1.5f and < 4 && m.Map.Sight(c, o.Cell) && !m.Occupied(c)); Put(m, h, spot, Mathf.Atan2(o.Cell.X - spot.X, o.Cell.Z - spot.Z) * Mathf.Rad2Deg);
            int before = m.Entity.Attachment; for (int i = 0; i < 6 && !m.Entity.Neutralized; i++) { h.Ap = 3; h.ChantTurn = -1; var c = m.Options(h).First(x => x.Key.StartsWith("chant:")); Assert.IsTrue(c.Ok, c.Why); c.Do(); }
            Assert.IsTrue(m.Entity.Hostile || m.Entity.Neutralized); Assert.Less(m.Entity.Attachment, before);
        }

        [Test] public void RarityImprovesOnlyItsOwnCountermeasure()
        {
            Assert.Less(Catalog.RevolverEvade(Rarity.Legendary), Catalog.RevolverEvade(Rarity.Common)); Assert.Less(Catalog.StakeDeflect(Rarity.Epic), Catalog.StakeDeflect(Rarity.Common));
            Assert.Greater(Catalog.VersePower(Rarity.Rare), Catalog.VersePower(Rarity.Common)); Assert.Less(Catalog.ScanRadius(Rarity.Rare), Catalog.ScanRadius(Rarity.Common)); Assert.Greater(Catalog.CameraBase(Rarity.Uncommon), Catalog.CameraBase(Rarity.Common));
            var p = Profile.Fresh(); int funds = p.Funds; Assert.IsTrue(p.Buy(ItemKind.SilverRevolver, Rarity.Uncommon, out _)); Assert.Less(p.Funds, funds); Assert.IsFalse(p.Buy(ItemKind.CaptureCamera, Rarity.Legendary, out var why)); Assert.IsNotNull(why);
        }

        [Test] public void SameCaseSamePlay()
        {
            string Run() { var m = New(77); new Bot(m).Play(14); return m.Case.Truth + "" + m.Entity.Cell + string.Join(",", m.Hunters.Select(h => h.Cell + "" + h.Hp)) + m.Aggression + m.Outcome; }
            Assert.AreEqual(Run(), Run());
        }

        /// <summary>The bot plays whole cases of each entity: every one must be winnable with common equipment.</summary>
        [Test] public void EveryEntityCanBeNeutralisedWithCommonEquipment([Values] EntityKind kind)
        {
            var r = new List<(Outcome o, int turns, int lost, int wounds, int downs, bool id)>();
            for (int s = 300; s < 316; s++) { var m = New(s, kind); var b = new Bot(m); b.Play(45); r.Add((m.Outcome, m.Turn, m.Hunters.Count(h => h.State == Condition.Lost), b.Wounds, b.Downs, m.Identified == kind)); }
            Debug.Log($"CASES {kind}: " + string.Join(" ", r.GroupBy(x => x.o).Select(g => $"{g.Key}:{g.Count()}")) + $" identified {r.Count(x => x.id)} turns {r.Average(x => x.turns):0.0} lost {r.Average(x => x.lost):0.0} wounds {r.Average(x => x.wounds):0.0} downs {r.Average(x => x.downs):0.0} | " + string.Join(" ", r.Select(x => $"{x.o.ToString()[0]}{x.turns}/{x.lost}")));
            Assert.GreaterOrEqual(r.Count(x => x.o == Outcome.Neutralized), 6, "a competent player should usually close the case");
        }
    }
}

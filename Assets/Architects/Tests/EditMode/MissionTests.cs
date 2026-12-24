using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    public sealed partial class MissionTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static MapData Data() => AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset");
        static Mission New(int seed, EntityKind? kind = null, int team = 4) { var c = Case.Make(seed, kind); var s = Setup.Quick(c, Profile.Fresh(), team); return new Mission(Cfg(), Data(), s); }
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

        // ---- M003: openings, plans and the answers to them -------------------------------------------------------

        /// <summary>A hostile werewolf or vampire in the lit living room, with the team placed by hand.</summary>
        static Mission Fight(EntityKind kind, int seed = 41)
        {
            var m = New(seed, kind); m.Arrive(); LightsOn(m); var room = Layout.Hallway; m.Occupant.Cell = m.Entity.Cell = room; foreach (var h in m.Hunters) h.Ap = 3;
            var near = m.Map.Reach(room, 4).Cost.Keys.Where(c => c.L == room.L && c.Flat(room) is > 1.6f and < 4 && m.Map.Sight(c, room) && !TacticalMap.IsStair(c)).OrderBy(c => c.Flat(room)).ToList();
            for (int i = 0; i < m.Hunters.Count; i++) Put(m, m.Hunters[i], near[i * 2], UnityEngine.Mathf.Atan2(room.X - near[i * 2].X, room.Z - near[i * 2].Z) * 57.3f);
            m.Options(m.Hunters[0]).First(i => i.Key == "confront").Do(); foreach (var h in m.Hunters) h.Ap = 3; foreach (Status x in System.Enum.GetValues(typeof(Status))) m.Entity.Guard(x, false); return m;
        }
        static Interaction Opt(Mission m, Hunter h, string key) => m.Options(h).FirstOrDefault(i => i.Key.StartsWith(key));
        static Hunter Armed(Mission m, ItemKind k) => m.Hunters.First(h => h.Find(k) != null);

        [Test] public void AHitWithoutEnoughOpeningsOnlyWounds()
        {
            int wounded = 0;
            for (int s = 41; s < 61; s++) { var m = Fight(EntityKind.Werewolf, s); if (m.OpeningCount() >= m.OpeningsNeeded) continue; Assert.IsTrue(m.Entity.Hostile); Opt(m, Armed(m, ItemKind.SilverRevolver), Key(m, ItemKind.SilverRevolver)).Do(); Assert.IsFalse(m.Entity.Neutralized, "seed " + s); if (m.Entity.Marked) wounded++; }
            Assert.Greater(wounded, 2, "some shots must land");
        }

        [Test] public void EnoughOpeningsLetAHitFinishIt()
        {
            int done = 0; for (int s = 41; s < 61; s++) { var m = Fight(EntityKind.Werewolf, s); m.Entity.Marked = m.Entity.Blinded = true; m.Entity.Put(Status.Staggered); Opt(m, Armed(m, ItemKind.SilverRevolver), Key(m, ItemKind.SilverRevolver)).Do(); if (m.Entity.Neutralized) done++; }
            Assert.Greater(done, 8);
        }

        [Test] public void BlindingIsAnOpeningForTheWholeTeamUntilItHasMoved()
        {
            var m = Fight(EntityKind.Werewolf); var by = m.Hunters.First(h => h.Torch); int before = m.OpeningCount(); Opt(m, by, "blind").Do();
            Assert.AreEqual(before + 1, m.OpeningCount()); m.EndTurn(); Assert.IsFalse(m.Entity.Blinded);
        }

        [Test] public void AWoundedWolfAvoidsARaisedGunAndHealsIfLeftAlone()
        {
            var m = Fight(EntityKind.Werewolf, 43); m.Entity.Marked = true; m.Entity.Plan = Plan.Attack; var gun = Armed(m, ItemKind.SilverRevolver); int hp = m.Hunters.Sum(h => h.Hp);
            gun.Ready = ItemKind.SilverRevolver; m.EndTurn(); if (m.Entity.Plan == Plan.Stalk || m.Entity.Circled > 0) Assert.AreEqual(hp, m.Hunters.Sum(h => h.Hp), "it must not attack into the gun");
            for (int i = 0; i < 8 && m.Entity.Marked && !m.Over; i++) { foreach (var h in m.Hunters) if (h.Find(ItemKind.SilverRevolver) != null) { h.Facing += 180; h.Ready = ItemKind.SilverRevolver; } m.EndTurn(); }
            Assert.IsFalse(m.Entity.Marked && !m.Entity.Neutralized && m.Hunters.All(h => h.Active), "waiting must not keep the wound open for ever");
        }

        [Test] public void HoldingTheStairsMeansTakingTheHit()
        {
            var m = Fight(EntityKind.Werewolf); m.Entity.Cell = new Cell(21, 19, 1); var on = m.Hunters[1]; Put(m, on, new Cell(22, 19), 0); foreach (var h in m.Hunters) if (h != on) Put(m, h, Layout.Starts[h.Id], 0);
            m.Entity.Plan = Plan.Attack; m.Entity.Prey = 0; m.EndTurn(); Assert.Less(on.Hp, m.Cfg.Health);
        }

        [Test] public void ABracedDoorHoldsOnceAndThenGivesWay()
        {
            var m = Fight(EntityKind.Werewolf); var d = m.Map.Doors.First(x => x.Name == "bathroom door"); var by = m.Hunters[0]; foreach (var h in m.Hunters.Skip(1)) Put(m, h, Layout.Starts[h.Id], 0); foreach (var x in m.Map.Doors) x.Open = false;
            for (int slam = 1; slam <= 2; slam++)
            {
                m.Entity.Cell = new Cell(21, 20, 1); Put(m, by, new Cell(21, 23, 1), 0); by.Ap = 3; Opt(m, by, "brace:" + d.Id).Do(); Assert.AreEqual(d, by.Braced);
                m.Entity.Marked = false; m.Entity.Plan = Plan.Attack; m.Entity.Prey = by.Id; m.EndTurn(); Assert.IsTrue(m.Entity.Lunged, "the slam is its attack, and an opening"); Assert.IsNull(by.Braced);
                Assert.AreEqual(slam == 2, d.Open); Assert.AreEqual(m.Cfg.Health - (slam - 1), by.Hp);
            }
        }

        [Test] public void DrawingItInDecidesWhomItGoesFor()
        {
            var m = Fight(EntityKind.Werewolf); foreach (var h in m.Hunters) { foreach (var o in m.Hunters) o.Ap = 3; if (m.Prey == h) continue; Opt(m, h, "draw").Do(); Assert.AreEqual(h, m.Prey); Assert.AreEqual(Plan.Attack, m.Entity.Plan); }
            var bait = m.Prey; m.EndTurn(); Assert.IsTrue(bait.Hp < m.Cfg.Health || m.Entity.Cell.Dist(bait.Cell) < 3, "it must actually come for the bait");
        }

        [Test] public void FeedingOnSomeoneAloneClosesTheStakeWound()
        {
            var m = Fight(EntityKind.Vampire); var bait = m.Hunters[0]; foreach (var h in m.Hunters.Skip(1)) Put(m, h, Layout.Starts[h.Id], 0);
            m.Entity.Marked = true; m.Entity.Plan = Plan.Attack; m.Entity.Prey = bait.Id; m.EndTurn(); Assert.Less(bait.Hp, m.Cfg.Health); Assert.IsFalse(m.Entity.Marked); Assert.AreEqual(Condition.Taken, bait.State);
        }

        [Test] public void AThreatIsAlwaysAnnounced([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Fight(kind); for (int i = 0; i < 6 && !m.Over && m.Entity.Hostile; i++) { Assert.AreNotEqual(Plan.None, m.Entity.Plan); Assert.IsNotEmpty(m.PlanLine); if (m.Entity.Plan == Plan.Attack) Assert.IsNotNull(m.Prey); m.EndTurn(); }
        }

        // ---- capture and rescue ------------------------------------------------------------------------------------

        /// <summary>The first investigator has been left alone and taken; the others are at the van.</summary>
        static Mission Taken(EntityKind kind, int seed = 41)
        {
            var m = Fight(kind, seed); foreach (var h in m.Hunters.Skip(1)) Put(m, h, Layout.Starts[h.Id], 0); m.Entity.Plan = Plan.Attack; m.Entity.Prey = 0; m.EndTurn(); Assert.AreEqual(m.Hunters[0], m.Captive, "someone alone is overpowered"); return m;
        }
        static void Beside(Mission m, params Hunter[] who) { foreach (var h in who) { var c = m.Map.Reach(m.Entity.Cell, 4).Cost.Keys.First(x => x != m.Entity.Cell && m.Map.Touching(x, m.Entity.Cell) && !m.Occupied(x)); Put(m, h, c, Mathf.Atan2(m.Entity.Cell.X - c.X, m.Entity.Cell.Z - c.Z) * 57.3f); } }

        [Test] public void ACaptiveIsAliveForOneWholeTurnAndThenLost([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Taken(kind); var c = m.Captive; Assert.AreEqual(Condition.Taken, c.State); Assert.GreaterOrEqual(c.Hp, 1); Assert.AreEqual(1, m.CaptiveTurns); Assert.AreEqual(m.Entity.Cell, c.Cell); StringAssert.Contains(c.Name, m.PlanLine); StringAssert.Contains(c.Name, m.Objective); Assert.AreEqual(0, m.Options(c).Count);
            foreach (var h in m.Hunters.Skip(1)) Assert.AreEqual(m.Cfg.ActionPoints, h.Ap, "the others have a complete turn"); m.Entity.Marked = true; m.EndTurn();
            Assert.AreEqual(Condition.Lost, c.State); Assert.IsNull(m.Captive); Assert.IsFalse(m.Entity.Marked, "its wounds close"); Assert.AreEqual(1, m.Entity.Fed);
        }

        [Test] public void SeizedInTheMiddleOfATurnStillLeavesAWholeOne()
        {
            var m = New(6, EntityKind.Werewolf); m.Arrive(); var o = m.Occupant; var h = m.Hunters[1]; Put(m, h, m.Map.Reach(o.Cell, 4).Cost.Keys.First(c => !m.Occupied(c) && c.Flat(o.Cell) > 1), 0); foreach (var x in m.Hunters) if (x != h) Put(m, x, Layout.Starts[x.Id], 0);
            m.Aggression = 92; h.Ap = 3; m.Options(h).First(i => i.Key == "provoke").Do(); if (m.Captive == null) Assert.Inconclusive("it did not reach anyone"); Assert.AreEqual(2, m.CaptiveTurns); m.EndTurn(); Assert.IsNotNull(m.Captive); Assert.AreEqual(1, m.CaptiveTurns);
        }

        [Test] public void TurningHostileInItsOwnTurnBuysNoExtraStrike()
        {
            var m = New(6, EntityKind.Werewolf); m.Arrive(); foreach (var h in m.Hunters) Put(m, h, m.Map.Reach(m.Occupant.Cell, 5).Cost.Keys.First(c => !m.Occupied(c)), 0); m.Aggression = 99.9f; m.EndTurn(); Assert.IsTrue(m.Entity.Hostile);
            int hp = m.Hunters.Sum(h => h.Hp); var taken = m.Captive; var who = m.Active.First(); m.Options(who).First(i => i.Key == "torch").Do(); Assert.AreEqual(hp, m.Hunters.Sum(h => h.Hp), "the player's turn is the player's"); Assert.AreEqual(taken, m.Captive);
        }

        [Test] public void TwoTogetherPullACaptiveFreeWithoutARoll([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Taken(kind); var c = m.Captive; foreach (var p in m.Map.Lamps) p.On = false; m.Map.RelightLamps(); var a = m.Hunters[1]; Beside(m, a); if (!m.Cornered) Assert.IsFalse(Opt(m, a, "pull").Ok, "one alone is not enough"); Beside(m, m.Hunters[2]); Opt(m, a, "pull").Do();
            Assert.AreEqual(Condition.Active, c.State); Assert.AreEqual(1, c.Ap); Assert.IsNull(m.Captive); Assert.AreEqual(Plan.Stalk, m.Entity.Plan, "it backs off, so the team can withdraw"); int hp = m.Hunters.Sum(h => h.Hp); m.EndTurn(); Assert.AreEqual(hp, m.Hunters.Sum(h => h.Hp));
        }

        [Test] public void BlindingOrLamplightLoosensItsHoldForOne()
        {
            var m = Taken(EntityKind.Werewolf); Beside(m, m.Hunters[1]); m.Entity.Blinded = true; var o = Opt(m, m.Hunters[1], "pull"); Assert.IsTrue(o.Ok, o.Why);
            m = Taken(EntityKind.Vampire); Beside(m, m.Hunters[1]); m.Entity.CoffinSealed = true; o = Opt(m, m.Hunters[1], "pull"); Assert.IsTrue(o.Ok, o.Why);
        }

        [Test] public void AHitMakesItDropTheCaptive()
        {
            int freed = 0; for (int s = 41; s < 56; s++) { var m = Taken(EntityKind.Werewolf, s); var c = m.Captive; var gun = Armed(m, ItemKind.SilverRevolver); if (gun == c) continue; LightsOn(m); Beside(m, gun); Opt(m, gun, Key(m, ItemKind.SilverRevolver)).Do(); if (m.Entity.Marked || m.Entity.Neutralized) { freed++; Assert.AreEqual(Condition.Active, c.State); Assert.IsNull(m.Captive); } else Assert.AreEqual(Condition.Taken, c.State); }
            Assert.Greater(freed, 2);
        }

        [Test] public void SomeoneStandingWithTheOthersIsHurtButNotTaken()
        {
            var m = Fight(EntityKind.Werewolf); m.Entity.Plan = Plan.Attack; var p = m.Hunters[0]; m.Entity.Prey = 0; m.EndTurn(); Assert.IsNull(m.Captive); Assert.IsTrue(m.Hunters.All(h => h.Active));
        }

        [Test] public void EnoughOpeningsUpCloseIsCertain()
        {
            for (int s = 41; s < 53; s++) { var m = Fight(EntityKind.Werewolf, s); m.Entity.Marked = m.Entity.Blinded = true; m.Entity.Put(Status.Staggered); var gun = Armed(m, ItemKind.SilverRevolver); if (gun.Cell.Dist(m.Entity.Cell) > m.Cfg.SureRange || m.CannotTarget(gun, gun.Find(ItemKind.SilverRevolver)) != null) continue; Opt(m, gun, Key(m, ItemKind.SilverRevolver)).Do(); Assert.IsTrue(m.Entity.Neutralized, "seed " + s); }
        }

        [Test] public void SameCaseSamePlay()
        {
            string Run() { var m = New(77); new Bot(m).Play(14); return m.Case.Truth + "" + m.Entity.Cell + string.Join(",", m.Hunters.Select(h => h.Cell + "" + h.Hp)) + m.Aggression + m.Outcome; }
            Assert.AreEqual(Run(), Run());
        }

        /// <summary>The bot plays whole cases of each entity: every one must be winnable with common equipment.</summary>
        [Test] public void EveryEntityCanBeNeutralisedWithCommonEquipment([Values] EntityKind kind, [Values(2, 3, 4)] int team)
        {
            var r = new List<(Outcome o, int turns, int lost, int wounds, int downs, bool id)>();
            for (int s = 300; s < 306; s++) { var m = New(s, kind, team); var b = new Bot(m); b.Play(45); r.Add((m.Outcome, m.Turn, m.Hunters.Count(h => h.State == Condition.Lost), b.Wounds, b.Downs, m.Identified == kind)); }
            Debug.Log($"CASES {kind} team {team}: " + string.Join(" ", r.GroupBy(x => x.o).Select(g => $"{g.Key}:{g.Count()}")) + $" identified {r.Count(x => x.id)} turns {r.Average(x => x.turns):0.0} lost {r.Average(x => x.lost):0.0} wounds {r.Average(x => x.wounds):0.0} downs {r.Average(x => x.downs):0.0} | " + string.Join(" ", r.Select(x => $"{x.o.ToString()[0]}{x.turns}/{x.lost}")));
            Assert.GreaterOrEqual(r.Count(x => x.o == Outcome.Neutralized), 3, "a competent player should usually close the case");
        }
    }
}

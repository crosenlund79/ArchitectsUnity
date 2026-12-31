using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    /// <summary>M007: assignments, circumstances, going unseen, and bracing.</summary>
    public sealed class AssignmentTests
    {
        static readonly string[] Keys = { "Farmhouse", "Chapel", "Mill", "Hospital", "Transmitter", "Quarry", "Motel", "Estate" };
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static Mission New(Aim aim, string key = "Farmhouse", int seed = 5, EntityKind? kind = null, int team = 3, System.Action<Setup> more = null) { var s = Setup.Quick(Case.Make(seed, kind, Sites.Get(key)), Profile.Fresh(), team); s.Aim = aim; more?.Invoke(s); return new Mission(Cfg(), SiteTests.Data(key), s); }
        static Interaction Opt(Mission m, Hunter h, string key) => m.Options(h).First(o => o.Key == key);
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void EveryAssignmentCanBeSetUpEverywhere([ValueSource(nameof(Keys))] string key)
        {
            foreach (var aim in Aims.All) for (int seed = 1; seed <= 6; seed++)
            {
                var kind = aim == Aim.Anchor ? EntityKind.Revenant : (EntityKind)(seed % 5); var m = New(aim, key, seed, kind, aim == Aim.Recon ? 1 + seed % 2 : 3); string at = $"{key} {aim} {kind} {seed}"; var reach = m.Map.Reach(m.Hunters[0].Cell, 9999).Cost;
                Assert.AreEqual(m.Hunters.Count, m.Hunters.Select(h => h.Cell).Distinct().Count(), at); foreach (var h in m.Hunters) Assert.IsTrue(m.Map.Walkable(h.Cell), at + " start"); Assert.IsTrue(reach.Keys.Any(m.CanLeaveAt), at + ": no way out");
                if (aim is Aim.Rescue or Aim.Protect) Assert.IsTrue(reach.ContainsKey(m.Guest.Cell), at + " guest"); if (aim == Aim.Recover) { var h = m.Hunters[0]; var was = h.Cell; Assert.IsTrue(reach.Keys.Any(c => { h.Cell = c; return m.Near(h, m.Relic.Cell); }), $"{at} relic {m.Relic.Cell}"); h.Cell = was; }
                foreach (var d in m.Map.Doors) if (d.Nailed) Assert.IsTrue(reach.Keys.Any(c => m.Map.Touching(c, d.A) || c == d.B), at + " boarded"); Assert.IsTrue(m.Goals.Count(g => g.Primary) == 1 && m.Goals.All(g => !g.Done), at); m.Arrive(); Assert.IsNotEmpty(m.Objective);
            }
        }

        [Test] public void TheSameSeedIsTheSameNight()
        {
            for (int s = 1; s < 8; s++) { string Night() { var m = New(Aim.Rescue, "Mill", s); return m.Guest.Cell + string.Join("|", m.Circumstances) + string.Join(",", m.Hunters.Select(h => h.Cell)) + string.Join(",", m.Map.Doors.Select(d => d.Open + "" + d.Nailed)) + string.Join(",", m.Evidence.Select(e => e.Cell)); } Assert.AreEqual(Night(), Night()); }
            var all = Enumerable.Range(1, 30).Select(s => New(Aim.Neutralize, "Mill", s)).ToList(); Assert.IsTrue(all.Any(m => m.MainsOut) && all.Any(m => !m.MainsOut) && all.Any(m => m.Map.Doors.Any(d => d.Nailed)) && all.Any(m => m.WayIn != null));
        }

        [Test] public void AssignmentsCanBeFulfilledAndLeftBehind([Values(Aim.Recon, Aim.Rescue, Aim.Recover, Aim.Protect, Aim.Survive)] Aim aim)
        {
            var r = new List<string>(); int good = 0, n = 0; foreach (var key in Keys) foreach (var kind in new[] { (EntityKind)(n % 5), (EntityKind)((n + 2) % 5) }) { n++; var m = New(aim, key, 60 + n, kind, aim == Aim.Recon ? 1 + n % 2 : 3); new Bot(m).Play(45); if (m.Outcome is Outcome.Fulfilled or Outcome.Neutralized) good++; r.Add($"{key[..3]}/{kind.ToString()[..3]}:{m.Outcome}{m.Turn}"); }
            Debug.Log($"AIM {aim}: {good} of {n}  " + string.Join(" ", r)); Assert.GreaterOrEqual(good, n / 2, string.Join(" ", r));
        }

        [Test] public void LeavingWithIntelligenceIsASuccessAndWithoutItIsNot()
        {
            foreach (bool enough in new[] { true, false }) { var m = New(Aim.Recon, team: 1, kind: EntityKind.Ghost); m.Arrive(); if (enough) foreach (var e in m.Evidence.Take(2)) e.Found = true; var h = m.Hunters[0]; h.Cell = m.WayIn[0]; Opt(m, h, "leave").Do(); Assert.AreEqual(enough ? Outcome.Fulfilled : Outcome.Withdrawn, m.Outcome); Assert.IsFalse(m.Entity.Neutralized); }
        }

        [Test] public void AVampireNoticesLightAndTheDarkHidesYou()
        {
            var m = New(Aim.Recon, team: 1, kind: EntityKind.Vampire); m.Arrive(); var h = m.Hunters[0]; foreach (var p in m.Map.Lamps) p.On = false; m.Map.RelightLamps(); var near = m.Map.Reach(m.Entity.Cell, 14).Cost.Keys.First(c => c.L == m.Entity.Cell.L && c.Flat(m.Entity.Cell) is > 5 and < 7 && m.Map.Sight(c, m.Entity.Cell) && !m.Map.Outdoors(c)); h.Cell = near; h.Quiet = true; h.TorchOn = true; m.RelightTorches();
            Assert.Greater(m.Exposures().Sum(x => x.amount), 0); h.TorchOn = false; m.RelightTorches(); Assert.AreEqual(0, m.Exposures().Sum(x => x.amount)); h.Noise = 10; Assert.Greater(m.Exposures().Sum(x => x.amount), 0);
        }

        // ---- bracing -------------------------------------------------------------------------------------------------------

        static Mission Fight(EntityKind kind, int seed, int team, float hold, bool together)
        {
            var c = Object.Instantiate(Cfg()); c.GuardHold = hold; c.GuardAlone = 0; var m = new Mission(c, SiteTests.Data("Farmhouse"), Setup.Quick(Case.Make(seed, kind), Profile.Fresh(), team)); m.Arrive(); foreach (var h in m.Hunters) h.TorchOn = false; var yard = m.Map.Reach(m.Hunters[0].Cell, 60).Cost.Keys.Where(x => m.Map.Outdoors(x) && x.L == 0).ToList();
            var a = m.Hunters[0]; a.Cell = yard.First(x => x.Flat(new Cell(30, 6)) < 2); int n = 0; foreach (var h in m.Hunters.Skip(1)) { h.Cell = yard.First(x => x.Flat(a.Cell) is var d && (together ? d is > 1 and < 3 : d is > 8 and < 12) && !m.Hunters.Any(o => o.Cell == x)); n++; }
            typeof(Mission).GetMethod("BecomeHostile", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(m, new object[] { false, null }); m.Entity.Cell = yard.First(x => x.Flat(a.Cell) is > 3 and < 5 && !m.Occupied(x)); m.Entity.Plan = Plan.Attack; m.Entity.Prey = 0; m.Drain(); return m;
        }

        [Test] public void HoldingOnBuysTheOthersOneWholeTurn([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Fight(kind, 9, 3, 1, false); var h = m.Hunters[0]; var g = Opt(m, h, "guard"); Assert.IsTrue(g.Ok, g.Why); g.Do(); Assert.AreEqual(1, h.Ap); Assert.IsFalse(Opt(m, h, "guard").Ok, "it does not stack"); int hp = h.Hp; m.EndTurn();
            Assert.AreEqual(h, m.Struggler); Assert.IsNull(m.Captive); Assert.AreEqual(0, h.Ap); Assert.AreEqual(hp, h.Hp); Assert.IsFalse(h.Guard); m.EndTurn(); Assert.IsNull(m.Struggler, "never twice running"); Assert.IsTrue(m.Captive == h || h.Hp < hp, "nobody came, so it finished what it began");
        }
        [Test] public void SomebodyBesideThemPullsThemClear()
        {
            var m = Fight(EntityKind.Werewolf, 9, 3, 1, false); var h = m.Hunters[0]; Opt(m, h, "guard").Do(); m.EndTurn(); Assert.AreEqual(h, m.Struggler); var by = m.Hunters[1]; by.Cell = m.Map.Reach(m.Entity.Cell, 3).Cost.Keys.First(c => m.Map.Touching(c, m.Entity.Cell) && !m.Occupied(c)); var o = Opt(m, by, "pull"); Assert.IsTrue(o.Ok, o.Why); o.Do(); Assert.IsNull(m.Struggler); Assert.AreEqual(1, h.Ap); Assert.IsTrue(h.Active);
        }
        [Test] public void BracingIsNoGuaranteeAndCostsNothingWhenNothingComes()
        {
            var m = Fight(EntityKind.Werewolf, 9, 3, 0, false); var h = m.Hunters[0]; Opt(m, h, "guard").Do(); m.EndTurn(); Assert.AreEqual(h, m.Captive);
            m = Fight(EntityKind.Werewolf, 9, 3, 1, false); h = m.Hunters[1]; Opt(m, h, "guard").Do(); int hp = h.Hp; m.EndTurn(); Assert.IsFalse(h.Guard); Assert.AreEqual(hp, h.Hp); Assert.AreEqual(m.Cfg.ActionPoints, h.Ap);
        }
        [Test] public void AloneItIsAWayOutAndNotAWayToStay()
        {
            var m = Fight(EntityKind.Vampire, 9, 2, 1, false); m.Hunters[1].State = Condition.Away; var h = m.Hunters[0]; h.Hp = 1; Opt(m, h, "guard").Do(); m.EndTurn(); Assert.IsNull(m.Struggler); Assert.AreEqual(1, h.Hp); Assert.Less(h.Ap, m.Cfg.ActionPoints); Assert.IsFalse(Opt(m, h, "guard").Ok);
        }
    }
}

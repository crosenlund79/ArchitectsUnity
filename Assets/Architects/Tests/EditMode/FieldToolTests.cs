using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEngine;

namespace Architects.Tests
{
    /// <summary>M004: every investigator can act against every entity, nothing stops it for good, and no single loss decides the case.</summary>
    public sealed partial class MissionTests
    {
        static string Key(Mission m, ItemKind k) => "use:" + m.Hunters.SelectMany(h => h.Gear).Concat(m.Piles.SelectMany(p => p.Gear)).First(g => g.Kind == k).Item.Id;
        static Gear Arm(Hunter h, ItemKind k) { h.Gear.RemoveAll(g => g.Field); var g = new Gear { Item = new Item { Id = -900 - (int)k - h.Id * 20, Kind = k }, Charges = 9 }; h.Gear.Add(g); return g; }
        /// <summary>Any entity out in the open, with the team around it in light and close enough for every tool.</summary>
        static Mission Open(EntityKind kind, int seed = 41)
        {
            bool roams = kind is EntityKind.Revenant or EntityKind.Ghost or EntityKind.Banshee or EntityKind.Shadow; var m = roams ? New(seed, kind) : Fight(kind, seed); m.Entity.Masked = false; if (roams)
            {
                m.Arrive(); LightsOn(m); var room = Layout.Hallway; if (m.Occupant != null) m.Occupant.Present = false; m.Entity.Cell = room; m.Entity.Hostile = m.Entity.Revealed = true; m.Entity.HostileTurns = 1; m.Entity.Prey = 0; m.Entity.Plan = Plan.Attack; if (kind == EntityKind.Ghost) { m.Entity.Manifest = 1; m.Entity.Strength = 1; }
                var near = m.Map.Reach(room, 4).Cost.Keys.Where(c => c.L == room.L && c.Flat(room) is > 1.6f and < 4 && m.Map.Sight(c, room) && !TacticalMap.IsStair(c)).OrderBy(c => c.Flat(room)).ToList();
                for (int i = 0; i < m.Hunters.Count; i++) { Put(m, m.Hunters[i], near[i * 2], Mathf.Atan2(room.X - near[i * 2].X, room.Z - near[i * 2].Z) * 57.3f); m.Hunters[i].Ap = 3; }
            }
            foreach (var h in m.Hunters) m.Face(h, Mathf.Atan2(m.Entity.Cell.X - h.Cell.X, m.Entity.Cell.Z - h.Cell.Z) * 57.3f); return m;
        }
        static Interaction Fire(Mission m, Hunter h, ItemKind k) { var g = Arm(h, k); h.Ap = 3; return m.Options(h).First(i => i.Key == "use:" + g.Item.Id); }

        [Test] public void EveryoneIsIssuedSomethingThatWorksOnEverything()
        {
            foreach (var p in Catalog.Roster) { var b = Catalog.Belt(p); Assert.AreEqual(Catalog.BeltIssue, b.Distinct().Count()); foreach (var e in Catalog.Entities) Assert.IsTrue(b.Any(k => Catalog.Against(k, e.Kind) != null), $"{p.Name} against a {e.Name}"); }
            foreach (int n in new[] { 2, 3, 4 }) foreach (var e in Catalog.Entities) { var s = Setup.Quick(Case.Make(9, e.Kind), Profile.Fresh(), n); Assert.AreEqual(n, s.Team.Count); Assert.IsTrue(s.Team.Any(t => t.kit.Any(i => i.Kind == e.Tool)), $"team of {n}: {e.Tool}"); }
        }

        [Test] public void EachToolLeavesItsConditionAndNeverEndsAnything([Values] EntityKind kind)
        {
            {   // the flashbang is thrown at a spot, not at a target, and is an order of its own
                var m = Open(kind); var h = m.Hunters[0]; Arm(h, ItemKind.Flashbang); h.Ap = 3; bool works = Catalog.Against(ItemKind.Flashbang, kind) != null; Assert.IsTrue(m.ThrowBang(h, m.Entity.Cell), m.BlastAt(h, m.Entity.Cell).Why); Assert.IsFalse(m.Entity.Neutralized); Assert.AreEqual(works, m.Entity.Is(Status.Disoriented));
            }
            foreach (var k in Catalog.FieldTools.Where(k => k != ItemKind.Flashbang))
            {
                bool took = false; for (int s = 41; s < 49; s++)
                {
                    var m = Open(kind, s); var h = m.Hunters[0]; var i = Fire(m, h, k); if (Catalog.Against(k, kind) == null) { Assert.IsFalse(i.Ok); StringAssert.Contains("Use another tool", i.Why); took = true; break; }
                    Assert.IsTrue(i.Ok, $"{k} on {kind}: {i.Why}"); StringAssert.Contains(Catalog.WhyNot(kind), i.Preview); i.Do(); Assert.IsFalse(m.Entity.Neutralized); took |= m.Entity.Is(Catalog.Gives(k));
                }
                Assert.IsTrue(took, $"{k} never took hold of a {kind}");
            }
        }

        [Test] public void FourTogetherBringDownAWerewolf()
        {   // the commission's example: one distracts it, one holds it, one breaks off its attack, one fires silver
            for (int s = 41; s < 49; s++)
            {
                var m = Open(EntityKind.Werewolf, s); var gun = Armed(m, ItemKind.SilverRevolver); var o = m.Hunters.Where(h => h != gun).ToList(); var silver = gun.Find(ItemKind.SilverRevolver);
                Opt(m, o[0], "draw").Do(); var bind = Fire(m, o[1], ItemKind.BindingLine); Assert.IsTrue(bind.Ok, bind.Why); bind.Do(); Assert.IsTrue(m.Entity.Is(Status.Restrained), "distracted, it cannot step out of the line"); Fire(m, o[2], ItemKind.DisruptionCharge).Do(); Assert.IsTrue(m.Exposed);
                gun.Ap = 3; if (gun.Cell.Dist(m.Entity.Cell) > m.Cfg.SureRange) continue; Opt(m, gun, "use:" + silver.Item.Id).Do(); Assert.IsTrue(m.Entity.Neutralized, "seed " + s);
            }
        }

        [Test] public void APairCanStillRescueAndFinish()
        {
            var pair = New(5, EntityKind.Werewolf, 2); var four = New(5, EntityKind.Werewolf); Assert.AreEqual(four.OpeningsNeeded - 1, pair.OpeningsNeeded);
            var m = Taken(EntityKind.Werewolf); LightsOn(m); var h = m.Hunters[1]; foreach (var o in m.Hunters) if (o != h && o.Active) Put(m, o, Layout.Starts[o.Id], 0); Beside(m, h); Fire(m, h, ItemKind.FlashGun).Do(); h.Ap = 1; var pull = Opt(m, h, "pull"); Assert.IsTrue(pull.Ok, pull.Why); pull.Do(); Assert.IsNull(m.Captive);
        }

        [Test] public void WhoeverHasItsAttentionGetsNoOpeningFromIt()
        {
            var m = Open(EntityKind.Werewolf); var h = m.Hunters[0]; Opt(m, h, "draw").Do(); Assert.AreEqual(m.OpeningCount(false, m.Hunters[1]) - 1, m.OpeningCount(false, h));
        }

        [Test] public void AConditionCostsItsNextTurnAndThenItIsOnItsGuard([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Open(kind); foreach (var h in m.Hunters.Skip(1)) Put(m, h, Layout.Starts[h.Id], 0); m.Entity.Prey = 0; m.Entity.Plan = Plan.Attack; int hp = m.Hunters.Sum(h => h.Hp);
            Fire(m, m.Hunters[0], ItemKind.DisruptionCharge).Do(); StringAssert.Contains("broken off", m.PlanLine); m.EndTurn(); Assert.AreEqual(hp, m.Hunters.Sum(h => h.Hp), "even somebody alone is safe for that turn"); Assert.IsNull(m.Captive); Assert.IsFalse(m.Entity.Is(Status.Disrupted));
            Assert.IsTrue(m.Entity.Guards(Status.Disrupted)); Assert.IsTrue(m.Entity.Guards(Status.Restrained), "stopping it another way does not work either"); Assert.IsFalse(m.Entity.Guards(Status.Staggered)); m.EndTurn(); if (m.Captive == null) Assert.IsFalse(m.Entity.Guards(Status.Disrupted));
        }

        [Test] public void ARestrainedEntityStaysWhereItIs([Values(EntityKind.Werewolf, EntityKind.Vampire, EntityKind.Possession, EntityKind.Revenant, EntityKind.Ghost)] EntityKind kind)
        {
            var m = Open(kind); foreach (var h in m.Hunters.Skip(kind == EntityKind.Ghost ? 1 : 0)) Put(m, h, Layout.Starts[h.Id], 0); /* a ghost calms down once the house is empty */ var at = m.Entity.Cell; m.Entity.Put(Status.Restrained); m.EndTurn(); Assert.AreEqual(at, m.Entity.Cell); if (kind == EntityKind.Ghost) Assert.Greater(m.Entity.Manifest, 0);
        }

        [Test] public void AStaggeredWerewolfHurtsButTakesNobody()
        {
            var m = Open(EntityKind.Werewolf); foreach (var h in m.Hunters.Skip(1)) Put(m, h, Layout.Starts[h.Id], 0); m.Entity.Prey = 0; m.Entity.Plan = Plan.Attack; m.Entity.Put(Status.Staggered); m.EndTurn(); Assert.IsNull(m.Captive); Assert.GreaterOrEqual(m.Hunters[0].Hp, m.Cfg.Health - 1);
        }

        [Test] public void AHeldChargeStopsACapture([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Open(kind); foreach (var h in m.Hunters.Skip(1)) Put(m, h, Layout.Starts[h.Id], 0); var a = m.Hunters[0]; Arm(a, ItemKind.DisruptionCharge); a.Ready = ItemKind.DisruptionCharge; m.Entity.Prey = 0; m.Entity.Plan = Plan.Attack; m.EndTurn(); Assert.IsNull(m.Captive); Assert.AreEqual(m.Cfg.Health, a.Hp);
        }

        [Test] public void AChargeMakesItLetGo([Values(EntityKind.Werewolf, EntityKind.Vampire)] EntityKind kind)
        {
            var m = Taken(kind); LightsOn(m); var c = m.Captive; Beside(m, m.Hunters[1]); var i = Fire(m, m.Hunters[1], ItemKind.DisruptionCharge); Assert.IsTrue(i.Ok, i.Why); i.Do(); Assert.IsNull(m.Captive); Assert.AreEqual(Condition.Active, c.State); Assert.IsFalse(m.Entity.Neutralized);
        }

        [Test] public void AnyFieldToolLoosensItsHold([Values(ItemKind.ServiceRevolver, ItemKind.Resonator, ItemKind.FlashGun, ItemKind.BindingLine)] ItemKind k)
        {
            for (int s = 41; s < 55; s++) { var m = Taken(EntityKind.Werewolf, s); LightsOn(m); var h = m.Hunters[1]; Beside(m, h); if (m.Cornered) continue; Assert.IsFalse(Opt(m, h, "pull").Ok); Fire(m, h, k).Do(); if (!m.Entity.Shaken) continue; h.Ap = 3; var pull = Opt(m, h, "pull"); Assert.IsTrue(pull.Ok, pull.Why); pull.Do(); Assert.IsNull(m.Captive); return; }
            Assert.Fail("it never took hold");
        }

        [Test] public void LosingTheSpecialistDoesNotLoseTheWeapon()
        {
            var m = Open(EntityKind.Werewolf); var gun = Armed(m, ItemKind.SilverRevolver); foreach (var h in m.Hunters) if (h != gun) Put(m, h, Layout.Starts[h.Id], 0); m.Entity.Prey = gun.Id; m.Entity.Plan = Plan.Attack; m.EndTurn(); Assert.AreEqual(gun, m.Captive);
            var pile = m.Piles.Single(); Assert.IsTrue(pile.Gear.Any(g => g.Kind == ItemKind.SilverRevolver)); Assert.IsTrue(gun.Gear.Any(g => g.Field), "the belt stays on"); m.EndTurn(); Assert.AreEqual(Condition.Lost, gun.State); Assert.AreEqual(0, gun.Gear.Count);
            var by = m.Active.First(); by.Gear.RemoveAll(g => !g.Field); Put(m, by, pile.Cell, 0); by.Ap = 3; var pick = m.Options(by).First(i => i.Key.StartsWith("pick:") && i.Label.Contains("silver")); Assert.IsTrue(pick.Ok, pick.Why); pick.Do(); Assert.AreEqual(2, by.Ap); Assert.IsNotNull(by.Find(ItemKind.SilverRevolver));
        }

        [Test] public void EquipmentCanBeTakenFromSomeoneWhoIsDownAndSwappedForSomethingElse()
        {
            var m = Open(EntityKind.Vampire); m.Entity.Cell = new Cell(21, 19, 1); var a = Armed(m, ItemKind.StakeThrower); var b = m.Hunters.First(h => h != a); a.State = Condition.Down; a.Hp = 0; Beside2(m, b, a.Cell); while (b.Load < b.Who.Capacity) b.Gear.Add(new Gear { Item = new Item { Id = 700 + b.Gear.Count, Kind = ItemKind.UvLamp } }); b.Ap = 1;
            Interaction Take() => m.Options(b).First(i => i.Key.StartsWith($"take:{a.Id}:") && i.Label.Contains("stake")); Assert.IsFalse(Take().Ok); StringAssert.Contains("free", Take().Why); m.Options(b).First(i => i.Key.StartsWith("drop:") && !i.Key.StartsWith("drop:-")).Do(); Assert.AreEqual(1, b.Ap, "putting something down is free"); Take().Do(); Assert.IsNotNull(b.Find(ItemKind.StakeThrower)); Assert.AreEqual(0, b.Ap);
        }
        static void Beside2(Mission m, Hunter h, Cell at) { h.Cell = m.Map.Reach(at, 2).Cost.Keys.First(c => c != at && m.Map.Touching(c, at) && !m.Occupied(c)); }

        [Test] public void ExposureHelpsTheReaderTheCameraAndTheSearch()
        {
            var m = Open(EntityKind.Possession); m.Entity.Cell = m.Entity.Cell; var r = Armed(m, ItemKind.RiteBook); r.Ap = 3; float Resisted() => Opt(m, r, "chant:").Odds.First(o => o.what == "Resisted").p; float before = Resisted(); m.Entity.Put(Status.Disoriented); m.Entity.Put(Status.Restrained); Assert.IsTrue(m.Exposed); Assert.Greater(before, 0); Assert.AreEqual(0, Resisted());
            m = Open(EntityKind.Ghost); var p = Armed(m, ItemKind.CaptureCamera); float plate = m.OddsOf(p, p.Find(ItemKind.CaptureCamera)).Win; m.Entity.Put(Status.Disoriented); m.Entity.Put(Status.Disrupted); Assert.Greater(m.OddsOf(p, p.Find(ItemKind.CaptureCamera)).Win, plate + .2f);
            m = Open(EntityKind.Revenant); Assert.AreEqual(0, m.Scans.Count); Fire(m, m.Hunters[0], ItemKind.FlashGun).Do(); Fire(m, m.Hunters[1], ItemKind.DisruptionCharge).Do(); Assert.AreEqual(1, m.Scans.Count, "the tether shows without a scanner"); var a = m.Entity.Anchor.Cell; Assert.AreEqual(a.L, m.Scans[0].Centre.L); Assert.LessOrEqual(a.Flat(m.Scans[0].Centre), m.Scans[0].Radius + 1);
        }

        [Test] public void EveryEntityAnnouncesWhatItIsAfter([Values] EntityKind kind) { var m = Open(kind); m.EndTurn(); if (m.Entity.Hostile) Assert.IsNotEmpty(m.PlanLine); }

        // ---- M006.2 ---------------------------------------------------------------------------------------------------

        [Test] public void AFlashbangCatchesEverybodyNearItAndSaysSoFirst()
        {
            var m = Open(EntityKind.Werewolf); var h = m.Hunters[0]; Arm(h, ItemKind.Flashbang); h.Ap = 3; var e = m.Entity; Beside(m, m.Hunters[1]); var b = m.BlastAt(h, e.Cell); Assert.IsNull(b.Why, b.Why); Assert.IsTrue(b.Entity); CollectionAssert.Contains(b.Caught, m.Hunters[1]); StringAssert.Contains(m.Hunters[1].Name, b.Text);
            Assert.IsTrue(m.ThrowBang(h, e.Cell)); Assert.AreEqual(1, h.Ap); Assert.IsTrue(e.Is(Status.Disoriented)); Assert.IsFalse(e.Neutralized); Assert.AreEqual(m.Cfg.DazedAp, m.Hunters[1].Dazed); Assert.IsNotNull(m.BlastAt(h, new Cell(1, 40)).Why); Assert.IsFalse(m.ThrowBang(h, new Cell(1, 40)));
        }
        [Test] public void EquipmentIsRatedFromWhatIsKnownAndNothingElse()
        {
            int all = Catalog.Entities.Aggregate(0, (a, e) => a | Catalog.Bit(e.Kind)); foreach (var e in Catalog.Entities) { Assert.AreEqual(Worth.Effective, Catalog.WorthOf(e.Tool, Catalog.Bit(e.Kind)).worth, e.Name); Assert.AreEqual(Worth.Unknown, Catalog.WorthOf(e.Tool, all).worth, e.Name); }
            foreach (var k in Catalog.FieldTools) foreach (var e in Catalog.Entities) Assert.AreEqual(Catalog.Against(k, e.Kind) == null ? Worth.Ineffective : Worth.Supportive, Catalog.WorthOf(k, Catalog.Bit(e.Kind)).worth, $"{k} {e.Name}");
        }
        [Test] public void DifficultyBendsACopyAndNeverTheSettings()
        {
            var c = ScriptableObject.CreateInstance<MissionConfig>(); int hp = c.Health; float speed = c.WolfSpeed, turn = c.PerTurn; var easy = c.For(Difficulty.Easy); var expert = c.For(Difficulty.Expert); Assert.AreSame(c, c.For(Difficulty.Normal)); Assert.Greater(easy.Health, hp); Assert.Less(easy.PerTurn, turn); Assert.Greater(expert.WolfSpeed, speed); Assert.AreEqual(hp, c.Health); Assert.AreEqual(speed, c.WolfSpeed); Assert.AreEqual(turn, c.PerTurn); Assert.AreEqual(Difficulty.Normal, JsonUtility.FromJson<Campaign>("{}").Difficulty);
        }
    }
}

using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;

namespace Architects.Tests
{
    /// <summary>M010, in the field: creatures that belong to somebody, and the first time that somebody is there.</summary>
    public class PatronTests
    {
        static MissionConfig Cfg => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static void Call(Mission m, string what, params object[] with) => typeof(Mission).GetMethod(what, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(m, with);
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);
        static Mission Night(EntityKind k, Patron p, int seed, string site = "Farmhouse", int team = 4) { var s = Setup.Lesson(Case.Make(seed, k, Sites.Get(site)), team); s.Bound = p; return Start(s); }
        static Mission Start(Setup s) => new(Cfg, SiteTests.Data(s.Case.Site.Key), s);

        [Test] public void AMarkIsOnlyLeftByWhatBelongsToSomebody()
        {
            foreach (var v in Patrons.Variants) foreach (var site in Sites.All)
            {
                var own = Night(v.Kind, v.Patron, 21, site.Key); var none = Night(v.Kind, Patron.None, 21, site.Key); Assert.AreEqual(1, own.Evidence.Count(e => Patrons.IsMark(e.Kind)), site.Key); Assert.AreEqual(0, none.Evidence.Count(e => Patrons.IsMark(e.Kind)));
                CollectionAssert.AreEqual(none.Evidence.Select(e => (e.Kind, e.Cell)).ToList(), own.Evidence.Where(e => !Patrons.IsMark(e.Kind)).Select(e => (e.Kind, e.Cell)).ToList(), "everything else is as it was"); Assert.IsFalse(own.BoundKnown);
            }
        }
        [Test] public void TheNatureIsTheSame([Values] bool grafted)
        {
            var v = Patrons.Variants[grafted ? 1 : 0]; int ended = 0; for (int seed = 30; seed < 36; seed++) { var m = Night(v.Kind, v.Patron, seed); var b = new Bot(m); b.Play(40); if (m.Outcome == Outcome.Neutralized) ended++; if (m.Entity.Neutralized) Assert.IsTrue(m.BoundKnown, "seen is known"); }
            Assert.GreaterOrEqual(ended, 4, v.Name);
        }
        [Test] public void TheMeetingCanBeWalkedAwayFrom()
        {
            int good = 0, asked = 0, book = 0; for (int seed = 50; seed < 58; seed++)
            {
                var m = Start(InquiryCatalog.Meeting(seed, 4)); var p = m.Principal; Assert.IsNotNull(p); Assert.IsFalse(m.Map.Walkable(p.Cell)); Assert.AreEqual(Layout.NameOf(p.Cell), Layout.NameOf(m.Relic.Cell)); Assert.IsTrue(m.Map.Reach(Layout.Starts[0], 9999).Cost.Keys.Any(c => c.L == p.Cell.L && c.Flat(p.Cell) <= 2 && m.Map.Sight(c, p.Cell)), "somebody can reach it");
                new Bot(m).Play(40); if (m.Outcome is Outcome.Fulfilled or Outcome.Neutralized) good++; asked += p.Asked.Count; if (m.Relic.Safe) book++; Assert.IsTrue(m.Witness.All(w => w.who >= 0 && w.who < 4)); TestContext.WriteLine($"{seed}: {m.Outcome} turn {m.Turn}, met {p.Met}, asked {p.Asked.Count}, book {m.Relic.Safe}, lost {m.Hunters.Count(h => h.State == Condition.Lost)}, seen {string.Join(" ", m.Witness)}");
            }
            Assert.GreaterOrEqual(good, 4); Assert.Greater(asked, 6); Assert.Greater(book, 1);
        }
        [Test] public void SpeakingSparesWhoeverWasNamed()
        {
            var m = Start(InquiryCatalog.Meeting(61, 4)); m.Arrive(); var p = m.Principal; var by = m.Hunters[0]; var spot = m.Map.Reach(Layout.Starts[0], 9999).Cost.Keys.Where(c => c.L == p.Cell.L && c.Flat(p.Cell) <= 2.5f && m.Map.Sight(c, p.Cell) && !m.Occupied(c)).OrderBy(c => c.Flat(p.Cell)).First(); by.Cell = spot; m.EndTurn(); Assert.IsTrue(p.Met);
            int left = p.Left; var ask = m.Options(by).First(o => o.Key.StartsWith("ask:")); Assert.IsTrue(ask.Ok); ask.Do(); Assert.AreEqual(1, p.Asked.Count); Assert.AreEqual(-1, p.Named); Assert.IsTrue(m.Witness.Contains((Tie.Spoke, 0))); Assert.IsFalse(m.Options(by).Any(o => o.Key.StartsWith("ask:") && o.Ok), "one a turn"); m.EndTurn(); Assert.IsTrue(m.Entity.Hostile, "what it keeps gets up"); Assert.IsFalse(m.Options(by).Any(o => o.Key.StartsWith("ask:") && o.Ok), "not the same person twice"); Assert.GreaterOrEqual(p.Named, 0); var other = m.Hunters[1]; other.Cell = m.Map.Reach(by.Cell, 6).Cost.Keys.Where(c => c.L == p.Cell.L && c.Flat(p.Cell) <= 2.9f && m.Map.Sight(c, p.Cell) && !m.Occupied(c)).First(); Assert.IsFalse(m.Options(other).Any(o => o.Key.StartsWith("ask:") && o.Ok), "it reads on for a turn"); m.EndTurn(); Assert.AreEqual(left - 1, p.Left); if (other.Active) Assert.IsTrue(m.Options(other).Any(o => o.Key.StartsWith("ask:") && o.Ok), "and looks up again");
        }
        [Test] public void TheStitchesRememberForOneTurnMore()
        {
            foreach (var p in new[] { Patron.None, Patron.Grafter })
            {
                var m = Night(EntityKind.Werewolf, p, 33); m.Arrive(); foreach (var h in m.Hunters) h.Hp = 99; var e = m.Entity; Call(m, "BecomeHostile", false, null); m.EndTurn(); Call(m, "Put", Status.Staggered, null); Assert.IsTrue(e.Is(Status.Staggered)); int barred = 0; for (int t = 0; t < 4 && !m.Over; t++) { m.EndTurn(); if (e.Guards(Status.Staggered)) barred++; }
                Assert.AreEqual(p == Patron.None ? 1 : 2, barred, p.ToString());
            }
        }
    }
}

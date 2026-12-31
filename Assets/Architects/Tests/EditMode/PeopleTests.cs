using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    /// <summary>The people: who they are, how they come to know each other, what events do to them, and that all of it survives a save.</summary>
    public sealed class PeopleTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static Agent Who(Campaign c, string first) => c.Agents.First(a => a.First == first);
        static Setup Plan(Campaign c, Incident i, params string[] who) => c.Prepare(i, who.Select(w => (Who(c, w), new List<Item>(), (ItemKind[])null)));
        static Mission Night(Campaign c, Incident i, params string[] who) { var m = new Mission(Cfg(), SiteTests.Data(i.Site), Plan(c, i, who)); m.Arrive(); return m; }
        static Hunter In(Mission m, string first) => m.Hunters.First(h => h.Who.Name.StartsWith(first));
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void EverybodyIsSomebody()
        {
            Assert.AreEqual(Catalog.Roster.Length, PersonnelCatalog.Cast.Length); Assert.AreEqual(12, PersonnelCatalog.Cast.Select(p => p.Background).Distinct().Count()); foreach (var p in PersonnelCatalog.Cast) { Assert.AreNotEqual(Strength.None, p.Strength); Assert.AreNotEqual(Trait.None, p.Traits); }
            for (int s = 1; s <= 20; s++)
            {
                var c = Campaign.Begin(s); foreach (var a in c.Agents.ToList()) a.Died = 0; for (int w = 0; w < 14; w++) { c.Stores.Funds = 999; c.Hire(c.Candidates[0]); for (int d = 0; d < 7; d++) c.Advance(); }
                foreach (var a in c.Agents) { Assert.GreaterOrEqual(a.Age(0), PersonnelCatalog.Adult, a.Name); foreach (var t in new[] { a.Origin, a.Background, a.Manner, a.Away, a.Keeps, PersonnelCatalog.Temper(a.Traits) }) Assert.IsNotEmpty(t, a.Name); foreach (var (p, q) in new[] { (Trait.Plain, Trait.Private), (Trait.Orderly, Trait.Restless), (Trait.Devout, Trait.Sceptic) }) Assert.AreNotEqual(p | q, a.Traits & (p | q), "nobody contradicts themselves"); }
            }
        }

        /// <summary>Months at the station. Bonds come one step at a time, take their time, and are only ever between people who could.</summary>
        static Campaign Months(int seed, int days)
        {
            var c = Campaign.Begin(seed); while (c.Living.Count() < 9) { c.Stores.Funds = 999; if (c.Candidates.Count > 0) c.Hire(c.Candidates[0]); else c.Advance(); }
            for (int d = 0; d < days; d++) { if (d % 14 == 1 && c.Ready.Count() > 6) { var w = c.Studies.Find(x => x.Id == "instruments"); if (w != null) { w.Done = 0; w.Finished = false; } foreach (var a in c.Ready.OrderBy(a => (a.Id * 5 + d) % 13).Take(2).ToList()) c.Assign(a, Duty.Research, "instruments"); }
                if (d % 5 == 0 && c.Live.FirstOrDefault() is { } i) { var team = c.Ready.OrderBy(a => (a.Id * 7 + d) % 11).Take(4).Select(a => a.First).ToArray(); if (team.Length > 1) { var m = Night(c, i, team); m.Outcome = Outcome.Withdrawn; c.Settle(m, i); } } c.Advance(); } return c;
        }
        [Test] public void BondsGrowSlowlyAndOnlyBetweenPeopleWhoCould([Values(1, 2, 3, 4)] int part)
        {
            string told = ""; int friends = 0, partners = 0, strained = 0; for (int s = part * 3; s < part * 3 + 3; s++)
            {
                var c = Months(s, 150); strained += c.Agents.Sum(a => a.Memories.Count(m => m.Kind == MemoryKind.Quarrel)); foreach (var b in c.Bonds)
                {
                    var (x, y) = (c.Person(b.A), c.Person(b.B)); if (b.Stage >= BondStage.Friend) friends++; if (!b.Partners) continue; partners++; told += $"{x.First}+{y.First} {b.Stage} on day {b.Since}. "; Assert.IsTrue(PersonnelCatalog.Suited(x, y, 1962), $"{x.Name} and {y.Name}"); Assert.GreaterOrEqual(b.Since - b.Met, PersonnelCatalog.FriendDays + PersonnelCatalog.CloseDays, "nobody falls into it overnight"); Assert.AreEqual(1, c.Ties(x).Count(t => t.Partners && c.Person(t.Other(x.Id)).Alive), "one at a time");
                    Assert.IsTrue(x.Memories.Any(m => m.Kind == MemoryKind.Love && m.With == y.Id) && y.Memories.Any(m => m.Kind == MemoryKind.Love && m.With == x.Id));
                }
                Assert.Less(c.Bonds.Count(b => b.Partners), 5, "a station, not a dance hall");
            }
            TestContext.WriteLine($"{friends} friendships, {partners} couples, {strained / 2} quarrels in 3 x 150 days. " + told); Assert.Greater(friends, 5); Assert.Greater(strained, 0);
        }

        [Test] public void WorkAloneNeverMakesFriends()
        {
            var c = Campaign.Begin(8); c.NextTalk = 9999; var (a, b) = (Who(c, "Tomas"), Who(c, "Ade")); for (int d = 0; d < 80; d++) { c.Agents.ForEach(x => x.Wounds = 0); var s = c.Studies.Find(w => w.Id == "instruments"); if (s != null) s.Done = 0; c.Assign(a, Duty.Research, "instruments"); c.Assign(b, Duty.Research, "instruments"); c.Advance(); }
            var bond = c.Between(a, b); Assert.Greater(bond.Shifts, 50); Assert.AreEqual(BondStage.Acquaintance, bond.Stage, "there is nothing to be gained by parking two people at one bench");
        }

        [Test] public void LoveIsNotAWeapon()
        {
            var c = Campaign.Begin(5); var i = c.Live.First(); string before = Describe(new Mission(Cfg(), SiteTests.Data(i.Site), Plan(c, i, "Ade", "Evelyn", "Ruth"))); var b = c.Between(Who(c, "Ade"), Who(c, "Evelyn")); b.Stage = BondStage.Couple; b.Warmth = 200; b.Home = true;
            Assert.AreEqual(before, Describe(new Mission(Cfg(), SiteTests.Data(i.Site), Plan(c, i, "Ade", "Evelyn", "Ruth"))));
        }
        static string Describe(Mission m) => $"{m.Aggression} {m.Candidates} " + string.Join("; ", m.Hunters.Select(h => $"{h.Name} {h.Hp} {h.Ap} {h.Who.Skill} {h.Who.Capacity} {string.Join(",", h.Gear.Select(g => g.Name + g.Charges))}"));

        [Test] public void RescuesAreRememberedByBoth()
        {
            var c = Campaign.Begin(30); var i = c.Live.First(); var m = Night(c, i, "Ruth", "Tomas", "Ade"); var (ruth, ade) = (In(m, "Ruth"), In(m, "Ade")); m.Deeds.Add(new Deed(DeedKind.Freed, ruth, ade)); m.Rescued.Add(ade); m.Deeds.Add(new Deed(DeedKind.Neutralized, ruth, null)); ade.Hp = 1; m.Outcome = Outcome.Neutralized; int warm = c.Between(Who(c, "Ruth"), Who(c, "Ade")).Warmth; c.Settle(m, i);
            Assert.AreEqual(1, Who(c, "Ruth").Rescues); Assert.AreEqual(1, Who(c, "Ruth").Neutralized); Assert.AreEqual(1, Who(c, "Ade").Taken); Assert.IsTrue(Who(c, "Ruth").Memories.Any(x => x.Kind == MemoryKind.Rescue && x.With == Who(c, "Ade").Id)); Assert.IsTrue(Who(c, "Ade").Memories.Any(x => x.Kind == MemoryKind.Saved && x.With == Who(c, "Ruth").Id));
            Assert.GreaterOrEqual(c.Between(Who(c, "Ruth"), Who(c, "Ade")).Warmth, warm + PersonnelCatalog.RescueWarmth); Assert.IsTrue(Who(c, "Ade").Burdened); Assert.IsNull(c.Unfit(Who(c, "Tomas")), "the others can go out again");
        }

        [Test] public void TheRulesNoteWhoDidWhat()
        {
            var c = Campaign.Begin(31); var m = Night(c, c.Live.First(), "Ruth", "Tomas"); var (r, t) = (In(m, "Ruth"), In(m, "Tomas")); t.State = Condition.Down; t.Hp = 0; t.Carrying = null; t.CarriedBy = r; r.Carrying = t; r.Cell = t.Cell = new Cell(Layout.Extraction.xMin, Layout.Extraction.yMin); var o = m.Options(r).First(x => x.Key == "leave"); o.Do();
            Assert.AreEqual(1, m.Deeds.Count); Assert.AreEqual(DeedKind.Carried, m.Deeds[0].Kind); Assert.AreSame(t, m.Deeds[0].Whom);
        }

        [Test] public void ALossWeighsOnThoseLeftButNeverTakesTheChoiceAway()
        {
            var c = Campaign.Begin(30); var (ruth, marg, tomas) = (Who(c, "Ruth"), Who(c, "Margaret"), Who(c, "Tomas")); c.Between(ruth, marg).Stage = BondStage.Close; var i = c.Live.First(); var m = Night(c, i, "Margaret", "Tomas"); In(m, "Margaret").State = Condition.Lost; m.Outcome = Outcome.Withdrawn; float calm = Plan(c, i, "Ruth", "Tomas").Unrest; c.Settle(m, i);
            Assert.IsFalse(marg.Alive); Assert.GreaterOrEqual(ruth.Burden, 16); Assert.Greater(ruth.Burden, tomas.Burden); StringAssert.Contains("Margaret", ruth.Weighs); Assert.IsTrue(ruth.Memories.Any(x => x.Kind == MemoryKind.Loss)); Assert.IsTrue(ruth.Mementos.Any(x => x.Contains("warrant card"))); Assert.AreEqual(ruth, c.Mourners(marg).First().who);
            Assert.IsNull(c.Unfit(ruth), "she can still be sent; it is the player's decision"); Assert.AreEqual(calm + PersonnelCatalog.BurdenUnrest * 2, Plan(c, i, "Ruth", "Tomas").Unrest); Assert.IsTrue(c.Assign(ruth, Duty.Leave)); Assert.IsNotNull(c.Unfit(ruth)); int days = 0; while (ruth.Burdened && days++ < 40) c.Advance(); Assert.Less(days, 10, "leave helps"); Assert.AreEqual(Duty.Standby, ruth.Duty); Assert.IsNull(c.Unfit(ruth));
            Assert.IsTrue(c.Book.Any(e => e.Head.StartsWith("A service for Margaret")));
        }

        [Test] public void SeparationIsFeltAndCanBeMended()
        {
            var c = Campaign.Begin(12); var (ade, eve) = (Who(c, "Ade"), Who(c, "Evelyn")); var b = c.Between(ade, eve); b.Stage = BondStage.Couple; b.Warmth = 80; b.Since = 0; c.Assign(ade, Duty.Monitoring); for (int d = 0; d < PersonnelCatalog.ApartDays; d++) c.Advance(); Assert.IsTrue(eve.Memories.Any(x => x.Kind == MemoryKind.Apart)); Assert.IsFalse(b.Strained);
            for (int d = 0; d < PersonnelCatalog.ApartDays; d++) c.Advance(); Assert.IsTrue(b.Strained); c.Assign(ade, Duty.Standby); for (int d = 0; d < 20; d++) c.Advance(); Assert.IsFalse(b.Strained); Assert.AreEqual(BondStage.Couple, b.Stage);
        }

        [Test] public void PracticeAndGoodColleaguesMakeACareer()
        {
            var c = Campaign.Begin(12); var ruth = Who(c, "Ruth"); c.Assign(ruth, Duty.Monitoring); int first = c.Effort(ruth, Expertise.Technician); for (int d = 0; d < PersonnelCatalog.PractisedDays; d++) c.Advance(); Assert.AreEqual(first + 1, c.Effort(ruth, Expertise.Technician)); Assert.AreEqual(1, c.Trades(ruth).Count()); c.Assign(ruth, Duty.Standby); c.Advance();
            ruth.Xp = 20; var tomas = Who(c, "Tomas"); tomas.Xp = 0; c.Between(ruth, tomas).Nights = 4; var i = c.Live.First(); var m = Night(c, i, "Ruth", "Tomas"); m.Outcome = Outcome.Withdrawn; c.Settle(m, i); Assert.AreEqual(Expertise.Naturalist, ruth.Taught); Assert.AreNotEqual(0, (int)(ruth.Person.Skill & Expertise.Naturalist)); Assert.AreEqual((Expertise)0, tomas.Taught, "that takes a veteran");
        }

        [Test] public void EverythingAboutPeopleSurvivesASave()
        {
            var c = Months(6, 60); var r = JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c)); r.Upgrade(); Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(r)); Assert.Greater(r.Agents.Sum(a => a.Memories.Count), 12); Assert.Greater(r.Moments.Count, 3); for (int d = 0; d < 30; d++) { c.Advance(); r.Advance(); } Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(r));
        }

        [Test] public void AnEarlierCampaignIsBroughtUpToDate()
        {
            var c = Campaign.Begin(44); var i = c.Live.First(); var m = Night(c, i, "Ruth", "Tomas", "Ade"); In(m, "Ade").State = Condition.Lost; m.Outcome = Outcome.Withdrawn; c.Settle(m, i); c.Advance();
            // as M005 wrote it: none of these fields existed
            string old = JsonUtility.ToJson(c); foreach (var f in new[] { "Bonds", "Moments", "Memories", "Mementos", "Practice", "Buried" }) old = System.Text.RegularExpressions.Regex.Replace(old, $"\"{f}\":\\[(?:[^\\[\\]\"]|\"(?:[^\"\\\\]|\\\\.)*\")*\\],?", ""); foreach (var f in new[] { "Born", "Traits", "Strength", "Leaning", "Burden", "Taught" }) old = System.Text.RegularExpressions.Regex.Replace(old, $"\"{f}\":-?\\d+,?", "");
            old = System.Text.RegularExpressions.Regex.Replace(old, "\"Hearts\":\\{[^}]*\\},?", "").Replace($"\"Format\":{Campaign.Version}", "\"Format\":1").Replace(",}", "}"); StringAssert.DoesNotContain("Warmth", old); var r = JsonUtility.FromJson<Campaign>(old); r.Upgrade();
            Assert.AreEqual(Campaign.Version, r.Format); Assert.AreEqual(1924, Who(r, "Ruth").Born); Assert.AreEqual(1, r.Between(Who(r, "Ruth"), Who(r, "Tomas")).Nights); Assert.IsTrue(Who(r, "Ruth").Memories.Any(x => x.Kind == MemoryKind.Loss)); Assert.AreEqual(c.Dice.State, r.Dice.State, "the region goes on as it would have"); for (int d = 0; d < 30; d++) { c.Advance(); r.Advance(); } Assert.AreEqual(string.Join(",", c.Incidents.Select(x => x.Seed + x.Family)), string.Join(",", r.Incidents.Select(x => x.Seed + x.Family)));
        }
    }
}

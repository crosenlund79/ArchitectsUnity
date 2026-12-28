using System.Collections.Generic;
using System.IO;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    /// <summary>The strategic rules: time, people, research, building, incidents, debriefing and saving, and a few whole weeks played by the bot.</summary>
    public sealed class CampaignTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static Agent Who(Campaign c, string first) => c.Agents.First(a => a.First == first);
        static List<(Agent, List<Item>, ItemKind[])> Team(Campaign c, int n = 4)
        {   // the counters to what is suspected first, then instruments, spread over whoever has room
            var free = c.Stores.Items.Where(i => !c.OnBench(i)).OrderByDescending(i => i.Rarity).ToList(); var t = c.Ready.OrderBy(a => a.Wounds).Take(n).Select(a => (a, new List<Item>(), (ItemKind[])null)).ToList();
            foreach (var k in new[] { ItemKind.MedicalBag, ItemKind.SilverRevolver, ItemKind.StakeThrower, ItemKind.RiteBook, ItemKind.AnchorScanner, ItemKind.CaptureCamera, ItemKind.EmfMeter, ItemKind.UvLamp, ItemKind.MedicalBag }) { var it = free.FirstOrDefault(i => i.Kind == k); var to = t.Where(x => x.Item2.Count < x.a.Carries).OrderBy(x => x.Item2.Count).FirstOrDefault(); if (it == null || to.a == null) continue; to.Item2.Add(it); free.Remove(it); } return t;
        }
        [Test] public void ATeamCanOnlyBeCalledBackBeforeItIsHunted()
        {
            var c = Campaign.Begin(5); var i = c.Live.First(); var m = Night(c, i, 3, false); m.Arrive(); Assert.IsTrue(m.CanRecall); int xp = c.Living.Sum(a => a.Xp); m.Abandon(); var d = c.Settle(m, i); Assert.AreEqual(Outcome.Abandoned, d.Outcome); Assert.AreEqual(xp, c.Living.Sum(a => a.Xp), "nothing is learned by turning round at the gate"); Assert.IsTrue(i.Live);
            var n = Night(c, i, 3, false); n.Arrive(); n.Entity.Hostile = true; Assert.IsFalse(n.CanRecall);
        }
        static Mission Night(Campaign c, Incident i, int n = 4, bool play = true) { var m = new Mission(Cfg(), SiteTests.Data(i.Site), c.Prepare(i, Team(c, n))); if (play) { new Bot(m).Play(60); if (!m.Over) m.Abandon(); } return m; }
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void ACampaignOpensWithChoices()
        {
            for (int s = 1; s < 30; s++)
            {
                var c = Campaign.Begin(s); Assert.AreEqual(6, c.Living.Count()); Assert.AreEqual(2, c.Live.Count(), "two cases compete from the first day"); Assert.AreEqual(2, c.Live.Select(i => i.Site).Distinct().Count()); Assert.AreEqual(2, c.Candidates.Count);
                foreach (var i in c.Live) { var f = c.File(i); Assert.AreEqual(4, f.Suspects.Count); Assert.GreaterOrEqual(f.Report.Count, 4); Assert.AreEqual(f.Report[0], c.File(i).Report[0], "a case file does not change between readings"); Assert.AreEqual(i.Family, f.Family); }
            }
        }

        [Test] public void NothingHappensUntilADayIsSpent()
        {
            var c = Campaign.Begin(4); string before = JsonUtility.ToJson(c); foreach (var i in c.Live) { c.File(i); c.Prospect(i); } foreach (var s in StrategyCatalog.Studies) c.CanStudy(s.Id); foreach (var a in c.Agents) c.Unfit(a); Assert.AreEqual(before, JsonUtility.ToJson(c)); c.Advance(); Assert.AreEqual(1, c.Day);
        }

        [Test] public void WorkKeepsPeopleOutOfTheField()
        {
            var c = Campaign.Begin(7); var ade = Who(c, "Ade"); Assert.IsNull(c.Unfit(ade)); Assert.IsTrue(c.Assign(ade, Duty.Monitoring)); Assert.IsNotNull(c.Unfit(ade));
            Assert.IsTrue(c.Assign(ade, Duty.Standby)); Assert.IsNull(c.Unfit(ade), "a change of mind on the same day costs nothing"); c.Assign(ade, Duty.Monitoring); c.Advance(); c.Assign(ade, Duty.Standby); Assert.IsNotNull(c.Unfit(ade), "work in progress has to be handed over"); c.Advance(); Assert.IsNull(c.Unfit(ade));
            Assert.IsTrue(c.Assign(ade, Duty.Monitoring)); Assert.IsFalse(c.Assign(Who(c, "Ruth"), Duty.Monitoring), "one chair at the receivers");
        }

        [Test] public void ResearchNeedsEvidenceAndUnlocksEquipment()
        {
            var c = Campaign.Begin(9); var tomas = Who(c, "Tomas"); string id = StrategyCatalog.Notes(EntityKind.Werewolf); Assert.IsNotNull(c.CanStudy(id)); Assert.AreEqual(Rarity.Common, c.Supplies(ItemKind.SilverRevolver)); Assert.IsFalse(c.Buy(ItemKind.SilverRevolver, Rarity.Uncommon));
            var i = c.Live.First(); i.Truth = EntityKind.Werewolf; for (int k = 0; k < 3; k++) c.Exhibits.Add(new Exhibit { Id = 900 + k, Incident = i.Id, Piece = k }); Assert.IsNotNull(c.CanStudy(id), "evidence from a case nobody has established teaches nothing"); i.Established = true;
            Assert.IsTrue(c.Assign(tomas, Duty.Research, id)); int days = 0; while (!c.Studied(id) && days++ < 20) c.Advance(); Assert.AreEqual(4, days, "ten units at three a day"); Assert.AreEqual(Duty.Standby, tomas.Duty); Assert.IsNull(c.Unfit(tomas), "finished work frees people at once");
            c.Stores.Funds = 5000; Assert.IsTrue(c.Buy(ItemKind.SilverRevolver, Rarity.Uncommon)); Assert.IsFalse(c.Buy(ItemKind.SilverRevolver, Rarity.Rare)); Assert.AreNotEqual(0, c.Prepare(i, Team(c)).Insight & Catalog.Bit(EntityKind.Werewolf));
        }

        [Test] public void BuildingTakesABlueprintMaterialsPeopleAndDays()
        {
            var c = Campaign.Begin(12); Assert.IsNotNull(c.CanBuild("aerial"), "no blueprint yet"); var i = c.Live.First(); int asks = c.File(i).ResearchLeft, funds = c.Stores.Funds; Assert.IsNotNull(c.Refuse(Who(c, "Ade"), Duty.Construction, "index"), "materials first"); Assert.IsTrue(c.Break("index")); Assert.Less(c.Stores.Funds, funds);
            Assert.IsTrue(c.Assign(Who(c, "Ade"), Duty.Construction, "index")); Assert.IsTrue(c.Assign(Who(c, "Harald"), Duty.Construction, "index")); c.Advance(); Assert.IsFalse(c.Built("index")); c.Advance(); Assert.IsTrue(c.Built("index")); Assert.AreEqual(asks + 1, c.File(i).ResearchLeft);
        }

        [Test] public void TheWorkshopRefitsAndPrimes()
        {
            var c = Campaign.Begin(15); c.Studies.Add(new Work { Id = "instruments", Finished = true }); var ade = Who(c, "Ade"); var emf = c.Stores.Items.First(x => x.Kind == ItemKind.EmfMeter); c.Stores.Funds = 1000; Assert.IsTrue(c.Refit(ade, emf)); Assert.IsTrue(c.OnBench(emf)); c.Advance(); c.Advance(); Assert.AreEqual(Rarity.Uncommon, emf.Rarity); Assert.IsFalse(c.OnBench(emf));
            c.Assign(ade, Duty.Workshop, Campaign.Prime); c.Advance(); c.Advance(); Assert.Greater(c.Primed, 0); var i = c.Live.First(); var plain = Catalog.Spec(ItemKind.FlashGun).Charges; var m = Night(c, i, 4, false); Assert.IsTrue(m.Hunters.SelectMany(h => h.Gear).Where(g => g.Kind == ItemKind.FlashGun).All(g => g.Charges == plain + 1));
        }

        [Test] public void TheListeningRoomLeadsSomewhere()
        {
            int leads = 0, help = 0; for (int s = 1; s <= 12; s++)
            {
                var c = Campaign.Begin(s); c.Assign(Who(c, "Ade"), Duty.Monitoring); for (int d = 0; d < 6; d++) c.Advance(); Assert.Greater(c.Recordings.Count, 1); Assert.IsTrue(c.Assign(Who(c, "Harald"), Duty.Interpretation)); for (int d = 0; d < 4; d++) c.Advance(); Assert.Greater(c.Readings, 0);
                foreach (var i in c.Incidents) Assert.AreNotEqual(0, c.File(i).Candidates & Catalog.Bit(i.Truth), "a recording never rules out the truth"); if (c.Incidents.Any(i => i.Cleared != 0)) leads++; if (c.Studies.Count > 0) help++;
            }
            Assert.Greater(leads, 3); Assert.Greater(help, 0);
        }

        [Test] public void NeglectHasConsequencesButNeverEndsTheCampaign()
        {
            for (int s = 1; s <= 8; s++)
            {
                var c = Campaign.Begin(s); for (int d = 0; d < 90; d++) { c.Advance(); Assert.LessOrEqual(c.Live.Count(), StrategyCatalog.MaxOpen); Assert.AreEqual(c.Live.Count(), c.Live.Select(i => i.Site).Distinct().Count(), "one case at a time in one place"); }
                Assert.IsTrue(c.Incidents.Any(i => i.State == IncidentState.Tragedy)); Assert.Less(c.Standing, 5); Assert.GreaterOrEqual(c.Stores.Funds, 0); Assert.Greater(c.Live.Count(), 0); Assert.AreEqual(6, c.Living.Count()); Assert.IsTrue(c.Stores.Items.Any(i => i.Kind == ItemKind.CaptureCamera), "the common countermeasures are never taken away");
                foreach (var i in c.Incidents.Where(i => i.State == IncidentState.Tragedy)) Assert.AreEqual(2, i.Stage, "never without two warnings");
            }
        }

        [Test] public void WoundsKeepPeopleHomeAndHealFasterInBed()
        {
            var c = Campaign.Begin(21); var a = Who(c, "Ruth"); var b = Who(c, "Tomas"); a.Wounds = b.Wounds = 2; Assert.IsNotNull(c.Unfit(a)); Assert.IsNotNull(c.Refuse(a, Duty.Research, "medicine")); Assert.IsTrue(c.Assign(a, Duty.Recovery)); int da = c.DaysToHeal(a), db = c.DaysToHeal(b), day = 0; while (a.Wounds > 0) { c.Advance(); day++; } Assert.AreEqual(da, day); while (b.Wounds > 0) { c.Advance(); day++; } Assert.AreEqual(db, day); Assert.Less(da, db);
            Assert.AreEqual(Duty.Standby, a.Duty); b.Wounds = 1; Assert.IsNull(c.Unfit(b), "a light wound is the player's decision"); var m = new Mission(Cfg(), SiteTests.Data(c.Live.First().Site), c.Prepare(c.Live.First(), new[] { (b, new List<Item>(), (ItemKind[])null), (a, new List<Item>(), null) })); Assert.AreEqual(Cfg().Health - 1, m.Hunters[0].Hp);
        }

        [Test] public void TheDebriefingChangesTheStation()
        {
            var c = Campaign.Begin(30); var i = c.Live.First(); int funds = c.Stores.Funds, trust = c.Standing; var m = Night(c, i, 4, false); m.Arrive(); foreach (var e in m.Evidence.Take(4)) e.Found = true; m.Entity.Neutralized = true; m.Outcome = Outcome.Neutralized; typeof(Mission).GetProperty("Fee").SetValue(m, 400); m.Hunters[0].State = Condition.Lost; m.Hunters[1].Hp = 1; var lost = m.Hunters[0].Who; m.Rescued.Add(m.Hunters[2]);
            var d = c.Settle(m, i); Assert.AreEqual(IncidentState.Closed, i.State); Assert.AreEqual(trust + 1, c.Standing); Assert.AreEqual(funds + d.Fee + d.Cash - d.Cost, c.Stores.Funds); Assert.AreEqual(5, c.Exhibits.Count); Assert.AreEqual(5, c.Samples(i.Truth)); Assert.AreEqual(1, c.Fallen.Count()); Assert.AreEqual(lost.Name, c.Fallen.First().Name); Assert.AreEqual(1, d.Rescued.Count);
            var hurt = c.Agents.Find(a => a.Id == m.Hunters[1].Who.Id); Assert.AreEqual(2, hurt.Wounds); Assert.AreEqual(Duty.Recovery, hurt.Duty, "the badly hurt go to bed"); Assert.AreEqual(4, hurt.Xp); Assert.AreEqual(1, hurt.Rank);
            for (int k = 0; k < 40; k++) c.Advance(); Assert.IsFalse(c.Living.Any(a => a.Name == lost.Name)); Assert.IsFalse(c.Candidates.Any(a => a.Name == lost.Name), "the dead do not come back");
        }

        [Test] public void AWithdrawalKeepsWhatWasLearned()
        {
            var c = Campaign.Begin(33); var i = c.Live.First(); int before = Catalog.Count(c.File(i).Candidates); var m = Night(c, i, 4, false); m.Arrive(); foreach (var e in m.Evidence.Take(3)) e.Found = true; typeof(Mission).GetProperty("Candidates").SetValue(m, Catalog.Bit(i.Truth)); m.Outcome = Outcome.Withdrawn; c.Settle(m, i);
            Assert.IsTrue(i.Live); Assert.AreEqual(1, Catalog.Count(c.File(i).Candidates)); Assert.Greater(before, 1); Assert.AreEqual(3, c.Samples(i.Truth)); var again = Night(c, i, 4, false); foreach (var e in again.Evidence.Take(3)) e.Found = true; again.Outcome = Outcome.Withdrawn; c.Settle(again, i); Assert.AreEqual(3, c.Exhibits.Count, "the same exhibit is not filed twice");
        }

        [Test] public void ALostTeamCanBeReplaced()
        {
            var c = Campaign.Begin(40); foreach (var a in c.Agents.ToList()) { a.Died = 0; } c.Stores.Funds = 0; Assert.AreEqual(0, c.HirePrice); while (c.Living.Count() < 2) { Assert.Greater(c.Candidates.Count, 0); Assert.IsTrue(c.Hire(c.Candidates[0])); } Assert.AreEqual(2, c.Ready.Count());
            for (int w = 0; w < 12; w++) { for (int d = 0; d < 7; d++) c.Advance(); c.Stores.Funds = 999; c.Hire(c.Candidates[0]); } Assert.AreEqual(c.Agents.Count, c.Agents.Select(a => a.Id).Distinct().Count()); Assert.IsTrue(c.Living.All(a => Catalog.Belt(a.Person).Length == 2 && !string.IsNullOrEmpty(a.Avatar)));
        }

        [Test] public void ASavedCampaignContinuesExactly()
        {
            string dir = Path.Combine(Application.temporaryCachePath, "campaign-test"); if (Directory.Exists(dir)) Directory.Delete(dir, true); var store = new CampaignStore(dir); var c = Campaign.Begin(77); c.Assign(Who(c, "Ade"), Duty.Monitoring); c.Break("index"); c.Assign(Who(c, "Harald"), Duty.Construction, "index"); for (int d = 0; d < 6; d++) c.Advance(); c.Request(c.Live.First(), 0);
            Assert.IsTrue(store.Save(c, CampaignStore.Slot(1), out _)); var r = store.Load(CampaignStore.Slot(1)); Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(r)); for (int d = 0; d < 25; d++) { c.Advance(); r.Advance(); } Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(r));
            store.Save(c, CampaignStore.Slot(1), out _); File.WriteAllText(Path.Combine(dir, "slot1.json"), "{ half a file"); Assert.IsNotNull(store.Load(CampaignStore.Slot(1)), "the previous version is still there"); Assert.IsNull(store.Load(CampaignStore.Slot(2))); Assert.AreEqual(1, store.All().Count); Directory.Delete(dir, true);
        }

        /// <summary>A few weeks as somebody might play them: go where it is worst, heal, study what was found. Real missions, real debriefings.</summary>
        [Test] public void WeeksCanBePlayed([Values(101, 202, 303)] int seed)
        {
            var c = Campaign.Begin(seed); int nights = 0; for (int guard = 0; guard < 60 && c.Day < 24; guard++)
            {
                foreach (var a in c.Living.Where(a => a.Wounds > 0 && a.Duty == Duty.Standby).ToList()) c.Assign(a, Duty.Recovery); while (c.Living.Count() < 5 && c.HirePrice <= c.Stores.Funds && c.Candidates.Count > 0) c.Hire(c.Candidates[0]);
                var i = c.Live.OrderByDescending(x => x.Stage).ThenBy(x => x.NextOn).FirstOrDefault(); if (i != null && c.Ready.Count(a => a.Wounds == 0) >= 3) { for (int l = 0; l < 2; l++) c.Request(i, l); var m = Night(c, i, 4); Assert.IsTrue(m.Over); c.Settle(m, i); nights++; Assert.IsNotNull(JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c))); }
                foreach (var s in StrategyCatalog.Studies) if (c.CanStudy(s.Id) == null && c.Ready.Count() > 4) c.Assign(c.Ready.Last(), Duty.Research, s.Id); c.Advance();
            }
            Assert.Greater(nights, 3); Assert.Greater(c.Exhibits.Count, 3); Assert.Greater(c.Living.Count(), 0); TestContext.WriteLine($"campaign {seed}: day {c.Day}, {nights} nights, {c.Incidents.Count(x => x.State == IncidentState.Closed)} closed, {c.Incidents.Count(x => x.State == IncidentState.Tragedy)} too late, {c.Fallen.Count()} lost, fund ${c.Stores.Funds}, standing {c.Standing}, studies {string.Join(",", c.Studies.Where(w => w.Finished).Select(w => w.Id))}");
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Architects.Knowledge;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    /// <summary>M008: the compendium's words, a ghost's room, and listening back.</summary>
    public sealed class BeyondTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static Agent Who(Campaign c, string n) => c.Agents.First(a => a.First == n);
        static Mission Night(Campaign c, Incident i, Aim? aim, int n) { foreach (var a in c.Living.Where(a => a.Duty != Duty.Observation)) { a.Wounds = 0; a.Burden = 0; c.Assign(a, Duty.Standby); } return new(Cfg(), SiteTests.Data(i.Site), c.Prepare(i, c.Ready.Take(n).Select(a => (a, new List<Item>(), (ItemKind[])null)).ToList(), aim)); }
        static void Win(Campaign c, Incident i, Aim aim) { var m = Night(c, i, aim, aim == Aim.Recon ? 1 : 3); m.Arrive(); foreach (var e in m.Evidence.Where(e => !e.Found).Take(3)) e.Found = true; if (m.Relic != null) m.Relic.Safe = true; if (m.Guest != null) m.Guest.Safe = true; if (aim is Aim.Neutralize or Aim.Anchor) m.Entity.Neutralized = true; foreach (var h in m.Hunters) h.State = Condition.Away; m.Outcome = m.Entity.Neutralized ? Outcome.Neutralized : Outcome.Fulfilled; c.Settle(m, i); }
        static void Desk(Campaign c) { foreach (var id in new[] { "carrier", "filters", "answering" }) if (!c.Studied(id)) c.Studies.Add(new Work { Id = id, Finished = true }); if (!c.Built("apparatus")) c.Buildings.Add(new Work { Id = "apparatus", Finished = true }); }
        static void Quiet(Campaign c, bool listen = true) { foreach (var i in c.Live.Where(i => i.Thread != SurveillanceCatalog.Listener).ToList()) i.State = IncidentState.Faded; foreach (var a in c.Living) { a.Wounds = 0; if (a.Duty == Duty.Standby && listen) c.Assign(a, a.First == "Ade" ? Duty.Monitoring : c.Unread.Any() && a.First == "Harald" ? Duty.Interpretation : Duty.Standby); } c.Advance(); }
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void EveryReferenceInTheCompendiumLeadsSomewhere()
        {
            foreach (var c in new[] { null, Campaign.Begin(7) }) { var k = new Compendium(Cfg(), c); foreach (var a in k.Articles) { Assert.IsNotEmpty(a.Body, a.Id); foreach (var s in a.See) Assert.IsNotNull(k.Get(s), $"{a.Id} -> {s}"); } foreach (EntityKind e in System.Enum.GetValues(typeof(EntityKind))) Assert.IsNotNull(k.Get(Compendium.Id(e)), e.ToString()); foreach (ItemKind i in System.Enum.GetValues(typeof(ItemKind))) Assert.IsNotNull(k.Get(Compendium.Id(i)), i.ToString()); }
        }
        [Test] public void WordsAreLinkedInCompanyOnly()
        {
            var w = new Compendium(Cfg()).Words; var ids = w.Mentioned("A ghost, a werewolf, silver, .38: restrained, disrupted and off balance.").ToList(); Assert.GreaterOrEqual(ids.Count, 6); Assert.IsEmpty(w.Mentioned("The front door is open. He took a turn around the yard."));
            var s = w.Link("Bring a ghost to the ghost.", true); Assert.AreEqual(1, s.Split("<link=").Length - 1, "once per text"); Assert.AreEqual(s, w.Link("Bring a ghost to the ghost.", true));
        }
        [Test] public void TheCompendiumKeepsWhatIsNotFoundOutToItself()
        {
            var c = Campaign.Begin(7); var before = new Compendium(Cfg(), c); Assert.Greater(before.Unwritten, 0); foreach (var d in SurveillanceCatalog.Discoveries) Assert.IsFalse(before.Articles.Any(a => a.Body.Any(p => p.Lines.Any(l => l.Contains(d.Text)))), d.Id); foreach (var d in SurveillanceCatalog.Discoveries) c.Learned.Add(d.Id); Assert.Less(new Compendium(Cfg(), c).Unwritten, before.Unwritten + 1);
        }

        [Test] public void AGhostKeepsItsRoomOverVisits()
        {
            for (int s = 1; s < 60; s++)
            {
                var c = Campaign.Begin(s); var i = c.Live.FirstOrDefault(x => x.Truth == EntityKind.Ghost); if (i == null) continue; var m = Night(c, i, Aim.Neutralize, 3); int room = m.Entity.Haunt; Assert.IsNull(m.Haunt, "nothing is known on the way in"); m.Arrive(); var sign = m.Evidence.First(e => e.Returns); sign.Found = true; Assert.AreEqual(Haunting.Suspected, m.Haunt.State); m.Outcome = Outcome.Withdrawn; c.Settle(m, i);
                Assert.AreEqual(m.Haunt.Room, i.Room); Assert.IsFalse(i.RoomSure); var n = Night(c, i, Aim.Neutralize, 3); Assert.AreEqual(room, n.Entity.Haunt); Assert.IsNotNull(n.Haunt); return;
            }
            Assert.Fail("no ghost");
        }
        [Test] public void TheNeedleIsRoughAndNeedsAMeter()
        {
            var m = new Mission(Cfg(), SiteTests.Data("Farmhouse"), Setup.Quick(Case.Make(41, EntityKind.Ghost), Profile.Fresh(), 4)); m.Arrive(); var with = m.Hunters.Select(h => (h, n: m.NeedleOf(h))).ToList(); Assert.IsTrue(with.Any(x => x.n != null)); foreach (var (h, n) in with) { Assert.AreEqual(h.Gear.Any(g => g.Kind == ItemKind.EmfMeter), n != null); if (n is { } k) { Assert.That(k.Level, Is.InRange(0, 4)); Assert.IsNotEmpty(Mission.Says(k)); } }
        }

        [Test] public void ObservingCostsWhatItSaid()
        {
            int noticed = 0; for (int s = 1; s <= 24; s++)
            {
                var c = Campaign.Begin(s); var a = Who(c, "Evelyn"); Assert.IsNotNull(c.CanObserve(a, SurveillanceCatalog.Carrier, Depth.Brief)); Desk(c); Assert.IsNotNull(c.CanObserve(a, SurveillanceCatalog.Carrier, Depth.Deep)); Assert.IsTrue(c.Observe(a, SurveillanceCatalog.Carrier, Depth.Long)); Assert.IsFalse(c.Ready.Contains(a), "nobody is in two places"); int health = a.Wounds; for (int d = 0; d < 6 && c.Observations.Count == 0; d++) c.Advance();
                Assert.AreEqual(1, c.Observations.Count); var o = c.Observations[0]; Assert.IsTrue(a.Alive); Assert.AreEqual(health, a.Wounds); Assert.Greater(a.Burden, 0); Assert.IsNotNull(c.CanObserve(a, SurveillanceCatalog.Carrier, Depth.Brief), "strained people do not go straight back"); Assert.AreEqual(o.Noticed, !string.IsNullOrEmpty(o.Cost)); if (o.Noticed) noticed++; Assert.AreEqual(Duty.Standby, a.Duty);
                var copy = JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c)); copy.Upgrade(); for (int d = 0; d < 12; d++) { c.Advance(); copy.Advance(); } Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(copy), "a saved campaign continues exactly");
            }
            Assert.That(noticed, Is.InRange(1, 23));
        }
        [Test] public void AMissedNightBreaksNothing() { var c = Campaign.Begin(9); for (int d = 0; d < 90; d++) { if (d == 8) foreach (var a in c.Living) c.Assign(a, Duty.Standby); Quiet(c, d < 8); } Assert.IsTrue(c.Windows.Any(w => w.Over && !w.Heard)); Assert.IsTrue(c.List == null || c.List.Done || c.List.Failed || c.List.Phase > 0); }

        [Test] public void TheCountedListIsFollowedToItsEnd([Values(true, false)] bool ask)
        {
            var c = Campaign.Begin(5); Desk(c); for (int d = 0; d < 60 && c.List is not { Phase: >= 1 }; d++) Quiet(c); var q = c.List; Assert.IsNotNull(q); Incident i = null; for (int d = 0; d < 12 && (i = c.Live.FirstOrDefault(x => x.Thread == q.Id)) == null; d++) Quiet(c); Assert.IsNotNull(i, "the mill"); Assert.AreEqual("Mill", i.Site); while (!q.Heard && c.Windows.Any(w => !w.Over) && i.Live) Quiet(c); Assert.IsTrue(q.Heard, "heard at the hour"); Assert.IsTrue(i.Heard);
            Win(c, i, c.AimsFor(i)[0]); Assert.AreEqual(2, q.Phase); Assert.IsTrue(c.Asking); if (ask) { c.Repairs = 0; c.SilentUntil = 0; while (c.Silent) Quiet(c); var a = Who(c, "Evelyn"); a.Burden = 0; c.Assign(a, Duty.Standby); Assert.IsNull(c.CanObserve(a, SurveillanceCatalog.Listener, Depth.Long)); Assert.IsTrue(c.Observe(a, SurveillanceCatalog.Listener, Depth.Long)); }
            i = null; for (int d = 0; d < 40 && (i = c.Live.FirstOrDefault(x => x.Thread == q.Id)) == null; d++) Quiet(c); Assert.IsNotNull(i, "the chapel"); Assert.AreEqual("Chapel", i.Site); Assert.AreEqual(ask, q.Answered); Win(c, i, c.AimsFor(i)[0]); Assert.IsTrue(q.Done); Assert.Greater(q.Links.Count, 2);
        }
        [Test] public void AnOldSaveLearnsToListen()
        {
            var c = Campaign.Begin(12); c.Advance(); var json = JsonUtility.ToJson(c); foreach (var f in new[] { "Observations", "Windows", "Learned" }) json = System.Text.RegularExpressions.Regex.Replace(json, $"\"{f}\":\\[[^\\]]*\\],?", ""); json = System.Text.RegularExpressions.Regex.Replace(json, "\"(Watch|Waves)\":\\{[^}]*\\},?", ""); var old = JsonUtility.FromJson<Campaign>(json); old.Upgrade(); old.Assign(Who(old, "Ade"), Duty.Monitoring); for (int d = 0; d < 30; d++) old.Advance(); Assert.IsNotNull(old.List); Assert.Greater(old.Windows.Count, 0);
        }
    }
}

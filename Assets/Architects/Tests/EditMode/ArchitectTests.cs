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
    /// <summary>M010, over the weeks: who writes, when and why, what they go by, and what comes of meeting one of them.</summary>
    public sealed class ArchitectTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static Mission Night(Campaign c, Incident i, int n = 4) => new(Cfg(), SiteTests.Data(i.Site), c.Prepare(i, c.Living.Take(n).Select(a => (a, new List<Item>(), (ItemKind[])null)).ToList(), null));
        static Debrief End(Campaign c, Incident i, bool meet = false, bool book = false)
        {
            var m = Night(c, i, c.AimsFor(i)[0] == Aim.Recon ? 2 : 4); m.Arrive(); foreach (var e in m.Evidence.Where(e => !e.Found).Take(3)) e.Found = true; if (m.Guest != null) m.Guest.Safe = true;
            if (meet) { var p = m.Principal; p.Met = true; p.Asked.Add(0); p.Asked.Add(1); p.Asked.Add(2); m.Witness.Add((Tie.Spoke, 0)); m.Relic.Safe = p.BookTaken = book; if (book) m.Witness.Add((Tie.Took, 1)); m.Outcome = Outcome.Fulfilled; }
            else if (m.Primary is Aim.Neutralize or Aim.Anchor) { m.Entity.Neutralized = true; m.Outcome = Outcome.Neutralized; if (m.Bound != Patron.None) { m.Witness.Add((Tie.Broke, 0)); m.Witness.Add((Tie.Bled, 1)); } } else { if (m.Relic != null) m.Relic.Safe = true; m.Outcome = Outcome.Fulfilled; }
            foreach (var h in m.Hunters) h.State = Condition.Away; return c.Settle(m, i);
        }
        /// <summary>Somebody who closes what comes up, listens a little and studies what there is.</summary>
        static void Days(Campaign c, int days, bool answer = true, System.Func<bool> until = null)
        {
            for (int d = 0; d < days && !(until?.Invoke() ?? false); d++)
            {
                foreach (var a in c.Living) { a.Burden = 0; a.Wounds = 0; } if (c.Recordings.Count(r => r.Read) < 6) c.Recordings.Add(new Recording { Read = true });
                if (d % 4 == 0 && c.Live.OrderByDescending(i => i.Stage).FirstOrDefault(i => i.Thread != InquiryCatalog.Reading) is { } i) End(c, i); foreach (var s in StrategyCatalog.Studies.Where(s => s.Patron != Patron.None && c.CanStudy(s.Id) == null)) c.Studies.Add(new Work { Id = s.Id, Finished = true });
                if (answer) foreach (var x in c.Unanswered.ToList()) if (x.Letter != "invitation") Assert.IsTrue(c.Answer(x, 0)); c.Advance();
            }
        }
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void NobodyWritesAtTheBeginning() { for (int s = 1; s < 6; s++) { var c = Campaign.Begin(s); Days(c, ContactCatalog.FirstDay - 1); Assert.IsFalse(c.AnyNoticed); Assert.IsTrue(c.Incidents.All(i => i.Patron == Patron.None)); Assert.IsNotNull(c.CanStudy("hand")); } }

        [Test] public void TheyMakeThemselvesKnownByAndBy([Values(3, 8, 21)] int seed)
        {
            var c = Campaign.Begin(seed); Days(c, 110); foreach (var p in Patrons.All) { var a = c.With(p); Assert.IsNotNull(a, p.ToString()); TestContext.WriteLine($"{p} {string.Join(" ", a.Said)} cases {a.Cases}"); Assert.Greater(a.Contacts, 2); Assert.Greater(a.Cases, 1); Assert.IsTrue(c.Named(p)); }
            Assert.IsTrue(c.With(Patron.Cataloguer).Said.Contains("invitation")); foreach (var x in c.Contacts) { Assert.IsFalse(x.Text.Contains("{") || c.KnowsHow(x).Contains("{"), x.Letter); Assert.IsNotEmpty(c.KnowsHow(x)); }
            int bound = c.Incidents.Count(i => i.Patron != Patron.None); Assert.Less(bound, c.Incidents.Count / 2, "most of them serve nobody"); Assert.AreEqual(JsonUtility.ToJson(c), JsonUtility.ToJson(JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c))));
            TestContext.WriteLine($"{seed}: {bound} of {c.Incidents.Count} cases. " + string.Join(", ", c.Contacts.Select(x => $"{x.Day} {x.Letter}")) + " | " + string.Join(", ", Patrons.All.SelectMany(p => c.Living.Where(a => c.Toward(p, a) != Attitude.Unaware).Select(a => $"{p} {ContactCatalog.About(c.Toward(p, a))} {a.First}"))));
        }
        [Test] public void TheyKnowOnlyWhatTheyWereThereFor()
        {
            var c = Campaign.Begin(12); Days(c, 90); Assert.Greater(c.Dealings.Count, 3); foreach (var d in c.Dealings) { Assert.IsNotEmpty(d.How); if (d.Incident >= 0) Assert.AreEqual(d.Who, c.Find(d.Incident).Patron, "seen by one of its own"); else Assert.IsTrue(c.Contacts.Any(x => x.Who == d.Who && x.RepliedOn == d.Day), "or said to it"); }
        }
        [Test] public void TheReadingRoomEndsInAMeeting([Values] bool book)
        {
            var c = Campaign.Begin(8); Days(c, 140, true, () => c.Unanswered.Any(x => x.Letter == "invitation")); var card = c.Unanswered.First(x => x.Letter == "invitation"); Assert.IsTrue(c.Answer(card, 0)); Assert.IsFalse(c.Answer(card, 0), "said once"); Incident i = null;
            for (int part = 0; part < 3; part++)
            {
                i = null; Days(c, 40, true, () => (i = c.Live.FirstOrDefault(x => x.Thread == InquiryCatalog.Reading && x.Step == part)) != null); Assert.IsNotNull(i, "part " + part); Assert.AreEqual(Patron.Cataloguer, i.Patron); if (part < 2) { var d = End(c, i); Assert.AreEqual(IncidentState.Followed, i.State); Assert.IsNotEmpty(d.Link); }
            }
            CollectionAssert.AreEqual(new[] { Aim.Recover }, c.AimsFor(i)); var last = End(c, i, true, book); Assert.IsTrue(c.With(Patron.Cataloguer).Met); Assert.IsFalse(i.Live); Assert.IsTrue(c.InquiryOf(i).Done); Assert.IsNotEmpty(last.Witnessed); Assert.AreEqual(book, c.Exhibits.Any(e => e.Title == "The county volume")); Assert.IsTrue(c.Exhibits.Any(e => e.Title == "What it said"));
            Days(c, 40, false, () => c.Contacts.Any(x => x.Letter == (book ? "overdue" : "renewal"))); var after = c.Contacts.FirstOrDefault(x => x.Letter is "overdue" or "renewal"); Assert.AreEqual(book ? "overdue" : "renewal", after?.Letter); if (book) { c.Answer(after, 0); Assert.IsFalse(c.Exhibits.Any(e => e.Title == "The county volume")); }
        }
        [Test] public void AnOlderCampaignMeetsThemInItsOwnTime() { var c = Campaign.Begin(9); Days(c, 10); c.Format = 3; c.Architects = null; var r = JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c).Replace("\"Architects\":[],", "")); r.Upgrade(); Assert.AreEqual(Campaign.Version, r.Format); Days(r, 60); Assert.IsTrue(r.AnyNoticed); }
    }
}

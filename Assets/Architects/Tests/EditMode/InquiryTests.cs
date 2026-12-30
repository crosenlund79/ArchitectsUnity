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
    /// <summary>M007: investigations that run over several nights, and what a case remembers between them.</summary>
    public sealed class InquiryTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static Mission Night(Campaign c, Incident i, Aim? aim, int n) => new(Cfg(), SiteTests.Data(i.Site), c.Prepare(i, c.Ready.Take(n).Select(a => (a, new List<Item>(), (ItemKind[])null)).ToList(), aim));
        /// <summary>A campaign in which this investigation is the one that has begun.</summary>
        static (Campaign c, Incident i) Begin(string id) { for (int s = 1; s < 80; s++) { var c = Campaign.Begin(s); for (int d = 0; d < 14; d++) { c.Advance(); if (c.Live.FirstOrDefault(x => x.Thread == id) is { } i) return (c, i); if (c.Inquiries.Any(q => q.Id != id)) break; } } Assert.Fail("never begins: " + id); return default; }
        static Debrief Succeed(Campaign c, Incident i, Aim aim, int team)
        {
            var m = Night(c, i, aim, team); Assert.AreEqual(aim, m.Primary); m.Arrive(); foreach (var e in m.Evidence.Where(e => !e.Found).Take(3)) e.Found = true; if (m.Guest != null) m.Guest.Safe = true; if (m.Relic != null) m.Relic.Safe = true; if (aim is Aim.Neutralize or Aim.Anchor) m.Entity.Neutralized = true; foreach (var h in m.Hunters) h.State = Condition.Away;
            m.Outcome = m.Entity.Neutralized ? Outcome.Neutralized : Outcome.Fulfilled; return c.Settle(m, i);
        }
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void AnInvestigationLeadsFromPlaceToPlace([Values("nightward", "harmon", "deadair")] string id)
        {
            var (c, i) = Begin(id); var story = InquiryCatalog.Get(id); var first = i;
            for (int step = 0; step < story.Parts.Length; step++)
            {
                var p = story.Parts[step]; Assert.AreEqual(p.Site, i.Site); Assert.AreEqual(story.Kind, i.Truth); Assert.AreEqual(p.Aim, c.AimsFor(i)[0]); if (p.Back) { Assert.AreEqual(first.Seed, i.Seed, "the same case"); var m = Night(c, i, p.Aim, 3); Assert.Greater(m.Evidence.Count(e => e.Found), 0, "what was read the first time is still known"); }
                var d = Succeed(c, i, p.Aim, p.Aim == Aim.Recon ? 1 : 3); if (step == story.Parts.Length - 1) { Assert.AreEqual(IncidentState.Closed, i.State); Assert.IsTrue(c.InquiryOf(i).Done); break; }
                Assert.AreEqual(IncidentState.Followed, i.State); Assert.AreEqual(p.Find, d.Link); Assert.IsNotEmpty(d.Next); Assert.IsTrue(c.Exhibits.Any(e => e.Title == p.Find)); foreach (var o in c.Incidents.Where(x => x.Live).ToList()) o.State = IncidentState.Faded; Incident next = null; for (int k = 0; k < 12 && next == null; k++) { foreach (var a in c.Agents) a.Burden = 0; c.Advance(); next = c.Live.FirstOrDefault(x => x.Thread == id); } Assert.IsNotNull(next, "part " + (step + 2)); i = next;
                Assert.IsNotNull(JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c))); for (int k = 0; k < 2 && !c.Prepared(i); k++) c.Advance(); Assert.IsTrue(c.Prepared(i), "the laboratory gets there");
            }
        }

        [Test] public void EndingItEarlyEndsTheInvestigation() { var (c, i) = Begin("nightward"); var d = Succeed(c, i, Aim.Neutralize, 3); Assert.IsTrue(c.InquiryOf(i).Done); Assert.AreEqual(IncidentState.Closed, i.State); Assert.IsNotEmpty(d.LinkText); }

        [Test] public void ReconnaissanceLeavesTheCaseOpenAndTheNextTeamKnowsMore()
        {
            var c = Campaign.Begin(33); var i = c.Live.First(); Assert.Contains(Aim.Recon, c.AimsFor(i)); var d = Succeed(c, i, Aim.Recon, 1); Assert.AreEqual(Outcome.Fulfilled, d.Outcome); Assert.IsTrue(i.Live); Assert.IsTrue(d.Unseen); Assert.Greater(d.Fee, 0); Assert.AreEqual(3, c.Exhibits.Count);
            var again = Night(c, i, Aim.Neutralize, 3); Assert.AreEqual(3, again.Evidence.Count(e => e.Found)); Assert.IsTrue(again.Journal.Any(j => j.Turn == 0)); Assert.AreEqual(0, Succeed(c, i, Aim.Recon, 1).Fee, "the county pays for that once");
        }

        [Test] public void WhatWasOpenedStaysEmptyAndItRemembersUs()
        {
            var c = Campaign.Begin(34); var i = c.Live.First(); var m = Night(c, i, Aim.Neutralize, 3); float calm = m.Aggression; m.Arrive(); var box = m.Caches[0]; box.Opened = true; typeof(Mission).GetProperty("Roused").SetValue(m, true); m.Outcome = Outcome.Withdrawn; c.Settle(m, i); Assert.AreEqual(1, i.Roused);
            var n = Night(c, i, Aim.Neutralize, 3); Assert.IsTrue(n.Caches.First(x => x.Id == box.Id).Opened); Assert.Greater(n.Aggression, calm);
        }

        [Test] public void ACampaignFromBeforeContinues() { var c = Campaign.Begin(12); c.Inquiries.Clear(); c.NextInquiry = 0; c.Threads.State = 0; var old = JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(c)); old.Upgrade(); for (int d = 0; d < 30; d++) old.Advance(); Assert.Greater(old.Inquiries.Count, 0); }
    }
}

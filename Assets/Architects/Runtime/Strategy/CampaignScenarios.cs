using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Strategy
{
    /// <summary>
    /// Developer scenarios: campaigns that have already been played up to a point, so that what comes late can be tried without playing weeks to get there. Nothing is written in by hand that the
    /// rules can bring about: a caretaker hands out the work, the nights are settled as the field would have left them, and the days pass through <see cref="Campaign.Advance"/>.
    /// The same scenario is the same campaign every time. Whoever starts one sees to it that it is never saved.
    /// </summary>
    public sealed class CampaignScenarios
    {
        /// <summary>One that can be chosen: where at the station it opens, and what there is to try.</summary>
        public sealed record Scenario(string Id, string Name, string About, string Try, string Room, string Tab);
        public static readonly Scenario[] All =
        {
            new("early", "Early campaign", "The first days. Six people, common equipment, one case closed.", "The first assignments, the first studies and the first buildings.", "overview", ""),
            new("team", "Established investigation team", "Six weeks in. Seasoned people who know each other, better equipment, field notes and a working laboratory. Nobody has listened to much yet.", "Choosing between people, refits, harder cases, bonds and the dossiers.", "personnel", "roster"),
            new("listening", "Advanced Listening Room", "Every instrument in the hose tower has been built. Recordings wait to be read and the desk is free.", "Observations of every depth, resonance included, signal analysis, the calendar and the counted list.", "listening", "desk"),
            new("contact", "First Architect contact", "The morning after the first message. It has not been answered.", "The letter, the answers to it, and what the station then knows of whoever sent it.", "listening", "post"),
            new("bound", "Architect-bound entity encounter", "One of their creatures is at large, and the Listening Room has established what it is. The equipment for it is in the store.", "Open the file, choose a team and go. Neutralise it, or see what it remembers.", "operations", ""),
            new("meeting", "Physical Architect confrontation", "The Reading Room, its last part: the chair in the library at Aldermoor is not empty tonight.", "Open the file, choose at least three people and go. Talk to it, take its book, bring the guest out, or leave.", "operations", ""),
        };
        /// <summary>A campaign ready to be played, what was last written in the day book, and the case it is about, if it is about one.</summary>
        public sealed record Ready(Campaign Campaign, List<DayEntry> News, Incident Case);

        readonly MissionConfig cfg; readonly Func<Site, MapData> map; Campaign c; List<DayEntry> news = new(); bool listens, settled = true; int nights;
        CampaignScenarios(MissionConfig cfg, Func<Site, MapData> map) { this.cfg = cfg; this.map = map; }

        public static Ready Make(string id, MissionConfig cfg, Func<Site, MapData> map) { var was = Layout.Site; try { return new CampaignScenarios(cfg, map).Play(id); } finally { Layout.Use(was); } }

        Ready Play(string id)
        {
            Incident about = null; c = Campaign.Begin(1962);
            switch (id)
            {
                case "early": settled = false; listens = true; Pass(4); break;
                case "team": Pass(44); Finish(c.Studies, "instruments", "medicine"); Finish(c.Buildings, "index", "ward", "bench", "shop"); break;
                case "listening": listens = true; Pass(24); Finish(c.Studies, "carrier", "filters", "pulses", "answering", "resonance"); Finish(c.Buildings, "aerial", "apparatus", "array", "resonator"); Pass(18); Pass(20, () => c.Unread.Count() >= 2 && !c.Watch.On && c.Observations.Count > 1, false); c.Repairs = c.SilentUntil = 0; break;
                case "contact": listens = true; Pass(160, () => c.Unanswered.Any()); break;
                case "bound": listens = true; Pass(260, () => (about = c.Live.FirstOrDefault(i => i.Patron != Patron.None && string.IsNullOrEmpty(i.Thread))) != null); Settled(about); break;
                case "meeting":
                    listens = true; Pass(360, () => c.Unanswered.Any(x => x.Letter == "invitation")); if (c.Unanswered.FirstOrDefault(x => x.Letter == "invitation") is { } card) c.Answer(card, 0);
                    for (int part = 0; part < 3; part++) { int step = part; about = null; Pass(80, () => (about = c.Live.FirstOrDefault(i => i.Thread == InquiryCatalog.Reading && i.Step == step)) != null); if (step < 2 && about != null) Night(about); } break;
            }
            Muster(); return new Ready(c, news, about);
        }

        // ---- the days ------------------------------------------------------------------------------------------------------

        /// <summary>Somebody runs the station for so many days, or until there is what was waited for.</summary>
        void Pass(int days, Func<bool> until = null, bool reads = true)
        {
            for (int d = 0; d < days && !(until?.Invoke() ?? false); d++)
            {
                if (settled && c.Living.Count() < 8 && c.Stores.Funds > 260 && c.Candidates.Count > 0) c.Hire(c.Candidates[0]); foreach (var x in c.Unanswered.Where(x => x.Letter != "invitation").ToList()) c.Answer(x, 0);
                if (c.Day % 4 == 1 && c.Live.Where(i => i.Thread != InquiryCatalog.Reading).OrderByDescending(i => i.Stage).ThenBy(i => i.NextOn).FirstOrDefault() is { } worst) Night(worst); Work(reads); news = c.Advance();
            }
        }
        /// <summary>Three are kept for the field. The others get whatever there is to do, by what they are good at.</summary>
        void Work(bool reads)
        {
            var free = c.Living.Where(a => a.Duty == Duty.Standby && a.Wounds == 0).ToList(); bool Put(Duty d, string job, Expertise e) { if (free.Count <= 3) return false; foreach (var a in free.OrderByDescending(a => (a.Skill & e) != 0).ThenByDescending(a => a.Id)) if (c.Assign(a, d, job)) { free.Remove(a); return true; } return false; }
            if (listens)
            {
                if (c.Built("apparatus") && !c.Watch.On && !c.Silent && c.Repairs == 0 && c.Attention < 5 && free.Count > 2 && free.Where(a => !a.Burdened).OrderByDescending(a => (a.Skill & (Expertise.Technician | Expertise.Occultist)) != 0).FirstOrDefault() is { } desk && c.Observe(desk, c.Asking ? SurveillanceCatalog.Listener : SurveillanceCatalog.Carrier, Depth.Brief)) free.Remove(desk);
                if (!c.On(Duty.Monitoring).Any()) Put(Duty.Monitoring, "", Expertise.Technician); if (reads && c.Unread.Any() && !c.On(Duty.Interpretation).Any()) Put(Duty.Interpretation, "", Expertise.Occultist | Expertise.Detective);
            }
            if (!settled) return; foreach (var f in StrategyCatalog.Facilities) { var w = c.Buildings.Find(b => b.Id == f.Id); if (w == null && c.CanBuild(f.Id) == null && c.Stores.Funds > f.Cost + 120 && c.Buildings.All(b => b.Finished)) { c.Break(f.Id); w = c.Buildings.Find(b => b.Id == f.Id); } if (w is { Finished: false } && !c.On(Duty.Construction).Any()) Put(Duty.Construction, f.Id, Expertise.Technician); }
            foreach (var s in StrategyCatalog.Studies.Where(s => c.CanStudy(s.Id) == null).OrderByDescending(s => s.Patron != Patron.None).ThenByDescending(s => listens && (s.Recordings > 0 || s.Observations > 0))) if (c.On(Duty.Research).Count() < (c.Living.Count() > 6 ? 2 : 1) && !c.On(Duty.Research, s.Id).Any()) Put(Duty.Research, s.Id, s.Skill);
        }

        // ---- the nights ----------------------------------------------------------------------------------------------------

        /// <summary>A night as it would have come back: what they were sent for is done, with a wound now and then.</summary>
        void Night(Incident i)
        {
            var aim = c.AimsFor(i)[0]; int most = Aims.MaxTeam(aim), least = Math.Max(2, Aims.MinTeam(aim)); var team = c.Living.Where(a => a.Wounds < StrategyCatalog.WoundsToGround && a.Duty == Duty.Standby).OrderBy(a => a.Wounds).ThenBy(a => a.Missions).Take(Math.Min(most, 3)).ToList();
            foreach (var a in c.Living.Where(a => a.Wounds < StrategyCatalog.WoundsToGround && !team.Contains(a) && a.Duty != Duty.Observation).ToList()) if (team.Count < least && c.Assign(a, Duty.Standby)) team.Add(a); if (team.Count < least) return; nights++;
            var m = new Mission(cfg, map(Sites.Get(i.Site)), c.Prepare(i, team.Select(a => (a, new List<Item>(), (ItemKind[])null)).ToList(), aim)); m.Arrive(); m.Turn = 9 + nights % 6; foreach (var e in m.Evidence.Where(e => !e.Found).Take(3 + nights % 2)) { e.Found = true; m.Walked.Add(Layout.RoomAt(e.Cell.X, e.Cell.Z, e.Cell.L)); }
            if (m.Guest != null) m.Guest.Safe = true; if (m.Relic != null) m.Relic.Safe = true;
            if (m.Primary is Aim.Neutralize or Aim.Anchor) { m.Entity.Neutralized = true; m.Outcome = Outcome.Neutralized; m.Deeds.Add(new Deed(DeedKind.Neutralized, m.Hunters[nights % m.Hunters.Count], null)); if (m.Bound != Patron.None) { m.Witness.Add((Tie.Broke, 0)); m.Witness.Add((Tie.Bled, 1)); } } else m.Outcome = Outcome.Fulfilled;
            foreach (var h in m.Hunters) h.State = Condition.Away; if (nights % 3 == 0) m.Hunters[^1].Hp = cfg.Health - (nights % 2 == 0 ? 2 : 1); c.Settle(m, i);
        }

        // ---- how it is handed over -----------------------------------------------------------------------------------------

        /// <summary>Done by people who wanted it done: for what a scenario must have and the days did not get round to.</summary>
        void Finish(List<Work> l, params string[] ids) { foreach (var id in ids) { var w = l.Find(x => x.Id == id); if (w is { Finished: true }) continue; foreach (var a in c.Living.Where(a => a.Job == id).ToList()) c.Assign(a, Duty.Standby); if (w == null) l.Add(w = new Work { Id = id }); w.Finished = true; w.FinishedOn = c.Day; w.Done = StrategyCatalog.Research(id)?.Work ?? StrategyCatalog.Building(id).Work; } }
        static void Settled(Incident i) { if (i == null) return; i.Established = i.PatronKnown = i.Heard = true; i.Cleared = Catalog.AllEntities & ~Catalog.Bit(i.Truth); }
        /// <summary>Everybody rested and free to be sent, money in hand, and the best the store can supply of every countermeasure.</summary>
        void Muster()
        {
            c.Watch = new Watch(); foreach (var a in c.Living) { if (a.Wounds > 0) { a.Wounds = a.Mending = 0; } a.Burden = 0; c.Assign(a, Duty.Standby); a.FreeOn = c.Day; } c.Stores.Funds = Math.Max(c.Stores.Funds, c.Day < 10 ? 300 : 700);
            foreach (ItemKind k in c.Stores.Items.Select(x => x.Kind).Distinct().ToList()) { var r = c.Supplies(k); if (c.Stores.Items.Where(x => x.Kind == k).All(x => x.Rarity < r)) c.Stores.Add(k, r); }
        }
    }
}

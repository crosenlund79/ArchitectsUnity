using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Strategy
{
    /// <summary>Connected investigations, and what a team can be sent to do at any open case.</summary>
    public sealed partial class Campaign
    {
        /// <summary>Has dice of its own, so that campaigns begun before there were any continue as they would have.</summary>
        Dice Fates { get { if (Threads.State == 0) Threads = new Dice(Seed * 7 + 3); return Threads; } }
        public Inquiry InquiryOf(Incident i) => string.IsNullOrEmpty(i?.Thread) ? null : Inquiries.Find(q => q.Id == i.Thread);
        public static InquiryCatalog.Part PartOf(Incident i) => string.IsNullOrEmpty(i?.Thread) ? null : InquiryCatalog.Get(i.Thread)?.Parts[i.Step];
        public IEnumerable<Inquiry> Running => Inquiries.Where(q => !q.Done && !q.Failed);

        // ---- what can be done about a case -------------------------------------------------------------------------------

        /// <summary>The assignments open for this case tonight, the one that matters most first.</summary>
        public List<Aim> AimsFor(Incident i)
        {
            if (i.Thread == InquiryCatalog.Reading && i.Step == 2) return new List<Aim> { Aim.Recover }; var l = new List<Aim>(); if (PartOf(i) is { } p) l.Add(p.Aim); if (i.Special != Aim.Neutralize && !i.SpecialDone) l.Add(i.Special); if (!l.Contains(Aim.Neutralize) && !l.Contains(Aim.Anchor)) l.Add(Aim.Neutralize); if (!i.Established && !l.Contains(Aim.Recon)) l.Add(Aim.Recon); return l;
        }
        /// <summary>The laboratory has finished with what the last part turned up: the team knows where to look, and the place takes longer to turn on them.</summary>
        public bool Prepared(Incident i) => InquiryOf(i) is { } q && (i.Step > 0 || q.Heard) && Day >= q.ReadyOn;
        /// <summary>It knows us there and has nothing left to wait for.</summary>
        bool Waiting(Incident i) => i.Roused > 0 && i.Stage == 2 && PartOf(i) == null && (i.Seed + i.Visits) % 2 == 0;

        void Commission(Setup s, Incident i, Aim? aim)
        {
            var open = AimsFor(i); int n = s.Team.Count; var a = aim ?? open.First(x => n <= Aims.MaxTeam(x)); s.Aim = a; s.Brief = PartOf(i)?.Brief ?? CaseCatalog.Get(i.Written)?.Brief; s.Prepared = Prepared(i); s.Heard = i.Heard; s.SeenAtHome = i.SeenAtHome; s.Visits = i.Visits; s.Roused = i.Roused; s.Emptied.AddRange(i.Emptied);
            foreach (var x in open) if (x != a && x is not (Aim.Recon or Aim.Neutralize or Aim.Anchor)) s.Also.Add(x); s.Known.AddRange(Exhibits.Where(e => (e.Incident == i.Id || e.Incident == i.Of) && e.Piece > 0).Select(e => e.Piece));
            if (a == Aim.Neutralize && Waiting(i)) { s.Aim = Aim.Survive; s.Also.Clear(); }
        }

        // ---- one leading to the next ---------------------------------------------------------------------------------------

        /// <summary>Begins an investigation when it is time, and opens the next part of one when its place is free.</summary>
        void Pursue()
        {
            if (NextInquiry == 0) NextInquiry = Day + 2 + Fates.Next(2);
            foreach (var q in Running.ToList()) if (q.Waiting && Day >= q.NextOn) Unfold(q);
            if (Day < NextInquiry || Running.Any(q => q.Id is not (SurveillanceCatalog.Listener or InquiryCatalog.Reading))) return; var left = InquiryCatalog.All.Where(s => Inquiries.All(q => q.Id != s.Id)).ToList(); if (left.Count == 0) return; var story = Fates.Pick(left); var fresh = new Inquiry { Id = story.Id, Began = Day, Waiting = true, NextOn = Day }; Inquiries.Add(fresh); Unfold(fresh);
        }
        void Unfold(Inquiry q)
        {
            var s = InquiryCatalog.Get(q.Id); var p = s.Parts[q.Step]; if (Live.Count() >= StrategyCatalog.MaxOpen || Live.Any(i => i.Site == p.Site) || q.Step == 0 && Incidents.Any(i => i.Site == p.Site && !i.Live && i.Ended > Day - 4)) return;   // it waits until somebody can look into it
            var first = p.Back ? Incidents.Find(i => i.Thread == q.Id && i.Step == 0) : null; var last = q.Step > 0 ? Incidents.Find(i => i.Thread == q.Id && i.Step == q.Step - 1) : null;
            var inc = new Incident { Id = NextId++, Seed = first?.Seed ?? 100 + Fates.Next(9900), Truth = s.Kind, Site = p.Site, Family = first?.Family ?? Family(Sites.Get(p.Site)), Opened = Day, Source = q.Step == 0 ? s.Source : "Our own investigation", Thread = q.Id, Step = q.Step, Edition = first?.Edition ?? 1, Of = first?.Id ?? -1, Stage = q.Late ? 1 : 0 };
            if (first != null) { inc.Visits = first.Visits; inc.Roused = first.Roused; inc.Emptied.AddRange(first.Emptied); inc.Leads.AddRange(first.Leads); } if (last is { Established: true }) { inc.Established = true; inc.Cleared = Catalog.AllEntities & ~Catalog.Bit(s.Kind); } else if (last != null) inc.Cleared = last.Cleared;
            inc.NextOn = Day + Pace() + 3; if (q.Id == InquiryCatalog.Reading) { inc.Patron = Patron.Cataloguer; inc.PatronKnown = true; inc.NextOn += 5; } if (q.Id == SurveillanceCatalog.Listener) { inc.NextOn += 3; inc.Heard = q.Heard && q.Step == 0 || q.Step == 1 && Day >= q.ReadyOn; } q.Waiting = false; Incidents.Add(inc); Write(q.Step == 0 ? $"New investigation: {s.Name}" : $"{s.Name}: {Place(File(inc))}", p.Why, true, inc.Id);
        }
        /// <summary>This part is over, well or badly. What was found, if anything, says where to go next.</summary>
        void Follow(Incident i, bool found, Debrief d = null)
        {
            var q = InquiryOf(i); if (q.Id == SurveillanceCatalog.Listener) { if (i.Step == 0) AfterMill(i, found, d); else Finale(i, found, d); return; } var s = InquiryCatalog.Get(q.Id); var p = s.Parts[i.Step]; if (i.Step + 1 >= s.Parts.Length) { q.Failed = !found; q.Done = found; NextInquiry = Day + 5 + Fates.Next(4); return; }
            q.Step = i.Step + 1; q.Waiting = true; q.Late = !found; q.NextOn = Day + 1; q.ReadyOn = found ? Day + (Built("bench") ? 2 : 3) : int.MaxValue; var next = s.Parts[q.Step]; string at = Place(Case.Make(1, s.Kind, Sites.Get(next.Site), i.Family)); if (!found) { Write($"{s.Name}: the trail is cold", $"What was there to be found is gone. It has turned up again all the same: {at}.", true, i.Id); return; }
            Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -2, Kind = p.Photo, Title = p.Find, Text = p.Says, Where = Place(File(i)) }); q.Links.Add(p.Find); if (d != null) { d.Exhibits.Add(p.Find); d.Link = p.Find; d.LinkText = p.Says; d.Next = $"It points to {at}. {p.Lab} That takes {(Built("bench") ? "a day" : "two days")} more; a team that waits for it goes in knowing where to look."; }
            Write($"{s.Name}: {p.Find.ToLowerInvariant()}", $"{p.Says} It points to {at}.", true, i.Id);
        }
        /// <summary>The entity itself is gone, wherever in the investigation that happened.</summary>
        void Conclude(Incident i, Debrief d)
        {
            var q = InquiryOf(i); if (q.Id == SurveillanceCatalog.Listener) { if (i.Step == 0) AfterMill(i, true, d); else Finale(i, true, d); return; } var s = InquiryCatalog.Get(q.Id); bool early = i.Step + 1 < s.Parts.Length; if (early && q.Id == InquiryCatalog.Reading) { Follow(i, true, d); d.LinkText += " The dead man is gone, and by the morning post there is a slip: the post has been filled."; return; } q.Done = true; q.Waiting = false; NextInquiry = Day + 5 + Fates.Next(4); d.Link = s.Name; d.LinkText = early ? $"It ended sooner than anybody expected. {s.End}" : s.End; Write($"{s.Name}: closed", d.LinkText, true, i.Id);
        }
        /// <summary>Now and then there is more at a place than what haunts it.</summary>
        void Complicate(Incident i)
        {
            if (Incidents.Count < 3 || Fates.Next(10) >= 4) return; i.Special = new[] { Aim.Rescue, Aim.Recover, Aim.Protect }[Fates.Next(3)];
            i.News.Add(i.Special switch { Aim.Rescue => "Somebody went in to look for themselves, and has not come out again.", Aim.Recover => "Something the county wants back is somewhere on the property.", _ => "One of the people who saw it is still inside, and will not come out." });
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Strategy
{
    public sealed partial class Campaign
    {
        public IEnumerable<Incident> Live => Incidents.Where(i => i.Live);
        public Incident Find(int id) => Incidents.Find(i => i.Id == id);

        /// <summary>The case file as it stands: the same haunting every time it is opened, with whatever has been ruled out since.</summary>
        public Case File(Incident i)
        {
            var c = Case.Make(i.Seed, i.Truth, Sites.Get(i.Site), i.Family, Month(i.Opened), i.Pool); if (CaseCatalog.Get(i.Written) is { } told) told.Tell(c); if (Built("index")) c.ResearchBudget++; if (Somebody(Strength.GoodEar)) c.ResearchBudget++; c.ResearchBudget = Math.Max(c.ResearchBudget, i.Leads.Count); foreach (var l in i.Leads) c.Investigate(c.Leads[l]); c.Cleared |= i.Cleared; return c;
        }
        /// <summary>Spends one preliminary request on an open case. Takes no time; the number of requests is what is scarce.</summary>
        public string Request(Incident i, int lead) { var c = File(i); var said = i.Live ? c.Investigate(c.Leads[lead]) : null; if (said != null) i.Leads.Add(lead); return said; }

        /// <summary>A new report, at a place where nothing else is going on.</summary>
        Incident Open(Site at = null, string source = null)
        {
            var free = Sites.All.Where(s => Live.All(i => i.Site != s.Key) && !Resting.Any(r => r.StartsWith(s.Key + "@") && int.Parse(r[(s.Key.Length + 1)..]) > Day)).ToList(); if (free.Count == 0 && !Live.Any()) free = Sites.All.ToList();   // the region is never quiet everywhere
            if (free.Count == 0) return null;
            if (at == null || !free.Contains(at)) { int fewest = free.Min(s => Incidents.Count(i => i.Site == s.Key)); at = Dice.Pick(free.Where(s => Incidents.Count(i => i.Site == s.Key) == fewest).ToList()); }
            if (Bag.Count == 0) { for (int k = 0; k < Catalog.Kinds; k++) Bag.Add(k); for (int k = Bag.Count - 1; k > 0; k--) { int j = Dice.Next(k + 1); (Bag[k], Bag[j]) = (Bag[j], Bag[k]); } }
            var kind = (EntityKind)Bag[0]; Bag.RemoveAt(0); var inc = new Incident { Id = NextId++, Seed = Dice.Range(100, 9999), Truth = kind, Site = at.Key, Family = Family(at), Opened = Day, Source = source ?? Dice.Pick(StrategyCatalog.Sources) }; inc.Edition = 1; inc.NextOn = Day + Pace(); Incidents.Add(inc); Complicate(inc); Written(inc);
            Write($"New report: {File(inc).Title}", $"{inc.Source}. {File(inc).Report[0]}", true, inc.Id); return inc;
        }
        /// <summary>Some reports are cases of their own, written out in full. Each is met once, when its entity turns up and its place is free.</summary>
        void Written(Incident i)
        {
            var w = CaseCatalog.All.FirstOrDefault(x => x.Kind == i.Truth && x.Site == i.Site && Incidents.All(o => o.Written != x.Id)) ?? CaseCatalog.All.FirstOrDefault(x => x.Kind == i.Truth && Incidents.All(o => o.Written != x.Id) && Live.All(o => o == i || o.Site != x.Site) && !Resting.Any(r => r.StartsWith(x.Site + "@") && int.Parse(r[(x.Site.Length + 1)..]) > Day));
            if (w == null || Incidents.Count < 3) return; i.Written = w.Id; if (i.Site != w.Site) { i.Site = w.Site; i.Family = Family(Sites.Get(w.Site)); } i.Source = w.Source; i.Special = w.Aim; i.News.Clear(); if (w.News != null) i.News.Add(w.News);
        }
        /// <summary>People come and go; the same family is not haunted twice at the same address.</summary>
        string Family(Site s) { var used = Incidents.Where(i => i.Site == s.Key).Select(i => i.Family).ToHashSet(); var l = Case.Families.Where(f => !used.Contains(f) && Live.All(i => i.Family != f)).ToList(); return l.Count > 0 ? Dice.Pick(l) : Dice.Pick(Case.Families); }
        int Pace() => Dice.Range(StrategyCatalog.PaceLo, StrategyCatalog.PaceHi) + (Built("exchange") ? 2 : 0);
        /// <summary>A place where something has just ended is left in peace for a while.</summary>
        void Rest(string site, int days) { Resting.RemoveAll(r => r.StartsWith(site + "@")); Resting.Add($"{site}@{Day + days}"); }

        void Region()
        {
            foreach (var i in Live.ToList())
            {
                if (Day < i.NextOn) continue; string title = File(i).Title;
                if (i.Truth == EntityKind.Ghost && i.Visits == 0 && PartOf(i) == null && Dice.Chance(.25f)) { End(i, IncidentState.Faded); i.News.Add(StrategyCatalog.Fades); Write($"{title}: quiet", StrategyCatalog.Fades, true, i.Id); continue; }
                if (i.Stage < 2) { i.Stage++; i.NextOn = Day + Pace(); string w = StrategyCatalog.Worse(i.Truth, i.Stage, i.Site); i.News.Add(w); Write($"{title}: {StrategyCatalog.Stages[i.Stage].ToLowerInvariant()}", w, true, i.Id); continue; }
                if (InquiryOf(i) is { } part) { Follow(i, false); part.Failed |= i.Step + 1 >= InquiryCatalog.Get(part.Id).Parts.Length; }
                End(i, IncidentState.Tragedy); string t = StrategyCatalog.Tragedy(i.Truth); i.News.Add(t); Trust(-2); Write($"{title}: too late", $"{t} The county's confidence in us has fallen.", true, i.Id);
            }
            Pursue(); if (Day >= NextReport) { if (Live.Count() + Running.Count(q => q.Waiting) < StrategyCatalog.MaxOpen) Open(); NextReport = Day + Dice.Range(StrategyCatalog.ReportLo, StrategyCatalog.ReportHi); }
        }
        void End(Incident i, IncidentState s) { i.State = s; i.Ended = Day; Rest(i.Site, s == IncidentState.Tragedy ? 9 : s == IncidentState.Followed ? 1 : 5); }

        /// <summary>Days until it next gets worse if nobody goes.</summary>
        public int DaysLeft(Incident i) => Math.Max(0, i.NextOn - Day);
        /// <summary>In plain words, what leaving it alone will mean.</summary>
        public string Prospect(Incident i)
        {
            int d = DaysLeft(i); string when = d <= 1 ? "by tomorrow" : $"in about {d} days"; if (Waiting(i)) return $"It knows us there, and it has stopped hiding. Whoever goes may find it waiting. Left alone, it will end badly {when}."; return i.Stage < 2 ? $"Left alone, it will get worse {when}." : $"Left alone, it will end badly {when}, and the county will hold us to it.";
        }
        public int FeeFor(Incident i, int fee) => (int)Math.Round(fee * StrategyCatalog.FeeShare * (1 + StrategyCatalog.StageFee * i.Stage) / 10f) * 10;
    }
}

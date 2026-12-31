using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Strategy
{
    /// <summary>
    /// The two Architects as the station comes to know them (M010): what they send, whose creatures turn up, what they have seen our people do, and the one meeting there is so far.
    /// It runs beside the county's ordinary troubles with dice of its own, and an Architect only ever goes by what is in <see cref="Dealings"/>.
    /// </summary>
    public sealed partial class Campaign
    {
        public List<Presence> Architects = new(); public List<Contact> Contacts = new(); public List<Dealing> Dealings = new(); public Dice Far = new();
        Dice Afar { get { if (Far.State == 0) Far = new Dice(Seed * 11 + 5); return Far; } }

        public Presence With(Patron p) => Architects.Find(a => a.Who == p);
        public bool Noticed(Patron p) => With(p) is { Contacts: > 0 }; public bool AnyNoticed => Architects.Any(a => a.Contacts > 0);
        /// <summary>It has a name of our own making once the laboratory has put its work together, or once somebody has sat across from it.</summary>
        public bool Named(Patron p) => Studied(p == Patron.Cataloguer ? "hand" : "grafts") || With(p) is { Met: true };
        public string NameOf(Patron p) => Named(p) ? Patrons.Name(p) : p == Patron.Cataloguer ? "whoever keeps the list" : "whoever sews";
        int Endings => Incidents.Count(i => i.State == IncidentState.Closed);

        // ---- what it makes of us ----------------------------------------------------------------------------------------------

        public IEnumerable<Dealing> Seen(Patron p, Agent a) => Dealings.Where(d => d.Who == p && d.Agent == a.Id);
        public Attitude Toward(Patron p, Agent a)
        {
            var l = Seen(p, a).ToList(); if (l.Count == 0) return Attitude.Unaware; int n = l.Sum(d => ContactCatalog.Weigh(p, d.What)); bool hurt = l.Any(d => d.What == Tie.Bled);
            return n <= -5 ? Attitude.Hostility : n <= -2 ? p == Patron.Cataloguer ? Attitude.Irritation : Attitude.Distrust : n < 0 ? p == Patron.Cataloguer ? Attitude.Distrust : Attitude.Irritation : n >= 3 ? Attitude.Respect : hurt && p == Patron.Grafter ? Attitude.Concern : Attitude.Curiosity;
        }
        /// <summary>How it stands to the station as a whole. This is its own opinion and not the sum of the others: what was said counts for more than who did what in the dark.</summary>
        public int Stance(Patron p) => Dealings.Where(d => d.Who == p).Sum(d => ContactCatalog.Weigh(p, d.What) * (d.What is Tie.Answered or Tie.Refused or Tie.Spoke or Tie.Spared ? 2 : 1));
        public string StanceOf(Patron p) => Stance(p) switch { >= 4 => "Well disposed", <= -6 => "Cold", <= -2 => "Reserved", _ => "Watching" };
        void Deal(Patron p, Tie t, int agent, string how, int incident = -1) { if (Person(agent) == null) return; Dealings.Add(new Dealing { Day = Day, Who = p, What = t, Agent = agent, How = how, Incident = incident }); }
        /// <summary>Whoever it has had most to do with and is still here; otherwise whoever was likely to be there.</summary>
        Agent Addressee(Patron p) => Living.OrderByDescending(a => Seen(p, a).Count()).ThenByDescending(a => a.Duty is Duty.Monitoring or Duty.Interpretation).ThenByDescending(a => a.Missions).ThenBy(a => a.Id).FirstOrDefault();

        // ---- messages ---------------------------------------------------------------------------------------------------------

        bool Begun(Patron p)
        {
            if (p == Patron.Cataloguer) return Endings >= ContactCatalog.FirstClosed && Day >= ContactCatalog.FirstDay && (Readings >= ContactCatalog.FirstReadings || Day >= ContactCatalog.Late);
            return With(Patron.Cataloguer) is { Contacts: > 0 } first && Day >= first.Since + 7 && Endings >= ContactCatalog.FirstClosed + 1;
        }
        /// <summary>One of them writes and then sends somebody; the other sends somebody and then has something to write about.</summary>
        static int Needed(Patron p) => p == Patron.Cataloguer ? 2 : 1;
        void Correspond()
        {
            foreach (var p in Patrons.All)
            {
                var a = With(p); if (a == null) { if (!Begun(p)) continue; Architects.Add(a = new Presence { Who = p, NextOn = Day + 1 + Afar.Next(3) }); }
                if (Day >= a.NextOn) { var l = NextLetter(p, a); if (l == null) a.NextOn = Day + 2; else Deliver(l, a); }
                if (a.Contacts >= Needed(p) && Day >= a.NextCase) Send(p, a);
            }
        }
        ContactCatalog.Letter NextLetter(Patron p, Presence a)
        {
            foreach (var l in ContactCatalog.All) if (l.Who == p && !a.Said.Contains(l.Id) && May(l.Id, a)) return l;
            if (Dealings.LastOrDefault(d => d.Who == p && d.Incident >= 0 && Person(d.Agent) is { Alive: true }) is not { } last || Contacts.LastOrDefault(c => c.Who == p) is { } said && said.Day >= last.Day) return null;
            return ContactCatalog.Get($"aside-{p}-{Toward(p, Person(last.Agent))}");
        }
        /// <summary>Each message has its occasion. Without it, it is not sent.</summary>
        bool May(string id, Presence a) => id switch
        {
            "inventory" or "graft" => true, "correction" => Debriefs.Count > 0, "warning" => Stance(a.Who) >= -1 && Warned() != null, "person" => Dealings.Any(d => d.Who == a.Who && d.Incident >= 0 && Person(d.Agent) is { Alive: true }),
            "invitation" => Studied("readers") && Inquiries.All(q => q.Id != InquiryCatalog.Reading), "overdue" => a.Met && a.Volume, "renewal" => a.Met && !a.Volume,
            "dictated" => Dealings.Any(d => d.Who == a.Who && d.What == Tie.Bled && Person(d.Agent) is { Alive: true }), "salve" => Stance(a.Who) > -6 && Living.Any(x => x.Wounds > 0), "complaint" => Dealings.Any(d => d.Who == a.Who && d.What == Tie.Broke && Person(d.Agent) is { Alive: true }), "offer" => a.Cases >= 2 && Stance(a.Who) > -6, _ => false,
        };
        /// <summary>A case it can say something about: nobody has been there and more than one suspicion could be struck out.</summary>
        Incident Warned() => Live.FirstOrDefault(i => i.Visits == 0 && !i.Established && Struck(i) != null);
        EntityKind? Struck(Incident i) { var c = File(i); foreach (var k in c.Suspects) if (k != i.Truth && (c.Candidates & Catalog.Bit(k)) != 0) return k; return null; }
        void Deliver(ContactCatalog.Letter l, Presence a)
        {
            var p = a.Who; if (a.Since < 0) a.Since = Day; a.Contacts++; a.Said.Add(l.Id); a.NextOn = Day + ContactCatalog.Between + Afar.Next(ContactCatalog.Spread) + (l.Id.StartsWith("aside") ? 8 : 0); if (a.NextCase == 0 && a.Contacts >= Needed(p)) a.NextCase = Day + 2;
            Dealing on = l.Id switch { "dictated" => Dealings.Last(d => d.Who == p && d.What == Tie.Bled && Person(d.Agent) is { Alive: true }), "complaint" => Dealings.Last(d => d.Who == p && d.What == Tie.Broke && Person(d.Agent) is { Alive: true }), "overdue" => Dealings.LastOrDefault(d => d.Who == p && d.What == Tie.Took), "renewal" => Dealings.LastOrDefault(d => d.Who == p && d.What is Tie.Spoke or Tie.Spared), _ when l.Id == "person" || l.Id.StartsWith("aside") => Dealings.Last(d => d.Who == p && d.Incident >= 0 && Person(d.Agent) is { Alive: true }), _ => null };
            var who = on != null && Person(on.Agent) is { Alive: true } x ? x : l.Id == "salve" ? Living.OrderByDescending(y => y.Wounds).First() : Addressee(p); var place = l.Id == "warning" ? Warned() : on != null ? Find(on.Incident) : null; string at = place != null ? Place(File(place)) : l.Id == "correction" ? Debriefs[^1].Title is var t && t.StartsWith("The ") ? "the " + t[4..] : t : "the last place", extra = "";
            if (l.Id == "warning") { var k = Struck(place).Value; place.Cleared |= Catalog.Bit(k); place.NextOn += 2; extra = Article(k); place.News.Add($"We have been told, by {NameOf(p)}, that it is not {Article(k)}. So far that has always been true."); }
            string text = string.Format(l.Text, who?.First ?? "nobody", at, extra); Contacts.Add(new Contact { Id = NextId++, Day = Day, Letter = l.Id, Who = p, Agent = who?.Id ?? -1, Incident = place?.Id ?? -1, Text = text }); Write(a.Contacts == 1 ? p == Patron.Cataloguer ? "Somebody has answered" : "Somebody has been in the yard" : l.Title, text, true, place?.Id ?? -1);
        }
        public IEnumerable<Contact> Unanswered => Contacts.Where(c => c.Reply < 0 && (ContactCatalog.Get(c.Letter)?.Answers.Length ?? 0) > 0);
        public string KnowsHow(Contact c) => string.Format(ContactCatalog.Get(c.Letter)?.Knows ?? "", Person(c.Agent)?.First ?? "us", c.Incident >= 0 && Find(c.Incident) is { } i ? Place(File(i)) : "the last place");
        public string Then(Contact c) => c.Reply < 0 ? null : string.Format(ContactCatalog.Get(c.Letter).Answers[c.Reply].Then, Person(c.Agent)?.First ?? "somebody");
        /// <summary>Whoever was addressed gives the answer. It costs nothing and cannot be taken back.</summary>
        public bool Answer(Contact c, int which)
        {
            var l = ContactCatalog.Get(c.Letter); if (l == null || c.Reply >= 0 || which < 0 || which >= l.Answers.Length) return false; var r = l.Answers[which]; var a = With(c.Who); if (r.Tie != Tie.Silent) Deal(c.Who, r.Tie, c.Agent, "It was said to it, in so many words.");
            c.Reply = which; c.RepliedOn = Day; c.Read = true; string then = string.Format(r.Then, Person(c.Agent)?.First ?? "somebody"); Write($"{l.Title}: {char.ToLowerInvariant(r.Say[0])}{r.Say[1..]}", then);
            switch (c.Letter)
            {
                case "graft" when which == 1: if (StrategyCatalog.Research("grafts") is { } s && !Studied(s.Id)) Push(s, 4); break;
                case "salve" when which == 0: if (Person(c.Agent) is { Wounds: > 0 } hurt) { hurt.Wounds--; hurt.Mending = 0; if (hurt.Wounds == 0 && hurt.Duty == Duty.Recovery) Stand(hurt); } break;
                case "invitation" when which == 0: Inquiries.Add(new Inquiry { Id = InquiryCatalog.Reading, Began = Day, Waiting = true, NextOn = Day }); Unfold(Inquiries[^1]); break;
                case "invitation": a.Said.Remove("invitation"); a.NextOn = Day + 10; break;
                case "overdue" when which == 0: a.Volume = false; a.Returned = true; a.NextCase = Math.Max(a.NextCase, Day + ContactCatalog.CaseEvery + 10); Exhibits.RemoveAll(e => e.Title == InquiryCatalog.ReadingRoom.Parts[2].Find); break;
                case "offer" when which == 0: a.Truce = true; a.NextCase = Day + 30; break;
            }
            return true;
        }

        // ---- what belongs to them ---------------------------------------------------------------------------------------------

        /// <summary>One of its creatures turns up in the county: an ordinary case in every other respect. How often depends a little on how we stand with it.</summary>
        void Send(Patron p, Presence a)
        {
            var kind = Patrons.Variants.First(v => v.Patron == p).Kind; if (Live.Count() + Running.Count(q => q.Waiting) >= StrategyCatalog.MaxOpen || Live.Any(i => i.Patron == p)) return;
            var free = Sites.All.Where(s => Live.All(i => i.Site != s.Key) && !Resting.Any(r => r.StartsWith(s.Key + "@") && int.Parse(r[(s.Key.Length + 1)..]) > Day)).ToList(); if (free.Count == 0) return; var at = Afar.Pick(free);
            var inc = new Incident { Id = NextId++, Seed = 100 + Afar.Next(9900), Truth = kind, Site = at.Key, Family = Family(at), Opened = Day, Source = p == Patron.Cataloguer ? "A postman on the early round" : "The county's dog catcher", Edition = 1, Patron = p, PatronKnown = Named(p) }; inc.NextOn = Day + Pace() + 1; Incidents.Add(inc); a.Cases++; a.NextCase = Day + ContactCatalog.CaseEvery + Afar.Next(6) + (Stance(p) >= 4 ? 6 : Stance(p) <= -6 ? -5 : 0);
            inc.News.Add(p == Patron.Cataloguer ? "He was seen from close by. He had something round his wrist that shone, with a number on it." : "It left hair on the wire, and a curl of silver thread with a knot in it."); Write($"New report: {File(inc).Title}", $"{inc.Source}. {File(inc).Report[0]} {inc.News[^1]}", true, inc.Id);
        }

        // ---- the morning after ------------------------------------------------------------------------------------------------

        /// <summary>What its creature, or it itself, was there to see. Nothing that happened anywhere else.</summary>
        void Observed(Mission m, Incident i, Debrief d)
        {
            if (i.Patron == Patron.None) return; if (m.BoundKnown) i.PatronKnown = true; var v = Patrons.Of(i.Patron, i.Truth); string how = m.Principal is { Met: true } ? "It was sitting there." : $"Its {v?.Name.ToLowerInvariant()} was there."; var l = new List<string>();
            foreach (var (what, who) in m.Witness) { var h = m.Hunters[who]; if (Person(h.Who.Id) is not { Alive: true } a) continue; Deal(i.Patron, what, a.Id, how, i.Id); l.Add($"{a.First} {ContactCatalog.Did(what)}"); }
            if (With(i.Patron) == null) Architects.Add(new Presence { Who = i.Patron, NextOn = Day + 4 }); if (l.Count > 0) d.Witnessed = $"{(m.Principal is { Met: true } ? "It saw this itself" : $"What was there belongs to {NameOf(i.Patron)}, and can tell")}: {string.Join("; ", l)}.";
        }
        /// <summary>Whatever came of it, somebody has sat across from one of them, and that part is over.</summary>
        void Meeting(Mission m, Incident i, Debrief d)
        {
            var p = m.Principal; var a = With(i.Patron); a.MetOn = Day; a.NextOn = Day + 6; a.NextCase = Math.Max(a.NextCase, Day + 14); bool all = m.Hunters.All(h => h.State != Condition.Lost), book = m.Relic is { Safe: true }, ended = m.Entity.Neutralized; a.Volume = book; var q = InquiryOf(i); if (q != null) { q.Done = true; q.Waiting = false; }
            var part = PartOf(i) ?? InquiryCatalog.ReadingRoom.Parts[2]; if (book) { Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -2, Kind = part.Photo, Title = part.Find, Text = part.Says, Where = Place(File(i)) }); d.Exhibits.Add(part.Find); q?.Links.Add(part.Find); }
            if (p.Asked.Count > 0 && m.Hunters.Any(h => h.State != Condition.Lost)) { string said = string.Join(" ", p.Asked.OrderBy(x => x).Select(x => Mission.Questions[x].plain)); Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -4, Kind = part.Photo, Title = "What it said", Text = said, Where = Place(File(i)) }); d.Exhibits.Add("What it said"); q?.Links.Add("What it said"); }
            var l = new List<string>(); l.Add(book ? "We have the volume it reads from." : p.BookTaken ? "The volume was in our hands for a while, and is not now." : "It took its volume with it, or left with it under its arm."); if (p.Asked.Count > 0) l.Add(p.Asked.Count == Mission.Questions.Length ? "It answered everything it was asked." : $"It answered {(p.Asked.Count == 1 ? "one question" : "two questions")}."); if (ended) l.Add("The dead man in the clerk's coat has been let go."); if (m.Guest is { Safe: true } g) l.Add($"{g.Name} is at home, and cannot be persuaded to say what was read."); if (!all) l.Add("Not everybody who went in came out. It has their names, and so have we.");
            d.Link = InquiryCatalog.ReadingRoom.Name; d.LinkText = $"{string.Join(" ", l)} It is not dead and nobody tried to make it so. It is somewhere else now, reading."; i.News.Add(d.LinkText); Write($"{InquiryCatalog.ReadingRoom.Name}: we have met", d.LinkText, true, i.Id); if (i.Live) End(i, ended ? IncidentState.Closed : IncidentState.Followed);
        }
    }
}

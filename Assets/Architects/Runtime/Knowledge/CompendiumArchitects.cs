using System.Linq;
using Architects.Strategy;
using Architects.Tactics;

namespace Architects.Knowledge
{
    /// <summary>What is known of the two Architects and of what belongs to them (M010). Every page is earned; a lesson shows the creatures, and leaves who made them to the campaign.</summary>
    public sealed partial class Compendium
    {
        void Behind()
        {
            bool any = C != null && C.AnyNoticed; const string under = "Not of their own accord";
            foreach (var v in Patrons.Variants)
            {
                bool met = C == null || C.Named(v.Patron) || C.Incidents.Any(i => i.Patron == v.Patron && i.PatronKnown && i.Visits > 0); string id = "bound-" + v.Token.ToLowerInvariant(), kind = Catalog.Def(v.Kind).Name.ToLowerInvariant(); var ev = Catalog.Ev(v.Mark);
                var a = Earned(met, id, Shelf.Entities, v.Name, $"{Up(Campaign.Article(v.Kind))} that belongs to somebody. It ends like any other; it does not behave like any other.", "bound", v.Kind == EntityKind.Revenant ? new[] { "the clerk with the number", "number 1140" } : new[] { "grafted wolf", "grafted wolves" }).Under(under).Shown(null, v.Kind == EntityKind.Revenant ? "Number 1140. The coat is county issue." : "The left arm is from something else.", v.Token);
                if (met)
                {
                    a.Say("What it is", v.Lore, $"Everything on the page about {Campaign.Article(v.Kind)} holds: how it is found out, what the field tools do to it, and above all what ends it."); a.Table("What is different", new[] { ("Whom it goes for", v.Kind == EntityKind.Revenant ? v.Habit : v.Second), ("What was put there", v.Kind == EntityKind.Revenant ? string.Format(v.Second, Cfg.CallNear) + $" After that it cannot be called for {Cfg.CallRest} turns." : v.Habit), ("What to do about it", v.Counter) });
                    a.Say("How to know it", $"{ev.Name}: anybody with training can read it, and it can lie anywhere the thing has been. It proves nothing about what the creature is. Seen from close by there is no mistaking it.");
                    if (C != null) { var l = C.Incidents.Where(i => i.Patron == v.Patron && i.PatronKnown && i.Visits > 0).ToList(); if (l.Count > 0) a.Say(Standing.Observed, "Our own cases", l.TakeLast(4).Select(i => $"{Campaign.Short(i.Opened)}, {C.File(i).Title}: {(i.State == IncidentState.Closed ? "ended by us" : i.Live ? "still there" : "over, one way or another")}.").ToArray()); a.Say(Standing.Theory, "Whose it is", C.Named(v.Patron) ? $"It belongs to {Patrons.Name(v.Patron)}." : "Somebody's. The laboratory has too little to go on."); }
                    a.With(Id(v.Kind), Id(v.Mark), "openings"); if (C != null) a.With("who-" + v.Patron.ToString().ToLowerInvariant());
                    var m = Add(Id(v.Mark), Shelf.Evidence, ev.Name, "Says that something here belongs to somebody. It does not say what is here.", "bound", v.Mark == EvidenceKind.WireTag ? new[] { "brass tag", "copper wire" } : new[] { "silver suture", "sutures" }).Shown("photo_" + v.Mark, "From the archive."); m.Say("What it proves", Catalog.Why(v.Mark, 0), $"So far only {Campaign.Article(v.Kind)} has ever been found wearing one, which is a thing to bear in mind and not a proof.").Say("Who reads it", "Anybody with training, close by and with a light.").With(id, "reading");
                }
            }
            if (!any) return; bool one = C.Noticed(Patron.Cataloguer), two = C.Noticed(Patron.Grafter), named = Patrons.All.Any(C.Named);
            var w = Add("correspondents", Shelf.Phenomena, named ? "The Architects" : "Somebody who answers", named ? "Two so far. Very old, very frail, cleverer than we are, and served by things that are neither." : "Somebody has begun to write to the station, and is well informed.", "listening", "the Architects", "Architects", "Architect").Say(Standing.Observed, "What has come", C.Contacts.GroupBy(x => x.Who).Select(g => $"{Up(C.NameOf(g.Key))}: {g.Count()} {(g.Count() == 1 ? "message" : "messages")}, the first on {Campaign.Long(g.First().Day)}.").ToArray());
            w.Say(Standing.Observed, "How they know what they know", "So far there has always been an ordinary way: an open receiver, a county file, something of theirs that was there and saw. Nothing that they have said has needed another explanation. It is worth keeping track of what they can have seen, and of what they cannot.");
            if (named) w.Say(Standing.Theory, "The word", "It is ours. Somebody in the laboratory wrote it on a folder, because everything that we had found so far looked as if it had been arranged. We do not know what they call themselves, or whether there is anybody left whom they would say it to.", "They are not ghosts and they are not devils. What was measured at Pine Ridge, and at the infirmary window, was breathing."); else w.Missing(Standing.Researched, "Who it is", $"Compare what has been sent. {string.Join(" ", new[] { "hand", "grafts" }.Where(s => C.Noticed(StrategyCatalog.Research(s).Patron)).Select(s => $"{StrategyCatalog.Research(s).Name}: {C.CanStudy(s) ?? "the laboratory can begin"}."))}");
            if (one && two) w.Say(Standing.Theory, "What there is between them", "Not friendship. Each has warned us of the other, in passing, the way one speaks of a neighbour. We have seen no sign that they work together, and none that they fight."); w.With("transmissions", "listening");
            foreach (var p in Patrons.All)
            {
                bool know = C.Named(p); var pr = C.With(p); bool cat = p == Patron.Cataloguer; var a = Earned(know, "who-" + p.ToString().ToLowerInvariant(), Shelf.Entities, cat ? "The Cataloguer" : "The Grafter", cat ? "Keeps a list of everybody. Courteous, exact, and quite unable to see what is wrong with that." : "Mends what is broken, whether or not it wants to be mended.", "bound", cat ? new[] { "the Cataloguer", "Cataloguer" } : new[] { "the Grafter", "Grafter" }).Under("Whose they are").Shown(null, cat ? pr is { Met: true } ? "Drawn from memory, the morning after." : "Drawn from what two librarians and a night porter remember." : "Drawn from what a farm boy saw through a hedge.", Patrons.Token(p)); if (!know) continue;
                a.Say(Standing.Researched, "What we have established", StrategyCatalog.Research(cat ? "hand" : "grafts") is var s && C.Studied(s.Id) ? s.Finding : "We have met it. Everything else is guesswork.", cat ? "It writes, and is written to. It asks for a chair, a lamp and a shut door." : "He writes in a hurry, through other people's hands. He is never where the letter was posted.");
                a.Say(Standing.Theory, "What it wants", cat ? "Nothing that it would call harm. It believes that a person who is written down is safe, and that nobody else is taking the trouble." : "To put things right. It does not occur to him that there might be two opinions about what is right.");
                a.Table("How it stands to us", new[] { ("The station", C.StanceOf(p)) }.Concat(C.Living.Where(x => C.Toward(p, x) != Attitude.Unaware).Take(6).Select(x => (x.Name, $"{(cat ? "It" : "He")} {ContactCatalog.About(C.Toward(p, x))} {x.First}.")))); a.Say("What serves it", $"{Patrons.Variants.First(v => v.Patron == p).Name}. Most creatures serve nobody."); if (cat) { var q = C.Exhibits.LastOrDefault(e => e.Title == "What it said"); if (q != null) a.Say(Standing.Observed, "What it said", q.Text); }
                a.With("correspondents", "bound-" + Patrons.Variants.First(v => v.Patron == p).Token.ToLowerInvariant());
            }
        }
    }
}

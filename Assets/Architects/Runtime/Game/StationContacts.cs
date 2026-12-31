using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>What has been said to the station by somebody who ought not to know it is there (M010): the messages, the answers, and what is behind each of them.</summary>
    public sealed partial class Station
    {
        void Correspondence(VisualElement v)
        {
            if (C.Unanswered.Any()) { v.Text("WAITING FOR AN ANSWER", "type head"); foreach (var x in C.Unanswered.Reverse().ToList()) Message(v, x); v.Text("WHO WRITES TO US", "type head"); }
            foreach (var a in C.Architects.Where(a => a.Contacts > 0))
            {
                bool named = C.Named(a.Who); var c = v.Box("job row seen"); var ph = c.Box("print contact-face"); ph.Box("print-image").style.backgroundImage = named ? A.Face(Patrons.Token(a.Who)) : A.Texture("contact_unknown"); var t = c.Box("ptext"); var h = t.Box("row"); string name = C.NameOf(a.Who); h.Text(char.ToUpperInvariant(name[0]) + name[1..], "job-name grow"); h.Text(C.StanceOf(a.Who), "job-side");
                t.Say(named ? a.Met ? $"We have sat across from it, on {Campaign.Short(a.MetOn)}." : ContactCatalog.Of(a.Who, "Our own name for it. Nobody at the station has seen it.") : "We do not know who this is. The laboratory could compare what it has sent.", "type fine");
                var known = C.Dealings.Where(d => d.Who == a.Who).GroupBy(d => (d.Agent, d.What)).Select(g => (n: g.Count(), d: g.Last())).Reverse().Take(4).ToList(); if (known.Count > 0) t.Text(a.Who == Patron.Grafter ? "WHAT HE HAS SEEN OF US" : "WHAT IT HAS SEEN OF US", "type head"); foreach (var (n, d) in known) t.Text($"{Campaign.Short(d.Day)}  {C.Person(d.Agent)?.First} {ContactCatalog.Of(a.Who, ContactCatalog.Did(d.What))}{(n > 1 ? $", {n} times" : "")}. {ContactCatalog.Of(a.Who, d.How)}", "type fine");
                if (Lexicon.Book.Get(named ? "who-" + a.Who.ToString().ToLowerInvariant() : "correspondents") != null) { var id = named ? "who-" + a.Who.ToString().ToLowerInvariant() : "correspondents"; t.Box("row").Press("In the compendium", "ink-button tight", () => app.Read(id)); }
            }
            var old = C.Contacts.Except(C.Unanswered).Reverse().ToList(); if (old.Count > 0) v.Text("WHAT HAS COME BEFORE", "type head"); foreach (var x in old) Message(v, x);
        }
        void Message(VisualElement v, Contact x)
        {
            var l = ContactCatalog.Get(x.Letter); if (l == null) return; bool open = x.Reply < 0 && l.Answers.Length > 0; var c = v.Box(open ? "job row seen noticed" : "job row seen"); var ph = c.Box("print seen-print"); ph.Box("print-image").style.backgroundImage = A.Texture(l.Picture); var t = c.Box("ptext"); var h = t.Box("row"); h.Icon(A, ContactCatalog.Icon(l.Way), "night-icon"); h.Text(l.Title, "job-name grow"); h.Text($"{Campaign.Short(x.Day)}, {ContactCatalog.Name(l.Way).ToLowerInvariant()}", "job-side");
            t.Say(x.Text, "type"); t.Text("How it could know: " + C.KnowsHow(x), "type fine"); if (C.Then(x) is { } then) { t.Text($"{Campaign.Short(x.RepliedOn)}  {l.Answers[x.Reply].Say}.", "type fine good"); t.Say(then, "meaning"); return; }
            if (!open) return; t.Text($"{C.Person(x.Agent)?.First ?? "Somebody"} answers for the station. It cannot be taken back.", "type fine"); var r = t.Box("row wrap"); for (int i = 0; i < l.Answers.Length; i++) { int n = i; r.Press(l.Answers[i].Say, "ink-button choice", () => { app.Click(); C.Answer(x, n); app.Autosave(); app.Bind(); Draw(); }).Hover(l.Answers[i].Say, Costs(x.Letter, i)); }
        }
        /// <summary>What an answer commits the station to, where it commits it to anything.</summary>
        static string Costs(string letter, int i) => (letter, i) switch
        {
            ("graft", 1) => "The laboratory gets a sample and a start on it.", ("salve", 0) => "One wound closes at once.", ("invitation", 0) => "Opens a connected investigation in three parts. It takes several nights, and the last of them is a meeting.", ("invitation", 1) => "It will ask again.", ("overdue", 0) => "The volume leaves the archive. Its creatures stay away for longer.", ("overdue", 1) => "The volume stays.", ("offer", 0) => "None of his creatures for a month.",
            _ => "Nothing is spent or won by it. It will remember who said it.",
        };
        /// <summary>Whom somebody is known to, on the page where one looks for what they have been through.</summary>
        void KnownTo(VisualElement v, Agent a)
        {
            var l = Patrons.All.Where(p => C.Noticed(p) && C.Toward(p, a) != Attitude.Unaware).ToList(); if (l.Count == 0) return; v.Text("KNOWN TO OTHERS", "type head");
            foreach (var p in l) { var r = v.Box("memory"); r.Icon(A, "bound", "night-icon"); var t = r.Box("ptext"); string name = C.NameOf(p); t.Text($"{char.ToUpperInvariant(name[0])}{name[1..]} {ContactCatalog.About(C.Toward(p, a))} {a.First}.", "memory-text"); t.Text($"{a.First} {string.Join(", ", C.Seen(p, a).GroupBy(d => d.What).Select(g => ContactCatalog.Of(p, ContactCatalog.Did(g.Key)) + (g.Count() > 1 ? $" ({g.Count()} times)" : "")))}.", "type fine"); }
        }
    }
}

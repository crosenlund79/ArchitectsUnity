using System;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>The case journal: everything found, what it means, and what has been said and done tonight.</summary>
    public sealed partial class Hud
    {
        // ---- journal ---------------------------------------------------------------------------------------------------

        public void ToggleJournal() { bool on = !JournalOpen; journal.Show(on); if (on) Fill(); app.Sound.Ui("ui/click", .3f, .8f); }
        void Open(string t) { tab = t; if (!JournalOpen) ToggleJournal(); else Fill(); }
        void Fill()
        {
            jtabs.Clear(); foreach (var t in (M.Guided ? new[] { "Guide" } : Array.Empty<string>()).Concat(new[] { "Assignment", "Findings", "Assessment", "Field tools", "Radio", "Presence", "Case file" })) { var tt = t; jtabs.Press(t, tab == t ? "jtab on" : "jtab", () => { tab = tt; Fill(); }); }
            jbody.Clear();
            switch (tab)
            {
                case "Guide":
                    jbody.Text(M.Entity.Neutralized ? "Neutralised." : Lesson.Now(M).title + ": " + Lesson.Now(M).text, "jnote");
                    if (M.Teaching || M.Identified == M.Entity.Kind) foreach (var (title, lines) in Lesson.Guide(M)) { var e = jbody.Box("entry key"); e.Text(title, "etitle"); foreach (var l in lines) e.Text(l, "etext guide-line"); }
                    break;
                case "Assignment":
                    jbody.Text(Aims.About(M.Primary), "jnote"); foreach (var g in M.Goals) { var e = jbody.Box(g.Primary ? "entry key" : "entry"); var r = e.Box("row"); r.Text(g.Text, "etitle"); r.Text(g.Failed ? "no longer possible" : g.Done ? "done" : g.Met ? "in hand" : g.Primary ? "the assignment" : "if possible", "ewhere"); e.Text(g.How, "etext"); }
                    if (M.Circumstances.Count > 0) { var e = jbody.Box("entry"); e.Text("Tonight", "etitle"); foreach (var c in M.Circumstances) e.Text(c, "etext"); }
                    break;
                case "Findings":
                    if (M.Journal.Count == 0) jbody.Text("Nothing yet. Investigators notice what their training and instruments let them read as they move through the building; nothing has to be ordered. Stand close to the occupant to read people, and bring a light into dark rooms.", "jnote");
                    foreach (var j in Enumerable.Reverse(M.Journal)) { var jj = j; var e = jbody.Press(null, j.Key ? "entry key" : "entry", () => { v.ShowStorey(jj.Cell); v.Rig.Look(Layout.World(jj.Cell), true); }); var r = e.Box("row"); r.Text(j.Title, "etitle"); r.Text($"{(j.Turn == 0 ? "Before" : $"Turn {j.Turn}")}, {j.Where}{(j.Finding != null ? ", " + j.Finding.By : "")}", "ewhere"); e.Text(j.Text, "etext"); if (j.Finding != null) Conclusion(e, j.Finding); }
                    break;
                case "Assessment":
                    jbody.Text("What is still possible is worked out from everything found. Supported: something found speaks for it. Ruled out: something found does not fit it. When one remains it is confirmed, and its countermeasure is given here.", "jnote");
                    foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>())
                    {
                        var d = Catalog.Def(k); bool live = (M.Candidates & Catalog.Bit(k)) != 0; var e = jbody.Box(live ? (M.Identified == k ? "entry key" : "entry") : "entry ruled"); var r = e.Box("row"); r.Text(d.Name, "etitle"); int bit = Catalog.Bit(k); var backs = M.Findings.Where(f => (f.Supported & bit) != 0).ToList(); r.Text(M.Identified == k ? "confirmed" : live ? backs.Count > 0 ? "supported" : "possible" : M.Case.Suspects.Contains(k) || M.Teaching ? "ruled out" : "not suspected", "ewhere"); e.Text(d.Lore, "etext");
                        if (live) e.Text($"Countermeasure: {d.Counter} {d.Conditions}", "etext dim");
                        if (live && backs.Count > 0) e.Text($"Supported by: {string.Join("; ", backs.Select(f => $"{f.Title.ToLowerInvariant()} ({f.By}, turn {f.Turn})"))}.", "etext dim");
                        if (!live) e.Text(M.Findings.FirstOrDefault(f => (f.RuledOut & bit) != 0) is { } no ? $"Ruled out on turn {no.Turn} by {no.By}: {no.Title.ToLowerInvariant()}. {no.Why}" : M.Teaching ? "In this lesson the entity is known from the start." : (M.Case.Cleared & bit) != 0 ? "Ruled out before the drive, by research or by an earlier night here." : "Nothing in the case file ever pointed to it.", "etext dim");
                    }
                    break;
                case "Field tools":
                    jbody.Text("Everyone carries two of these. They work against almost anything, and end nothing: each puts a condition on the entity that costs it something on its next turn and is an opening for the others until then. After it wears off, the entity is on its guard against the same thing for a turn, and it is never stopped outright two turns running.", "jnote");
                    foreach (var k in Catalog.FieldTools)
                    {
                        var sp = Catalog.Spec(k); var e = jbody.Box("entry"); var r = e.Box("row"); r.Text($"{sp.Name}: {Catalog.Gives(k).ToString().ToLowerInvariant()}", "etitle"); r.Text($"{sp.Ap} AP, {sp.Charges} uses, {sp.Range:0} m", "ewhere"); e.Text(sp.Help, "etext");
                        foreach (var d in Catalog.Entities.Where(d => (M.Candidates & Catalog.Bit(d.Kind)) != 0)) e.Text($"{d.Name}: {Catalog.Against(k, d.Kind) ?? "no use at all."}", "etext dim");
                    }
                    foreach (var d in Catalog.Entities.Where(d => (M.Candidates & Catalog.Bit(d.Kind)) != 0)) { var e = jbody.Box("entry key"); var r = e.Box("row"); r.Text($"Ending a {d.Name.ToLowerInvariant()}", "etitle"); r.Text($"exposed at {M.NeededFor(d.Kind)} openings", "ewhere"); e.Text($"{Catalog.WhyNot(d.Kind)} {d.Counter} Exposed: {char.ToLowerInvariant(Catalog.ExposedGives(d.Kind)[0])}{Catalog.ExposedGives(d.Kind)[1..]}", "etext"); }
                    break;
                case "Radio":
                    foreach (var c in Enumerable.Reverse(M.Comms)) { var e = jbody.Box(c.Urgent ? "entry key" : "entry"); var r = e.Box("row"); r.Text(c.Who >= 0 ? M.Hunters[c.Who].Name : "Base", "etitle"); r.Text($"Turn {c.Turn}", "ewhere"); if (c.Code != null) e.Text($"\"{c.Code}\"", "etext code"); e.Text(c.Plain, "etext"); }
                    break;
                case "Presence":
                    jbody.Text($"Now: {M.Mood}, {M.Aggression:0} of 100. At 100 it stops pretending, ready or not. Every entity has its own tolerance; a detective on the team softens intrusions.", "jnote");
                    foreach (var (d, why, t) in Enumerable.Reverse(M.AggressionLog)) { if (why == null) continue; var e = jbody.Box("entry"); var r = e.Box("row"); r.Text($"{(d > 0 ? "+" : "")}{d:0.#}", d > 0 ? "etitle bad" : "etitle"); r.Text($"Turn {t}", "ewhere"); e.Text(why, "etext"); }
                    break;
                default:
                    jbody.Text($"{M.Case.Title}, {M.Case.Date}. {M.Case.Summary}", "etext"); foreach (var l in M.Case.Report) jbody.Text("— " + l, "etext"); foreach (var l in M.Case.Leads.Where(l => l.Done)) jbody.Text($"Research, {l.Title}: {(l.Tests == M.Case.Truth ? l.Yes : l.No)}", "etext dim");
                    break;
            }
        }
    }
}

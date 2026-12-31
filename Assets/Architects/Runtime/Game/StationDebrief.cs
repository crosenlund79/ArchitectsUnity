using System;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>The morning after: one folder with what the night cost and what it brought.</summary>
    public sealed partial class Station
    {
        public void ShowDebrief(VisualElement into, Debrief d, Action done)
        {
            into.Clear(); var f = into.Box("folder-page"); f.style.backgroundImage = A.Texture("folder_manila"); var head = f.Box("folder-head"); head.Text("DEBRIEFING", "folder-tab"); head.Text(d.Title, "folder-title"); head.Box("grow"); head.Text(Campaign.Long(d.Day), "folder-fund"); var cols = f.Box("folder-cols"); int home = d.People.Count(p => !p.Lost);
            var l = cols.Box("paper wide"); l.style.backgroundImage = A.Texture("paper_sheet"); l.Text(d.Outcome switch { Outcome.Neutralized => "Case closed", Outcome.Fulfilled when string.IsNullOrEmpty(d.Brought) => "It has been spoken to", Outcome.Fulfilled => d.Aim switch { Aim.Recon => d.Unseen ? "In and out, unseen" : "Back with what we needed", Aim.Survive => "Out alive", _ => "Done, and it is still there" }, Outcome.Withdrawn => home == d.People.Count ? "Withdrawn, everyone safe" : "Withdrawn", Outcome.Abandoned => "Called back", _ => "Nobody came back" }, "paper-title");
            l.Text(d.Outcome switch { Outcome.Neutralized => $"It was {Campaign.Article(d.Truth)}. It is over, and the county has been told as much as it wants to know.", Outcome.Fulfilled when string.IsNullOrEmpty(d.Brought) => "Somebody has sat across from it, and come home to say so.", Outcome.Fulfilled => $"{d.Brought} What haunts the place is still there{(d.Unseen ? ", and does not know that anybody came" : "")}. The next team starts from what this one found.", Outcome.Withdrawn => "Whatever is there is still there, and now it knows our faces. What was learned is in the file.", Outcome.Abandoned => "The file goes back in the drawer. Nothing that was found came home with the team.", _ => "The van was found at first light with its doors open." }, "type");
            if (d.Outcome != Outcome.Neutralized) l.Text(d.Knew ? $"The team is sure of one thing: it is {Campaign.Article(d.Truth)}." : "What it is has not been established.", "type");
            var row = l.Box("fates"); foreach (var p in d.People) { var a = C.Agents.Find(x => x.Id == p.Agent); var c = row.Box(p.Lost ? "fate lost" : "fate"); c.Box("fportrait").style.backgroundImage = A.Face(a.Avatar); c.Text(p.Name, "ink-name"); c.Text(p.State + (p.Rescued ? ", rescued" : ""), p.Lost || p.Wounds > 1 ? "type fine bad" : "type fine"); if (!p.Lost && p.Xp > 0) c.Text($"+{p.Xp} experience{(p.Promoted ? $", now {StrategyCatalog.Ranks[a.Rank].ToLowerInvariant()}" : "")}", "type fine"); if (p.Wounds >= StrategyCatalog.WoundsToGround) c.Text(a.Duty == Duty.Recovery ? "In the infirmary" : "No bed free", "type fine"); if (p.Note != null) c.Text(p.Note, "type fine personal"); }
            if (d.LinkText != null && d.LinkText != "") { l.Text(d.Next is { Length: > 0 } ? "WHERE IT POINTS" : "THE END OF IT", "type head"); l.Text($"{d.Link}. {d.LinkText}", "type"); if (d.Next is { Length: > 0 }) l.Text(d.Next, "type"); }
            if (!string.IsNullOrEmpty(d.Witnessed)) { l.Text("WHO ELSE WAS THERE", "type head"); l.Say(d.Witnessed, "type"); }
            l.Text($"RECOVERED EVIDENCE  ({d.Found} of {d.Total} read)", "type head"); if (d.Exhibits.Count == 0) l.Text("Nothing new for the archive.", "type"); else { var ev = l.Box("row wrap"); foreach (var x in C.Exhibits.Where(e => e.Incident == d.Incident && e.Day == d.Day).Take(8)) { var c = ev.Box("evidence"); c.Box("evidence-photo").style.backgroundImage = A.Texture("photo_" + x.Kind); c.Text(x.Title, "type fine"); } }
            var r = cols.Box("paper narrow"); r.style.backgroundImage = A.Texture("paper_sheet"); void Line(string a, string b, string cls = "type") { var w = r.Box("row book-row"); w.Text(a, "key-ink"); w.Text(b, cls + " grow"); }
            r.Text("ACCOUNT", "type head"); Line("Assignment", Aims.Name(d.Aim)); Line("County fee", d.Fee > 0 ? $"${d.Fee}" : "none"); if (d.Cash > 0) Line("Found there", $"${d.Cash}"); Line("Fuel, plates, silver", $"-${d.Cost}"); Line("Fund now", $"${C.Stores.Funds}");
            r.Text("EQUIPMENT", "type head"); foreach (var x in d.Equipment) Line("Brought back", x); foreach (var x in d.Verses) Line("Verse", x); foreach (var x in d.LostEquipment) Line("Left behind", x, "type bad"); if (d.Reissued > 0) Line("Re-issued", $"{d.Reissued} standard {(d.Reissued == 1 ? "piece" : "pieces")}"); if (d.Equipment.Count + d.Verses.Count + d.LostEquipment.Count + d.Reissued == 0) r.Text("Everything came back that went out.", "type");
            r.Text("WHAT IT CHANGES", "type head"); var i = C.Find(d.Incident); if (d.Exhibits.Count > 0 && i.Established) r.Text($"The laboratory now has {C.Samples(i.Truth)} exhibits from {Campaign.Article(i.Truth)} to work on.", "type"); else if (d.Exhibits.Count > 0) r.Text("The exhibits will teach us something once we know what left them.", "type"); if (i.Live) r.Text(C.Prospect(i), "type"); if (d.People.Any(p => p.Lost)) r.Text("There is an empty locker upstairs. Applicants can be seen in Personnel.", "type"); r.Text($"The county's confidence: {C.Confidence.ToLowerInvariant()}.", "type"); r.Text($"{d.Turns} {(d.Turns == 1 ? "turn" : "turns")} in the field. A day has passed.", "type fine");
            var foot = f.Box("brief-foot"); foot.Box("grow"); foot.Press("Back to the station", "big", () => { app.Click(); done(); });
        }
    }
}

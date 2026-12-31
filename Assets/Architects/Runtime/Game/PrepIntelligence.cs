using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Knowledge;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// Everything the station knows about a case in one place, and what a planned team would be missing. It only ever uses what has been found out:
    /// what is still possible is treated as possible, and nothing is ruled out here that the player has not ruled out.
    /// </summary>
    public sealed partial class Prep
    {
        void Intelligence()
        {
            c = C.File(i); var f = Folder(c.Title, "INTELLIGENCE"); var cols = f.Box("folder-cols"); var A = app.Assets; var live = Catalog.In(c.Candidates).ToList();
            var left = cols.Box("paper narrow intel"); left.style.backgroundImage = A.Texture("paper_sheet"); var v = left.Scroll("grow"); v.Text(i.Established ? "WHAT IT IS" : "WHAT IT COULD BE", "type head");
            foreach (var k in c.Suspects.Concat(live).Distinct()) { bool may = live.Contains(k), sure = i.Established && k == i.Truth; var r = v.Box(may ? "intel-face" : "intel-face out"); r.Box("intel-photo").style.backgroundImage = A.Face(Icons.Face(k)); var t = r.Box("ptext"); t.Reference(Compendium.Id(k), "intel-name"); t.Text(sure ? "Established" : !may ? "Ruled out" : live.Count == 1 ? "All that is left, not yet confirmed" : "Possible", sure ? "type fine bad" : "type fine"); if (may) t.Say(Catalog.Def(k).Counter, "type fine"); if (may && C.Knows(k)) t.Say($"Researched: {StrategyCatalog.Research(StrategyCatalog.Notes(k)).Gives}", "type fine good"); }
            if (i.PatronKnown && i.Patron != Patron.None && Patrons.Of(i.Patron, i.Truth) is { } own) { bool sure = i.Established || live.Count == 1; var b = v.Box("intel-face"); b.Box("intel-photo").style.backgroundImage = sure ? A.Face(own.Token) : A.Texture("photo_" + own.Mark); var bt = b.Box("ptext"); bt.Text($"It belongs to {C.NameOf(i.Patron)}", "type"); bt.Say(sure ? $"{own.Habit} {own.Counter}" : $"{Catalog.Ev(own.Mark).Name}. It says whose the thing is, and not what it is. Expect it to behave as others of its kind do not.", "type fine"); }
            v.Text("FROM THE LISTENING ROOM", "type head"); bool any = false; if (i.Heard) { any = true; v.Say("Something has been heard in one of its rooms. The team will be told which on the way in: begin there.", "type"); }
            foreach (var r in C.Recordings.Where(r => r.About == i.Id).Reverse().Take(3)) { any = true; v.Text($"{Campaign.Short(r.Day)}, {(r.Sure ? "established" : "only a guess")}", r.Sure ? "type fine good" : "type fine"); v.Say(r.Read ? r.Meaning : r.Text, "type"); } foreach (var o in C.Observations.Where(o => o.About == i.Id).Reverse().Take(2)) { any = true; v.Text($"{Campaign.Short(o.Day)}, from the observation desk", "type fine good"); v.Say(o.Text + (string.IsNullOrEmpty(o.Cost) ? "" : " " + o.Cost), "type"); } if (!any) v.Say(C.Built("apparatus") ? "Nothing yet. The observation desk could listen to the place on purpose." : "Nothing yet. Recordings that are read now and then concern an open case.", "type fine");

            var mid = cols.Box("paper intel-map"); mid.style.backgroundImage = A.Texture("paper_sheet"); var site = Sites.Get(i.Site); var h = mid.Box("row"); h.Text("THE PLACE", "type head grow"); h.Reference(Compendium.Id(site), "codex-see"); var nights = C.Debriefs.Where(d => C.Find(d.Incident)?.Site == i.Site).ToList();
            if (SitePlan.Draw(mid, C, i, A)) { mid.Text($"Drawn from {(nights.Count == 1 ? "one visit" : $"{Math.Max(1, nights.Count)} visits")}. Only rooms somebody from the station has stood in are on it.", "type fine"); } else { var ph = mid.Box("print intel-place"); ph.Box("print-image").style.backgroundImage = A.Texture("case_" + i.Site); mid.Text("Nobody from the station has been inside. There is no plan, only the photograph that came with the report. A reconnaissance would change that.", "type"); }
            var mv = mid.Scroll("grow"); if (!string.IsNullOrEmpty(i.Room)) mv.Say(i.RoomSure ? $"Haunting room, confirmed: the {i.Room}. If it is left to itself it shows itself there and nowhere else." : $"Suspected haunting room: the {i.Room}. One more sign from there would settle it.", i.RoomSure ? "type bad" : "type");
            var found = C.Exhibits.Where(e => e.Incident == i.Id || e.Incident == i.Of).ToList(); mv.Text("EVIDENCE FROM THERE", "type head"); if (found.Count == 0) mv.Text("None in the archive.", "type fine"); foreach (var e in found) mv.Say($"{e.Title}, {e.Where}, {Campaign.Short(e.Day)}. {(Points(e) is { } p ? p : "")}", "type fine");
            if (nights.Count > 0) { mv.Text("WHO HAS BEEN THERE", "type head"); foreach (var d in nights.AsEnumerable().Reverse().Take(4)) mv.Text($"{Campaign.Short(d.Day)}: {string.Join(", ", d.People.Select(x => x.Name.Split(' ')[0]))}. {(C.Find(d.Incident) == i ? "" : "An earlier case. ")}{d.Found} of {d.Total} pieces of evidence.", "type fine"); } if (i.Roused > 0) mv.Text("It has met us before, and starts more restless.", "type fine bad");

            var right = cols.Box("paper narrow intel"); right.style.backgroundImage = A.Texture("paper_sheet"); right.Text($"THE TEAM AS PLANNED: {Aims.Name(aim).ToUpperInvariant()}", "type head"); right.Text(team.Count == 0 ? "Nobody chosen yet." : string.Join(", ", team.Select(a => a.First)), "type"); var rv = right.Scroll("grow"); Concerns(rv, true);
            var foot = f.Box("brief-foot"); foot.Press("Case file", "big plain dark", () => { app.Click(); CaseFile(); }); foot.Box("grow"); foot.Press("Choose the team", "big", () => { app.Click(); Team(); });
        }
        static string Points(Exhibit e) => e.Piece < 0 || e.Kind == EvidenceKind.Behaviour ? null : Catalog.Ev(e.Kind).Fits is var fits && fits == Catalog.AllEntities ? null : $"Points to {Finding.AnyOf(fits)}.";
        bool Holds(ItemKind k) => team.Any(a => kit.TryGetValue(a.Id, out var l) && l.Any(x => x.Kind == k) || belt.TryGetValue(a.Id, out var b) && b.Contains(k)); bool Trained(Expertise e) => team.Any(a => (a.Skill & e) != 0);

        /// <summary>What the planned team lacks, worst first, then what would help. Going anyway is always allowed.</summary>
        List<(string icon, string text, int grave)> Lacks()
        {
            var l = new List<(string, string, int)>(); var live = Catalog.In(c.Candidates).ToList(); bool end = aim is Aim.Neutralize or Aim.Anchor, look = aim == Aim.Recon; if (team.Count == 0) return l;
            var bare = live.Where(k => !Holds(Catalog.Def(k).Tool)).ToList(); string Tool(EntityKind k) => Catalog.Spec(Catalog.Def(k).Tool).Name.ToLowerInvariant(); string One(EntityKind k) => Campaign.Article(k);
            if (end && live.Count == 1 && bare.Count == 1) l.Add((Icons.Of(Catalog.Def(live[0]).Tool), $"Nobody carries a {Tool(live[0])}. {Cap(One(live[0]))} cannot be ended without one.", 2)); else if (end && bare.Count == live.Count && live.Count > 1) l.Add(("neutralize", $"Nothing they carry would end any of what this could be: {string.Join(", ", live.Select(One))}.", 2)); else if (end) foreach (var k in bare) l.Add((Icons.Of(Catalog.Def(k).Tool), $"No {Tool(k)}: if it is {One(k)}, they can hold it off and find out, not end it.", 1));
            if (!i.Established)
            {
                bool meter = Holds(ItemKind.EmfMeter), camera = Holds(ItemKind.CaptureCamera), uv = Holds(ItemKind.UvLamp); if (!meter && live.Any(k => (Catalog.Ev(EvidenceKind.Emf).Fits & Catalog.Bit(k)) != 0)) l.Add(("emf_meter", "No EMF meter: a field anomaly would go unread, and nothing would lead them to it.", look ? 2 : 1));
                if (!camera && live.Contains(EntityKind.Ghost) && !bare.Contains(EntityKind.Ghost)) l.Add(("capture_camera", "No capture camera: a figure on a plate would not be found.", 1)); if (!uv && live.Contains(EntityKind.Vampire)) l.Add(("uv_lamp", "No ultraviolet lamp: blood that has been wiped away stays invisible.", look ? 1 : 0));
                foreach (var e in Catalog.Expertises.Select(x => x.e)) { if (Trained(e)) continue; var blind = Catalog.Evidence.Where(x => Catalog.Tells(x.Kind) && (x.Skill & e) != 0 && !team.Any(a => (x.Skill & a.Skill) != 0) && live.Any(k => (x.Fits & Catalog.Bit(k)) != 0)).Select(x => x.Name.ToLowerInvariant()).Distinct().ToList(); if (blind.Count > 0) l.Add(("personnel", $"Without {(e == Expertise.Occultist ? "an" : "a")} {e.ToString().ToLowerInvariant()}, this would go unrecognised: {string.Join(", ", blind)}.", look ? 1 : 0)); }
            }
            if (live.Contains(EntityKind.Ghost) && end && !Holds(ItemKind.BindingLine)) l.Add(("binding_line", "A binding line on somebody's belt would hold a ghost for a second plate.", 0)); if (live.Contains(EntityKind.Possession) && end && !Trained(Expertise.Occultist)) l.Add(("rite_book", "An occultist reads the verses more strongly.", 0)); if (live.Contains(EntityKind.Revenant) && end && !Trained(Expertise.Occultist) && live.Count == 1) l.Add(("anchor_stone", "An occultist would know the anchor from an ordinary thing.", 0));
            if (!Holds(ItemKind.MedicalBag) && !look) l.Add(("medical_bag", "No medical bag. Whoever goes down has to be carried.", team.Count > 1 ? 0 : 1)); foreach (var a in team) { if (a.Wounds > 0) l.Add(("hurt", $"{a.First} goes out already wounded.", 1)); if (a.Burdened) l.Add(("entranced", $"{a.Weighs}: {a.First} is not over it, and the place will feel it.", 1)); }
            if (team.Count == 1 && !look) l.Add(("struggling", "Alone, there is nobody to pull them free.", 1)); if (InquiryNotReady() is { } wait) l.Add(("research", wait, 1)); return l.OrderByDescending(x => x.Item3).ToList();
        }
        /// <summary>In a connected investigation, going before the laboratory or the receivers are done means going with less.</summary>
        string InquiryNotReady()
        {
            if (C.InquiryOf(i) is not { } q || C.Prepared(i) || q.Late) return null; if (q.Id == SurveillanceCatalog.Listener) return i.Step == 0 ? C.Windows.FirstOrDefault(w => w.Id == SurveillanceCatalog.MillNight.Id) is { Over: false } w ? $"The hour the voice gave has not come: {Campaign.Short(w.Opens)}. With somebody at the receivers, the team would know which room to begin with." : null : null; return i.Step > 0 ? $"The laboratory is not done with what led here until {Campaign.Short(q.ReadyOn)}." : null;
        }
        void Concerns(VisualElement p, bool all)
        {
            var l = Lacks(); if (team.Count == 0) return; if (l.Count == 0) { p.Text("Nothing that we know of is missing.", "type fine good"); return; } bool grave = l.Any(x => x.grave > 0); if (all && grave) p.Text("BEFORE THEY GO", "type head"); bool rest = false;
            foreach (var (icon, text, g) in all ? l : l.Where(x => x.grave > 0).Take(4)) { if (all && g == 0 && !rest) { rest = true; p.Text("WOULD HELP", "type head"); } var r = p.Box(g == 2 ? "row lack grave" : "row lack"); r.Icon(app.Assets, icon, "night-icon"); r.Say(text, g == 2 ? "type fine bad lack-text" : "type fine lack-text"); }
            if (all) p.Text("None of this keeps anybody from going. It is what we can tell from here.", "type fine");
        }
        static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];
    }
}

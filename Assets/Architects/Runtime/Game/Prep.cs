using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>Before the drive out: the case folder with its preliminary research, then the team and what they carry. One screen each, everything one click away.</summary>
    public sealed partial class Prep
    {
        readonly App app; readonly VisualElement root; Incident i; Case c; readonly List<Agent> team = new(); readonly Dictionary<int, List<Item>> kit = new(); readonly Dictionary<int, ItemKind[]> belt = new(); Agent focus; int beltSlot = -1; Aim aim;
        Campaign C => app.Campaign; Profile P => C.Stores;

        public Prep(App app, VisualElement root) { this.app = app; this.root = root; }

        /// <summary>Opens the folder. The team that went out last is suggested again, as far as it can go.</summary>
        public void Open(Incident i)
        {
            this.i = i; i.Read = true; c = C.File(i); aim = C.AimsFor(i)[0]; var ready = C.Ready.ToList(); var again = team.Select(a => ready.Find(r => r.Id == a.Id)).Where(a => a != null).ToList(); team.Clear(); kit.Clear(); foreach (var a in again.Concat(ready.OrderBy(a => a.Wounds)).Distinct().Take(Mathf.Clamp(Math.Max(3, again.Count), Aims.MinTeam(aim), Aims.MaxTeam(aim)))) Pick(a); focus = team.FirstOrDefault(); AutoKit(); CaseFile();
        }

        bool front;
        /// <summary>Escape goes back one page, and from the first one to the station.</summary>
        public void Escape() { app.Click(); if (front) app.BackToStation(); else CaseFile(); }
        VisualElement Folder(string title, string tab)
        {
            front = tab.StartsWith("CASE"); root.Clear(); var f = root.Box("folder-page"); f.style.backgroundImage = app.Assets.Texture("folder_manila"); var head = f.Box("folder-head"); head.Text(tab, "folder-tab"); head.Text(title, "folder-title"); head.Box("grow"); head.Text($"{Campaign.Long(C.Day)}  ·  FUND ${P.Funds}", "folder-fund"); return f;
        }

        // ---- case file and research --------------------------------------------------------------------------------

        void CaseFile()
        {
            c = C.File(i); var f = Folder(c.Title, $"CASE {c.Seed}"); var cols = f.Box("folder-cols");
            var sheet = cols.Box("paper report"); sheet.style.backgroundImage = app.Assets.Texture("paper_sheet"); sheet.Text("COUNTY OF ASHBY — REPORT OF UNEXPLAINED OCCURRENCES", "type head"); sheet.Say($"{Campaign.Long(i.Opened).ToUpperInvariant()}.  {c.Title.ToUpperInvariant()}.  SOURCE: {i.Source.ToUpperInvariant()}.", "type"); sheet.Say(c.Summary, "type");
            if (C.InquiryOf(i) is { } q) Why(sheet, q);
            var found = C.Exhibits.Where(e => e.Incident == i.Id || e.Incident == i.Of).ToList(); if (found.Count > 0) { sheet.Text("EVIDENCE ALREADY IN THE ARCHIVE:", "type head"); sheet.Say(string.Join(", ", found.Select(e => e.Title)) + ". Whoever goes back starts from there.", "type"); if (i.Emptied.Count > 0) sheet.Say("Places already searched there are empty. " + (i.Roused > 0 ? "It has met us before, and starts more restless." : ""), "type fine"); }
            sheet.Text("STATEMENTS ON FILE:", "type head"); foreach (var l in c.Report) sheet.Say("— " + l, "type"); if (i.News.Count > 0) { sheet.Text("SINCE THEN:", "type head"); foreach (var l in i.News) sheet.Say("— " + l, "type"); }
            var place = sheet.Box("photo place-photo"); place.style.backgroundImage = app.Assets.Texture("case_" + i.Site); place.Text("The premises", "photo-cap"); var face = c.Occupant != null ? app.Assets.Face(c.Occupant.Avatar) : null; if (face) { var ph = sheet.Box("photo"); ph.style.backgroundImage = face; ph.Text(c.Occupant.Name, "photo-cap"); }

            var side = cols.Box("paper narrow"); side.style.backgroundImage = app.Assets.Texture("paper_sheet"); side.Text($"URGENCY: {StrategyCatalog.Stages[i.Stage].ToUpperInvariant()}", "type head"); side.Say($"{StrategyCatalog.StageHelp[i.Stage]} {C.Prospect(i)}", i.Stage == 2 ? "type fine bad" : "type fine"); Choices(side); side.Text("SUSPECTED", "type head");
            foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>()) { if (!c.Suspects.Contains(k)) continue; bool cleared = (c.Cleared & Catalog.Bit(k)) != 0; side.Say((cleared ? "✕  " : "○  ") + Catalog.Def(k).Name + (cleared ? "  (ruled out)" : i.Established && k == i.Truth ? "  (established)" : C.Knows(k) ? "  (we have field notes on it)" : ""), cleared ? "type struck" : "type"); }
            if (i.Established) side.Say("We know what it is. There is nothing left to ask the county about.", "type fine"); else { side.Text($"PRELIMINARY RESEARCH  ({c.ResearchLeft} of {c.ResearchBudget} requests left)", "type head"); side.Say("Each request can rule one suspect out. It never confirms one: that takes evidence from the place itself.", "type fine"); }
            for (int n = 0; n < c.Leads.Count && !i.Established; n++)
            {
                var l = c.Leads[n]; int nn = n; if (l.Done) { var d = side.Box("lead done"); d.Say(l.Title, "type"); d.Say(l.Tests == c.Truth ? l.Yes : l.No, "type fine"); continue; }
                side.Press($"Request: {l.Title}  ({l.Source})", c.ResearchLeft > 0 ? "lead" : "lead off", () => { if (C.Request(i, nn) != null) { app.Click(); app.Autosave(); CaseFile(); AutoKit(); } });
            }
            var foot = f.Box("brief-foot"); foot.Press("Back to the station", "big plain dark", () => { app.Click(); app.BackToStation(); }); foot.Press("Intelligence", "big plain dark", () => { app.Click(); Intelligence(); }); foot.Box("grow"); foot.Press("Choose the team", "big", () => { app.Click(); Team(); });
        }

        /// <summary>What a team can be sent there to do. Reconnaissance is always open until it is known what is there.</summary>
        void Choices(VisualElement side)
        {
            side.Text("ASSIGNMENT", "type head"); foreach (var a in C.AimsFor(i))
            {
                var aa = a; var b = side.Press(null, aim == a ? "lead aim-choice on" : "lead aim-choice", () => { aim = aa; while (team.Count > Aims.MaxTeam(aim)) Pick(team[^1]); app.Click(); CaseFile(); }); b.Icon(app.Assets, Aims.Icon(a), "lead-icon"); var t = b.Box("lead-col"); t.Text(Aims.Name(a), "type head"); t.Say($"{Size(a)}{(Aims.Share(a) < 1 ? i.Paid && a == Aim.Recon ? ", already paid for" : $", pays about {Aims.Share(a) * 100:0}% of a closed case" : "")}", "type fine"); b.Hover(Aims.Name(a), Aims.About(a));
            }
            side.Say(Aims.About(aim), "type fine");
        }
        static string Size(Aim a) => Aims.MaxTeam(a) == 2 ? "One or two people" : "Two to four people";
        /// <summary>A part of something larger: why this place, what pointed here, and whether it is worth waiting for the laboratory.</summary>
        void Why(VisualElement sheet, Inquiry q)
        {
            var s = InquiryCatalog.Get(q.Id); sheet.Text($"{s.Name.ToUpperInvariant()}  ({(i.Step + 1)} of {s.Parts.Length}). WHY WE ARE GOING:", "type head"); sheet.Say(Campaign.PartOf(i).Why, "type"); if (q.Links.Count > 0) sheet.Say("What led here: " + string.Join(", then ", q.Links.Select(l => l.ToLowerInvariant())) + ".", "type fine");
            if (i.Step > 0) sheet.Say(q.Late ? "The trail went cold on the way. Nobody can say more than that." : C.Prepared(i) ? "The laboratory has finished. The team knows where to look, and the place will take longer to turn on them." : $"{s.Parts[i.Step - 1].Lab} It will be done on {Campaign.Short(q.ReadyOn)}. A team can go before that, but it goes knowing less.", C.Prepared(i) || q.Late ? "type" : "type bad");
        }

        // ---- team and equipment ------------------------------------------------------------------------------------

        void Pick(Agent p) { if (team.Contains(p)) { team.Remove(p); kit.Remove(p.Id); if (focus == p) focus = team.FirstOrDefault(); } else if (team.Count < Aims.MaxTeam(aim)) { team.Add(p); kit[p.Id] = new List<Item>(); if (!belt.ContainsKey(p.Id)) belt[p.Id] = Catalog.Belt(p.Person); focus = p; beltSlot = -1; } }
        IEnumerable<Item> Free => P.Sorted.Where(x => !kit.Values.Any(l => l.Contains(x)) && !C.OnBench(x));
        void AutoKit()
        {   // a sensible default: each person gets what fits their training, then the counters to what is still suspected
            if (team.Count == 0) return; foreach (var l in kit.Values) l.Clear(); var free = P.Items.Where(x => !C.OnBench(x)).OrderByDescending(x => x.Rarity).ToList(); var live = Catalog.In(c.Candidates).ToList();
            void Give(Agent p, ItemKind k) { if (!kit.TryGetValue(p.Id, out var l) || l.Count >= p.Carries) return; var it = free.FirstOrDefault(x => x.Kind == k); if (it != null) { l.Add(it); free.Remove(it); } }
            Agent By(Expertise e) => team.FirstOrDefault(p => (p.Skill & e) != 0 && kit[p.Id].Count < p.Carries) ?? team.OrderBy(p => kit[p.Id].Count).First();
            foreach (var k in live) Give(By(k switch { EntityKind.Possession => Expertise.Occultist, EntityKind.Revenant => Expertise.Technician, EntityKind.Ghost => Expertise.Technician, EntityKind.Vampire or EntityKind.Shapeshifter => Expertise.Detective, EntityKind.Banshee or EntityKind.Shadow => Expertise.Technician, _ => Expertise.Naturalist }), Catalog.Def(k).Tool);
            Give(By(Expertise.Physician), ItemKind.MedicalBag); Give(By(Expertise.Technician), ItemKind.EmfMeter); foreach (var p in team) Give(p, ItemKind.UvLamp); foreach (var p in team) Give(p, ItemKind.EmfMeter); foreach (var p in team) Give(p, ItemKind.MedicalBag);
        }

        void Team()
        {
            var f = Folder(c.Title, "TEAM AND EQUIPMENT"); var cols = f.Box("folder-cols"); var left = cols.Box("paper wide"); left.style.backgroundImage = app.Assets.Texture("paper_sheet"); left.Text($"{Aims.Name(aim).ToUpperInvariant()}: WHO GOES  ({Size(aim).ToLowerInvariant().Replace(" people", "")})", "type head");
            left.Say(aim == Aim.Recon ? "Expertise decides which evidence each one can read, and evidence is what they are going for. Nobody knows they are coming. Somebody alone draws the least attention, and has nobody to pull them free." : "Expertise decides which evidence each one can read. A bigger team has more hands, but the presence notices a crowd and grows uneasy faster, and whoever goes is not working here.", "type fine"); var roster = left.Scroll("grow").Box("roster");
            foreach (var p in C.Living.OrderBy(a => C.Unfit(a) != null))
            {
                var pp = p; string no = C.Unfit(p); bool on = team.Contains(p); var card = roster.Press(null, no != null ? "pcard away" : on ? (focus == p ? "pcard on focus" : "pcard on") : "pcard", () => { if (no != null) return; if (team.Contains(pp) && focus != pp) focus = pp; else Pick(pp); app.Click(); Team(); });
                var face = card.Box("pface"); face.style.backgroundImage = app.Assets.Face(p.Avatar); var t = card.Box("ptext"); t.Text(p.Name, "pname"); t.Say($"{p.Title}  ·  {(p.Rank > 0 ? StrategyCatalog.Ranks[p.Rank].ToLowerInvariant() + "  ·  " : "")}carries {p.Carries}", "pskill"); if (no != null) { t.Say(no, "type fine bad"); continue; }
                if (p.Wounds > 0) t.Say("Goes out one wound down", "type fine bad"); if (p.Burdened) t.Say($"{p.Weighs} is still on {(p.Female ? "her" : "his")} mind", "type fine bad"); if (on && Beside(p) is { } tie) t.Say(tie, "type fine"); t.Say("Reads: " + string.Join("; ", Catalog.Expertises.Where(e => (p.Skill & e.e) != 0).Select(e => e.recognises)), "pbio dim");
                if (!on) continue; var slots = card.Box("slots"); var l = kit[p.Id];
                for (int n = 0; n < p.Carries; n++) if (n < l.Count) { var it = l[n]; Gear(slots, it.Kind, it.Rarity, it.Name, "Click to put it back.", () => { l.Remove(it); app.Click(); Team(); }); } else slots.Box("gear-card empty").Hover("Empty hand", $"{p.First} can carry {p.Carries}. Click a piece on the right to give it.");
                slots.Box("gear-gap"); for (int n = 0; n < Catalog.BeltIssue; n++) { int nn = n; var g = Gear(slots, belt[p.Id][n], Rarity.Common, Catalog.Spec(belt[p.Id][n]).Name, "On the belt. Click to change it.", () => { focus = pp; beltSlot = beltSlot == nn ? -1 : nn; app.Click(); Team(); }); g.AddToClassList("belted"); if (focus == p && beltSlot == n) g.AddToClassList("on"); }
            }
            var right = cols.Box("paper narrow"); right.style.backgroundImage = app.Assets.Texture("paper_sheet"); if (focus != null) Stores(right); else right.Say("Choose somebody first. People at work or in the infirmary have to be recalled from their room in the station.", "type");
            var foot = f.Box("brief-foot"); foot.Press("Case file", "big plain dark", () => { app.Click(); CaseFile(); }); foot.Press("Intelligence", "big plain dark", () => { app.Click(); Intelligence(); }); foot.Press("Quick kit", "big plain dark", () => { AutoKit(); app.Click(); Team(); }); foot.Text($"{C.Difficulty}", "ink-note").Hover($"Difficulty: {C.Difficulty}", C.Difficulty.About() + " It can be changed in the station menu."); foot.Box("grow"); if (C.Primed > 0) foot.Text("Primed field tools go with them: one more use each", "ink-note");
            if (C.Weight(team) is > 0 and var w) foot.Text($"Somebody's mind is elsewhere: the presence starts {w} points more restless", "ink-note"); bool ready = team.Count >= Aims.MinTeam(aim); foot.Press(ready ? $"Drive out with {team.Count}" : aim == Aim.Recon ? "Somebody must go" : "At least two must go", ready ? "big" : "big off", () => { if (!ready) return; app.Click(); Go(); });
        }
        /// <summary>What there is between somebody and the others going, in a word or two. It changes nothing out there except for them.</summary>
        string Beside(Agent a)
        {
            var l = new List<string>(); foreach (var o in team) { if (o == a || C.Between(a, o) is not { } b) continue; if (b.Strained) l.Add($"not speaking to {o.First}"); else if (b.Partners) l.Add($"with {o.First}"); else if (b.Stage >= BondStage.Friend) l.Add($"{(b.Stage == BondStage.Close ? "close to" : "friends with")} {o.First}"); }
            if (l.Count == 0) return null; string s = string.Join(", ", l); return char.ToUpperInvariant(s[0]) + s[1..] + ".";
        }
        /// <summary>A piece of equipment as a drawing. How useful it is against what is still suspected is on its corner; the rest is told on hovering.</summary>
        VisualElement Gear(VisualElement p, ItemKind k, Rarity r, string name, string hint, Action act)
        {
            bool rate = C.Difficulty != Difficulty.Expert; var b = p.Press(null, "gear-card", act); b.Icon(app.Assets, Icons.Of(k), "gear-draw"); if (rate && Catalog.Rated(k)) b.Icon(app.Assets, Icons.Of(Catalog.WorthOf(k, c.Candidates).worth), "gear-worth"); if (r > Rarity.Common) b.Box("tool-rare").style.backgroundColor = Hud.Rare(r); b.Hover(t => { Hud.About(t, k, r, name, rate ? c.Candidates : null); t.Text(hint, "tip-fine"); }); return b;
        }
        void Stores(VisualElement e)
        {
            var mine = belt[focus.Id]; if (beltSlot >= 0)
            {
                e.Text($"FOR {focus.First.ToUpperInvariant()}'S BELT", "type head"); e.Say("Standard issue: ends nothing, makes openings, takes no room. Everybody carries two.", "type fine"); var g = e.Box("row wrap gear-shelf"); foreach (var k in Catalog.FieldTools) { var kk = k; bool worn = mine.Contains(k); var b = Gear(g, k, Rarity.Common, Catalog.Spec(k).Name, worn ? "Already on the belt." : "Click to take it instead.", () => { if (worn) return; mine[beltSlot] = kk; beltSlot = -1; app.Click(); Team(); }); if (worn) b.AddToClassList("off"); }
            }
            e.Text($"ON HAND, FOR {focus.First.ToUpperInvariant()}", "type head"); var list = e.Scroll("grow stock"); var shelf = list.Box("row wrap gear-shelf"); bool full = kit[focus.Id].Count >= focus.Carries;
            foreach (var it in Free) { var ii = it; var b = Gear(shelf, it.Kind, it.Rarity, it.Name, full ? $"{focus.First} cannot carry any more." : $"Click to give it to {focus.First}. It comes back to the shelf after the case.", () => { if (kit[focus.Id].Count >= focus.Carries) return; kit[focus.Id].Add(ii); app.Click(); Team(); }); if (full) b.AddToClassList("off"); }
            if (!Free.Any()) list.Say("Everything is packed.", "type fine"); if (C.Difficulty != Difficulty.Expert) { var key = e.Box("row wrap worth-key"); foreach (var (w, text) in new[] { (Worth.Effective, "can end it"), (Worth.Supportive, "makes openings"), (Worth.Ineffective, "no use"), (Worth.Unknown, "not enough evidence") }) { key.Icon(app.Assets, Icons.Of(w), "key-worth"); key.Say(text, "type fine"); } }
            if (Lacks().Any(x => x.grave > 0)) { e.Text("BEFORE THEY GO", "type head"); Concerns(e, false); }
            e.Text("VERSES KNOWN", "type head"); e.Say(P.Verses.Count == 0 ? "None yet. Old places sometimes keep them." : string.Join(", ", P.Verses.Select(v => $"{Catalog.Verses[v].Name} (+{Catalog.Verses[v].Power})")), "type fine");
        }
        void Go() => app.Send(C.Prepare(i, team.Select(p => (p, kit[p.Id], belt[p.Id])), aim), i);
    }
}

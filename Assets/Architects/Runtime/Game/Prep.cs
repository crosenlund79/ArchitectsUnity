using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// Before the drive out: the case folder with its preliminary research, then the team, their equipment and the supply store.
    /// Deliberately light: one screen each, everything one click away.
    /// </summary>
    public sealed class Prep
    {
        readonly App app; readonly VisualElement root; Case c; EntityKind? forced; readonly List<Catalog.Person> team = new(); readonly Dictionary<int, List<Item>> kit = new(); readonly Dictionary<int, ItemKind[]> belt = new(); Catalog.Person focus; bool shop; Rarity shopTier;
        Profile P => app.Profile;

        public Prep(App app, VisualElement root, int seed) { this.app = app; this.root = root; }

        public void Open(Case c, EntityKind? kind) { this.c = c; forced = kind; team.Clear(); kit.Clear(); belt.Clear(); shop = false; foreach (var i in new[] { 0, 1, 2 }) Pick(Catalog.Roster[i]); focus = team[0]; AutoKit(); CaseFile(); }

        VisualElement Folder(string title, string tab)
        {
            root.Clear(); var f = root.Box("folder-page"); f.style.backgroundImage = app.Assets.Texture("folder_manila"); var head = f.Box("folder-head"); head.Text(tab, "folder-tab"); head.Text(title, "folder-title"); head.Box("grow"); head.Text($"FUND  ${P.Funds}", "folder-fund"); return f;
        }

        // ---- case file and research --------------------------------------------------------------------------------

        void CaseFile()
        {
            var f = Folder(c.Title, $"CASE {c.Seed}"); var cols = f.Box("folder-cols");
            var sheet = cols.Box("paper"); sheet.style.backgroundImage = app.Assets.Texture("paper_sheet"); sheet.Text($"COUNTY OF ASHBY — REPORT OF UNEXPLAINED OCCURRENCES", "type head"); sheet.Text($"{c.Date.ToUpperInvariant()}.  {c.Title.ToUpperInvariant()}.", "type"); sheet.Text(c.Summary, "type");
            sheet.Text("STATEMENTS ON FILE:", "type head"); foreach (var l in c.Report) sheet.Text("— " + l, "type");
            var face = c.Occupant != null ? app.Assets.Face(c.Occupant.Avatar) : null; if (face) { var ph = sheet.Box("photo"); ph.style.backgroundImage = face; ph.Text(c.Occupant.Name, "photo-cap"); }

            var side = cols.Box("paper narrow"); side.style.backgroundImage = app.Assets.Texture("paper_sheet"); side.Text("SUSPECTED", "type head");
            foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>()) { bool s = c.Suspects.Contains(k), cleared = (c.Cleared & Catalog.Bit(k)) != 0; if (!s) continue; side.Text((cleared ? "✕  " : "○  ") + Catalog.Def(k).Name + (cleared ? "  (ruled out)" : ""), cleared ? "type struck" : "type"); }
            side.Text($"PRELIMINARY RESEARCH  ({c.ResearchLeft} of {c.ResearchBudget} requests left)", "type head");
            side.Text("Each request can rule one suspect out. It never confirms one: that takes evidence in the house.", "type fine");
            foreach (var l in c.Leads)
            {
                var ll = l; if (l.Done) { var d = side.Box("lead done"); d.Text(l.Title, "type"); d.Text((l.Tests == c.Truth ? l.Yes : l.No), "type fine"); continue; }
                side.Press($"Request: {l.Title}  ({l.Source})", c.ResearchLeft > 0 ? "lead" : "lead off", () => { if (c.Investigate(ll) != null) { app.Click(); CaseFile(); } });
            }
            var foot = f.Box("brief-foot"); foot.Press("Back", "big plain", () => { app.Click(); app.BackToMenu(); }); foot.Box("grow"); foot.Press("Choose the team", "big", () => { app.Click(); Team(); });
        }

        // ---- team, equipment, store --------------------------------------------------------------------------------

        void Pick(Catalog.Person p) { if (team.Contains(p)) { if (team.Count > 2) { team.Remove(p); kit.Remove(p.Id); if (focus == p) focus = team[0]; } } else if (team.Count < 4) { team.Add(p); kit[p.Id] = new List<Item>(); if (!belt.ContainsKey(p.Id)) belt[p.Id] = Catalog.Belt(p); focus = p; } }
        IEnumerable<Item> Free => P.Sorted.Where(i => !kit.Values.Any(l => l.Contains(i)));
        void AutoKit()
        {   // a sensible default: each person gets what fits their training, then the counters to what is still suspected
            foreach (var l in kit.Values) l.Clear(); var free = P.Items.OrderByDescending(i => i.Rarity).ToList(); var live = Catalog.In(c.Candidates).ToList();
            void Give(Catalog.Person p, ItemKind k) { if (!kit.TryGetValue(p.Id, out var l) || l.Count >= p.Capacity) return; var i = free.FirstOrDefault(x => x.Kind == k); if (i != null) { l.Add(i); free.Remove(i); } }
            Catalog.Person By(Expertise e) => team.FirstOrDefault(p => (p.Skill & e) != 0) ?? team.OrderBy(p => kit[p.Id].Count).First();
            foreach (var k in live) Give(By(k switch { EntityKind.Possession => Expertise.Occultist, EntityKind.Revenant => Expertise.Technician, EntityKind.Ghost => Expertise.Technician, EntityKind.Vampire => Expertise.Detective, _ => Expertise.Naturalist }), Catalog.Def(k).Tool);
            Give(By(Expertise.Physician), ItemKind.MedicalBag); Give(By(Expertise.Technician), ItemKind.EmfMeter); foreach (var p in team) Give(p, ItemKind.UvLamp); foreach (var p in team) Give(p, ItemKind.EmfMeter); foreach (var p in team) Give(p, ItemKind.MedicalBag);
        }

        void Team()
        {
            var f = Folder("Team and equipment", "PREPARATION"); var cols = f.Box("folder-cols");
            var left = cols.Box("paper wide"); left.style.backgroundImage = app.Assets.Texture("paper_sheet"); left.Text("INVESTIGATORS  (two to four)", "type head");
            left.Text("Expertise decides which evidence each one can read. A bigger team has more hands and more action points, but the presence notices a crowd and grows uneasy faster.", "type fine");
            var roster = left.Box("roster");
            foreach (var p in Catalog.Roster)
            {
                var pp = p; bool on = team.Contains(p); var card = roster.Press(null, on ? (focus == p ? "pcard on focus" : "pcard on") : "pcard", () => { if (team.Contains(pp) && focus != pp) focus = pp; else Pick(pp); app.Click(); Team(); });
                var face = card.Box("pface"); face.style.backgroundImage = app.Assets.Portrait(p); var t = card.Box("ptext"); t.Text(p.Name, "pname"); t.Text($"{p.Title}  ·  carries {p.Capacity}", "pskill"); t.Text(p.Bio, "pbio"); t.Text("Reads: " + string.Join("; ", Catalog.Expertises.Where(e => (p.Skill & e.e) != 0).Select(e => e.recognises)), "pbio dim");
                if (on) { var slots = card.Box("slots"); var l = kit[p.Id]; for (int s = 0; s < p.Capacity; s++) { if (s < l.Count) { var it = l[s]; var b = slots.Press(Catalog.Spec(it.Kind).Short, "kslot full", () => { l.Remove(it); app.Click(); Team(); }); b.style.borderLeftColor = Hud.Rare(it.Rarity); } else slots.Box("kslot").Text("empty", "kempty"); }
                    var row = card.Box("slots"); row.Text("Belt", "belt-label"); for (int s = 0; s < Catalog.BeltIssue; s++) { int n = s; row.Press(Catalog.Spec(belt[p.Id][s]).Name, "kslot full belted", () => { Swap(belt[pp.Id], n); focus = pp; app.Click(); Team(); }); } }
            }
            var right = cols.Box("paper narrow"); right.style.backgroundImage = app.Assets.Texture("paper_sheet");
            if (shop) Store(right); else Stores(right);
            var foot = f.Box("brief-foot"); foot.Press("Case file", "big plain", () => { app.Click(); CaseFile(); }); foot.Press("Quick kit", "big plain", () => { AutoKit(); app.Click(); Team(); }); foot.Press(shop ? "Close the store" : "Supply store", "big plain", () => { shop = !shop; app.Click(); Team(); }); foot.Box("grow");
            bool ready = team.Count >= 2; foot.Press($"Drive out with {team.Count}", ready ? "big" : "big off", () => { if (!ready) return; app.Click(); Go(); });
        }
        /// <summary>The next field tool that is not already on the belt.</summary>
        static void Swap(ItemKind[] b, int slot) { int i = Array.IndexOf(Catalog.FieldTools, b[slot]); do i = (i + 1) % Catalog.FieldTools.Length; while (b.Contains(Catalog.FieldTools[i])); b[slot] = Catalog.FieldTools[i]; }
        void Stores(VisualElement e)
        {
            e.Text($"ON {focus.Name.Split(' ')[0].ToUpperInvariant()}'S BELT — click a belt slot to change it", "type head"); e.Text("Standard issue: works on anything, ends nothing, makes openings. Takes no room.", "type fine");
            foreach (var k in belt[focus.Id]) { var sp = Catalog.Spec(k); e.Text($"{sp.Name}, {sp.Ap} AP, {sp.Charges} uses, {sp.Range:0} m. {Catalog.StatusHelp(Catalog.Gives(k))}{(k == ItemKind.ServiceRevolver ? " No use on a ghost or a host." : "")}", "type fine"); }
            e.Text($"EQUIPMENT ON HAND — click to give to {focus.Name.Split(' ')[0]}", "type head"); e.Text("Equipment is not used up between cases; charges are refilled. Better pieces improve one specific thing, never everything.", "type fine");
            var list = e.Box("stock");
            foreach (var it in Free) { var ii = it; var r = list.Press(null, "stock-item", () => { if (kit[focus.Id].Count < focus.Capacity) { kit[focus.Id].Add(ii); app.Click(); Team(); } }); var n = r.Text(it.Name, "sname"); n.style.color = Hud.Ink(it.Rarity); r.Text(Catalog.Effect(it.Kind, it.Rarity), "seffect"); }
            if (!Free.Any()) list.Text("Everything is packed.", "type fine");
            e.Text("VERSES KNOWN", "type head"); if (P.Verses.Count == 0) e.Text("None yet. Old houses sometimes keep them.", "type fine"); foreach (var v in P.Verses) e.Text($"{Catalog.Verses[v].Name}  (+{Catalog.Verses[v].Power})", "type fine");
        }
        void Store(VisualElement e)
        {
            e.Text("SUPPLY STORE", "type head"); e.Text("Provisional prices. Common equipment is enough to close a case; rarer pieces make one thing more reliable.", "type fine");
            var tiers = e.Box("row wrap"); foreach (Rarity r in Enum.GetValues(typeof(Rarity))) { var rr = r; var b = tiers.Press(Catalog.RarityNames[(int)r], shopTier == r ? "tier on" : "tier", () => { shopTier = rr; Team(); }); b.style.borderBottomColor = Hud.Rare(r); }
            var list = e.Box("stock");
            foreach (ItemKind k in Enum.GetValues(typeof(ItemKind)))
            {
                if (Catalog.IsField(k)) continue;
                var kk = k; int price = Catalog.Price(k, shopTier); var r = list.Box("stock-item row"); var t = r.Box("grow"); var n = t.Text(Catalog.ItemName(k, shopTier), "sname"); n.style.color = Hud.Ink(shopTier); t.Text(Catalog.Effect(k, shopTier), "seffect");
                r.Press($"${price}", price <= P.Funds ? "buy" : "buy off", () => { if (P.Buy(kk, shopTier, out _)) { app.SaveProfile(); app.Click(); Team(); } });
            }
        }
        void Go()
        {
            var s = new Setup { Case = c }; s.Verses.AddRange(P.Verses); foreach (var p in team) s.Team.Add((p, kit[p.Id].Concat(Catalog.Issue(p, belt[p.Id])).ToList())); app.Send(s, forced);
        }
    }
}

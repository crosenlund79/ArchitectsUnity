using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Knowledge;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// The field compendium: a binder over whatever is on the screen, at the station and in the field alike. Reading stops nothing and costs nothing.
    /// What it says comes from Architects.Knowledge, which reads the rules themselves; this only lays it out.
    /// </summary>
    public sealed class CompendiumView
    {
        static readonly Shelf[] Shelves = (Shelf[])Enum.GetValues(typeof(Shelf)); const string Marked = "compendium.marks";
        readonly App app; readonly VisualElement root; readonly List<string> path = new(); int here = -1; Shelf? shelf; string query = ""; readonly List<string> marks; VisualElement rail, list, page; TextField find; VisualElement back, forth, mark;
        ViewAssets A => app.Assets; Compendium Book => Lexicon.Book; public bool IsOpen { get; private set; } /// <summary>Keys belong to the search field while somebody types in it.</summary>
        public bool Typing => IsOpen && find?.panel != null && find.focusController?.focusedElement is VisualElement f && (f == find || find.Contains(f)); public string At => here >= 0 && here < path.Count ? path[here] : null;

        public CompendiumView(App app, VisualElement layer) { this.app = app; root = layer; root.Show(false); marks = PlayerPrefs.GetString(Marked, "").Split(',').Where(s => s != "").ToList(); }

        /// <summary>Opens at an article, or where it was last closed.</summary>
        public void Open(string id = null)
        {
            bool was = IsOpen; IsOpen = true; if (!was) { root.Show(true); Frame(); app.Sound.Ui("ui/open", .4f); } if (id != null && Book.Get(id) != null) Go(id); else { if (At != null && Book.Get(At) == null) here = -1; Draw(); }
        }
        public void Close() { if (!IsOpen) return; IsOpen = false; root.Show(false); root.Clear(); app.Sound.Ui("ui/close", .4f); }
        /// <summary>Forgets where it was, for another campaign.</summary>
        public void Reset() { Close(); path.Clear(); here = -1; shelf = null; query = ""; }

        void Go(string id) { if (At != id) { if (here < path.Count - 1) path.RemoveRange(here + 1, path.Count - here - 1); path.Add(id); here = path.Count - 1; } shelf = Book.Get(id).Shelf; app.Sound.Ui("ui/page", .4f); Draw(); }
        void Step(int by) { int to = here + by; if (to < -1 || to >= path.Count) return; here = to; if (At != null && Book.Get(At) is { } a) shelf = a.Shelf; app.Sound.Ui("ui/page", .35f); Draw(); }

        void Frame()
        {
            root.Clear(); var b = root.Box("codex"); b.style.backgroundImage = A.Texture("folder_manila"); var h = b.Box("codex-head"); h.Text("COUNTY OF ASHBY", "codex-stamp"); h.Text("Field compendium", "codex-title"); h.Text("RESTRICTED", "codex-class"); h.Box("grow");
            back = Tool(h, "‹  Back", () => Step(-1)); forth = Tool(h, "Forward  ›", () => Step(1)); Tool(h, "Contents", () => { if (here >= 0) { if (here < path.Count - 1) path.RemoveRange(here + 1, path.Count - here - 1); here = -1; path.Clear(); } query = ""; shelf = null; find.SetValueWithoutNotify(""); app.Click(); Draw(); }); Tool(h, "Close  K", Close);
            var c = b.Box("codex-cols"); rail = c.Box("codex-rail"); var mid = c.Box("codex-index"); mid.style.backgroundImage = A.Texture("paper_sheet"); find = new TextField { value = query, maxLength = 40 }; find.AddToClassList("codex-find"); find.textEdition.placeholder = "Search the compendium"; find.RegisterValueChangedCallback(e => { query = e.newValue; Index(); }); mid.Add(find); list = mid.Box("codex-list"); page = c.Box("codex-page", PickingMode.Position); page.style.backgroundImage = A.Texture("paper_sheet");
        }
        static VisualElement Tool(VisualElement p, string text, Action act) => p.Press(text, "codex-tool", act);

        void Draw()
        {
            back.EnableInClassList("off", here < 0); forth.EnableInClassList("off", here >= path.Count - 1); rail.Clear();
            foreach (var s in Shelves) { var ss = s; var t = rail.Press(null, shelf == s ? "codex-tab on" : "codex-tab", () => { shelf = ss; query = ""; find.SetValueWithoutNotify(""); app.Click(); Draw(); }); t.Box("codex-swatch").style.backgroundColor = Paint(s); t.Icon(A, Icon(s), "codex-tab-icon"); t.Text(Compendium.Name(s), "codex-tab-text"); }
            rail.Box("grow"); if (Book.Unwritten > 0) rail.Text($"{Book.Unwritten} {(Book.Unwritten == 1 ? "page has" : "pages have")} not been written yet. The Listening Room, the laboratory and the field will fill them.", "codex-note"); Index(); page.Clear(); if (At != null && Book.Get(At) is { } a) Article(a); else Contents();
        }
        static Color Paint(Shelf s) { ColorUtility.TryParseHtmlString(Glossary.Ink(s, false), out var c); return c; }
        static string Icon(Shelf s) => s switch { Shelf.Entities => "suspicion", Shelf.Equipment => "resonator", Shelf.Evidence => "evidence", Shelf.Phenomena => "listening", Shelf.Relics => "artifact", Shelf.Conditions => "restrained", Shelf.Procedures => "journal", _ => "operations_map" };

        /// <summary>What the shelf holds, or what the search found, or what has been marked.</summary>
        void Index()
        {
            list.Clear(); var v = list.Scroll("grow"); bool search = query.Trim().Length > 0; if (search) { var hits = Book.Search(query); v.Text(hits.Count == 0 ? "NOTHING FOUND" : $"{hits.Count} FOUND", "type head"); foreach (var a in hits) Line(v, a); return; }
            if (shelf is { } s) { v.Text(Compendium.Name(s).ToUpperInvariant(), "type head"); string under = null; foreach (var g in Book.Articles.Where(a => a.Shelf == s).GroupBy(a => a.Sub ?? "")) { if (g.Key != "" && s is Shelf.Equipment or Shelf.Relics && g.Key != under) v.Text(under = g.Key, "codex-under"); foreach (var a in g) Line(v, a); } return; }
            v.Text("MARKED", "type head"); var kept = marks.Select(Book.Get).Where(a => a != null).ToList(); if (kept.Count == 0) v.Text("Nothing yet. Mark a page with the ribbon at its top, and it is kept here.", "type fine"); foreach (var a in kept) Line(v, a); var seen = path.AsEnumerable().Reverse().Distinct().Select(Book.Get).Where(a => a != null).Take(8).ToList(); if (seen.Count > 0) { v.Text("LAST READ", "type head"); foreach (var a in seen) Line(v, a); }
        }
        /// <summary>An entity is shown by its face, everything else by its drawing.</summary>
        void Drawing(VisualElement p, Article a, string cls) { var e = p.Icon(A, a.Icon, cls); if (a.Face != null && A.Face(a.Face) is { } f && f) { e.style.backgroundImage = f; e.AddToClassList("codex-face"); } }
        void Line(VisualElement p, Article a) { string id = a.Id; var r = p.Press(null, At == id ? "codex-line on" : "codex-line", () => Go(id)); Drawing(r, a, "codex-line-icon"); r.Text(a.Title, "codex-line-text"); if (marks.Contains(id)) r.Box("codex-ribbon small"); }

        /// <summary>The first page: what the colours and stamps mean, and where to begin.</summary>
        void Contents()
        {
            var v = page.Scroll("grow"); v.Text("What this is", "codex-name"); v.Say("Everything the county's investigators have agreed on, and a good deal they have not. The case journal is about tonight; this is about every night. It can be opened anywhere with K, and reading it takes no time.", "codex-lead");
            v.Text("Words that lead here", "codex-h"); v.Text("Wherever one of these is underlined, at the station or in the field, resting the pointer on it explains it and clicking it opens its page.", "codex-p"); var g = v.Box("row wrap codex-key"); foreach (var s in Shelves) { var ss = s; var k = g.Press(null, "codex-key-item", () => { shelf = ss; app.Click(); Draw(); }); k.Icon(A, Icon(s), "codex-key-icon"); k.Text($"<color={Glossary.Ink(s, false)}><u>{Compendium.Name(s)}</u></color>", "codex-key-text"); }
            v.Text("How sure we are", "codex-h"); foreach (Standing s in Enum.GetValues(typeof(Standing))) { var r = v.Box("row codex-legend"); Stamp(r, s, true); r.Text(s switch { Standing.Established => "How things work in the field. It can be relied on.", Standing.Observed => "Seen by our own people, on the date given.", Standing.Researched => "Worked out in the laboratory from what was brought back.", Standing.Theory => "Somebody here thinks so. Nobody has shown it.", _ => "What is told in the county. Nothing in the field depends on it." }, "codex-p"); }
            v.Text("Where to begin", "codex-h"); var b = v.Box("row wrap"); foreach (var id in new[] { "turn", "reading", "openings", "exposed", "presence", "hauntroom", "ghostplate", "rescue", "recon", "listening" }) b.Reference(id, "codex-ref");
        }
        static void Stamp(VisualElement p, Standing s, bool always = false) { if (s == Standing.Established && !always) return; p.Text(s switch { Standing.Observed => "FIELD OBSERVATION", Standing.Researched => "RESEARCHED", Standing.Theory => "UNCONFIRMED THEORY", Standing.Folklore => "FOLKLORE", _ => "ESTABLISHED" }, "codex-standing " + s.ToString().ToLowerInvariant()); }

        void Article(Article a)
        {
            var top = page.Box("codex-top"); Drawing(top, a, "codex-icon"); var n = top.Box("ptext"); n.Text($"<color={Glossary.Ink(a.Shelf, false)}>{Compendium.Name(a.Shelf).ToUpperInvariant()}{(a.Sub != null ? "  ·  " + a.Sub.ToUpperInvariant() : "")}</color>", "codex-shelf"); n.Text(a.Title, "codex-name"); bool on = marks.Contains(a.Id);
            mark = top.Press(null, on ? "codex-ribbon on" : "codex-ribbon", () => { if (!marks.Remove(a.Id)) marks.Add(a.Id); PlayerPrefs.SetString(Marked, string.Join(",", marks)); app.Sound.Ui("ui/pin", .4f); Draw(); }); mark.Hover(on ? "Marked" : "Mark this page", on ? "Click to take the ribbon out." : "It is kept on the contents page.");
            var cols = page.Box("codex-body"); var v = cols.Scroll("codex-text"); v.Say(a.Short, "codex-lead", false, a.Id);
            foreach (var p in a.Body)
            {
                var s = v.Box(p.Locked != null ? "codex-part locked" : p.Standing is Standing.Folklore or Standing.Theory ? "codex-part loose" : "codex-part"); var h = s.Box("row codex-part-head"); if (p.Head != null) h.Text(p.Head, "codex-h"); Stamp(h, p.Standing); if (p.Locked != null) { s.Say("Not written yet. " + p.Locked.TrimEnd('.') + ".", "codex-p dim", false, a.Id); continue; }
                for (int i = 0; i < p.Lines.Count; i++) if (a.Short.Contains(p.Lines[i])) continue; else if (p.Steps) { var r = s.Box("codex-step"); r.Text($"{i + 1}", "codex-num"); r.Say(p.Lines[i], "codex-p codex-grow", false, a.Id); } else s.Say(p.Lines[i], "codex-p", false, a.Id);
                foreach (var (left, right) in p.Rows) { var r = s.Box("codex-row"); r.Say(left, "codex-left", false, a.Id); r.Say(right, "codex-p codex-grow", false, a.Id); }
            }
            var side = cols.Box("codex-side"); var face = a.Face != null ? A.Face(a.Face) : null; var pic = a.Picture != null ? A.Texture(a.Picture) : null; if (face) Print(side, face, a.Caption, "codex-print tall"); if (pic) Print(side, pic, a.Caption, "codex-print"); if (a.Diagram != null) Diagrams.Draw(side, a.Diagram);
            var see = a.See.Distinct().Where(x => x != a.Id && Book.Get(x) != null).ToList(); if (see.Count > 0) { side.Text("SEE ALSO", "type head"); var sv = side.Scroll("grow"); foreach (var x in see) sv.Reference(x, "codex-see"); }
        }
        static void Print(VisualElement p, Texture2D t, string caption, string cls) { var e = p.Box(cls); e.Box("codex-image").style.backgroundImage = t; if (!string.IsNullOrEmpty(caption)) e.Text(caption, "codex-cap"); }
    }
}

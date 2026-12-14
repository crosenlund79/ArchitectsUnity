using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>In-mission interface: hunters, what the selected one can do and why not, captions for every important sound, and the journal.</summary>
    public sealed class Hud
    {
        readonly App app; readonly MissionView v; readonly VisualElement root, cards, acts, acts2, markers, banner, journal, deduce, entries, vignette, found, emf, pips; readonly VisualElement needle; readonly Label turn, goal, who, tip, hover, omen, storey, end, endSub, foundTitle, foundText, emfValue, emfText;
        readonly List<(Label l, float until)> feed = new(); readonly VisualElement feedBox; readonly Dictionary<Hunter, (VisualElement card, Label status, VisualElement hp, VisualElement ap, Label tools, Label tag)> card = new(); readonly List<(VisualElement e, Func<Vector3?> at)> floating = new(); float omenUntil, hurt, foundUntil, emfUntil, askUntil; bool handing; readonly List<(string t, string x)> foundQueue = new();
        Mission M => v.M; public bool PointerOver { get; private set; } public bool JournalOpen => journal.style.display == DisplayStyle.Flex;

        public Hud(App app, MissionView view, VisualElement layer)
        {
            this.app = app; v = view; root = layer.Box("hud fill"); vignette = root.Box("vignette fill"); markers = root.Box("fill");
            var tl = root.Box("topleft"); turn = tl.Text("", "turn"); goal = tl.Text("", "goal"); feedBox = root.Box("feed");
            var tr = root.Box("topright"); tr.Press("Journal  J", "small", ToggleJournal); var st = tr.Box("storey"); st.Press("−", "tiny", () => v.SetLevel(v.House.Level - 1)); storey = st.Text("", "storey-text"); st.Press("+", "tiny", () => v.SetLevel(v.House.Level + 1)); tr.Press("Menu", "small", app.Pause); var cp = tr.Box("compass"); needle = cp.Box("needle"); needle.Text("N", "needle-n"); needle.Box("needle-bar");
            cards = root.Box("cards"); foreach (var h in M?.Hunters ?? new()) Card(h);
            var mid = root.Box("actionbar"); var head = mid.Box("acthead"); who = head.Text("", "who"); pips = head.Box("pips"); tip = mid.Text("", "tip"); acts = mid.Box("acts"); acts2 = mid.Box("acts second");
            var br = root.Box("endbox"); var b = br.Press(null, "end", AskEndTurn); end = b.Text("End turn", "end-text"); endSub = b.Text("", "end-sub"); hover = root.Text("", "hover"); omen = root.Text("", "omen"); banner = root.Box("banner"); banner.Text("THE HOUSE MOVES", "banner-text"); banner.Show(false);
            found = root.Box("found"); foundTitle = found.Text("", "found-title"); foundText = found.Text("", "found-text"); found.Show(false); emf = root.Box("emf"); emf.Text("EMF", "emf-unit"); emfValue = emf.Text("", "emf-value"); emfText = emf.Text("", "emf-text"); emf.Show(false);
            journal = root.Box("journal", PickingMode.Position); var jh = journal.Box("jhead"); jh.Text("Journal", "jtitle"); jh.Press("Close  J", "small", ToggleJournal); var cols = journal.Box("jcols"); deduce = cols.Box("deduce"); var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("entries"); cols.Add(sc); entries = sc.contentContainer; journal.Show(false);
        }
        public void Ready() { cards.Clear(); card.Clear(); foreach (var h in M.Hunters) Card(h); Refresh(); }

        void Card(Hunter h)
        {
            var c = cards.Press(null, "card", () => v.Select(h)); var p = c.Box("portrait"); p.style.backgroundImage = app.Assets.Portraits[h.Id]; var t = c.Box("cardtext"); var top = t.Box("row"); top.Text($"{h.Id + 1}", "num"); top.Text(h.Name, "name"); var hp = t.Box("row hp"); var ap = t.Box("row ap"); var tools = t.Text("", "tools"); var s = t.Text("", "status"); var tag = markers.Text(h.Name, "tag"); card[h] = (c, s, hp, ap, tools, tag); 
        }
        static void Pips(VisualElement e, int n, int of, string cls) { e.Clear(); for (int i = 0; i < of; i++) e.Box($"pip {cls}{(i < n ? " on" : "")}"); }
        static string Short(Tool t) => t switch { Tool.UVLamp => "UV", Tool.EmfDetector => "EMF", Tool.SpiritCamera => "Camera", Tool.Wards => "Wards", Tool.MedKit => "Medical", Tool.RiteKit => "Rite", Tool.Bell => "Bell", _ => "Lanterns" };

        public void Refresh()
        {
            if (M == null || card.Count == 0) return; turn.text = $"Turn {M.Turn}"; goal.text = M.Objective; storey.text = v.House.Level switch { 0 => "Ground floor", 1 => "Upper floor", _ => "Outside" };
            foreach (var (h, c) in card)
            {
                Pips(c.hp, h.Hp, M.Cfg.Health, "health"); Pips(c.ap, h.Active ? h.Ap : 0, M.Cfg.ActionPoints, "action"); c.tools.text = string.Join("  ", h.Tools.Select(t => Short(t.Tool) + (t.Charges >= 0 ? " " + t.Charges : ""))); c.card.EnableInClassList("selected", h == v.Selected); c.card.EnableInClassList("out", !h.Active); c.card.EnableInClassList("spent", h.Active && h.Ap == 0);
                c.status.text = h.State switch { Condition.Down => h.CarriedBy != null ? "Being carried" : h.Steadied ? "Down, steady" : $"Down, {h.Fade} turns left", Condition.Lost => "Lost", Condition.Away => "In the van", _ => h.Hidden ? "Hidden" : h.Held != null ? "Holding the " + h.Held.Name.ToLowerInvariant() : h.Carrying != null ? "Carrying " + h.Carrying.Name : h.TorchDead > 0 ? $"No flashlight, {h.TorchDead}" : M.Warded(h.Cell) ? "Inside a ward" : Cap(Layout.NameOf(h.Cell)) }; c.status.EnableInClassList("bad", h.State is Condition.Down or Condition.Lost);
            }
            acts.Clear(); acts2.Clear(); tip.text = ""; var s = v.Selected; bool live = !v.Busy && !M.Over && s is { Active: true }; who.text = s == null ? "" : $"{s.Name}, {Layout.NameOf(s.Cell)}, {(M.LightAt(s.Cell) switch { Light3.Lit => "in light", Light3.Dim => "in moonlight", _ => "in the dark" })}"; Pips(pips, s?.Ap ?? 0, M.Cfg.ActionPoints, "action");
            if (live) { var hands = v.Options.Where(o => o.Rank == 9).ToList(); foreach (var o in v.Options.Where(o => o.Rank < 9)) Act(o.Rank == 0 ? acts : acts2, o); if (hands.Count > 0) { acts2.Press(handing ? "Hand over  ×" : "Hand over…", "act", () => { handing = !handing; Refresh(); }); if (handing) foreach (var o in hands) Act(acts2, o); } else handing = false; }
            int left = M.Active.Sum(h => h.Ap); end.text = "End turn"; endSub.text = left == 0 ? "Everyone is done" : $"{left} AP unspent"; end.parent.EnableInClassList("ready", left == 0); end.parent.EnableInClassList("wait", v.Busy); askUntil = 0; Markers(); if (JournalOpen) Fill();
        }
        static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];
        void Act(VisualElement row, Interaction o)
        {
            var b = row.Press(o.Label, o.Ok ? "act" : "act off", () => v.Do(o)); if (o.Ap > 0) b.Text($"{o.Ap} AP", "cost"); b.RegisterCallback<PointerEnterEvent>(_ => tip.text = o.Why != null ? o.Why + (o.Help != null ? "  " + o.Help : "") : o.Help ?? ""); b.RegisterCallback<PointerLeaveEvent>(_ => tip.text = "");
        }

        // ---- things pinned to the world --------------------------------------------------------------------------------

        void Markers()
        {
            foreach (var (e, _) in floating) e.RemoveFromHierarchy(); floating.Clear(); if (v.Busy || M.Over) return;
            foreach (var o in v.Options.Where(o => o.Marker && o.Rank is 5 or 6 && o.Marker)) { var oo = o; var m = markers.Press(null, o.Ok ? "dot" : "dot off", () => v.Do(oo)); m.Text(o.Label, "dot-label"); Pin(m, o.At, o.World); }
            foreach (var p in v.Pois) { var pp = p; var near = v.Options.FirstOrDefault(o => o.Marker && o.Rank is >= 0 and < 5 && o.At == p.Cell && o.Ok); var m = markers.Press(null, p.Suspect ? "poi suspect" : "poi", () => { if (near != null) v.Do(near); else v.GoTo(pp); }); m.Text(near != null ? near.Label + (near.Ap > 0 ? $"  {near.Ap} AP" : "") : p.Label, "dot-label"); Pin(m, p.Cell, p.At); }
        }
        void Pin(VisualElement e, Cell c, Vector3 at) => floating.Add((e, () => v.OnStorey(c) ? at : null));
        bool Place(VisualElement e, Vector3 at) { var cam = v.Rig.Cam; var s = cam.WorldToViewportPoint(at); bool on = s.z > 0 && s.x is > -.05f and < 1.05f && s.y is > -.05f and < 1.05f; e.Show(on); if (on) { var size = root.layout.size; e.style.left = s.x * size.x; e.style.top = (1 - s.y) * size.y; } return on; }

        public void Tick()
        {
            float now = Time.unscaledTime; var panel = root.panel; if (panel != null && Mouse.current != null) { var p = Mouse.current.position.ReadValue(); var pp = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(p.x, Screen.height - p.y)); PointerOver = panel.Pick(pp) != null; bool show = !string.IsNullOrEmpty(v.HoverText) && !v.Busy && !PointerOver; hover.Show(show); if (show) { hover.text = v.HoverText; hover.style.left = pp.x + 20; hover.style.top = pp.y + 14; } }
            foreach (var (e, at) in floating) { var w = at(); if (w is { } p) Place(e, p); else e.Show(false); } foreach (var (h, c) in card) if (h.Present) { Place(c.tag, v.HeadOf(h)); c.tag.EnableInClassList("selected", h == v.Selected); c.tag.style.opacity = v.OnStorey(h.Cell) ? 1 : .35f; } else c.tag.Show(false);
            for (int i = feed.Count - 1; i >= 0; i--) { float left = feed[i].until - now; feed[i].l.style.opacity = Mathf.Clamp01(left); if (left <= 0) { feed[i].l.RemoveFromHierarchy(); feed.RemoveAt(i); } }
            needle.style.rotate = new Rotate(-v.Rig.Yaw); omen.style.opacity = Mathf.Clamp01(omenUntil - now); hurt = Mathf.MoveTowards(hurt, 0, Time.unscaledDeltaTime * .7f); vignette.style.opacity = Mathf.Max(hurt, M != null ? Mathf.Clamp01((M.Disturbance - 45) / 110) * (.75f + .25f * Mathf.Sin(now * 1.7f)) : 0);
            if (now > foundUntil) { if (foundQueue.Count > 0) { (foundTitle.text, foundText.text) = foundQueue[0]; foundUntil = now + 2.6f + foundText.text.Length * .032f; foundQueue.RemoveAt(0); found.Show(true); } else found.Show(false); } found.style.opacity = Mathf.Clamp01((foundUntil - now) * 2); if (now > emfUntil) emf.Show(false); if (askUntil > 0 && now > askUntil) { askUntil = 0; end.text = "End turn"; }
            if (app.State == AppState.Mission && Keyboard.current.jKey.wasPressedThisFrame) ToggleJournal();
        }

        // ---- messages --------------------------------------------------------------------------------------------------

        public void Caption(string t, float s = 6) { if (string.IsNullOrEmpty(t)) return; var l = feedBox.Text(t, "caption"); feed.Add((l, Time.unscaledTime + s)); if (feed.Count > 7) { feed[0].l.RemoveFromHierarchy(); feed.RemoveAt(0); } }
        public void Tip(string t) => tip.text = t;
        public void Found(string title, string text) { if (foundTitle.text == title && Time.unscaledTime < foundUntil) return; foundQueue.Add((title, text)); if (foundQueue.Count > 3) foundQueue.RemoveAt(0); }
        public void Omen(string t, int weight) { omen.text = t; omen.EnableInClassList("grave", weight > 1); omenUntil = Time.unscaledTime + 4; Caption(t, 9); }
        public void Banner(bool on) => banner.Show(on);
        public void Hurt() => hurt = 1;
        public void Emf(Hunter h, int value, string text) { emfValue.text = value.ToString(); emfText.text = $"{Cap(Layout.NameOf(h.Cell))}. {text}"; for (int i = 0; i <= 5; i++) emf.EnableInClassList("v" + i, i == value); emf.Show(true); emfUntil = Time.unscaledTime + 4.5f; }
        public void AskEndTurn()
        {
            if (v.Busy || M.Over) return; int left = M.Active.Count(h => h.Ap == M.Cfg.ActionPoints); if (left > 0 && askUntil < Time.unscaledTime) { askUntil = Time.unscaledTime + 3; end.text = "Sure?"; endSub.text = left == 1 ? "One hunter has not acted" : $"{left} hunters have not acted"; return; } askUntil = 0; v.EndTurn();
        }

        // ---- journal ---------------------------------------------------------------------------------------------------

        public void ToggleJournal() { bool on = !JournalOpen; journal.Show(on); if (on) Fill(); app.Sound.Ui("ui/click", .3f, .8f); }
        void Fill()
        {
            deduce.Clear(); entries.Clear(); deduce.Text("What it brought", "jsub"); bool any = false; foreach (var k in M.Keepsakes.Where(k => k.Seen || k.Inspected)) { any = true; Line(k.Name, k.Confirmed ? "this is it" : k.RuledOut ? "ruled out" : k.Inspected ? "handled by it" : "not examined", k.Confirmed ? "yes" : k.RuledOut ? "no" : k.Inspected ? "maybe" : ""); } if (!any) deduce.Text("Nothing found yet. Look for objects set apart from the rest.", "jnote");
            deduce.Text("What it cannot stand", "jsub"); for (int i = 0; i < 3; i++) Line(Cap(Mission.ElementName[i]), M.Minds[i] switch { true => "it cannot stand this", false => "it does not mind", _ => "unknown" }, M.Minds[i] switch { true => "yes", false => "no", _ => "" });
            deduce.Text("How it behaves", "jsub"); var ways = M.Journal.Where(j => j.Kind == ClueKind.Behaviour && !j.Title.EndsWith("is gone")).ToList(); foreach (var j in ways) { deduce.Text(j.Title, "jknown"); deduce.Text(j.Text, "jnote"); } if (ways.Count == 0) deduce.Text("Nobody has seen it do anything yet.", "jnote");
            if (M.Journal.Count == 0) entries.Text("Findings are written down here by themselves, with where they were made. Sweep rooms with the UV lamp, read the field, photograph what feels wrong, and examine anything out of place.", "jnote");
            foreach (var j in Enumerable.Reverse(M.Journal)) { var jj = j; var e = entries.Press(null, j.Key ? "entry key" : "entry", () => { v.ShowStorey(jj.Cell); v.Rig.Look(Layout.World(jj.Cell), true); }); var r = e.Box("row"); r.Text(j.Title, "etitle"); r.Text($"Turn {j.Turn}, {j.Where}", "ewhere"); e.Text(j.Text, "etext"); }
        }
        void Line(string a, string b, string cls) { var r = deduce.Box("jline " + cls); r.Text(a, "jname"); r.Text(b, "jstate"); }
        public void Remove() => root.RemoveFromHierarchy();
    }
}

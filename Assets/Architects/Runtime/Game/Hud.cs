using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Knowledge;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// In-mission interface. The board is the thing to look at, so everything here is small, along the edges, and drawn as pictures that explain themselves on hovering:
    /// investigators, their equipment and what they can do, the entity's temper, the shared assessment, the radio. Discoveries stay until they are put away.
    /// Every sound that matters also has a caption.
    /// </summary>
    public sealed partial class Hud
    {
        readonly App app; readonly MissionView v; readonly VisualElement root, aims, cards, bar, menu, markers, banner, journal, jbody, jtabs, vignette, notice, threat, threatFill, assess, comms, arrive, meter, needle, etag, feedBox;
        readonly Label turn, goal, tip, hover, omen, storey, end, endSub, threatState, threatWhy;
        sealed class Card { public VisualElement Box, Hp, Ap, Gear, State; public Label Count, Tag; }
        sealed class Notice { public string Title, Text, Icon; public Finding Finding; public bool Grave; }
        readonly List<(Label l, float until)> feed = new(); readonly Dictionary<Hunter, Card> card = new(); readonly List<(VisualElement e, Func<Vector3?> at)> floating = new(); readonly List<(VisualElement e, float until)> commsLines = new(); readonly List<Notice> notices = new();
        int newFor, newAgainst, shownComms; float newUntil, omenUntil, hurt, askUntil; string tab = "Findings", open;
        Mission M => v.M; ViewAssets A => app.Assets; public bool PointerOver { get; private set; } public bool JournalOpen => journal.style.display == DisplayStyle.Flex;
        static readonly Color[] Bands = { new(.44f, .66f, .62f), new(.86f, .7f, .36f), new(.9f, .5f, .26f), new(.86f, .26f, .2f), new(.7f, .1f, .1f) };

        public Hud(App app, MissionView view, VisualElement layer)
        {
            this.app = app; v = view; root = layer.Box("hud fill"); vignette = root.Box("vignette fill"); markers = root.Box("fill"); etag = root.Box("etag");
            var tl = root.Box("topleft"); turn = tl.Text("", "turn"); goal = tl.Text("", "goal"); aims = tl.Box("row aims"); feedBox = root.Box("feed");
            threat = root.Press(null, "threat", () => Open("Presence")); threat.Icon(A, "suspicion", "threat-eye"); var tc = threat.Box("threat-col"); var th = tc.Box("row"); threatState = th.Text("", "threat-state"); var track = tc.Box("threat-track"); threatFill = track.Box("threat-fill"); foreach (float k in new[] { 35f, 65f, 90f }) { var t = track.Box("threat-tick"); t.style.left = Length.Percent(k); } threatWhy = tc.Text("", "threat-why");
            threat.Hover(b => { b.Text("Presence", "tip-title"); b.Text(M.Entity.Hostile ? "It has stopped pretending." : $"{M.Aggression:0} of 100. At 100 it stops pretending, ready or not. Large teams, time, searching and accusations all wear on it.", "tip-text"); foreach (var (_, why, n) in M.Exposures()) b.Text($"If the turn ended now: +{n:0.#}  {why}", "tip-no"); foreach (var (d, why, n) in M.AggressionLog.Where(x => x.why != null).Reverse().Take(4)) b.Text($"Turn {n}: {(d > 0 ? "+" : "")}{d:0.#}  {why}", "tip-fine"); });
            var tr = root.Box("topright"); IconPress(tr, "journal", "Case journal  (J)", "Everything found tonight, what it means, and what has been said.", ToggleJournal); IconPress(tr, "compendium", "Field compendium  (K)", "What is known in general: entities, equipment, evidence, conditions, places. Reading it takes no time and no action points.", () => app.Read()); IconPress(tr, "storey_down", "Storey down  (F)", null, () => v.SetLevel(v.House.Level - 1)); storey = tr.Text("", "storey-text"); IconPress(tr, "storey_up", "Storey up  (R)", "Above the top storey, the roof goes back on.", () => v.SetLevel(v.House.Level + 1)); IconPress(tr, "pause", "Menu  (Esc)", null, app.Pause); var cp = tr.Box("compass"); needle = cp.Box("needle"); needle.Text("N", "needle-n"); needle.Box("needle-bar");
            assess = root.Press(null, "assess", () => Open(M.Guided ? "Guide" : "Assessment")); assess.RegisterCallback<GeometryChangedEvent>(e => feedBox.style.top = Mathf.Max(250, e.newRect.yMax + 10)); comms = root.Box("comms"); tl.RegisterCallback<GeometryChangedEvent>(e => comms.style.top = e.newRect.yMax + 8); cards = root.Box("cards");
            var mid = root.Box("actionbar"); meter = mid.Box("meter"); meter.Show(false); meter.Hover("EMF meter", "It feels a disturbance through walls and much farther off than it can be read, but only roughly. Follow it until the needle is right up: then it is read by itself. A field that stays in one place marks a room something keeps returning to."); meter.RegisterCallback<ClickEvent>(_ => app.Read("item-emfmeter")); tip = mid.Text("", "tip"); menu = mid.Box("item-menu", PickingMode.Position); menu.Show(false); bar = mid.Box("bar");
            var br = root.Box("endbox"); var b = br.Press(null, "end", AskEndTurn); b.Icon(A, "end_turn", "end-icon"); var ec = b.Box("end-col"); end = ec.Text("End turn", "end-text"); endSub = ec.Text("", "end-sub"); endBox = b; hover = root.Text("", "hover"); omen = root.Text("", "omen"); banner = root.Box("banner"); banner.Text("THE NIGHT MOVES", "banner-text"); banner.Show(false);
            notice = root.Press(null, "found", Dismiss); notice.Show(false); arrive = root.Box("arrive", PickingMode.Position); arrive.Show(false);
            journal = root.Box("journal", PickingMode.Position); var jh = journal.Box("jhead"); jh.Text("Case journal", "jtitle"); jtabs = jh.Box("jtabs"); jh.Press("Close  J", "small", ToggleJournal); var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("jscroll"); journal.Add(sc); jbody = sc.contentContainer; journal.Show(false);
        }
        readonly VisualElement endBox;
        void IconPress(VisualElement p, string icon, string title, string text, Action act) => p.Press(null, "icon-press", act).Hover(title, text).Icon(A, icon, "small-icon");
        public void Ready() { tab = M.Guided ? "Guide" : "Findings"; cards.Clear(); card.Clear(); foreach (var h in M.Hunters) AddCard(h); shownComms = 0; foreach (var (e, _) in commsLines) e.RemoveFromHierarchy(); commsLines.Clear(); Refresh(); }

        void AddCard(Hunter h)
        {
            var c = cards.Press(null, "card", () => v.Select(h)); var p = c.Box("portrait"); p.style.backgroundImage = A.Portrait(h.Who); var n = p.Text("", "card-count"); var t = c.Box("cardtext"); var top = t.Box("row"); top.Text($"{h.Id + 1}", "num"); top.Text(h.Name, "name"); var ap = top.Box("row ap"); var hp = t.Box("row hp"); var low = t.Box("row card-low"); var gear = low.Box("gear"); var s = c.Box("card-state");
            card[h] = new Card { Box = c, Hp = hp, Ap = ap, Gear = gear, State = s, Count = n, Tag = markers.Text(h.Name, "tag") }; c.Hover(b => Who(b, h));
        }
        /// <summary>Everything about one investigator that the card only hints at.</summary>
        void Who(VisualElement b, Hunter h)
        {
            b.Text($"{h.Name}, {h.Who.Title.ToLowerInvariant()}", "tip-title"); b.Text(h.State switch { Condition.Down => h.Steadied ? "Down, but steady." : $"Down: {h.Fade} turns left.", Condition.Lost => "Lost.", Condition.Away => "In the van.", Condition.Taken => "In its grip.", _ => $"{h.Hp} of {M.Cfg.Health} health, {h.Ap} AP. {Cap(Layout.NameOf(h.Cell))}, {Light(h.Cell)}." }, "tip-text");
            foreach (var (_, what) in States(h)) b.Text(what, "tip-fine"); b.Text("Reads: " + string.Join("; ", Catalog.Expertises.Where(e => (h.Who.Skill & e.e) != 0).Select(e => e.recognises)), "tip-fine"); if (h.Gear.Count > 0) b.Text("Carries: " + string.Join(", ", h.Gear.Select(g => g.Spec.Name.ToLowerInvariant() + (g.Charges >= 0 ? $" ({g.Charges})" : ""))), "tip-fine");
        }
        string Light(Cell c) => M.LightAt(c) switch { Light3.Lit => "in light", Light3.Dim => "in moonlight", _ => "in the dark" };
        /// <summary>The conditions somebody is in, each with its drawing and what it means.</summary>
        IEnumerable<(string icon, string what)> States(Hunter h)
        {
            if (h.State == Condition.Taken) yield return ("taken", M.CaptiveTurns == 1 ? "It has hold of them. This turn, or never." : $"It has hold of them. {M.CaptiveTurns} turns left."); if (h.State == Condition.Down) yield return (h.CarriedBy != null ? "carried" : h.Steadied ? "bandage" : "down", h.CarriedBy != null ? "Being carried; does not fade meanwhile." : h.Steadied ? "Steadied: will not fade, but cannot get up alone." : $"Fading: {h.Fade} turns to steady them, treat them or carry them out."); if (!h.Active) yield break;
            if (M.Prey == h && M.Entity.Hostile && M.Entity.Plan == Plan.Attack && M.PlanLine != null) yield return ("suspicion", $"It wants {h.Name}."); if (h.Hidden) yield return ("hidden", "Hidden: a hostile entity loses track of them. They cannot see or act."); if (h.Ready is { } r) yield return ("ready", $"Holds the {Catalog.Spec(r).Name.ToLowerInvariant()} ready.");
            if (h.Braced != null) yield return ("brace_door", $"Bracing the {h.Braced.Name}."); if (h.Carrying != null) yield return ("carried", $"Carrying {h.Carrying.Name}."); if (h.Entranced > 0) yield return ("entranced", "Entranced: less to give next turn."); if (h.Struggling) yield return ("struggling", "Holding it off with bare hands: no action points, and no strength for another turn of it."); if (h.Guard) yield return ("brace_self", $"Braced: {Mathf.RoundToInt(M.GuardChance(h) * 100)}% to hold against its next attack. Walking gives it up."); if (h.Quiet && M.Covert) yield return ("sneak", "Moving quietly: shorter steps, and nobody hears them."); if (M.Guest is { Here: true } g && g.With == h.Id) yield return ("rescue", $"Leading {g.Name}."); if (M.Relic is { Safe: false } r2 && r2.By == h.Id) yield return ("artifact", $"Carries the {r2.Name.ToLowerInvariant()}."); if (h.Dazed > 0) yield return ("dazed", $"Stunned, by a flashbang or a cry: {h.Dazed} AP less next turn."); if (h.TorchDead > 0) yield return ("torch_off", $"Flashlight dead for {h.TorchDead} more {(h.TorchDead == 1 ? "turn" : "turns")}.");
        }
        static void Pips(VisualElement e, int n, int of, string cls) { e.Clear(); for (int i = 0; i < of; i++) e.Box($"pip {cls}{(i < n ? " on" : "")}"); }
        public static Color Rare(Rarity r) { ColorUtility.TryParseHtmlString(Catalog.RarityColors[(int)r], out var c); return c; }
        /// <summary>The rarity colour darkened for ink on paper.</summary>
        public static Color Ink(Rarity r) => r == Rarity.Common ? new Color(.16f, .15f, .13f) : Color.Lerp(Rare(r), Color.black, .45f);

        public void Refresh()
        {
            if (M == null || card.Count == 0) return; turn.text = M.Arrived ? $"Turn {M.Turn}" : M.Case.Title; goal.text = Lexicon.Tint(M.Objective); storey.text = StoreyName;
            foreach (var (h, c) in card)
            {
                Pips(c.Hp, h.Hp, M.Cfg.Health, "health"); Pips(c.Ap, h.Active ? h.Ap : 0, M.Cfg.ActionPoints, "action"); c.Gear.Clear(); foreach (var g in h.Gear.OrderBy(g => g.Field)) c.Gear.Icon(A, Icons.Of(g.Kind), g.Charges == 0 ? "gear-icon empty" : "gear-icon"); c.State.Clear(); foreach (var (icon, _) in States(h).Take(3)) c.State.Icon(A, icon, "state-icon");
                c.Box.EnableInClassList("selected", h == v.Selected); c.Box.EnableInClassList("out", !h.Active && h.State != Condition.Taken); c.Box.EnableInClassList("taken", h.State == Condition.Taken); c.Box.EnableInClassList("spent", h.Active && h.Ap == 0); c.Tag.EnableInClassList("taken", h.State == Condition.Taken); c.Tag.text = h.State == Condition.Taken ? $"{h.Name}: {M.CaptiveTurns} {(M.CaptiveTurns == 1 ? "turn" : "turns")} left" : h.Name;
                c.Count.text = h.State switch { Condition.Down when !h.Steadied && h.CarriedBy == null => h.Fade.ToString(), Condition.Taken => M.CaptiveTurns.ToString(), Condition.Lost => "✕", _ => "" };
            }
            AimRow(); Threat(); Assessment(); EntityTag(); Comms(); Bar(); Tip(v.Aiming != null ? "Choose where it lands. Right click or Esc: put it away." : "");
            int left = M.Active.Sum(h => h.Ap); end.text = "End turn"; endSub.text = left == 0 ? "Everyone is done" : $"{left} AP unspent"; endBox.EnableInClassList("ready", left == 0); endBox.EnableInClassList("wait", v.Busy || !M.Arrived); askUntil = 0; Markers(); if (JournalOpen) Fill();
        }
        /// <summary>The cutaway changed: only the storey name and what is pinned to the world follow.</summary>
        public void Storey() { if (M != null) storey.text = StoreyName; }
        string StoreyName => v.House.Level switch { -1 => "Below", 0 => "Ground", 1 => "Upper", _ => "Outside" };
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];

        // ---- what the selected investigator has and can do ------------------------------------------------------------------

        void Bar()
        {
            bar.Clear(); var s = v.Selected; Meter(s); if (v.Busy || M.Over || !M.Arrived || s is not { Active: true }) { Close(); return; }
            var tools = bar.Box("bar-group"); bool field = false; foreach (var g in s.Gear.OrderBy(g => g.Field)) { if (g.Field && !field && tools.childCount > 0) tools.Box("bar-gap"); field = g.Field; Tool(tools, s, g); }
            var hands = v.Options.Where(o => o.Rank == 9 && o.Gear == null).ToList(); if (hands.Count > 0) { var b = tools.Press(null, open == "hands" ? "tool on" : "tool", () => Toggle("hands")); b.Icon(A, "take", "tool-icon"); b.Hover("Take equipment", $"From somebody beside {s.Name}."); }
            var acts = bar.Box("bar-group"); foreach (var o in v.Options.Where(o => o.Rank < 9 && o.Gear == null && !(o.Marker && o.Rank == 6))) Act(acts, o); Menu();
        }
        void Tool(VisualElement row, Hunter s, Gear g)
        {
            string key = "gear" + g.Item.Id; var mine = v.Options.Where(o => o.Gear == g).ToList(); bool use = mine.Any(o => o.Ok && !o.Key.StartsWith("drop") && !o.Key.StartsWith("give")), aimed = v.Aiming != null && v.Aiming.Gear == g; var b = row.Press(null, "tool" + (open == key || aimed ? " on" : "") + (use ? "" : " idle") + (g.Charges == 0 ? " spent" : "") + (s.Ready == g.Kind ? " held" : ""), () => { if (v.Aiming != null) v.CancelAim(); Toggle(key); });
            b.Icon(A, Icons.Of(g.Kind), "tool-icon"); if (g.Charges >= 0) b.Text(g.Charges.ToString(), "tool-count"); if (g.Rarity != Rarity.Common) { var r = b.Box("tool-rare"); r.style.backgroundColor = Rare(g.Rarity); } if (Rates && Catalog.Rated(g.Kind)) b.Icon(A, Icons.Of(Catalog.WorthOf(g.Kind, M.Candidates).worth), "tool-worth");
            b.Hover(t => About(t, g.Kind, g.Rarity, g.Name, Rates ? M.Candidates : null, g.Charges));
        }
        /// <summary>Equipment is not rated on the hardest difficulty: knowing what works is the player's business there.</summary>
        bool Rates => M.Level != Difficulty.Expert;
        /// <summary>A piece of equipment explained: what it does, and what it is worth against what is still possible.</summary>
        public static void About(VisualElement t, ItemKind k, Rarity r, string name, int? candidates, int charges = -1)
        {
            var sp = Catalog.Spec(k); t.Text(name, "tip-title"); if (candidates is { } c && Catalog.Rated(k)) { var (w, why) = Catalog.WorthOf(k, c); t.Text(w switch { Worth.Effective => "EFFECTIVE", Worth.Supportive => "SUPPORTIVE", Worth.Ineffective => "INEFFECTIVE", _ => "UNKNOWN" }, "tip-worth " + w.ToString().ToLowerInvariant()); t.Text(Lexicon.Tint(why), "tip-text"); }
            t.Text(Lexicon.Tint(Catalog.IsField(k) ? sp.Help : $"{sp.Help} {Catalog.Effect(k, r)}."), "tip-fine"); if (sp.Ap > 0) t.Text($"{sp.Ap} AP{(sp.Range > 0 ? $", {sp.Range:0} m" : "")}{(charges >= 0 ? $", {charges} left" : "")}", "tip-cost");
        }
        void Act(VisualElement row, Interaction o)
        {
            var b = row.Press(null, "tool act" + (o.Ok ? "" : " idle") + (o.Ok && o.Rank == 0 ? " urge" : ""), () => { Close(); v.Do(o); }); b.Icon(A, Icons.Of(o), "tool-icon"); if (o.Ap > 0) b.Text(o.Ap.ToString(), "tool-ap"); if (Target(o) is { } who) { var f = b.Box("tool-face"); f.style.backgroundImage = A.Portrait(who.Who); } b.Hover(t => Explain(t, o));
        }
        Hunter Target(Interaction o) { var k = o.Key.Split(':'); return k[0] is "heal" or "steady" or "carry" && k.Length > 1 && int.TryParse(k[1], out int id) && id >= 0 && id < M.Hunters.Count ? M.Hunters[id] : k[0] == "pull" ? M.Captive ?? M.Struggler : null; }
        void Explain(VisualElement t, Interaction o) { t.Text(o.Label, "tip-title"); if (o.Ap > 0) t.Text($"{o.Ap} AP", "tip-cost"); if (o.Why != null) t.Text(o.Why, "tip-no"); if (o.Help != null) t.Text(Lexicon.Tint(o.Help), "tip-text"); Odds(t, o); }
        /// <summary>The outcome odds of a risky action as one stacked bar, before anything is committed.</summary>
        static void Odds(VisualElement into, Interaction o)
        {
            if (!o.Ok) return; if (o.Odds.Count > 0) { var odds = into.Box("odds"); for (int i = 0; i < o.Odds.Count; i++) { var (what, p) = o.Odds[i]; if (p <= .005f) continue; var seg = odds.Box("odds-seg"); seg.style.width = Length.Percent(p * 100); seg.style.backgroundColor = Shades[Mathf.Min(i, 3)]; if (p > .16f) seg.Text($"{what} {Mathf.RoundToInt(p * 100)}%", "odds-text"); } }
            if (o.Preview != null) into.Text(o.Preview, "tip-fine");
        }
        static readonly Color[] Shades = { new(.42f, .7f, .5f), new(.86f, .66f, .3f), new(.78f, .48f, .3f), new(.45f, .45f, .48f) };

        void Toggle(string key) { open = open == key ? null : key; app.Click(); Refresh(); }
        void Close() { open = null; menu.Show(false); }
        /// <summary>What can be done with the piece of equipment that was clicked: costs, odds, and why not.</summary>
        void Menu()
        {
            menu.Clear(); var g = open == null ? null : v.Selected?.Gear.Find(x => "gear" + x.Item.Id == open); var list = open == "hands" ? v.Options.Where(o => o.Rank == 9 && o.Gear == null).ToList() : g != null ? v.Options.Where(o => o.Gear == g).ToList() : null; if (list == null) { Close(); return; }
            menu.Show(true); var head = menu.Box("row menu-head"); head.Text(g != null ? g.Name : "Take equipment", "menu-title"); if (g != null) head.Press("read more", "menu-read", () => app.Read(Compendium.Id(g.Kind))).Hover(null, "Its page in the field compendium."); head.Box("grow"); if (g != null && Rates && Catalog.Rated(g.Kind)) { var w = Catalog.WorthOf(g.Kind, M.Candidates).worth; head.Icon(A, Icons.Of(w), "menu-worth"); head.Text(w.ToString(), "menu-worth-text " + w.ToString().ToLowerInvariant()); }
            if (g != null && !list.Any(o => !o.Key.StartsWith("give") && !o.Key.StartsWith("drop"))) menu.Text(g.Kind == ItemKind.MedicalBag ? "Nobody within reach needs it." : "Works by itself while they carry it.", "menu-note");
            foreach (var o in list)
            {
                var oo = o; var r = menu.Press(null, o.Ok ? "menu-row" : "menu-row off", () => { if (!oo.Ok) { v.Do(oo); return; } open = null; menu.Show(false); v.Do(oo); }); string k = o.Key.Split(':')[0]; r.Icon(A, k == "take" && int.TryParse(o.Key[(o.Key.LastIndexOf(':') + 1)..], out int id) && M.Hunters.SelectMany(h => h.Gear).FirstOrDefault(x => x.Item.Id == id) is { } theirs ? Icons.Of(theirs.Kind) : Icons.Of(o), "menu-icon"); var c = r.Box("menu-col2"); c.Text(Lexicon.Tint(o.Label), "menu-label"); if (!o.Ok) c.Text(Lexicon.Tint(o.Why), "menu-why"); else Odds(c, o); r.Text(o.Ap > 0 ? $"{o.Ap} AP" : "free", "cost"); if (o.Help != null) r.Hover(null, o.Help);
            }
        }

        // ---- the entity's temper, the assessment, the radio --------------------------------------------------------------

        void Threat()
        {
            float k = M.Entity.Hostile ? 100 : M.Aggression; int band = M.Entity.Neutralized ? 0 : M.Entity.Hostile ? 4 : k >= M.Cfg.Edge ? 3 : k >= M.Cfg.Agitated ? 2 : k >= M.Cfg.Uneasy ? 1 : 0;
            threatFill.style.width = Length.Percent(M.Entity.Neutralized ? 0 : k); threatFill.style.backgroundColor = Bands[band]; threatState.text = M.Entity.Neutralized ? "Gone" : M.Mood; threatState.style.color = Bands[band];
            var last = M.AggressionLog.LastOrDefault(x => x.why != null); var risk = M.Exposures(); threatWhy.text = M.Entity.Neutralized ? "" : risk.Count > 0 ? $"+{risk.Sum(x => x.amount):0} if the turn ended now: {risk[0].why.ToLowerInvariant()}{(risk.Count > 1 ? $", and {risk.Count - 1} more" : "")}" : M.Covert && M.Arrived && last.why == null ? "Nobody has noticed you" : M.PlanLine is { } plan ? plan : last.why == null || M.Entity.Hostile ? "" : $"{(last.delta > 0 ? "+" : "")}{last.delta:0}  {last.why}"; threatWhy.Show(threatWhy.text != ""); threat.EnableInClassList("hot", band >= 3); threat.EnableInClassList("noticed", risk.Count > 0);
        }
        void Assessment()
        {
            assess.Clear(); assess.EnableInClassList("urgent", M.Captive != null || M.Struggler != null); assess.EnableInClassList("exposed", false); if (M.Captive != null) { RescuePanel(); Hint(); return; } if (M.Struggler != null) { StrugglePanel(); Hint(); return; } assess.EnableInClassList("exposed", M.Exposed); bool news = newAgainst != 0 && Time.unscaledTime < newUntil && !M.Entity.Hostile;   // what a discovery just struck off is shown before anything else
            if (!news && M.Identified == M.Entity.Kind && !M.Entity.Neutralized && (M.Hunts && !M.Teaching || M.Entity.Hostile || M.Entity.Manifest > 0)) { OpeningsPanel(); Hint(); return; }
            var faces = assess.Box("faces"); bool fresh = Time.unscaledTime < newUntil; foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>()) if (M.Teaching ? M.Identified == k : M.Case.Suspects.Contains(k))
            {
                var kk = k; int bit = Catalog.Bit(k); bool live = (M.Candidates & bit) != 0; var backs = M.Findings.Count(f => (f.Supported & bit) != 0); var f2 = faces.Box("face" + (M.Identified == k ? " yes" : live ? backs > 0 ? " backed" : "" : " no") + (fresh && (newAgainst & bit) != 0 ? " newly-out" : fresh && live && (newFor & bit) != 0 ? " newly-in" : ""));
                f2.style.backgroundImage = A.Face(Icons.Face(k)); if (!live) f2.Box("face-slash"); else if (backs > 0 && M.Identified != k) f2.Text(backs.ToString(), "face-count"); f2.Hover(b => { var (state, why) = Standing(kk); b.Text($"{Catalog.Def(kk).Name}: {state}", "tip-title"); b.Text(Lexicon.Tint(Catalog.Def(kk).Lore), "tip-text"); if (why != null) b.Text(why, "tip-fine"); b.Text("Click to read more", "tip-cost"); }); f2.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); app.Read(Compendium.Id(kk)); });
            }
            if (M.Identified is { } x) { assess.Say($"{Catalog.Def(x).Name}: {(M.Teaching ? "the lesson" : "confirmed")}", "aname sure", true); if (M.Level != Difficulty.Expert && !M.Guided) assess.Say(Catalog.Def(x).Counter, "acounter", true); } else assess.Say($"{Catalog.Count(M.Candidates)} still possible", "aname", true); Hint();
        }
        /// <summary>Where one suspect stands, and what put it there.</summary>
        (string state, string why) Standing(EntityKind k)
        {
            int bit = Catalog.Bit(k); if ((M.Candidates & bit) != 0) { var backs = M.Findings.Where(f => (f.Supported & bit) != 0).ToList(); return (M.Identified == k ? "confirmed" : backs.Count > 0 ? "supported" : "possible", backs.Count > 0 ? $"Supported by: {string.Join("; ", backs.Select(f => $"{f.Title.ToLowerInvariant()} ({f.By}, turn {f.Turn})"))}." : null); }
            return M.Findings.FirstOrDefault(f => (f.RuledOut & bit) != 0) is { } no ? ("ruled out", $"Ruled out on turn {no.Turn} by {no.By}: {no.Title.ToLowerInvariant()}. {no.Why}") : M.Teaching ? ("ruled out", "In this lesson the entity is known from the start.") : (M.Case.Cleared & bit) != 0 ? ("ruled out", "Ruled out before the drive, by research or by an earlier night here.") : ("not suspected", "Nothing in the case file ever pointed to it.");
        }
        /// <summary>What to do about the situation as it is now, for lessons and the easiest difficulty. The whole guide is in the journal.</summary>
        void Hint()
        {
            HauntRows(); if (!M.Guided) return; var (title, text) = Lesson.Now(M); var h = assess.Box("hint"); h.Say(title, "hint-title", true); h.Say(text, "hint-text", true); if (M.Captive == null && M.Struggler == null && Known) Checklist(h);
        }
        /// <summary>What it is has been settled, so how to end it may be laid out.</summary>
        bool Known => (M.Teaching || M.Identified == M.Entity.Kind) && !M.Entity.Neutralized;
        /// <summary>The whole procedure at a glance: what is done, what comes next and who can do it.</summary>
        void Checklist(VisualElement h)
        {
            var steps = Procedure.Now(M); h.Text($"ENDING {(M.BoundKnown ? "THE" : "A")} {M.ItsName.ToUpperInvariant()}: {steps.Count(s => s.Done)} OF {steps.Count(s => !s.Optional)}", "step-head"); int n = 0;
            foreach (var s in steps) { var ss = s; n++; var r = h.Box(s.Now ? "step now" : s.Done ? "step done" : "step"); if (s.Done) r.Icon(A, "worth_effective", "step-tick"); else r.Text(n.ToString(), "step-num"); var t = r.Box("step-col"); t.Say(s.Title + (s.Optional && !s.Done ? "  (helps)" : ""), "step-title", true); if (s.Who != null && (s.Now || s.Optional && !s.Done && M.Entity.Hostile)) t.Say(s.Who, "step-who", true); r.Hover(b => { b.Text(ss.Title, "tip-title"); b.Text(Lexicon.Tint(ss.Text), "tip-text"); if (ss.Who != null) b.Text(ss.Who, "tip-fine"); }); }
        }
        /// <summary>Where a ghost is to be waited for, as far as the team can tell, and where it was last seen. The two are not the same thing.</summary>
        void HauntRows()
        {
            if (M.Entity.Neutralized) return; void Row(string icon, string title, string text, Cell at, string help) { var r = assess.Press(null, "arow haunt", () => { v.ShowStorey(at); v.Rig.Look(Layout.World(at), true); }); r.RegisterCallback<ClickEvent>(e => e.StopPropagation()); r.Icon(A, icon, "arow-icon"); var c = r.Box("head-col"); c.Text(title, "haunt-title"); c.Say(text, "haunt-text", true); r.Hover(title, help + " Click to look."); }
            if (M.MainsOut && Layout.Site.Fuse is { } box) Row("fuse_box", "The mains are out", $"Fuse box: {Layout.NameOf(box.Cell)}, {Floor(box.Cell)}", box.Cell, $"No wired lamp works until somebody stands at the fuse box and puts the mains back on, {M.Cfg.FuseAp} AP. Lanterns and candles burn without it.");
            if (M.Haunt is { } h) { bool sure = h.State == Haunting.Confirmed; Row(sure ? "haunt_confirmed" : "haunt_suspected", sure ? "Haunting room: confirmed" : "Haunting room: suspected", Cap(h.Room), h.Cell, $"{Cap(string.Join(", and ", h.Signs))}. {(sure ? "Left to itself it shows itself here and nowhere else, tonight and on any other night." : "One more sign from the same room would settle it.")}"); }
            if (M.LastSeen is { } l) Row("last_seen", "Last seen", $"{Cap(l.Room)}, turn {l.Turn}", l.Cell, l.Drawn ? "It was called up or enraged, so this says nothing about the room it returns to." : "It came by itself: that is its room.");
        }
        /// <summary>What the EMF meter in the selected hands is doing: how strong, and roughly which way.</summary>
        void Meter(Hunter s)
        {
            meter.Clear(); var n = s != null && !v.Busy && !M.Over && M.Arrived ? M.NeedleOf(s) : null; meter.Show(n != null && v.Aiming == null); if (n is not { } x) return; meter.Icon(A, "emf_meter", "meter-icon"); var g = meter.Box("row"); for (int i = 0; i < 4; i++) g.Box(i < x.Level ? $"meter-bar on l{x.Level}" : "meter-bar").style.height = 9 + i * 5; meter.Text(Mission.Says(x), "meter-text");
        }
        /// <summary>While it has somebody: how long is left, and what loosens its hold.</summary>
        void RescuePanel()
        {
            var c = M.Captive; int n = M.CaptiveTurns; var head = assess.Box("row"); head.Icon(A, "taken", "head-icon"); var col = head.Box("head-col"); col.Text($"It has {c.Name}", "head-title"); col.Say(n == 1 ? "This turn, or never" : $"{n} turns left", "head-sub", true); foreach (var o in M.Holds()) { var oo = o; var r = assess.Box(o.On ? "arow yes" : "arow"); r.Icon(A, o.On ? "worth_effective" : "worth_unknown", "arow-icon"); r.Say(o.Name, "aname", true); if (!o.On) r.Hover(o.Name, oo.How); }
            if (M.Level is Difficulty.Easy or Difficulty.Normal || M.Teaching) assess.Say($"Any one of these lets somebody beside it pull {c.Name} free.", "acounter", true);
        }
        /// <summary>Somebody is fighting it off alone. One turn, and three ways to use it.</summary>
        void StrugglePanel()
        {
            var s = M.Struggler; var head = assess.Box("row"); head.Icon(A, "struggling", "head-icon"); var col = head.Box("head-col"); col.Text($"{s.Name} is holding it off", "head-title"); col.Say("This turn only", "head-sub", true);
            foreach (var (icon, what, how) in new[] { ("pull", $"Pull {s.Name} clear", $"{M.Cfg.PullAp} AP from right beside them. No roll."), ("disrupted", "Shake it or hold it", "Any field tool that takes hold breaks its grip, from a distance."), ("hurt", "Wound it", "A hit with what hurts it drives it off.") }) { var r = assess.Box("arow"); r.Icon(A, icon, "arow-icon"); r.Say(what, "aname", true); r.Hover(what, how); }
            if (M.Level != Difficulty.Expert) assess.Say($"If nobody does, it finishes what it began. {s.Name} cannot hold on twice.", "acounter", true);
        }
        /// <summary>What the team was sent for, one drawing each: bright once it is in hand, struck when it can no longer be done.</summary>
        void AimRow()
        {
            aims.Clear(); foreach (var g in M.Goals) { var gg = g; var e = aims.Press(null, "aim" + (g.Primary ? " primary" : "") + (g.Failed ? " failed" : g.Done || g.Met ? " met" : ""), () => Open("Assignment")); e.Icon(A, g.Icon, "aim-icon"); e.Hover(b => { b.Text(gg.Text, "tip-title"); b.Text(gg.Failed ? "No longer possible" : gg.Done ? "Done" : gg.Met ? "In hand: now leave" : gg.Primary ? "The assignment" : "If possible", "tip-cost"); b.Text(gg.How, "tip-text"); }); }
        }
        /// <summary>Once it is known what it is: what the team has put on it, what else makes it vulnerable, and what enough of that is worth.</summary>
        void OpeningsPanel()
        {
            var e = M.Entity; var all = M.Openings(); int on = all.Count(o => o.On), need = M.OpeningsNeeded; var head = assess.Box("row"); var face = head.Box("head-face"); face.style.backgroundImage = A.Face(M.BoundKnown ? M.Variant.Token : Icons.Face(e.Kind)); var col = head.Box("head-col"); col.Text(on >= need ? "Exposed" : $"{on} of {need} openings", on >= need ? "head-title lit" : "head-title"); col.Say(M.ItsName, "head-sub", true);
            var row = assess.Box("chips"); foreach (var o in all)
            {
                var oo = o; bool guard = o.Status is { } g && e.Guards(g) && !o.On; var c = row.Box(o.On ? "chip on" : guard ? "chip guard" : "chip"); c.Icon(A, o.Status is { } s ? Icons.Of(s) : OpeningIcon(o.Name), "chip-icon");
                c.Hover(b => { b.Text($"{oo.Name}: {(oo.On ? "open" : guard ? "on its guard" : "closed")}", "tip-title"); b.Text(guard ? "It will not fall for the same thing again this turn." : oo.How + (oo.On && oo.Status is { } st && e.Until(st) == 2 ? " An opening until your turn ends." : ""), "tip-text"); b.Text("Click to read more", "tip-cost"); }); c.RegisterCallback<ClickEvent>(x => { x.StopPropagation(); app.Read(oo.Status is { } st ? Compendium.Id(st) : "own-openings"); });
            }
            if (M.Level == Difficulty.Expert || M.Level == Difficulty.Hard && on < need) return; if (!M.Guided) assess.Say(on >= need || M.Untaped ? M.Worth : e.Def.Counter, "acounter", true);
        }
        static string OpeningIcon(string name) { string n = name.ToLowerInvariant(); return n.Contains("lamp") || n.Contains("light") ? "lamp_on" : n.Contains("coffin") || n.Contains("earth") ? "coffin" : n.Contains("corner") || n.Contains("way out") ? "door_barred" : n.Contains("wound") || n.Contains("silver") || n.Contains("stake") ? "hurt" : n.Contains("anchor") ? "anchor_stone" : n.Contains("attack") || n.Contains("reach") ? "staggered" : "evidence"; }
        /// <summary>What is on it right now, pinned above its head.</summary>
        void EntityTag()
        {
            etag.Clear(); if (M.Entity.Neutralized) return; if (M.Exposed) etag.Text("EXPOSED", "etag-exposed"); var row = etag.Box("row"); foreach (var s in Enum.GetValues(typeof(Status)).Cast<Status>().Where(s => M.Entity.Is(s))) row.Icon(A, Icons.Of(s), "etag-icon").Hover(s.ToString(), Catalog.StatusHelp(s)); if (row.childCount == 0) row.RemoveFromHierarchy();
        }
        void Comms()
        {
            for (; shownComms < M.Comms.Count; shownComms++)
            {
                var c = M.Comms[shownComms]; var e = comms.Box(c.Urgent ? "cline urgent" : "cline"); var face = e.Box("cface"); if (c.Who >= 0) face.style.backgroundImage = A.Portrait(M.Hunters[c.Who].Who); else face.Icon(A, "listening", "cbase"); var col = e.Box("ccol"); if (c.Code != null) col.Text($"\"{c.Code}\"", "ccode"); col.Text(Lexicon.Tint(c.Plain), "cplain"); commsLines.Add((e, Time.unscaledTime + 8 + c.Plain.Length * .03f));
                while (commsLines.Count > 2) { commsLines[0].e.RemoveFromHierarchy(); commsLines.RemoveAt(0); }
            }
        }

        // ---- arrival ------------------------------------------------------------------------------------------------

        public void Arrival(Mission m, Action goIn, Action back)
        {
            arrive.Clear(); arrive.Show(true); var sheet = arrive.Box("arrive-sheet"); var o = m.Occupant; var row = sheet.Box("row");
            bool plain = m.Primary is not (Aim.Recon or Aim.Survive), greeted = plain && m.WayIn == null; if (o != null && plain) { var f = row.Box("arrive-face"); f.style.backgroundImage = A.Face(o.Def.Avatar); }
            var col = row.Box("arrive-col"); col.Text(m.Case.Title.ToUpperInvariant(), "arrive-case"); col.Text(m.Primary == Aim.Recon ? "Nobody knows you are here" : m.Primary == Aim.Survive ? "It was waiting" : !greeted ? "Another way in" : o != null ? o.Name : "Nobody answers", "arrive-name");
            col.Say(m.Primary == Aim.Recon ? $"{(o != null ? $"{o.Name} is somewhere inside and has not been told. " : "")}Lights, noise and being seen give you away, each entity in its own way. When you have enough, leave by the road or the way you came." : m.Primary == Aim.Survive ? "The team was already deep inside when what the case file only guessed at showed itself. Get to the van." : !greeted ? $"You came in {m.WayInName}.{(o != null ? $" {o.Name} is expecting you, inside." : " Nobody has answered the telephone here all week.")}" : o != null ? Greeting(m) : m.Case.Site.Story.Unlatched, "arrive-text", true);
            var job = sheet.Box("row arrive-aim"); job.Icon(A, Aims.Icon(m.Primary), "arrive-icon"); var jc = job.Box("arrive-col"); jc.Say(Aims.Name(m.Primary), "arrive-job", true); jc.Say(m.Goals[0].Text + ". " + m.Goals[0].How, "arrive-text", true); foreach (var a in m.Goals.Skip(1).Where(g => g.Icon is "rescue" or "witness" or "artifact")) jc.Say("Also: " + a.Text + ".", "arrive-text", true); foreach (var c in m.Circumstances) sheet.Say("— " + c, "arrive-fact", true);
            sheet.Say($"{(m.Hunters.Count == 1 ? "One investigator" : $"{m.Hunters.Count} investigators")}. {(m.Hunters.Count > 2 ? "A larger team covers more ground, but it is noticed: the presence grows uneasy faster." : "A small team draws little attention.")}{(m.Hunters.Count == 1 ? " Alone, there is nobody to pull you free: leave early." : "")}", "arrive-note", true);
            if (m.Teaching) sheet.Say($"Teaching: this is a {(m.Variant is { } made ? $"{Catalog.Def(m.Entity.Kind).Name.ToLowerInvariant()} that belongs to somebody, the {made.Name.ToLowerInvariant()}. {made.Lore}" : $"{m.Entity.Def.Name.ToLowerInvariant()}. {m.Entity.Def.Lore}")} Hints follow the situation in the panel on the right; the whole guide is in the journal, J. Nothing here touches a campaign.", "arrive-text", true);
            var foot = sheet.Box("row"); foot.Press("Back to the van", "big plain", back); foot.Box("grow"); foot.Press(m.Primary == Aim.Survive ? "Get out" : m.Primary == Aim.Recon ? "Slip in" : o != null ? "Go in" : "Let yourselves in", "big", () => { arrive.Show(false); goIn(); });
        }
        static string Greeting(Mission m)
        {
            var o = m.Occupant; string first = o.First;
            return o.Def.Role switch
            {
                OccupantRole.Entity when m.Entity.Kind == EntityKind.Vampire => $"\"Come in, come in. Forgive the lamps; I keep them low.\" {first} holds the door and does not step out onto the lit step. \"Take all the time you need.\"",
                OccupantRole.Entity when m.Entity.Kind == EntityKind.Shapeshifter => $"\"You'll be the people from the county.\" {first} studies each face in turn, a little too long. \"You'll be the people from the county,\" {first} says again, better this time. \"Come in.\"",
                OccupantRole.Entity => $"\"You'll be the people from the county.\" {first} looks past you at the treeline before stepping aside. \"{m.Case.Site.Story.Mind}\"",
                OccupantRole.Host => $"\"Oh. Yes. They said you'd come.\" {first} smiles a moment too long. \"I haven't been sleeping. Come in, please, before the cold does.\"",
                _ => $"\"Thank God.\" {first} has not slept. \"Whatever it is, it's worse at night. Go wherever you need to. I'll keep out of your way.\"",
            };
        }

        // ---- things pinned to the world --------------------------------------------------------------------------------

        void Markers()
        {
            foreach (var (e, _) in floating) e.RemoveFromHierarchy(); floating.Clear(); fuse?.RemoveFromHierarchy(); fuse = null; v.Highlight(-1); if (v.Busy || M.Over || !M.Arrived || v.Aiming != null) return;
            foreach (var o in v.Options.Where(o => o.Marker && o.Rank is 6))
            {
                var oo = o; bool lamp = o.Key.StartsWith("lamp:"); int id = lamp ? int.Parse(o.Key[5..]) : -1; var m = markers.Press(null, o.Ok ? "dot" : "dot off", () => v.Do(oo)); m.Icon(A, Icons.Of(o), "dot-icon"); m.Text(o.Ap > 0 ? o.Ap.ToString() : "0", "dot-ap"); m.Hover(t => { Explain(t, oo); t.Text(lamp ? oo.Label.StartsWith("Switch off") ? "On now. Free." : "Off now. Free." : "Free.", "tip-cost"); }); Pin(m, o.At, o.World);
                if (lamp) { m.RegisterCallback<PointerEnterEvent>(_ => v.Highlight(id, oo.World)); m.RegisterCallback<PointerLeaveEvent>(_ => v.Highlight(-1)); }
            }
            foreach (var p in v.Pois) { var pp = p; if (p.Fuse) { Fuse(p); continue; } var near = v.Options.FirstOrDefault(o => o.Marker && o.Rank < 5 && o.At == p.Cell && o.Ok && o.Key != "fuse" && o.Key.StartsWith("pick:") == p.Gear); var m = markers.Press(null, p.Gear ? "poi gear" : p.Suspect ? "poi suspect" : "poi", () => { if (near != null) v.Do(near); else v.GoTo(pp); }); m.Icon(A, p.Icon, "dot-icon"); if (near is { Ap: > 0 }) m.Text(near.Ap.ToString(), "dot-ap"); m.Hover(t => { t.Text(pp.Label, "tip-title"); if (near != null) Explain(t, near); else t.Text("Click to walk there.", "tip-text"); }); Pin(m, p.Cell, p.At); }
        }
        /// <summary>The fuse box is never lost: its marker does not care for darkness, stays at the edge of the view when the box is beyond it, and says which room and floor when it is not on the one being looked at.</summary>
        void Fuse(MissionView.Poi p)
        {
            fuseAt = p; var near = v.Options.FirstOrDefault(o => o.Key == "fuse"); fuse = markers.Press(null, M.MainsOut ? "poi fuse out" : "poi fuse", () => { if (near is { Ok: true }) v.Do(near); else if (v.OnStorey(p.Cell)) v.GoTo(p); else { v.ShowStorey(p.Cell); v.Rig.Look(p.At, true); } }); fuse.Icon(A, p.Icon, "dot-icon"); if (near != null) fuse.Text(near.Ap.ToString(), "dot-ap");
            var t = fuse.Box("fuse-tag"); t.Text("Fuse box", "fuse-name"); t.Text($"{Cap(Layout.NameOf(p.Cell))}, {Floor(p.Cell)}", "fuse-where");
            fuse.Hover(b => { b.Text(p.Label, "tip-title"); b.Text($"{Cap(Layout.NameOf(p.Cell))}, {Floor(p.Cell)}.", "tip-text"); if (near != null) Explain(b, near); else b.Text(v.OnStorey(p.Cell) ? $"Click to walk there. Beside it, {M.Cfg.FuseAp} AP {(M.MainsOut ? "puts the mains back on" : "puts out every lamp at once")}." : "Click to look at that floor.", "tip-fine"); });
        }
        static string Floor(Cell c) => c.L == Layout.Below ? "below ground" : c.L == 1 ? "upper floor" : "ground floor";
        VisualElement fuse; MissionView.Poi fuseAt;
        /// <summary>Kept clear of the panels. Seen from another storey it stands over the same spot on the floor that is shown.</summary>
        void PlaceFuse()
        {
            bool here = v.OnStorey(fuseAt.Cell); var at = fuseAt.At; if (!here) at.y = (v.House.Level == 1 ? 3.3f : v.House.Level < 0 ? -2.7f : 0) + 1.2f; var s = v.Rig.Cam.WorldToViewportPoint(at); if (s.z < 0) { s.x = 1 - s.x; s.y = 0; } var size = root.layout.size; if (float.IsNaN(size.x) || size.x < 1) return;
            float x = s.x * size.x, y = (1 - s.y) * size.y, cx = Mathf.Clamp(x, 110, size.x - 410), cy = Mathf.Clamp(y, 170, size.y - 270); if (cx < 430 && cy < 520 && (!here || cx != x || cy != y)) cy = Mathf.Min(520, size.y - 270); /* below the radio messages */ bool edge = Mathf.Abs(cx - x) + Mathf.Abs(cy - y) > 2; fuse.style.left = cx; fuse.style.top = cy; fuse.EnableInClassList("away", !here || edge);
        }
        void Pin(VisualElement e, Cell c, Vector3 at) => floating.Add((e, () => v.OnStorey(c) ? at : null));
        bool Place(VisualElement e, Vector3 at) { var cam = v.Rig.Cam; var s = cam.WorldToViewportPoint(at); bool on = s.z > 0 && s.x is > -.05f and < 1.05f && s.y is > -.05f and < 1.05f; e.Show(on); if (on) { var size = root.layout.size; e.style.left = s.x * size.x; e.style.top = (1 - s.y) * size.y; } return on; }

        public void Tick()
        {
            float now = Time.unscaledTime; var panel = root.panel; if (panel != null && Mouse.current != null) { var p = Mouse.current.position.ReadValue(); var pp = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(p.x, Screen.height - p.y)); PointerOver = panel.Pick(pp) != null; bool show = !string.IsNullOrEmpty(v.HoverText) && !v.Busy && !PointerOver; hover.Show(show); if (show) { hover.text = v.HoverText; hover.style.left = pp.x + 20; hover.style.top = pp.y + 14; } }
            foreach (var (e, at) in floating) { var w = at(); if (w is { } p) Place(e, p); else e.Show(false); } if (fuse != null) PlaceFuse();
            foreach (var (h, c) in card) if ((h.Present || h.State == Condition.Taken) && h.CarriedBy == null) { Place(c.Tag, v.HeadOf(h)); c.Tag.EnableInClassList("selected", h == v.Selected); c.Tag.style.opacity = v.OnStorey(h.Cell) ? 1 : .35f; } else c.Tag.Show(false);
            if (M != null && etag.childCount > 0 && v.EntityHead is { } eh) Place(etag, eh); else etag.Show(false);
            for (int i = feed.Count - 1; i >= 0; i--) { float left = feed[i].until - now; feed[i].l.style.opacity = Mathf.Clamp01(left); if (left <= 0) { feed[i].l.RemoveFromHierarchy(); feed.RemoveAt(i); } }
            for (int i = 0; i < commsLines.Count; i++) { float left = commsLines[i].until - now; commsLines[i].e.style.opacity = Mathf.Clamp01(left * .5f); }
            needle.style.rotate = new Rotate(-v.Rig.Yaw); omen.style.opacity = Mathf.Clamp01(omenUntil - now); hurt = Mathf.MoveTowards(hurt, 0, Time.unscaledDeltaTime * .7f);
            float tension = M == null || M.Entity.Neutralized ? 0 : M.Entity.Hostile ? .7f : Mathf.Clamp01((M.Aggression - 55) / 90); vignette.style.opacity = Mathf.Max(hurt, tension * (.75f + .25f * Mathf.Sin(now * 1.7f)));
            if (newUntil > 0 && now > newUntil) { newUntil = 0; newFor = newAgainst = 0; if (M != null) Assessment(); }
            if (askUntil > 0 && now > askUntil) { askUntil = 0; end.text = "End turn"; }
            if (app.State == AppState.Mission && Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) ToggleJournal();
        }

        // ---- messages --------------------------------------------------------------------------------------------------

        public void Caption(string t, float s = 6) { if (string.IsNullOrEmpty(t) || feed.Count > 0 && feed[^1].l.text == Lexicon.Tint(t)) return; var l = feedBox.Text(Lexicon.Tint(t), "caption"); feed.Add((l, Time.unscaledTime + s)); if (feed.Count > 3) { feed[0].l.RemoveFromHierarchy(); feed.RemoveAt(0); } }
        public void Tip(string t) { tip.text = t; tip.style.visibility = string.IsNullOrEmpty(t) ? Visibility.Hidden : Visibility.Visible; }
        /// <summary>Something that must not be missed: it waits its turn and stays until it is clicked away or dismissed with Escape. Nothing waits for it.</summary>
        public void Found(string title, string text, string icon = "search", bool grave = false) { if (notices.Any(n => n.Title == title && n.Text == text)) return; notices.Insert(icon is "struggling" or "taken" ? 0 : notices.Count, new Notice { Title = title, Text = text, Icon = icon, Grave = grave }); ShowNotice(); }
        /// <summary>A warning that is no longer true does not wait to be read.</summary>
        public void Settled(string icon) { if (notices.RemoveAll(n => n.Icon == icon) > 0) ShowNotice(); }
        /// <summary>A discovery: the card says who, what, for and against and why, and the assessment marks what changed.</summary>
        public void Found(Finding f, string text) { notices.Add(new Notice { Title = f.Title, Text = text, Icon = "evidence", Finding = f }); ShowNotice(); newFor |= f.Supported; newAgainst |= f.RuledOut; newUntil = Time.unscaledTime + 10; Assessment(); if (JournalOpen) Fill(); }
        void ShowNotice()
        {
            notice.Clear(); notice.Show(notices.Count > 0); if (notices.Count == 0) return; var n = notices[0]; notice.EnableInClassList("grave", n.Grave); var top = notice.Box("row"); top.Icon(A, n.Icon, "found-icon"); top.Say(n.Title, "found-title"); if (!string.IsNullOrEmpty(n.Text)) notice.Say(n.Text, "found-text"); if (n.Finding is { } f) { notice.Text($"{f.How} by {f.By}, {f.Where}", "found-by"); Conclusion(notice, f); }
            notice.Text(notices.Count > 1 ? $"Click or Esc: next, {notices.Count - 1} more" : "Click or Esc to put away", "found-foot");
        }
        void Dismiss() { if (notices.Count == 0) return; notices.RemoveAt(0); app.Click(); ShowNotice(); }
        /// <summary>Escape puts away the topmost thing. False when there was nothing, and the game may pause.</summary>
        public bool Escape() { if (JournalOpen) ToggleJournal(); else if (v.Aiming != null) v.CancelAim(); else if (open != null) { Close(); Refresh(); } else if (notices.Count > 0) Dismiss(); else return false; return true; }
        /// <summary>For, against and why, on paper: the same lines on the card and in the journal.</summary>
        static void Conclusion(VisualElement e, Finding f)
        {
            if (f.Taught) e.Say(f.Summary, "verdict for");
            else { if (f.Confirmed is { } k) e.Say($"Confirmed: {Catalog.Def(k).Name.ToLowerInvariant()}", "verdict sure"); else if (f.Supported != 0) e.Say($"Supported: {Finding.Names(f.Supported).ToLowerInvariant()}", "verdict for"); e.Say(f.RuledOut != 0 ? $"Ruled out: {Finding.Names(f.RuledOut).ToLowerInvariant()}" : "Nothing new ruled out", f.RuledOut != 0 ? "verdict against" : "verdict"); }
            e.Say(f.Reason, "verdict-why");
        }
        public void Omen(string t, int weight) { omen.text = t; omen.EnableInClassList("grave", weight > 1); omenUntil = Time.unscaledTime + 3; Caption(t, 9); }
        public void Banner(bool on) => banner.Show(on);
        public void Hurt() => hurt = 1;
        public void AskEndTurn()
        {
            if (v.Busy || M.Over || !M.Arrived) return; int left = M.Active.Count(h => h.Ap == M.Cfg.ActionPoints); if (left > 0 && askUntil < Time.unscaledTime) { askUntil = Time.unscaledTime + 3; end.text = "Sure?"; endSub.text = left == 1 ? "One has not acted" : $"{left} have not acted"; return; } askUntil = 0; v.EndTurn();
        }
        public void Remove() => root.RemoveFromHierarchy();
    }
}

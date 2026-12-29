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
    /// <summary>
    /// In-mission interface: investigators, what the selected one can do (with odds), the entity's temper and why it changed,
    /// the shared assessment, the radio, and the case journal. Every sound that matters also has a caption.
    /// </summary>
    public sealed class Hud
    {
        readonly App app; readonly MissionView v; readonly VisualElement root, cards, acts, acts2, markers, banner, journal, jbody, jtabs, vignette, found, pips, threat, threatFill, assess, comms, odds, arrive;
        readonly VisualElement needle, etag; readonly Label turn, goal, who, tip, hover, omen, storey, end, endSub, foundTitle, foundText, threatState, threatWhy, preview;
        readonly List<(Label l, float until)> feed = new(); readonly VisualElement feedBox; readonly Dictionary<Hunter, (VisualElement card, Label status, VisualElement hp, VisualElement ap, VisualElement gear, VisualElement belt, Label tag)> card = new();
        readonly List<(VisualElement e, Func<Vector3?> at)> floating = new(); readonly List<(VisualElement e, float until)> commsLines = new(); readonly List<(string t, string x, Finding f)> foundQueue = new(); readonly VisualElement foundLines; int newFor, newAgainst; float newUntil;
        float omenUntil, hurt, foundUntil, askUntil; bool handing; string tab = "Findings"; int shownComms;
        Mission M => v.M; public bool PointerOver { get; private set; } public bool JournalOpen => journal.style.display == DisplayStyle.Flex;
        static readonly Color[] Bands = { new(.44f, .66f, .62f), new(.86f, .7f, .36f), new(.9f, .5f, .26f), new(.86f, .26f, .2f), new(.7f, .1f, .1f) };

        public Hud(App app, MissionView view, VisualElement layer)
        {
            this.app = app; v = view; root = layer.Box("hud fill"); vignette = root.Box("vignette fill"); markers = root.Box("fill"); etag = root.Box("etag");
            var tl = root.Box("topleft"); turn = tl.Text("", "turn"); goal = tl.Text("", "goal"); feedBox = root.Box("feed");
            threat = root.Press(null, "threat", () => Open("Presence")); var th = threat.Box("row"); th.Text("PRESENCE", "threat-label"); threatState = th.Text("", "threat-state"); var track = threat.Box("threat-track"); threatFill = track.Box("threat-fill"); foreach (float k in new[] { 35f, 65f, 90f }) { var t = track.Box("threat-tick"); t.style.left = Length.Percent(k); } threatWhy = threat.Text("", "threat-why");
            var tr = root.Box("topright"); tr.Press("Case journal  J", "small", ToggleJournal); var st = tr.Box("storey"); st.Press("−", "tiny", () => v.SetLevel(v.House.Level - 1)); storey = st.Text("", "storey-text"); st.Press("+", "tiny", () => v.SetLevel(v.House.Level + 1)); tr.Press("Menu", "small", app.Pause); var cp = tr.Box("compass"); needle = cp.Box("needle"); needle.Text("N", "needle-n"); needle.Box("needle-bar");
            assess = root.Press(null, "assess", () => Open(M.Teaching ? "Guide" : "Assessment")); assess.RegisterCallback<GeometryChangedEvent>(e => feedBox.style.top = Mathf.Max(330, e.newRect.yMax + 10)); comms = root.Box("comms");
            cards = root.Box("cards");
            var mid = root.Box("actionbar"); var head = mid.Box("acthead"); who = head.Text("", "who"); pips = head.Box("pips"); tip = mid.Text("", "tip"); odds = mid.Box("odds"); preview = mid.Text("", "preview"); acts = mid.Box("acts"); acts2 = mid.Box("acts second");
            var br = root.Box("endbox"); var b = br.Press(null, "end", AskEndTurn); end = b.Text("End turn", "end-text"); endSub = b.Text("", "end-sub"); hover = root.Text("", "hover"); omen = root.Text("", "omen"); banner = root.Box("banner"); banner.Text("THE NIGHT MOVES", "banner-text"); banner.Show(false);
            found = root.Box("found"); foundTitle = found.Text("", "found-title"); foundText = found.Text("", "found-text"); foundLines = found.Box("found-lines"); found.Show(false);
            arrive = root.Box("arrive", PickingMode.Position); arrive.Show(false);
            journal = root.Box("journal", PickingMode.Position); var jh = journal.Box("jhead"); jh.Text("Case journal", "jtitle"); jtabs = jh.Box("jtabs"); jh.Press("Close  J", "small", ToggleJournal); var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("jscroll"); journal.Add(sc); jbody = sc.contentContainer; journal.Show(false);
        }
        public void Ready() { root.EnableInClassList("teaching", M.Teaching); tab = M.Teaching ? "Guide" : "Findings"; cards.Clear(); card.Clear(); foreach (var h in M.Hunters) Card(h); shownComms = 0; foreach (var (e, _) in commsLines) e.RemoveFromHierarchy(); commsLines.Clear(); Refresh(); }

        void Card(Hunter h)
        {
            var c = cards.Press(null, "card", () => v.Select(h)); var p = c.Box("portrait"); p.style.backgroundImage = app.Assets.Portrait(h.Who); var t = c.Box("cardtext"); var top = t.Box("row"); top.Text($"{h.Id + 1}", "num"); top.Text(h.Name, "name");
            t.Text(h.Who.Title, "skill"); var hp = t.Box("row hp"); var ap = t.Box("row ap"); var gear = t.Box("gear"); var belt = t.Box("gear belt"); var s = t.Text("", "status"); var tag = markers.Text(h.Name, "tag"); card[h] = (c, s, hp, ap, gear, belt, tag);
        }
        static void Pips(VisualElement e, int n, int of, string cls) { e.Clear(); for (int i = 0; i < of; i++) e.Box($"pip {cls}{(i < n ? " on" : "")}"); }
        public static Color Rare(Rarity r) { ColorUtility.TryParseHtmlString(Catalog.RarityColors[(int)r], out var c); return c; }
        /// <summary>The rarity colour darkened for ink on paper.</summary>
        public static Color Ink(Rarity r) => r == Rarity.Common ? new Color(.16f, .15f, .13f) : Color.Lerp(Rare(r), Color.black, .45f);

        public void Refresh()
        {
            if (M == null || card.Count == 0) return; turn.text = M.Arrived ? $"Turn {M.Turn}" : M.Case.Title; goal.text = M.Objective; storey.text = v.House.Level switch { 0 => "Ground floor", 1 => "Upper floor", _ => "Outside" };
            foreach (var (h, c) in card)
            {
                Pips(c.hp, h.Hp, M.Cfg.Health, "health"); Pips(c.ap, h.Active ? h.Ap : 0, M.Cfg.ActionPoints, "action"); c.gear.Clear(); c.belt.Clear();
                foreach (var g in h.Gear.Where(g => g.Field)) c.belt.Text($"{g.Spec.Short} {g.Charges}", g.Charges > 0 ? "gearitem belt" : "gearitem belt empty");
                foreach (var g in h.Gear.Where(g => !g.Field)) { var l = c.gear.Text(g.Spec.Short + (g.Charges >= 0 ? " " + g.Charges : ""), "gearitem"); l.style.color = Rare(g.Rarity); }
                c.card.EnableInClassList("selected", h == v.Selected); c.card.EnableInClassList("out", !h.Active && h.State != Condition.Taken); c.card.EnableInClassList("taken", h.State == Condition.Taken); c.tag.EnableInClassList("taken", h.State == Condition.Taken); c.tag.text = h.State == Condition.Taken ? $"{h.Name}: {M.CaptiveTurns} {(M.CaptiveTurns == 1 ? "turn" : "turns")} left" : h.Name; c.card.EnableInClassList("spent", h.Active && h.Ap == 0);
                c.status.text = h.State switch { Condition.Down => h.CarriedBy != null ? "Being carried" : h.Steadied ? "Down, steady" : $"Down, {h.Fade} turns left", Condition.Lost => "Lost", Condition.Away => "In the van", Condition.Taken => M.CaptiveTurns == 1 ? "In its grip, this turn only" : $"In its grip, {M.CaptiveTurns} turns", _ => h.Hidden ? "Hidden" : h.Ready is { } r ? $"{Catalog.Spec(r).Short} held ready" : h.Carrying != null ? "Carrying " + h.Carrying.Name : h.Braced != null ? "Bracing the door" : M.Prey == h && M.Entity.Plan == Plan.Attack ? "It wants " + h.Name : h.Entranced > 0 ? "Entranced" : h.TorchDead > 0 ? $"No flashlight, {h.TorchDead}" : Cap(Layout.NameOf(h.Cell)) };
                c.status.EnableInClassList("bad", h.State is Condition.Down or Condition.Lost or Condition.Taken || h.Entranced > 0 || M.Prey == h && M.Entity.Plan == Plan.Attack && h.Active);
            }
            Threat(); Assessment(); EntityTag(); Comms();
            acts.Clear(); acts2.Clear(); tip.text = ""; Odds(null); var s = v.Selected; bool live = !v.Busy && !M.Over && M.Arrived && s is { Active: true };
            who.text = s == null ? "" : $"{s.Name}, {s.Who.Title.ToLowerInvariant()}. {Cap(Layout.NameOf(s.Cell))}, {(M.LightAt(s.Cell) switch { Light3.Lit => "in light", Light3.Dim => "in moonlight", _ => "in the dark" })}"; Pips(pips, s?.Ap ?? 0, M.Cfg.ActionPoints, "action");
            if (live) { var hands = v.Options.Where(o => o.Rank == 9).ToList(); foreach (var o in v.Options.Where(o => o.Rank < 9 && !Idle(s, o))) Act(o.Rank <= 1 ? acts : acts2, o); if (hands.Count > 0) { acts2.Press(handing ? "Equipment  ×" : "Equipment…", "act", () => { handing = !handing; Refresh(); }); if (handing) foreach (var o in hands) Act(acts2, o); } else handing = false; }
            int left = M.Active.Sum(h => h.Ap); end.text = "End turn"; endSub.text = left == 0 ? "Everyone is done" : $"{left} AP unspent"; end.parent.EnableInClassList("ready", left == 0); end.parent.EnableInClassList("wait", v.Busy || !M.Arrived); askUntil = 0; Markers(); if (JournalOpen) Fill();
        }
        /// <summary>Field tools have nothing to be used on while nothing has shown itself; holding one ready still makes sense.</summary>
        bool Idle(Hunter h, Interaction o) => !o.Ok && !M.Entity.Hostile && !M.EntityVisible && o.Key.StartsWith("use:") && h.Gear.Any(g => g.Field && o.Key == "use:" + g.Item.Id);
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];
        void Act(VisualElement row, Interaction o)
        {
            var b = row.Press(o.Label, o.Ok ? (o.Odds.Count > 0 ? "act risky" : "act") : "act off", () => v.Do(o)); if (o.Ap > 0) b.Text($"{o.Ap} AP", "cost");
            b.RegisterCallback<PointerEnterEvent>(_ => { tip.text = o.Why != null ? o.Why + (o.Help != null ? "  " + o.Help : "") : o.Help ?? ""; Odds(o); });
            b.RegisterCallback<PointerLeaveEvent>(_ => { tip.text = ""; Odds(null); });
        }
        /// <summary>The outcome odds of a risky action as one stacked bar, before anything is committed.</summary>
        void Odds(Interaction o)
        {
            odds.Clear(); bool on = o is { Ok: true } && (o.Odds.Count > 0 || o.Preview != null); odds.Show(on && o.Odds.Count > 0); preview.Show(on); if (!on) return; preview.text = o.Preview;
            var palette = new[] { new Color(.42f, .7f, .5f), new Color(.86f, .66f, .3f), new Color(.78f, .48f, .3f), new Color(.45f, .45f, .48f) };
            for (int i = 0; i < o.Odds.Count; i++) { var (what, p) = o.Odds[i]; if (p <= .005f) continue; var seg = odds.Box("odds-seg"); seg.style.width = Length.Percent(p * 100); seg.style.backgroundColor = palette[Mathf.Min(i, 3)]; if (p > .12f) seg.Text($"{what} {Mathf.RoundToInt(p * 100)}%", "odds-text"); }
        }

        // ---- the entity's temper, the assessment, the radio --------------------------------------------------------------

        void Threat()
        {
            float k = M.Entity.Hostile ? 100 : M.Aggression; int band = M.Entity.Neutralized ? 0 : M.Entity.Hostile ? 4 : k >= M.Cfg.Edge ? 3 : k >= M.Cfg.Agitated ? 2 : k >= M.Cfg.Uneasy ? 1 : 0;
            threatFill.style.width = Length.Percent(M.Entity.Neutralized ? 0 : k); threatFill.style.backgroundColor = Bands[band]; threatState.text = M.Entity.Neutralized ? "Gone" : M.Mood; threatState.style.color = Bands[band];
            var last = M.AggressionLog.LastOrDefault(x => x.why != null); threatWhy.text = M.Entity.Neutralized ? "Neutralised." : M.PlanLine is { } plan ? plan : last.why == null ? "Watching. Large teams, time, searching and accusations all wear on it." : $"{(last.delta > 0 ? "+" : "")}{last.delta:0}  {last.why}";
            threat.EnableInClassList("hot", band >= 3);
        }
        void Assessment()
        {
            assess.Clear(); assess.EnableInClassList("urgent", M.Captive != null); assess.EnableInClassList("exposed", false); if (M.Captive != null) { RescuePanel(); Hint(); return; } assess.EnableInClassList("exposed", M.Exposed); bool news = newAgainst != 0 && Time.unscaledTime < newUntil && !M.Entity.Hostile;   // what a discovery just struck off is shown before anything else
            if (!news && M.Identified == M.Entity.Kind && !M.Entity.Neutralized && (M.Hunts && !M.Teaching || M.Entity.Hostile || M.Entity.Manifest > 0)) { OpeningsPanel(); Hint(); return; }
            if (M.Teaching) { var top = assess.Box("row"); top.Text("TEACHING: " + M.Entity.Def.Name.ToUpperInvariant(), "threat-label"); top.Text("guide", "assess-count"); Hint(); return; }
            var head = assess.Box("row"); head.Text("ASSESSMENT", "threat-label"); var id = M.Identified; head.Text(id != null ? "confirmed" : $"{Catalog.Count(M.Candidates)} possible", "assess-count");
            foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>())
            {
                bool suspect = M.Case.Suspects.Contains(k), live = (M.Candidates & Catalog.Bit(k)) != 0; int bit = Catalog.Bit(k); bool fresh = Time.unscaledTime < newUntil; int n = M.Findings.Count(f => (f.Supported & bit) != 0); string cls = (id == k ? "arow yes" : live ? n > 0 ? "arow backed" : "arow" : "arow no") + (fresh && (newAgainst & bit) != 0 ? " newly-out" : fresh && live && (newFor & bit) != 0 ? " newly-in" : "");
                var r = assess.Box(cls); r.Text(Catalog.Def(k).Name, "aname"); r.Text(id == k ? "confirmed" : live ? n > 0 ? $"supported, {n}" : "possible" : suspect ? "ruled out" : "not suspected", "astate");
            }
            if (id is { } x) assess.Text(Catalog.Def(x).Counter, "acounter");
        }
        /// <summary>Teaching: what to do about the situation as it is now. The whole guide is in the journal.</summary>
        void Hint() { if (!M.Teaching) return; var (title, text) = Lesson.Now(M); var h = assess.Box("hint"); h.Text(title, "hint-title"); h.Text(text, "hint-text"); }
        /// <summary>While it has somebody: how long is left, and what loosens its hold.</summary>
        void RescuePanel()
        {
            var c = M.Captive; int n = M.CaptiveTurns; var head = assess.Box("row"); head.Text("IT HAS " + c.Name.ToUpperInvariant(), "threat-label"); head.Text(n == 1 ? "this turn only" : $"{n} turns left", "assess-count");
            foreach (var o in M.Holds()) { var r = assess.Box(o.On ? "arow yes" : "arow"); r.Text(o.Name, "aname"); r.Text(o.On ? "in place" : "not yet", "astate"); if (!o.On) assess.Text(o.How, "ahow"); }
            assess.Text($"Any one of these lets somebody beside it pull {c.Name} free, without a roll.", "acounter");
        }
        /// <summary>Once it is known what it is: what the team has put on it and for how long, what else makes it vulnerable, and what enough of that is worth.</summary>
        void OpeningsPanel()
        {
            var e = M.Entity; var all = M.Openings(); int on = all.Count(o => o.On), need = M.OpeningsNeeded; var head = assess.Box("row"); head.Text(e.Def.Name.ToUpperInvariant() + ": OPENINGS", "threat-label"); head.Text(on >= need ? "exposed" : $"{on} of {need}", "assess-count");
            var chips = assess.Box("chips"); foreach (var o in all) if (o.Status is { } s) chips.Text(o.Name, o.On ? "chip on" : e.Guards(s) ? "chip guard" : "chip");
            foreach (var o in all) if (o.On && o.Status is { } s) assess.Text($"{o.Name}: {char.ToLowerInvariant(o.How[0])}{o.How[1..]}{(e.Until(s) == 2 ? " An opening until your turn ends." : "")}", "ahow");
            if (Enum.GetValues(typeof(Status)).Cast<Status>().Any(s => e.Guards(s) && !e.Is(s))) assess.Text("Faded: on its guard, will not work this turn.", "ahow");
            foreach (var o in all) if (o.Status == null) { var r = assess.Box(o.On ? "arow yes" : "arow"); r.Text(o.Name, "aname"); r.Text(o.On ? "open" : "closed", "astate"); if (!o.On) assess.Text(o.How, "ahow"); }
            if (on >= need) assess.Text("EXPOSED", "exposed-line"); assess.Text(on >= need ? Catalog.ExposedGives(e.Kind) : $"{e.Def.Counter} With {need} openings at once it is exposed: {char.ToLowerInvariant(Catalog.ExposedGives(e.Kind)[0])}{Catalog.ExposedGives(e.Kind)[1..]}{(M.Hunts ? " A held shot that catches it attacking has one more." : "")}", "acounter");
        }
        /// <summary>What is on it right now, pinned above its head.</summary>
        void EntityTag()
        {
            etag.Clear(); if (M.Entity.Neutralized) return; var on = Enum.GetValues(typeof(Status)).Cast<Status>().Where(s => M.Entity.Is(s)).ToList(); if (M.Exposed) etag.Text("EXPOSED", "etag-exposed"); if (on.Count > 0) etag.Text(string.Join("  ·  ", on), "etag-text");
        }
        void Comms()
        {
            for (; shownComms < M.Comms.Count; shownComms++)
            {
                var c = M.Comms[shownComms]; var e = comms.Box(c.Urgent ? "cline urgent" : "cline");
                if (c.Code != null) { var top = e.Box("row"); if (c.Who >= 0) { var face = top.Box("cface"); face.style.backgroundImage = app.Assets.Portrait(M.Hunters[c.Who].Who); } top.Text((c.Who >= 0 ? M.Hunters[c.Who].Name.ToUpperInvariant() + "  " : "") + $"\"{c.Code}\"", "ccode"); }
                else e.Text("BASE", "cbase");
                e.Text(c.Plain, "cplain"); commsLines.Add((e, Time.unscaledTime + 9 + c.Plain.Length * .03f));
                while (commsLines.Count > 3) { commsLines[0].e.RemoveFromHierarchy(); commsLines.RemoveAt(0); }
            }
        }

        // ---- arrival ------------------------------------------------------------------------------------------------

        public void Arrival(Mission m, Action goIn, Action back)
        {
            arrive.Clear(); arrive.Show(true); var sheet = arrive.Box("arrive-sheet"); var o = m.Occupant; var row = sheet.Box("row");
            if (o != null) { var f = row.Box("arrive-face"); f.style.backgroundImage = app.Assets.Face(o.Def.Avatar); }
            var col = row.Box("arrive-col"); col.Text(m.Case.Title.ToUpperInvariant(), "arrive-case"); col.Text(o != null ? o.Name : "Nobody answers", "arrive-name");
            col.Text(o != null ? Greeting(m) : m.Case.Site.Story.Unlatched, "arrive-text");
            sheet.Text($"{m.Hunters.Count} investigators. {(m.Hunters.Count > 2 ? "A larger team covers more ground, but it is noticed: the presence grows uneasy faster." : "A small team draws little attention.")}", "arrive-note");
            if (m.Teaching) sheet.Text($"Teaching: this is a {m.Entity.Def.Name.ToLowerInvariant()}. {m.Entity.Def.Lore} Hints follow the situation in the panel on the right; the whole guide is in the journal, J. Nothing here touches a campaign.", "arrive-text");
            var foot = sheet.Box("row"); foot.Press("Back to the van", "big plain", back); foot.Box("grow"); foot.Press(o != null ? "Go in" : "Let yourselves in", "big", () => { arrive.Show(false); goIn(); });
        }
        static string Greeting(Mission m)
        {
            var o = m.Occupant; string first = o.First;
            return o.Def.Role switch
            {
                OccupantRole.Entity when m.Entity.Kind == EntityKind.Vampire => $"\"Come in, come in. Forgive the lamps; I keep them low.\" {first} holds the door and does not step out onto the lit step. \"Take all the time you need.\"",
                OccupantRole.Entity => $"\"You'll be the people from the county.\" {first} looks past you at the treeline before stepping aside. \"{m.Case.Site.Story.Mind}\"",
                OccupantRole.Host => $"\"Oh. Yes. They said you'd come.\" {first} smiles a moment too long. \"I haven't been sleeping. Come in, please, before the cold does.\"",
                _ => $"\"Thank God.\" {first} has not slept. \"Whatever it is, it's worse at night. Go wherever you need to. I'll keep out of your way.\"",
            };
        }

        // ---- things pinned to the world --------------------------------------------------------------------------------

        void Markers()
        {
            foreach (var (e, _) in floating) e.RemoveFromHierarchy(); floating.Clear(); if (v.Busy || M.Over || !M.Arrived) return;
            foreach (var o in v.Options.Where(o => o.Marker && o.Rank is 6)) { var oo = o; var m = markers.Press(null, o.Ok ? "dot" : "dot off", () => v.Do(oo)); m.Text(o.Label, "dot-label"); Pin(m, o.At, o.World); }
            foreach (var p in v.Pois) { var pp = p; var near = v.Options.FirstOrDefault(o => o.Marker && o.Rank < 5 && o.At == p.Cell && o.Ok && o.Key.StartsWith("pick:") == p.Gear); var m = markers.Press(null, p.Gear ? "poi gear" : p.Suspect ? "poi suspect" : "poi", () => { if (near != null) v.Do(near); else v.GoTo(pp); }); m.Text(near != null ? near.Label + (near.Ap > 0 ? $"  {near.Ap} AP" : "") : p.Label, "dot-label"); Pin(m, p.Cell, p.At); }
        }
        void Pin(VisualElement e, Cell c, Vector3 at) => floating.Add((e, () => v.OnStorey(c) ? at : null));
        bool Place(VisualElement e, Vector3 at) { var cam = v.Rig.Cam; var s = cam.WorldToViewportPoint(at); bool on = s.z > 0 && s.x is > -.05f and < 1.05f && s.y is > -.05f and < 1.05f; e.Show(on); if (on) { var size = root.layout.size; e.style.left = s.x * size.x; e.style.top = (1 - s.y) * size.y; } return on; }

        public void Tick()
        {
            float now = Time.unscaledTime; var panel = root.panel; if (panel != null && Mouse.current != null) { var p = Mouse.current.position.ReadValue(); var pp = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(p.x, Screen.height - p.y)); PointerOver = panel.Pick(pp) != null; bool show = !string.IsNullOrEmpty(v.HoverText) && !v.Busy && !PointerOver; hover.Show(show); if (show) { hover.text = v.HoverText; hover.style.left = pp.x + 20; hover.style.top = pp.y + 14; } }
            foreach (var (e, at) in floating) { var w = at(); if (w is { } p) Place(e, p); else e.Show(false); }
            foreach (var (h, c) in card) if ((h.Present || h.State == Condition.Taken) && h.CarriedBy == null) { Place(c.tag, v.HeadOf(h)); c.tag.EnableInClassList("selected", h == v.Selected); c.tag.style.opacity = v.OnStorey(h.Cell) ? 1 : .35f; } else c.tag.Show(false);
            if (M != null && etag.childCount > 0 && v.EntityHead is { } eh) Place(etag, eh); else etag.Show(false);
            for (int i = feed.Count - 1; i >= 0; i--) { float left = feed[i].until - now; feed[i].l.style.opacity = Mathf.Clamp01(left); if (left <= 0) { feed[i].l.RemoveFromHierarchy(); feed.RemoveAt(i); } }
            for (int i = 0; i < commsLines.Count; i++) commsLines[i].e.style.opacity = i == commsLines.Count - 1 ? Mathf.Max(.55f, Mathf.Clamp01(commsLines[i].until - now)) : Mathf.Clamp01((commsLines[i].until - now) * .5f);
            needle.style.rotate = new Rotate(-v.Rig.Yaw); omen.style.opacity = Mathf.Clamp01(omenUntil - now); hurt = Mathf.MoveTowards(hurt, 0, Time.unscaledDeltaTime * .7f);
            float tension = M == null || M.Entity.Neutralized ? 0 : M.Entity.Hostile ? .7f : Mathf.Clamp01((M.Aggression - 55) / 90); vignette.style.opacity = Mathf.Max(hurt, tension * (.75f + .25f * Mathf.Sin(now * 1.7f)));
            if (newUntil > 0 && now > newUntil) { newUntil = 0; newFor = newAgainst = 0; if (M != null) Assessment(); }
            if (now > foundUntil) { if (foundQueue.Count > 0) { var next = foundQueue[0]; foundQueue.RemoveAt(0); foundUntil = now + ShowFound(next.t, next.x, next.f); found.Show(true); } else found.Show(false); } found.style.opacity = Mathf.Clamp01((foundUntil - now) * 2);
            if (askUntil > 0 && now > askUntil) { askUntil = 0; end.text = "End turn"; }
            if (app.State == AppState.Mission && Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) ToggleJournal();
        }

        // ---- messages --------------------------------------------------------------------------------------------------

        public void Caption(string t, float s = 6) { if (string.IsNullOrEmpty(t) || feed.Count > 0 && feed[^1].l.text == t) return; var l = feedBox.Text(t, "caption"); feed.Add((l, Time.unscaledTime + s)); if (feed.Count > 4) { feed[0].l.RemoveFromHierarchy(); feed.RemoveAt(0); } }
        public void Tip(string t) => tip.text = t;
        public void Found(string title, string text) { if (foundTitle.text == title && Time.unscaledTime < foundUntil) return; foundQueue.Add((title, text, null)); if (foundQueue.Count > 5) foundQueue.RemoveAt(0); }
        /// <summary>A discovery: the card says who, what, for and against and why, and the assessment marks what changed. Nothing waits for it.</summary>
        public void Found(Finding f, string text) { foundQueue.Add((f.Title, text, f)); if (foundQueue.Count > 5) foundQueue.RemoveAt(0); newFor |= f.Supported; newAgainst |= f.RuledOut; newUntil = Time.unscaledTime + 10; Assessment(); if (JournalOpen) Fill(); }
        float ShowFound(string title, string text, Finding f)
        {
            foundTitle.text = title; foundText.text = text ?? ""; foundText.Show(!string.IsNullOrEmpty(text)); foundLines.Clear(); int length = foundText.text.Length; if (f != null) { foundLines.Text($"{f.How} by {f.By}, {f.Where}", "found-by"); Conclusion(foundLines, f); length += f.Reason.Length; }
            return Mathf.Min(13, 3 + length * .025f) * (foundQueue.Count > 0 ? .7f : 1);
        }
        /// <summary>For, against and why, on paper: the same lines on the card and in the journal.</summary>
        static void Conclusion(VisualElement e, Finding f)
        {
            if (f.Taught) e.Text(f.Summary, "verdict for");
            else { if (f.Confirmed is { } k) e.Text($"Confirmed: {Catalog.Def(k).Name.ToLowerInvariant()}", "verdict sure"); else if (f.Supported != 0) e.Text($"Supported: {Finding.Names(f.Supported).ToLowerInvariant()}", "verdict for"); e.Text(f.RuledOut != 0 ? $"Ruled out: {Finding.Names(f.RuledOut).ToLowerInvariant()}" : "Nothing new ruled out", f.RuledOut != 0 ? "verdict against" : "verdict"); }
            e.Text(f.Reason, "verdict-why");
        }
        public void Omen(string t, int weight) { omen.text = t; omen.EnableInClassList("grave", weight > 1); omenUntil = Time.unscaledTime + 4; Caption(t, 9); }
        public void Banner(bool on) => banner.Show(on);
        public void Hurt() => hurt = 1;
        public void AskEndTurn()
        {
            if (v.Busy || M.Over || !M.Arrived) return; int left = M.Active.Count(h => h.Ap == M.Cfg.ActionPoints); if (left > 0 && askUntil < Time.unscaledTime) { askUntil = Time.unscaledTime + 3; end.text = "Sure?"; endSub.text = left == 1 ? "One investigator has not acted" : $"{left} investigators have not acted"; return; } askUntil = 0; v.EndTurn();
        }

        // ---- journal ---------------------------------------------------------------------------------------------------

        public void ToggleJournal() { bool on = !JournalOpen; journal.Show(on); if (on) Fill(); app.Sound.Ui("ui/click", .3f, .8f); }
        void Open(string t) { tab = t; if (!JournalOpen) ToggleJournal(); else Fill(); }
        void Fill()
        {
            jtabs.Clear(); foreach (var t in (M.Teaching ? new[] { "Guide" } : Array.Empty<string>()).Concat(new[] { "Findings", "Assessment", "Field tools", "Radio", "Presence", "Case file" })) { var tt = t; jtabs.Press(t, tab == t ? "jtab on" : "jtab", () => { tab = tt; Fill(); }); }
            jbody.Clear();
            switch (tab)
            {
                case "Guide":
                    jbody.Text($"{M.Entity.Def.Name}. {(M.Entity.Neutralized ? "Neutralised." : Lesson.Now(M).title + ": " + Lesson.Now(M).text)}", "jnote");
                    foreach (var (title, lines) in Lesson.Guide(M)) { var e = jbody.Box("entry key"); e.Text(title, "etitle"); foreach (var l in lines) e.Text(l, "etext guide-line"); }
                    break;
                case "Findings":
                    if (M.Journal.Count == 0) jbody.Text("Nothing yet. Investigators notice what their training and instruments let them read as they move through the building; nothing has to be ordered. Stand close to the occupant to read people, and bring a light into dark rooms.", "jnote");
                    foreach (var j in Enumerable.Reverse(M.Journal)) { var jj = j; var e = jbody.Press(null, j.Key ? "entry key" : "entry", () => { v.ShowStorey(jj.Cell); v.Rig.Look(Layout.World(jj.Cell), true); }); var r = e.Box("row"); r.Text(j.Title, "etitle"); r.Text($"Turn {j.Turn}, {j.Where}{(j.Finding != null ? ", " + j.Finding.By : "")}", "ewhere"); e.Text(j.Text, "etext"); if (j.Finding != null) Conclusion(e, j.Finding); }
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
                    jbody.Text("Everyone carries two of these. They work against anything, and end nothing: each puts a condition on the entity that costs it something on its next turn and is an opening for the others until then. After it wears off, the entity is on its guard against the same thing for a turn, and it is never stopped outright two turns running.", "jnote");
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
        public void Remove() => root.RemoveFromHierarchy();
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// The Old Station: the headquarters as a set of illustrated rooms. Shows the campaign and passes decisions on to it; every rule is in <see cref="Campaign"/>.
    /// This part is the frame (navigation, calendar, day book, assigning people); the rooms are in Station*.cs.
    /// </summary>
    public sealed partial class Station
    {
        public static readonly (string key, string name, string text)[] Places =
        {
            ("overview", "The Old Station", ""), ("operations", "Operations room", ""), ("archive", "Evidence archive", ""),
            ("laboratory", "Research laboratory", "Exhibits from cases we understand are taken apart here, slowly, by whoever can be spared."),
            ("workshop", "Workshop and armory", "The fire brigade left a lathe, a pole and forty years of oil. It does very well."),
            ("infirmary", "Infirmary", "Once the police cells. The doors have been taken off, at the patients' request."),
            ("personnel", "Personnel", "Everybody who has signed on: what they are doing, what they have been through, and who they go through it with."),
            ("listening", "Listening Room", "The old dispatch receivers, in the hose tower. They were never switched off, only turned to other frequencies."),
        };
        readonly App app; readonly VisualElement root; string at = "overview", tab = ""; List<DayEntry> report; Incident picked; Exhibit shown; VisualElement stage;
        Campaign C => app.Campaign; ViewAssets A => app.Assets; public string At => at;
        public Station(App app, VisualElement root) { this.app = app; this.root = root; }

        /// <summary>Enters the station, with anything that happened since on top.</summary>
        public void Open(string place = "overview", List<DayEntry> news = null, string page = "") { app.Sound.Quiet(); at = place; tab = page; picked = null; shown = null; file = null; report = news != null && news.Any(e => e.Key) ? news : null; Draw(); }
        public void Go(string place) { if (at == place) return; at = place; tab = ""; shown = null; file = null; app.Click(); app.Sound.Quiet(); quiet = UnityEngine.Random.Range(5f, 12f); if (place == "listening") app.Sound.Ui("radio/tune", .3f); Draw(); }
        void Tab(string t) { tab = t; app.Sound.Ui("ui/page", .45f); Draw(); }

        static string Signal(SignalKind k) => k switch { SignalKind.Voices => "hq/signal_voices", SignalKind.Numbers => "hq/signal_numbers", SignalKind.Tones => "hq/signal_tones", _ => "hq/signal_carrier" };
        float quiet = 8;
        /// <summary>
        /// The sound of the building, called every frame while the station is open. One quiet thing that belongs to the room, and now and then somebody or something elsewhere.
        /// The archive, the infirmary and the files on people are left alone.
        /// </summary>
        public void Hum(SoundStage s)
        {
            bool still = at is "archive" or "infirmary" || file != null; s.Loop("hq/boiler", still ? 0 : at == "workshop" ? .30f : at is "overview" or "operations" ? .10f : .05f); s.Loop("hq/valves", at == "listening" ? .42f : at == "laboratory" ? .14f : 0); s.Loop("ambient/wind", at is "overview" or "listening" ? .10f : still ? .04f : 0); s.Loop("hq/typing", at == "personnel" && !still && Mathf.Repeat(Time.time, 47) < 13 ? .22f : 0);
            if ((quiet -= Time.deltaTime) > 0) return; quiet = UnityEngine.Random.Range(14f, 38f); float r = UnityEngine.Random.value; if (still) { s.Aside(r < .5f ? "house/groan" : "house/pipes", .22f, 700); return; }
            if (at == "listening") { s.Aside(r < .6f ? "radio/tune" : "hq/relay", .16f, 2400); return; } if (at is "workshop" or "laboratory" && r < .4f) { s.Aside("hq/relay", .35f, 3000); return; }
            if (r < .22f) s.Aside("hq/telephone_far", .34f); else if (r < .40f) s.Aside("hq/upstairs", .5f, 900); else if (r < .58f) s.Aside("hq/stairs", .4f); else if (r < .72f) s.Aside("house/pipes", .4f); else if (r < .84f) s.Aside("door/close", .5f, 800); else s.Aside("hq/hang", .3f, 1500);
        }

        void Draw()
        {
            app.Bind(); root.Clear(); sheets.Clear(); var pic = root.Box("fill room-picture"); pic.style.backgroundImage = A.Texture("room_" + at); if (at != "overview") root.Box("fill room-shade"); stage = root.Box("stage");
            Head(); switch (at) { case "operations": Operations(); break; case "archive": Archive(); break; case "laboratory": Laboratory(); break; case "workshop": Workshop(); break; case "infirmary": Infirmary(); break; case "personnel": Personnel(); break; case "listening": Listening(); break; default: Overview(); break; } Foot();
            if (report != null) Report();
        }

        void Head()
        {
            var h = root.Box("sbar"); foreach (var (k, n, _) in Places) { var kk = k; int busy = k switch { "operations" => C.Live.Count(), "listening" => C.Unread.Count() + C.Unanswered.Count(), "infirmary" => C.Living.Count(a => a.Wounds > 0), _ => 0 }; var b = h.Press(null, at == k ? "stab on" : "stab", () => Go(kk)); b.Icon(A, RoomIcon(k), "stab-icon"); b.Text(Short(k), "press-text"); b.Hover(n, Status(k)); if (busy > 0) b.Text(busy.ToString(), k == "operations" && C.Live.Any(i => i.Stage == 2) ? "sbadge bad" : "sbadge"); }
            h.Box("grow"); if (app.Scenario != null) h.Text("SCENARIO", "sbar-scenario").Hover($"Developer scenario: {app.Scenario}", "Made for testing. Nothing of it is saved, and no campaign of yours is touched."); IconButton(h, "compendium", "Field compendium  (K)", "Everything that is known in general: entities, equipment, evidence, conditions, places. Reading takes no time.", () => app.Read()); var m = h.Box("row sfund"); m.Icon(A, "funds", "stab-icon"); m.Text($"${C.Stores.Funds}", "sfact"); m.Hover("The fund", $"Wages, materials and equipment are paid from it. Every Monday the county sends ${StrategyCatalog.StipendBase + StrategyCatalog.StipendPerStanding * C.Standing} and we pay ${StrategyCatalog.Wage * C.Living.Count()} in wages.\nThe county's confidence in us: {C.Confidence.ToLowerInvariant()}.");
            var dy = h.Box("row sfund"); dy.Icon(A, "day", "stab-icon"); dy.Text(Campaign.Long(C.Day), "sdate"); dy.Hover("Today", $"Day {C.Day + 1} of the campaign. Difficulty: {C.Difficulty.ToString().ToLowerInvariant()}.");
        }

        void Foot()
        {
            var f = root.Box("sfoot"); IconButton(f, "save", "Station menu", "Copies of the campaign, difficulty, sound, main menu.", Menu); var last = C.Book.LastOrDefault(); var l = f.Box("sledger"); if (last != null) { l.Text($"DAY BOOK  {Campaign.Short(last.Day)}  {last.Head}", "sledger-head"); l.Say(last.Text, "sledger-text", true); }
            var idle = C.Ready.Count(); var sb = f.Box("row sfund"); sb.Icon(A, "standby", "stab-icon"); sb.Text(idle.ToString(), "sfact"); sb.Hover(idle == 0 ? "Nobody is on standby" : $"{idle} on standby", idle == 0 ? "Recall somebody before a case can be taken on." : string.Join(", ", C.Ready.Select(a => a.Name))); IconButton(f, "day_next", "Wait for news", "Lets days pass until something needs a decision.", () => Pass(true)); var end = f.Press(null, "big", () => Pass(false)); end.Icon(A, "end_turn", "end-day-icon"); end.Text("End the day", "press-text");
        }
        static string Short(string k) => k switch { "operations" => "Operations", "archive" => "Archive", "laboratory" => "Laboratory", "workshop" => "Workshop", "infirmary" => "Infirmary", "personnel" => "Personnel", "listening" => "Listening", _ => "Station" };
        static string RoomIcon(string k) => k switch { "operations" => "operations_map", "archive" => "archive", "laboratory" => "research", "workshop" => "workshop", "infirmary" => "infirmary", "personnel" => "personnel", "listening" => "listening", _ => "garage" };
        /// <summary>A drawn button; what it does is said on hovering.</summary>
        VisualElement IconButton(VisualElement p, string icon, string title, string text, Action act) { var b = p.Press(null, "draw-button", () => { app.Click(); act(); }); b.Icon(A, icon, "draw-icon"); b.Hover(title, text); return b; }
        void Pass(bool untilNews)
        {
            app.Sound.Ui("hq/relay", .5f); int heard = C.Recordings.Count, cases = C.Incidents.Count, looked = C.Observations.Count; var e = untilNews ? C.AdvanceUntilNews() : C.Advance(); app.Autosave(); if (C.Recordings.Count > heard) app.Sound.Ui(Signal(C.Recordings[^1].Kind), .3f); if (C.Incidents.Count > cases) app.Sound.Later("hq/telephone", .7f, .38f); if (C.Observations.Count > looked) app.Sound.Later(C.Observations[^1].Noticed ? "hq/answer" : "hq/observed", .8f, .5f); picked = picked is { Live: true } ? picked : null; report = e.Any(x => x.Key) ? e : null; Draw();
        }

        /// <summary>What happened, on a sheet over the room. Only shown when something in it asks for a decision.</summary>
        void Report()
        {
            var e = report; var s = Sheet(e[0].Day == e[^1].Day ? Campaign.Long(e[^1].Day) : $"{Campaign.Short(e[0].Day)} to {Campaign.Long(e[^1].Day)}", "Continue", () => { report = null; }); s.Text("FROM THE DAY BOOK", "type head"); var v = s.Scroll("sheet-scroll"); if (C.Observations.LastOrDefault() is { } plate && plate.Day >= e[0].Day) { var ph = v.Box("print news-print"); ph.Box("print-image").style.backgroundImage = A.Texture(string.IsNullOrEmpty(plate.Image) ? "glimpse_noise" : plate.Image); }
            foreach (var x in e) { var r = v.Box(x.Key ? "day-news urgent" : "day-news"); r.Say(x.Head, "day-news-head"); r.Say(x.Text, "day-news-text"); if (x.Incident >= 0 && C.Find(x.Incident) is { Live: true } i) r.Press("Open the file", "ink-button", () => { report = null; app.Click(); app.OpenCase(i); }); }
            foreach (var m in C.Moments.Where(m => m.Day >= e[0].Day)) v.Text(m.Text, "overheard sheet-heard");
        }

        /// <summary>What a developer scenario has set up, and the way into it.</summary>
        public void Introduce(CampaignScenarios.Scenario s, Incident i)
        {
            var p = Sheet(s.Name, "Begin", null); p.Text("DEVELOPER SCENARIO, NOT SAVED", "type head"); p.Say(s.About, "type"); p.Say($"To try: {char.ToLowerInvariant(s.Try[0])}{s.Try[1..]}", "type"); var work = C.Studies.Count(w => w.Finished); p.Say($"{Campaign.Long(C.Day)}. {C.Living.Count()} people, ${C.Stores.Funds}, {C.Debriefs.Count} nights in the field, {work} {(work == 1 ? "study" : "studies")} finished, {C.Buildings.Count(b => b.Finished)} improvements built, {C.Recordings.Count} recordings.", "type fine");
            if (i != null) p.Press("Open the file", "ink-button strong", () => { report = null; app.Click(); app.OpenCase(i); });
        }

        void Menu()
        {
            app.Click(); var s = Sheet("Station menu", "Back to the station", null); bool staged = app.Scenario != null; s.Say(staged ? $"Developer scenario: {app.Scenario}. Nothing of it is saved. To keep a campaign, begin one from the main menu." : "The campaign is saved by itself after every day and every case. These are for keeping a second copy.", "type fine"); var saved = app.Saves.All();
            for (int n = 1; n <= CampaignStore.Slots && !staged; n++) { string slot = CampaignStore.Slot(n); var r = s.Box("row save-row"); var old = saved.Find(x => x.slot == slot).c; r.Text($"Copy {n}", "key-ink"); r.Say(old == null ? "empty" : App.Describe(old), "type grow"); r.Press("Save here", "ink-button", () => { app.Click(); bool ok = app.Saves.Save(C, slot, out var why); Draw(); Menu(); if (!ok) Notice("The campaign could not be saved: " + why); }); if (old != null) r.Press("Load", "ink-button", () => { app.Click(); app.Continue(slot); }); }
            s.Text("DIFFICULTY", "type head"); var dv = s.Box("difficulty paper-difficulty"); app.Difficulties(dv, C.Difficulty, d => { C.Difficulty = d; app.Click(); app.Autosave(); }); s.Box("grow"); app.Settings(s); var b = s.Box("row sheet-buttons"); b.Press("Main menu", "big plain dark", () => { app.Autosave(); app.BackToMenu(); }); b.Press("Quit", "big plain dark", () => { app.Autosave(); App.Quit(); });
        }

        // ---- shared pieces ------------------------------------------------------------------------------------------

        /// <summary>A sheet of paper in the middle of the screen. The button closes it.</summary>
        VisualElement Sheet(string title, string close, Action then)
        {
            var o = root.Box("fill sheet-shade", PickingMode.Position); var s = o.Box("station-sheet"); s.style.backgroundImage = A.Texture("paper_sheet"); s.Text(title, "paper-title"); var body = s.Box("sheet-body"); void Shut() { app.Click(); sheets.RemoveAll(x => x.o == o); o.RemoveFromHierarchy(); then?.Invoke(); } sheets.Add((o, Shut)); if (close != null) { var b = s.Box("row sheet-buttons"); b.Box("grow"); b.Press(close, "big", Shut); } return body;
        }
        /// <summary>The sheets lying open, the topmost last.</summary>
        readonly List<(VisualElement o, Action shut)> sheets = new();
        /// <summary>Escape puts away whatever is on top: a sheet, somebody's file, something held up at the board. With nothing open it brings up the station menu.</summary>
        public void Escape()
        {
            if (sheets.Count > 0) { sheets[^1].shut(); return; } if (file != null) { CloseFile(); return; }
            if (at == "archive" && (shown != null || tape != null || plate != null)) { shown = null; tape = null; plate = null; app.Click(); Draw(); return; } Menu();
        }
        void Notice(string text) => Sheet("A note", "Understood", null).Say(text, "type");
        /// <summary>The left side of a room: its name, a line about it and who is working there.</summary>
        VisualElement Side(string note, params Duty[] here)
        {
            var p = Places.First(x => x.key == at); var l = stage.Box("room-side"); l.Text(p.name, "room-title"); l.Say(p.text, "room-text", true); if (note != null) l.Say(note, "room-text", true); if (here.Length == 0) return l; var who = C.Living.Where(a => here.Contains(a.Duty)).ToList(); l.Text(at == "infirmary" ? (who.Count == 0 ? "Every bed is empty" : "In bed") : who.Count == 0 ? "Nobody is working here" : "At work here", "room-label"); foreach (var a in who) { var r = l.Box("row worker"); r.Box("worker-face").style.backgroundImage = A.Face(a.Avatar); var t = r.Box("ptext"); t.Text(a.Name, "worker-name"); t.Say(C.Doing(a), "worker-job", true); } return l;
        }
        VisualElement Paper(string cls) { var p = stage.Box(cls); p.style.backgroundImage = A.Texture("paper_sheet"); return p; }
        /// <summary>The dividers of a room's paper: a drawing and a name each, the open one brought forward. Returns their row, for anything that stands beside them.</summary>
        VisualElement Tabs(VisualElement p, params (string key, string name, string icon, int count)[] t) { if (t.All(x => x.key != tab)) tab = t[0].key; var r = p.Box("paper-tabs"); foreach (var (k, n, icon, count) in t) { var kk = k; Divider(r, n, icon, count, tab == k, () => Tab(kk)); } return r; }
        void Divider(VisualElement r, string name, string icon, int count, bool on, Action open) { var b = r.Press(null, on ? "jtab on" : "jtab", open); b.Icon(A, icon, "jtab-icon"); b.Text(name, "press-text"); if (count > 0) b.Text(count.ToString(), at == "listening" ? "jtab-count due" : "jtab-count"); }
        static void Track(VisualElement p, int done, int total, string note = null) { var r = p.Box("row track-row"); var t = r.Box("track"); var f = t.Box("track-fill"); f.style.width = Length.Percent(Mathf.Clamp01(done / (float)Mathf.Max(1, total)) * 100); r.Text(note ?? $"{done} of {total}", "track-text"); }
        static string Days(int n) => n == 1 ? "1 day" : $"{n} days";

        /// <summary>The people on a job, and a place to add one more. Clicking somebody sends them back to standby.</summary>
        void Crew(VisualElement p, Duty d, string job, Expertise fits, Func<Agent, bool> assign = null, string empty = "Assign somebody")
        {
            var r = p.Box("row crew"); foreach (var a in C.On(d, job).ToList()) { var aa = a; var b = r.Press(null, "crew-face", () => { app.Click(); C.Assign(aa, Duty.Standby); Draw(); }); b.style.backgroundImage = A.Face(a.Avatar); b.Text(a.First, "crew-name"); }
            if (C.On(d).Count() < C.Places(d)) r.Press(empty, "ink-button", () => Choose(d, job, fits, assign)); else r.Say(d is Duty.Monitoring or Duty.Interpretation ? C.Places(d) > 1 ? "Both chairs are taken" : "The chair is taken" : "Every place is taken", "type fine");
        }
        void Choose(Duty d, string job, Expertise fits, Func<Agent, bool> assign)
        {
            app.Click(); var s = Sheet("Who can be spared?", "Nobody", null); s.Say("People at work cannot be sent out. Taking somebody off work begun on an earlier day costs a day of handing over.", "type fine"); var v = s.Scroll("sheet-scroll");
            foreach (var a in C.Living.OrderBy(a => C.Refuse(a, d, job) != null).ThenBy(a => a.Duty != Duty.Standby).ThenByDescending(a => (a.Skill & fits) != 0))
            {
                var aa = a; string no = a.Duty == d && a.Job == (job ?? "") ? "Already here" : C.Refuse(a, d, job); var r = v.Press(null, no == null ? "spare" : "spare off", () => { if (no != null) return; app.Click(); if (assign != null) assign(aa); else C.Assign(aa, d, job); Draw(); });
                r.Box("worker-face").style.backgroundImage = A.Face(a.Avatar); var t = r.Box("ptext"); t.Text(a.Name, "pname"); t.Say($"{a.Title}  ·  {C.Doing(a)}", "pskill"); var cross = C.On(d, job).FirstOrDefault(x => x != a && C.Between(a, x) is { Strained: true }); string slow = cross != null ? $"Not speaking to {cross.First}: slower" : a.Burdened ? $"{a.Weighs}: slower for now" : null; bool fit = (a.Skill & fits) != 0, old = C.Practised(a, d); r.Say(no ?? slow ?? (fit ? "Suited to it: works half as fast again" : old ? "Has done it long enough to be good at it" : ""), no == null && slow == null ? "spare-note good" : "spare-note");
            }
        }

        // ---- the whole building -------------------------------------------------------------------------------------

        /// <summary>Where the rooms are in the cutaway picture, in percent. They follow the set in Editor/StationSet.cs.</summary>
        static readonly (string key, float x, float y, float w, float h)[] Spots = { ("workshop", 12f, 70.2f, 28.9f, 20.2f), ("infirmary", 41.7f, 70.2f, 22.7f, 20.2f), ("personnel", 65.3f, 70.2f, 22.7f, 20.2f), ("operations", 12f, 48.5f, 28.9f, 20.2f), ("archive", 41.7f, 48.5f, 22.7f, 20.2f), ("laboratory", 65.3f, 48.5f, 22.7f, 20.2f), ("listening", 17.5f, 26.8f, 18.6f, 20.2f) };
        void Overview()
        {
            foreach (var (k, x, y, w, h) in Spots) { var kk = k; var b = stage.Press(null, "spot", () => Go(kk)); b.style.left = Length.Percent(x); b.style.top = Length.Percent(y); b.style.width = Length.Percent(w); b.style.height = Length.Percent(h); var tg = b.Box("spot-tag"); tg.Icon(A, RoomIcon(k), "spot-icon"); var t = tg.Box("spot-words"); t.Text(Places.First(p => p.key == k).name, "spot-name"); t.Text(Status(k), k == "operations" && C.Live.Any(i => i.Stage == 2) ? "spot-text bad" : "spot-text"); }
            var d = stage.Box("daybook"); d.style.backgroundImage = A.Texture("paper_sheet"); d.Text("DAY BOOK", "type head"); foreach (var e in C.Book.AsEnumerable().Reverse().Take(4)) { var r = d.Box("day-line"); r.Text(Campaign.Short(e.Day), "day-date"); r.Text(e.Head, e.Key ? "day-head urgent" : "day-head"); }
            if (C.Moments.LastOrDefault() is { } seen && C.Day - seen.Day < 8) { d.Text("NOTICED", "type head"); d.Text(seen.Text, "overheard"); }
        }
        string Status(string k)
        {
            string Who(params Duty[] d) => string.Join(", ", C.Living.Where(a => d.Contains(a.Duty)).Select(a => a.First));
            switch (k)
            {
                case "operations": { int n = C.Live.Count(), c = C.Live.Count(i => i.Stage == 2); return n == 0 ? "No open cases" : $"{n} open {(n == 1 ? "case" : "cases")}{(c > 0 ? $", {c} critical" : "")}"; }
                case "archive": return C.Exhibits.Count == 0 ? "The board is empty" : $"{C.Exhibits.Count} exhibits";
                case "laboratory": { string w = Who(Duty.Research); int open = StrategyCatalog.Studies.Count(s => C.CanStudy(s.Id) == null); return w != "" ? w + " at work" : open > 0 ? $"{open} {(open == 1 ? "study" : "studies")} possible" : "Waiting for evidence"; }
                case "workshop": { string w = Who(Duty.Workshop, Duty.Construction); return w != "" ? w + " at work" : "Quiet"; }
                case "infirmary": { int n = C.Living.Count(a => a.Wounds > 0); return n == 0 ? "All beds empty" : $"{n} hurt"; }
                case "personnel": return $"{C.Living.Count()} on the books, {C.Ready.Count()} on standby";
                default: { if (C.Unanswered.Any()) return "There is a message for us"; if (C.Repairs > 0) return "The set needs repairing"; if (C.Silent) return "Nothing on the air"; if (C.Watch.On) return $"{C.Person(C.Watch.Agent)?.First} at the observation desk"; if (C.Tonight is { Heard: false } win) return $"{Campaign.NightOf(win).Name}: tonight"; string w = Who(Duty.Monitoring, Duty.Interpretation); int u = C.Unread.Count(); return (w != "" ? w + " listening" : "Nobody is listening") + (u > 0 ? $", {u} unread" : ""); }
            }
        }
    }
}

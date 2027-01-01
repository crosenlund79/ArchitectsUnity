using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Architects.Knowledge;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Architects.Game
{
    public enum AppState { Loading, Menu, Station, Briefing, Mission, Paused, Results }

    /// <summary>
    /// Application shell: loading, menu, the campaign and its saves, the station, case preparation, pause, results. Test encounters run beside the campaign and never touch it.
    /// Command line: -mission starts a test encounter immediately (-entity Werewolf picks the encounter, -site Chapel the place, -team 2 the team size, -aim Recon the assignment), -seed N fixes the case,
    /// -station starts a new campaign in the station without saving it, -scenario early|team|listening|contact|bound|meeting one that has already been played up to a point, -fps shows diagnostics, -bench S measures S seconds of the mission unlocked, logs the result with a screenshot and quits.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public ViewAssets Assets { get; private set; } public SoundStage Sound { get; private set; } public AppState State { get; private set; } = AppState.Loading; /// <summary>The campaign being played, or null at the menu.</summary>
        public Campaign Campaign { get; private set; } /// <summary>The campaign the running mission belongs to; null in a test encounter.</summary>
        public Campaign InPlay => testing ? null : Campaign; public CampaignStore Saves { get; private set; } public Station Station { get; private set; }
        VisualElement root, hudLayer, menu, station, brief, pause, results, loading, codex, bar; Label fps, driving; MissionView view; Hud hud; Prep prep; Incident current; Site testSite; bool volatileRun; /// <summary>The developer scenario being played, or null. Nothing of one is ever written to disk.</summary>
        public string Scenario { get; private set; } float fpsTime, worst; int frames; bool direct; EntityKind? directKind;
        /// <summary>The last test encounter, so it can be played again exactly.</summary>
        (int seed, EntityKind? kind, Site site)? last; bool testing, teaching, belongs, meeting; int testTeam = 4; Aim testAim; EntityKind lesson = EntityKind.Werewolf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() { var a = ViewAssets.Load(); if (!a) return; var g = new GameObject("App"); DontDestroyOnLoad(g); g.AddComponent<App>().Init(a); }

        void Init(ViewAssets a)
        {
            Assets = a; var args = Environment.GetCommandLineArgs(); direct = args.Contains("-mission"); int i = Array.IndexOf(args, "-seed"); int seed = i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int s) ? s : NewSeed();
            int k = Array.IndexOf(args, "-entity"); if (k >= 0 && k + 1 < args.Length && Enum.TryParse(args[k + 1], true, out EntityKind ek)) directKind = ek; int tm = Array.IndexOf(args, "-team"); if (tm >= 0 && tm + 1 < args.Length && int.TryParse(args[tm + 1], out int tn)) testTeam = Mathf.Clamp(tn, 1, 4); int ai = Array.IndexOf(args, "-aim"); if (ai >= 0 && ai + 1 < args.Length && Enum.TryParse(args[ai + 1], true, out Aim am)) testAim = am; Suit(); belongs = args.Contains("-bound"); int si = Array.IndexOf(args, "-site"); testSite = si >= 0 && si + 1 < args.Length ? Sites.All.FirstOrDefault(x => x.Key.Equals(args[si + 1], StringComparison.OrdinalIgnoreCase)) : null; bool straight = args.Contains("-station");
            Sound = SoundStage.Make(a, transform); Sound.Master = PlayerPrefs.GetFloat("volume", .9f); Sound.Atmosphere = PlayerPrefs.GetFloat("atmosphere", 1); QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; Saves = CampaignStore.Default;
            var d = gameObject.AddComponent<UIDocument>(); d.panelSettings = a.Panel; root = d.rootVisualElement; root.styleSheets.Add(a.Style); root.AddToClassList("root"); root.pickingMode = PickingMode.Ignore; hudLayer = root.Box("fill"); menu = root.Box("fill menu"); station = root.Box("fill station", PickingMode.Position); brief = root.Box("fill brief", PickingMode.Position); pause = root.Box("fill pause", PickingMode.Position); results = root.Box("fill results", PickingMode.Position); loading = root.Box("fill loading", PickingMode.Position); codex = root.Box("fill codex-shade", PickingMode.Position); fps = root.Text("", "fps"); fps.Show(args.Contains("-fps") || PlayerPrefs.GetInt("fps", 0) == 1);
            Reader = new CompendiumView(this, codex); Lexicon.Art = a; Lexicon.Open = Read; Bind(); prep = new Prep(this, brief); Station = new Station(this, station);
            var lg = loading.Box("load-logo"); lg.style.backgroundImage = a.Logo; driving = loading.Text("", "load-text"); bar = loading.Box("load-track").Box("load-bar"); foreach (var e in new[] { menu, station, brief, pause, results }) e.Show(false); BuildMenu(); int b = Array.IndexOf(args, "-bench"); if (b >= 0 && b + 1 < args.Length && float.TryParse(args[b + 1], out float secs)) { direct = true; StartCoroutine(Bench(secs)); } int sc = Array.IndexOf(args, "-scenario"); var staged = sc >= 0 && sc + 1 < args.Length ? CampaignScenarios.All.FirstOrDefault(x => x.Id.Equals(args[sc + 1], StringComparison.OrdinalIgnoreCase)) : null; if (staged != null) Stage(staged); else if (straight) { volatileRun = true; NewCampaign(seed); } else if (direct && args.Contains("-meeting")) { teaching = meeting = true; Drive(EntityKind.Revenant, seed); } else StartCoroutine(direct ? Load((testSite ?? Sites.Farmhouse).Key, () => Test(directKind, seed)) : Load("Farmhouse", null));
        }
        // ---- the compendium ----------------------------------------------------------------------------------------------

        public CompendiumView Reader { get; private set; } (Campaign, int) bound;
        /// <summary>Opens the compendium, at an article if one is named. Nothing waits for it: no turn, no action points, no day.</summary>
        public void Read(string id) { Bind(); Reader.Open(id); }
        public void Read() => Read(null);
        /// <summary>Reads the general knowledge again when what this campaign knows has changed. A lesson uses the whole of it, and no campaign's notes.</summary>
        public void Bind()
        {
            var c = Campaign; int stamp = c == null ? 0 : HashCode.Combine(c.Day, c.Recordings.Count(r => r.Read) * 100 + c.Recordings.Count, c.Observations.Count, c.Exhibits.Count, c.Learned.Count, c.Incidents.Sum(i => i.Visits + 10 * (int)i.State), c.Attention * 100 + c.Stores.Verses.Count, c.Contacts.Count * 1000 + c.Dealings.Count * 10 + c.Studies.Count(w => w.Finished));
            if (Lexicon.Book != null && bound == (c, stamp)) return; if (bound.Item1 != c) Reader?.Reset(); bound = (c, stamp); Lexicon.Book = new Compendium(Assets.Config, c);
        }

        IEnumerator Bench(float seconds)
        {
            QualitySettings.vSyncCount = 0; while (State != AppState.Mission) yield return null; string dir = Application.persistentDataPath;
            foreach (var (name, at, dist) in new[] { ("yard", new Cell(21, 11), 25f), ("ground", new Cell(21, 17), 17f), ("upper", new Cell(20, 20, 1), 18f) })
            {
                view.ShowStorey(at); view.Rig.Jump(Layout.World(at), 22, dist); yield return new WaitForSecondsRealtime(3); var times = new List<float>(); for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { times.Add(Time.unscaledDeltaTime * 1000); yield return null; }
                times.Sort(); Debug.Log($"BENCH {name} {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName}: average {1000 / times.Average():0} fps, 99th percentile frame {times[(int)(times.Count * .99f)]:0.0} ms"); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"bench_{name}.png")); yield return new WaitForSecondsRealtime(.5f);
            }
            Debug.Log("BENCH done"); Application.Quit();
        }
        public static int NewSeed() => UnityEngine.Random.Range(100, 10000);

        // ---- the campaign ------------------------------------------------------------------------------------------------

        public static string Describe(Campaign c) => $"{Campaign.Short(c.Day)} {Campaign.DateOf(c.Day).Year}, {c.Debriefs.Count(d => d.Outcome == Outcome.Neutralized)} closed, {c.Living.Count()} people";
        public void NewCampaign(int seed) { Campaign = Campaign.Begin(seed); Campaign.Difficulty = chosen; Autosave(); ToStation(Campaign.Book.ToList()); }
        /// <summary>Starts a developer scenario. It is made afresh every time and kept apart from every saved campaign.</summary>
        public void Stage(CampaignScenarios.Scenario s) => StartCoroutine(Load("Start", () => { volatileRun = true; Scenario = s.Name; testing = false; var r = CampaignScenarios.Make(s.Id, Assets.Config, Assets.Map); Campaign = r.Campaign; Campaign.Difficulty = chosen; State = AppState.Station; station.Show(true); Station.Open(s.Room, null, s.Tab); Station.Introduce(s, r.Case); }));
        /// <summary>Whatever was being played is put away. From here on a campaign is an ordinary one again.</summary>
        void Leave() { Campaign = null; volatileRun = false; Scenario = null; }
        public void Continue(string slot) { var c = Saves.Load(slot); if (c == null) { BuildMenu(); return; } Leave(); Campaign = c; ToStation(null); }
        /// <summary>Keeps the running copy up to date. A failed write is reported in the log and never stops play.</summary>
        public void Autosave() { if (Campaign != null && !volatileRun) Saves.Save(Campaign, CampaignStore.Auto, out _); }
        void OnApplicationQuit() { if (State is AppState.Station or AppState.Briefing) Autosave(); }
        void ToStation(List<DayEntry> news, string room = "overview") => StartCoroutine(Load("Start", () => { State = AppState.Station; station.Show(true); Station.Open(room, news); }));
        /// <summary>From a case file back to the map.</summary>
        public void BackToStation(string room = "operations") { brief.Show(false); State = AppState.Station; station.Show(true); Station.Open(room); }
        public void OpenCase(Incident i) { State = AppState.Briefing; station.Show(false); brief.Show(true); prep.Open(i); }

        // ---- loading -------------------------------------------------------------------------------------------------

        /// <summary>Loads a site with its mission view, or "Start", the empty scene the station is shown over.</summary>
        IEnumerator Load(string scene, Action then)
        {
            foreach (var e in new[] { menu, station, brief, pause, results }) e.Show(false); bool site = scene != "Start"; if (site) Layout.Use(Sites.Get(scene)); driving.text = !site ? "The Old Station" : then == null ? "County of Ashby" : $"Driving out to {Place(Sites.Get(scene))}";
            Reader.Close(); State = AppState.Loading; loading.Show(true); loading.style.opacity = 1; bar.style.width = Length.Percent(4); yield return null; hud?.Remove(); hud = null; view = null; Sound.Attach(() => null); Sound.Tension = 0; Sound.Quiet();
            if (SceneManager.GetActiveScene().name != scene || Time.timeSinceLevelLoad > 1) { var op = SceneManager.LoadSceneAsync(scene); if (op == null) { Debug.LogError("Scene missing: " + scene); yield break; } while (!op.isDone) { bar.style.width = Length.Percent(5 + 80 * Mathf.Clamp01(op.progress / .9f)); yield return null; } }
            bar.style.width = Length.Percent(90); yield return null; foreach (var l in FindObjectsByType<AudioListener>()) if (l.transform.root != transform) l.enabled = false;
            if (site) { var house = FindAnyObjectByType<HouseView>(); var rig = new GameObject("Camera rig").AddComponent<CameraRig>(); rig.Init(Camera.main); view = new GameObject("Mission").AddComponent<MissionView>(); view.Init(this, house, rig); rig.Jump(new Vector3(19.5f, 3.2f, 14), -32, 29, 17); rig.Drift(.5f); }
            for (int i = 0; i < 8; i++) { bar.style.width = Length.Percent(91 + i); yield return null; } if (then != null) then(); else { State = AppState.Menu; BuildMenu(); menu.Show(true); } for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 1.6f) { loading.style.opacity = t; yield return null; } loading.Show(false);
        }
        static string Place(Site s) => s.Key switch { "Farmhouse" => "the farm", "Mill" => "the mill", "Hospital" => "the hospital", "Quarry" => "the quarry", "Transmitter" => "the station", "Motel" => "the motel", "Estate" => "the house", _ => s.Story.Title };

        // ---- menu --------------------------------------------------------------------------------------------------------

        void BuildMenu()
        {
            menu.Clear(); menu.Box("fill shade").style.backgroundImage = Shade(); var left = menu.Box("menu-col"); left.Box("logo").style.backgroundImage = Assets.Logo; left.Text("The Supernatural Hunters", "menu-case");
            left.Text("County of Ashby, 1962. An old fire and police station, a van, and the few people who answer the calls nobody else will take.", "menu-text"); var saved = Saves.All();
            var b = left.Box("menu-buttons"); if (saved.Count > 0) { var (slot, c, _) = saved[0]; b.Press("Continue", "big", () => { Click(); Continue(slot); }); } b.Press("New campaign", saved.Count > 0 ? "big plain" : "big", () => { Click(); Fold(left, "fresh", Fresh); });
            if (saved.Count > 0) b.Press("Load", "big plain", () => { Click(); Fold(left, "loads", e => { foreach (var (slot, c, when) in saved) e.Press($"{(slot == CampaignStore.Auto ? "Latest" : "Copy " + slot[4..])}:  {Describe(c)}", "small", () => { Click(); Continue(slot); }); }); }); b.Press("Teaching mode", "big plain", () => { Click(); Fold(left, "tests", Lessons); }); b.Press("Field compendium", "big plain", () => { Click(); Read(); }); b.Press("Developer scenarios", "big plain", () => { Click(); Fold(left, "scenarios", Scenarios); }); b.Press("Quit", "big plain", Quit);
            if (saved.Count > 0) left.Text($"Latest campaign: {Describe(saved[0].c)}", "menu-fund"); Settings(left);
        }
        /// <summary>One set of further choices under the buttons at a time.</summary>
        void Fold(VisualElement left, string name, Action<VisualElement> fill) { var old = left.Q(className: "encounters"); bool same = old != null && old.name == name; old?.RemoveFromHierarchy(); foreach (var c in new[] { "settings", "menu-fund" }) left.Q(className: c)?.Show(same); if (same) return; var e = left.Box("encounters"); e.name = name; fill(e); }
        /// <summary>For testing what comes late: campaigns already played up to a point, each described before it is started.</summary>
        void Scenarios(VisualElement e)
        {
            e.Clear(); e.AddToClassList("lessons"); e.Text("Developer scenarios", "lesson-title"); e.Text("A campaign that has already been played up to a point, for testing. All of it can be played on from there. It is never saved, and your own campaigns are not touched.", "set-label wide-label");
            foreach (var s in CampaignScenarios.All) { var ss = s; var r = e.Press(null, "scenario", () => { Click(); Stage(ss); }); r.Text(s.Name, "scenario-name"); r.Text(s.About, "scenario-text"); } e.Text("DIFFICULTY", "lesson-label"); Difficulties(e.Box("difficulty"), chosen, x => { chosen = x; Click(); });
        }
        void Fresh(VisualElement e) { e.Clear(); e.Text("How hard should the nights be? It can be changed between cases, from the station menu.", "set-label wide-label"); var d = e.Box("difficulty"); Difficulties(d, chosen, x => { chosen = x; Click(); }); if (Saves.All().Any(x => x.slot == CampaignStore.Auto)) e.Text("The campaign in progress will be replaced. Save a copy from the station menu first if you want to keep it.", "set-label wide-label"); e.Press("Begin the campaign", "small on", () => { Click(); Leave(); NewCampaign(NewSeed()); }); }
        Difficulty chosen = Difficulty.Normal, testDifficulty = Difficulty.Easy;
        /// <summary>The four difficulties side by side with what the chosen one means.</summary>
        public void Difficulties(VisualElement e, Difficulty now, Action<Difficulty> set)
        {
            e.Clear(); var r = e.Box("row wrap"); foreach (var d in DifficultyRules.InOrder) { var dd = d; r.Press(d.ToString(), d == now ? "small on" : "small", () => { set(dd); Difficulties(e, dd, set); }).Hover(d.ToString(), d.About()); } e.Text(now.About(), "set-label wide-label");
        }
        /// <summary>Teaching mode: a chosen entity in a chosen place, known from the start, beside any campaign and never part of it.</summary>
        void Lessons(VisualElement e)
        {
            Suit(); e.Clear(); e.AddToClassList("lessons"); e.Text("Teaching mode", "lesson-title"); e.Text("You know from the start what it is. Your campaign, people and money are not touched.", "set-label wide-label");
            VisualElement Row(string label) { e.Text(label, "lesson-label"); return e.Box("row wrap"); } void Pick(VisualElement r, string text, bool on, Action set, string help = null) { var b = r.Press(text, on ? "small on" : "small", () => { set(); Click(); Lessons(e); }); if (help != null) b.Hover(text, help); }
            var w = Row("PLACE"); foreach (var s in Sites.All) Pick(w, s.Key == "Farmhouse" ? "Dunmore farmhouse" : s.Story.Title.Replace("The ", "").Replace(", the east wing", ""), (testSite ?? Sites.Farmhouse) == s, () => testSite = s);
            var r = Row("ENTITY"); foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>()) Pick(r, Catalog.Def(k).Name, lesson == k, () => lesson = k, Catalog.Def(k).Lore);
            if (Patrons.For(lesson) is { } made) { var br = Row("WHOSE IT IS"); Pick(br, "Nobody's", !belongs, () => belongs = false, "As most of them are."); Pick(br, made.Name, belongs, () => belongs = true, made.Lore + " " + made.Habit); }
            var ar = Row("ASSIGNMENT"); foreach (var a in Aims.All) if (Aims.Fits(a, lesson)) Pick(ar, Aims.Name(a), testAim == a, () => testAim = a, Aims.About(a)); e.Text(Aims.About(testAim), "set-label wide-label");
            var n = Row("TEAM"); for (int z = Aims.MinTeam(testAim); z <= Aims.MaxTeam(testAim); z++) { int size = z; Pick(n, z == 1 ? "Alone" : $"Team of {z}", testTeam == z, () => testTeam = size); }
            e.Text("DIFFICULTY", "lesson-label"); Difficulties(e.Box("difficulty"), testDifficulty, x => { testDifficulty = x; Click(); }); var go = e.Box("row wrap lesson-go"); go.Press("Begin the lesson", "small on", () => { Click(); teaching = true; meeting = false; Drive(lesson, NewSeed()); }); go.Press("Test encounter: unknown entity, no guidance", "small", () => { Click(); teaching = meeting = false; Drive(null, NewSeed()); }); go.Press("A meeting: the reading room", "small", () => { Click(); teaching = meeting = true; Drive(EntityKind.Revenant, NewSeed()); }).Hover("A meeting", "The end of a longer investigation, by itself: a lit library, a dead man who has been numbered, and whoever numbered him. It gives away what a campaign finds out slowly.");
        }
        /// <summary>Keeps the chosen team and entity within what the assignment allows.</summary>
        void Suit() { if (!Aims.Fits(testAim, lesson)) testAim = Aim.Neutralize; testTeam = Mathf.Clamp(testTeam, Aims.MinTeam(testAim), Aims.MaxTeam(testAim)); }
        static Texture2D Shade() { var t = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; for (int i = 0; i < 128; i++) t.SetPixel(i, 0, new Color(.016f, .024f, .032f, .93f * Mathf.SmoothStep(1, 0, i / 127f))); t.Apply(); return t; }
        public void Settings(VisualElement p)
        {
            var r = p.Box("settings"); r.Text("Volume", "set-label"); var s = new Slider(0, 1) { value = Sound ? Sound.Master : .9f }; s.AddToClassList("vol"); s.RegisterValueChangedCallback(e => { Sound.Master = e.newValue; PlayerPrefs.SetFloat("volume", e.newValue); }); r.Add(s); r.Text("Atmosphere", "set-label"); var m = new Slider(0, 1) { value = Sound ? Sound.Atmosphere : 1 }; m.AddToClassList("vol"); m.RegisterValueChangedCallback(e => { Sound.Atmosphere = e.newValue; PlayerPrefs.SetFloat("atmosphere", e.newValue); }); r.Add(m); r.Press("Full screen", "small", () => Screen.fullScreen = !Screen.fullScreen); r.Press("FPS  F3", "small", ToggleFps);
        }
        void ToggleFps() { bool on = fps.style.display == DisplayStyle.None; fps.Show(on); PlayerPrefs.SetInt("fps", on ? 1 : 0); }
        public void Click() => Sound.Ui("ui/click", .4f);

        // ---- preparation -----------------------------------------------------------------------------------------------

        public void BackToMenu() { Leave(); if (view) { foreach (var e in new[] { station, brief, results }) e.Show(false); State = AppState.Menu; BuildMenu(); menu.Show(true); } else StartCoroutine(Load("Farmhouse", null)); }
        void Drive(EntityKind? kind, int seed) => StartCoroutine(Load(meeting ? "Estate" : (testSite ?? Sites.Farmhouse).Key, () => Test(kind, seed)));
        /// <summary>A test encounter, or a lesson: a standard team and kit, and nothing won or lost carries over anywhere.</summary>
        void Test(EntityKind? kind, int seed) { var site = testSite ?? Sites.Farmhouse; last = (seed, kind, site); testing = true; if (meeting) { var g = InquiryCatalog.Meeting(seed, Mathf.Max(3, testTeam)); g.Difficulty = testDifficulty; Begin(g); return; } var file = Case.Make(seed, kind, site); var s = teaching && kind != null ? Setup.Lesson(file, testTeam, testAim) : Setup.Quick(file, Profile.Fresh(), testTeam); s.Aim = Aims.Fits(testAim, file.Truth) ? testAim : Aim.Neutralize; s.Verses.Clear(); s.Difficulty = testDifficulty; if (teaching && belongs && Patrons.For(file.Truth) is { } made) s.Bound = made.Patron; Begin(s); }
        /// <summary>Sends a team out from the station. The campaign is saved as it was before they left.</summary>
        public void Send(Setup s, Incident i) { Autosave(); testing = false; current = i; StartCoroutine(Load(i.Site, () => Begin(s))); }
        void Begin(Setup s) { foreach (var e in new[] { menu, station, brief, pause, results }) e.Show(false); hudLayer.Clear(); Bind(); hud = new Hud(this, view, hudLayer); view.Begin(s, hud); hud.Ready(); State = AppState.Mission; view.Refresh(); }

        // ---- pause and results -------------------------------------------------------------------------------------------

        public void Pause()
        {
            if (State != AppState.Mission) return; State = AppState.Paused; pause.Show(true); pause.Clear(); var b = pause.Box("sheet"); b.Text("Paused", "sheet-title"); b.Press("Continue", "big", Resume); if (testing) b.Press(teaching ? "Restart the lesson" : "Restart this case", "big plain", Again); bool may = testing || view.M.CanRecall; b.Press(testing ? teaching ? "End the lesson" : "Abandon the case" : may ? "Call the team back" : "Too late to call them back: they must get out", may ? "big plain" : "big plain off", () => { if (!may) return; Resume(); Abandon(view); }); b.Press("Main menu", "big plain", () => { Leave(); StartCoroutine(Load("Farmhouse", null)); }); if (!testing) b.Text(Scenario != null ? $"Developer scenario: {Scenario}. Leaving ends it; nothing of it is saved." : "Leaving now returns the campaign to the evening before the drive.", "set-label wide-label"); b.Press("Quit", "big plain", Quit);
            var k = b.Box("keys"); foreach (var (a, t) in new[] { ("Left click", "select, walk, use"), ("Right click", "face a direction"), ("1 to 4, Tab", "choose investigator"), ("W A S D", "move the view"), ("Q E, middle drag", "turn the view"), ("Wheel", "zoom"), ("R F", "storey up, down"), ("T", "flashlight"), ("J", "case journal"), ("K", "field compendium"), ("Space", "end turn, hurry events"), ("F3", "frame rate") }) { var r = k.Box("row key-row"); r.Text(a, "key"); r.Text(t, "key-text"); } Settings(b);
        }
        void Resume() { pause.Show(false); State = AppState.Mission; }
        void Again() { if (last is not { } l) { StartCoroutine(Load("Farmhouse", null)); return; } StartCoroutine(Load(l.site.Key, () => Test(l.kind, l.seed))); }
        public void Abandon(MissionView v) { if (v.M == null || v.M.Over) return; v.M.Abandon(); v.M.Drain(); Finish(v); }
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Finish(MissionView v)
        {
            State = AppState.Results; results.Show(true); results.Clear(); var m = v.M; Sound.Tension = 0;
            if (!testing && Campaign != null) { var d = Campaign.Settle(m, current); var news = Campaign.Advance(); Autosave(); Station.ShowDebrief(results, d, () => ToStation(news)); return; }
            var o = m.Outcome; var b = results.Box("sheet wide folder"); b.style.backgroundImage = Assets.Texture("paper_sheet"); int home = m.Hunters.Count(h => h.State != Condition.Lost); bool knew = o == Outcome.Neutralized || m.Identified == m.Case.Truth;
            b.Text(o switch { Outcome.Neutralized => "Case closed", Outcome.Fulfilled when m.Principal != null => "It has been spoken to", Outcome.Fulfilled => m.Primary switch { Aim.Recon => m.Thorough ? "Everything worth knowing" : "Enough to go on with", Aim.Survive => "Out alive", _ => "Done, and it is still there" }, Outcome.Withdrawn => home == m.Hunters.Count ? "Withdrawn, everyone safe" : "Withdrawn", Outcome.Abandoned => "Case abandoned", _ => "Nobody came back" }, "sheet-title"); b.Text(teaching ? "Teaching mode: nothing carries over to any campaign." : "A test encounter: nothing carries over.", "sheet-text");
            var (f, t) = m.EvidenceCount; var g = b.Box("facts"); void Fact(string a, string c) { var r = g.Box("row key-row"); r.Text(a, "key"); r.Text(c, "key-text"); }
            Fact("Place", m.Case.Title); Fact("Assignment", Aims.Name(m.Primary)); foreach (var x in m.Goals.Where(x => !x.Primary && (x.Done || x.Failed))) Fact(x.Done ? "Done" : "Failed", x.Text); Fact("Turns", m.Turn.ToString()); Fact("Evidence read", $"{f} of {t}"); if (m.Principal is { } sat) Fact("The reader", !sat.Met ? "was never found" : $"answered {sat.Asked.Count} of {Mission.Questions.Length}, and {(sat.BookTaken ? "lost its volume" : "kept its volume")}"); Fact("It was", knew ? m.BoundKnown ? m.ItsName.ToLowerInvariant() : Catalog.Def(m.Case.Truth).Name.ToLowerInvariant() : "never established"); Fact("Presence at the end", m.Entity.Neutralized ? "gone" : m.Primary == Aim.Recon && !m.Roused ? "never knew you were there" : m.Mood.ToLowerInvariant()); Fact("Case", $"{m.Case.Seed}");
            var row = b.Box("fates"); foreach (var h in m.Hunters) { var c = row.Box(h.State == Condition.Lost ? "fate lost" : "fate"); c.Box("fportrait").style.backgroundImage = Assets.Portrait(h.Who); c.Text(h.Name, "fname"); c.Text(h.State == Condition.Lost ? "Lost" : h.Hp <= 0 ? "Carried out" : h.Hp < m.Cfg.Health ? "Wounded" : "Unhurt", "fstate"); }
            var foot = b.Box("brief-foot"); foot.Press(teaching ? "Same lesson again" : "Same case again", "big", Again); foot.Press("Another seed", "big plain", () => Drive(last?.kind, NewSeed())); foot.Press("Main menu", "big plain", () => StartCoroutine(Load("Farmhouse", null)));
        }

        void Update()
        {
            hud?.Tick(); if (State is AppState.Station or AppState.Briefing) Station.Hum(Sound); var k = Keyboard.current; if (k != null) { if (k.f3Key.wasPressedThisFrame) ToggleFps(); if (k.kKey.wasPressedThisFrame && State != AppState.Loading && !Reader.Typing) { if (Reader.IsOpen) Reader.Close(); else Read(); } if (k.escapeKey.wasPressedThisFrame) { if (Reader.IsOpen) Reader.Close(); else if (State == AppState.Mission) { if (hud == null || !hud.Escape()) Pause(); } else if (State == AppState.Paused) Resume(); else if (State == AppState.Station) Station.Escape(); else if (State == AppState.Briefing) prep.Escape(); } }
            frames++; fpsTime += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (fpsTime >= .5f) { fps.text = $"{frames / fpsTime:0} fps  {fpsTime / frames * 1000:0.0} ms  worst {worst * 1000:0.0} ms"; frames = 0; fpsTime = worst = 0; }
        }
        /// <summary>For automated checks: the current mission view, if any.</summary>
        public MissionView View => view;
    }
}

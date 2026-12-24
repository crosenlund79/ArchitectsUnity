using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Architects.Game
{
    public enum AppState { Loading, Menu, Briefing, Mission, Paused, Results }

    /// <summary>
    /// Application shell: loading, menu over the live farmhouse, case preparation, pause, results and restart. Owns the saved profile.
    /// Command line: -mission starts a case immediately (-entity Werewolf picks the encounter, -team 2 the team size), -seed N fixes the case, -fps shows diagnostics,
    /// -bench S measures S seconds of the mission unlocked, logs the result with a screenshot and quits.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public ViewAssets Assets { get; private set; } public SoundStage Sound { get; private set; } public AppState State { get; private set; } = AppState.Loading; public Profile Profile { get; private set; }
        VisualElement root, hudLayer, menu, brief, pause, results, loading, bar; Label fps; MissionView view; Hud hud; Prep prep; float fpsTime, worst; int frames; bool direct; EntityKind? directKind;
        /// <summary>The last case as it was sent out, so it can be played again exactly.</summary>
        (int seed, EntityKind? kind, List<int> leads, List<(int who, List<int> items, List<ItemKind> belt)> team)? last; bool testing; int testTeam = 4;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() { var a = ViewAssets.Load(); if (!a) return; var g = new GameObject("App"); DontDestroyOnLoad(g); g.AddComponent<App>().Init(a); }

        void Init(ViewAssets a)
        {
            Assets = a; var args = Environment.GetCommandLineArgs(); direct = args.Contains("-mission"); int i = Array.IndexOf(args, "-seed"); int seed = i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int s) ? s : NewSeed();
            int k = Array.IndexOf(args, "-entity"); if (k >= 0 && k + 1 < args.Length && Enum.TryParse(args[k + 1], true, out EntityKind ek)) directKind = ek; int tm = Array.IndexOf(args, "-team"); if (tm >= 0 && tm + 1 < args.Length && int.TryParse(args[tm + 1], out int tn)) testTeam = Mathf.Clamp(tn, 2, 4);
            Sound = SoundStage.Make(a, transform); Sound.Master = PlayerPrefs.GetFloat("volume", .9f); QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; Profile = LoadProfile();
            var d = gameObject.AddComponent<UIDocument>(); d.panelSettings = a.Panel; root = d.rootVisualElement; root.styleSheets.Add(a.Style); root.AddToClassList("root"); root.pickingMode = PickingMode.Ignore; hudLayer = root.Box("fill"); menu = root.Box("fill menu"); brief = root.Box("fill brief", PickingMode.Position); pause = root.Box("fill pause", PickingMode.Position); results = root.Box("fill results", PickingMode.Position); loading = root.Box("fill loading", PickingMode.Position); fps = root.Text("", "fps"); fps.Show(args.Contains("-fps") || PlayerPrefs.GetInt("fps", 0) == 1);
            prep = new Prep(this, brief, seed);
            var lg = loading.Box("load-logo"); lg.style.backgroundImage = a.Logo; loading.Text("Driving out to the farmhouse", "load-text"); bar = loading.Box("load-track").Box("load-bar"); foreach (var e in new[] { menu, brief, pause, results }) e.Show(false); BuildMenu(); int b = Array.IndexOf(args, "-bench"); if (b >= 0 && b + 1 < args.Length && float.TryParse(args[b + 1], out float secs)) { direct = true; StartCoroutine(Bench(secs)); } StartCoroutine(Load(direct ? () => Test(directKind, seed) : null));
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

        // ---- the saved profile: funds, equipment, verses ---------------------------------------------------------------

        static Profile LoadProfile()
        {
            var json = PlayerPrefs.GetString("profile", null); if (!string.IsNullOrEmpty(json)) { try { var p = JsonUtility.FromJson<Profile>(json); if (p != null && p.Items.Count > 0) return p; } catch (Exception e) { Debug.LogWarning("Profile unreadable, starting fresh: " + e.Message); } }
            return Profile.Fresh();
        }
        public void SaveProfile() { PlayerPrefs.SetString("profile", JsonUtility.ToJson(Profile)); PlayerPrefs.Save(); }
        public void ResetProfile() { Profile = Profile.Fresh(); SaveProfile(); }

        // ---- loading -------------------------------------------------------------------------------------------------

        IEnumerator Load(Action then)
        {
            State = AppState.Loading; loading.Show(true); loading.style.opacity = 1; bar.style.width = Length.Percent(4); yield return null; hud?.Remove(); hud = null; view = null; Sound.Attach(() => null); Sound.Tension = 0;
            if (SceneManager.GetActiveScene().name != "Farmhouse" || Time.timeSinceLevelLoad > 1) { var op = SceneManager.LoadSceneAsync("Farmhouse"); while (!op.isDone) { bar.style.width = Length.Percent(5 + 80 * Mathf.Clamp01(op.progress / .9f)); yield return null; } }
            bar.style.width = Length.Percent(90); yield return null; var house = FindAnyObjectByType<HouseView>(); var cam = Camera.main; foreach (var l in FindObjectsByType<AudioListener>()) if (l.transform.root != transform) l.enabled = false; var rig = new GameObject("Camera rig").AddComponent<CameraRig>(); rig.Init(cam); view = new GameObject("Mission").AddComponent<MissionView>(); view.Init(this, house, rig);
            rig.Jump(new Vector3(19.5f, 3.2f, 14), -32, 29, 17); rig.Drift(.5f); for (int i = 0; i < 8; i++) { bar.style.width = Length.Percent(91 + i); yield return null; } if (then != null) then(); else { State = AppState.Menu; BuildMenu(); menu.Show(true); } for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 1.6f) { loading.style.opacity = t; yield return null; } loading.Show(false);
        }

        // ---- menu --------------------------------------------------------------------------------------------------------

        void BuildMenu()
        {
            menu.Clear(); menu.Box("fill shade").style.backgroundImage = Shade(); var left = menu.Box("menu-col"); left.Box("logo").style.backgroundImage = Assets.Logo; left.Text("The Supernatural Hunters", "menu-case");
            left.Text("County of Ashby, 1960s. Trained investigators answer the calls nobody else will take. Research the case, choose the team and its equipment, then find out what is in the house before it finds out why you came.", "menu-text");
            var b = left.Box("menu-buttons"); b.Press("Open a new case", "big", () => { Click(); OpenCase(NewSeed(), null); }); b.Press("Test an encounter", "big plain", () => { Click(); Encounters(left); }); b.Press("Quit", "big plain", Quit);
            left.Text($"Fund ${Profile.Funds}   ·   {Profile.Items.Count} pieces of equipment   ·   {Profile.Closed} of {Profile.Cases} cases closed", "menu-fund"); Settings(left);
        }
        void Encounters(VisualElement left)
        {
            var old = left.Q(className: "encounters"); foreach (var c in new[] { "settings", "menu-fund" }) left.Q(className: c).Show(old != null); if (old != null) { old.RemoveFromHierarchy(); return; } var e = left.Box("encounters"); e.Text("Straight into a case with a sensible team and kit. For testing; research is skipped.", "set-label");
            var n = e.Box("row"); foreach (int size in new[] { 2, 3, 4 }) { int z = size; n.Press($"Team of {z}", testTeam == z ? "small on" : "small", () => { testTeam = z; Click(); Encounters(left); Encounters(left); }); }
            var r = e.Box("row wrap"); foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>()) { var kk = k; r.Press(Catalog.Def(k).Name, "small", () => { Click(); Test(kk, NewSeed()); }); } r.Press("Any", "small", () => { Click(); Test(null, NewSeed()); });
        }
        static Texture2D Shade() { var t = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; for (int i = 0; i < 128; i++) t.SetPixel(i, 0, new Color(.016f, .024f, .032f, .93f * Mathf.SmoothStep(1, 0, i / 127f))); t.Apply(); return t; }
        void Settings(VisualElement p)
        {
            var r = p.Box("settings"); r.Text("Volume", "set-label"); var s = new Slider(0, 1) { value = Sound ? Sound.Master : .9f }; s.AddToClassList("vol"); s.RegisterValueChangedCallback(e => { Sound.Master = e.newValue; PlayerPrefs.SetFloat("volume", e.newValue); }); r.Add(s); r.Press("Full screen", "small", () => Screen.fullScreen = !Screen.fullScreen); r.Press("FPS  F3", "small", ToggleFps);
            if (State == AppState.Menu) r.Press("Reset fund", "small", () => { ResetProfile(); BuildMenu(); });
        }
        void ToggleFps() { bool on = fps.style.display == DisplayStyle.None; fps.Show(on); PlayerPrefs.SetInt("fps", on ? 1 : 0); }
        public void Click() => Sound.Ui("ui/click", .4f);

        // ---- preparation -----------------------------------------------------------------------------------------------

        void OpenCase(int seed, EntityKind? kind) { State = AppState.Briefing; menu.Show(false); brief.Show(true); prep.Open(Case.Make(seed, kind), kind); }
        public void BackToMenu() { brief.Show(false); State = AppState.Menu; BuildMenu(); menu.Show(true); }
        /// <summary>A test encounter: the standard kit, and nothing won or lost carries over to the fund.</summary>
        void Test(EntityKind? kind, int seed) { var c = Case.Make(seed, kind); var s = Setup.Quick(c, Profile.Fresh(), testTeam); s.Verses.Clear(); Send(s, kind, true); }

        /// <summary>Sends the team out. Remembers the setup so the same case can be restarted.</summary>
        public void Send(Setup s, EntityKind? kind, bool test = false)
        {
            testing = test; last = (s.Case.Seed, kind, s.Case.Leads.Select((l, i) => (l, i)).Where(x => x.l.Done).Select(x => x.i).ToList(), s.Team.Select(t => (t.who.Id, t.kit.Where(i => i.Id >= 0).Select(i => i.Id).ToList(), t.kit.Where(i => i.Id < 0).Select(i => i.Kind).ToList())).ToList());
            foreach (var e in new[] { menu, brief, pause, results }) e.Show(false); hudLayer.Clear(); hud = new Hud(this, view, hudLayer); view.Begin(s, hud); hud.Ready(); State = AppState.Mission; view.Refresh();
        }
        Setup Rebuild()
        {
            var (seed, kind, leads, team) = last.Value; var c = Case.Make(seed, kind); foreach (var i in leads) c.Investigate(c.Leads[i]);
            if (testing) { var q = Setup.Quick(c, Profile.Fresh(), team.Count); q.Verses.Clear(); return q; }
            var s = new Setup { Case = c }; s.Verses.AddRange(Profile.Verses); foreach (var (who, items, belt) in team) s.Team.Add((Catalog.Roster[who], items.Select(id => Profile.Items.Find(x => x.Id == id)).Where(x => x != null).Concat(Catalog.Issue(Catalog.Roster[who], belt)).ToList())); return s;
        }

        // ---- pause and results -------------------------------------------------------------------------------------------

        public void Pause()
        {
            if (State != AppState.Mission) return; State = AppState.Paused; pause.Show(true); pause.Clear(); var b = pause.Box("sheet"); b.Text("Paused", "sheet-title"); b.Press("Continue", "big", Resume); b.Press("Restart this case", "big plain", Again); b.Press("Abandon the case", "big plain", () => { Resume(); Abandon(view); }); b.Press("Main menu", "big plain", () => { pause.Show(false); StartCoroutine(Load(null)); }); b.Press("Quit", "big plain", Quit);
            var k = b.Box("keys"); foreach (var (a, t) in new[] { ("Left click", "select, walk, use"), ("Right click", "face a direction"), ("1 to 4, Tab", "choose investigator"), ("W A S D", "move the view"), ("Q E, middle drag", "turn the view"), ("Wheel", "zoom"), ("R F", "storey up, down"), ("T", "flashlight"), ("J", "case journal"), ("Space", "end turn, hurry events"), ("F3", "frame rate") }) { var r = k.Box("row key-row"); r.Text(a, "key"); r.Text(t, "key-text"); } Settings(b);
        }
        void Resume() { pause.Show(false); State = AppState.Mission; }
        void Again() { pause.Show(false); results.Show(false); if (last == null) { StartCoroutine(Load(null)); return; } var s = Rebuild(); StartCoroutine(Load(() => Send(s, last.Value.kind, testing))); }
        public void Abandon(MissionView v) { if (v.M == null || v.M.Over) return; v.M.Abandon(); v.M.Drain(); Finish(v); }
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Finish(MissionView v)
        {
            State = AppState.Results; var m = v.M; results.Show(true); results.Clear(); var o = m.Outcome; var b = results.Box("sheet wide folder"); b.style.backgroundImage = Assets.Texture("paper_sheet");
            int home = m.Hunters.Count(h => h.State != Condition.Lost); bool knew = o == Outcome.Neutralized || m.Identified == m.Case.Truth;
            b.Text(o switch { Outcome.Neutralized => "Case closed", Outcome.Withdrawn => home == m.Hunters.Count ? "Withdrawn, everyone safe" : "Withdrawn", Outcome.Abandoned => "Case abandoned", _ => "Nobody came back" }, "sheet-title");
            b.Text(o switch
            {
                Outcome.Neutralized => $"The {m.Case.Title.Replace("The ", "").ToLowerInvariant()} is only a house again. The county pays its fee.",
                Outcome.Withdrawn => "The team pulled out alive. Whatever is there is still there, and now it knows your faces.",
                Outcome.Abandoned => "The file goes back in the drawer, unfinished.",
                _ => "The van was found at first light with its doors open.",
            }, "sheet-text");
            var (f, t) = m.EvidenceCount; var g = b.Box("facts"); void Fact(string a, string c) { var r = g.Box("row key-row"); r.Text(a, "key"); r.Text(c, "key-text"); }
            Fact("Turns", m.Turn.ToString()); Fact("Evidence read", $"{f} of {t}"); Fact("It was", knew ? Catalog.Def(m.Case.Truth).Name.ToLowerInvariant() : "never established"); Fact("Presence at the end", m.Entity.Neutralized ? "gone" : m.Mood.ToLowerInvariant()); Fact("Case", $"{m.Case.Seed}");

            // rewards: provisional economy; nothing is kept from a case abandoned or lost
            int fee = o == Outcome.Neutralized ? m.Fee : 0, cash = o is Outcome.Neutralized or Outcome.Withdrawn ? m.Cash : 0; var gone = m.Abandoned.ToList(); var kept = o is Outcome.Neutralized or Outcome.Withdrawn ? m.Haul.Where(i => !gone.Contains(i)).ToList() : new List<Item>(); var verses = o is Outcome.Neutralized or Outcome.Withdrawn ? m.NewVerses.ToList() : new List<int>();
            // the county re-issues standard (common) equipment, so a lost case never leaves the team without a countermeasure; rarer pieces are gone
            var lost = gone.Where(i => Profile.Items.Contains(i) && i.Rarity != Rarity.Common).ToList(); var reissued = gone.Count(i => i.Rarity == Rarity.Common);
            if (testing) { fee = cash = 0; kept.Clear(); verses.Clear(); lost.Clear(); reissued = 0; }
            if (!testing) Profile.Funds += fee + cash; foreach (var i in kept) if (!Profile.Items.Contains(i)) { i.Id = Profile.NextId++; Profile.Items.Add(i); } foreach (var vv in verses) if (!Profile.Verses.Contains(vv)) Profile.Verses.Add(vv); foreach (var i in lost) Profile.Items.Remove(i);
            if (!testing) { Profile.Cases++; if (o == Outcome.Neutralized) Profile.Closed++; SaveProfile(); }
            var rw = b.Box("facts"); void Reward(string a, string c, string col = null) { var r = rw.Box("row key-row"); r.Text(a, "key"); var l = r.Text(c, "key-text"); if (col != null && ColorUtility.TryParseHtmlString(col, out var cc)) l.style.color = cc; }
            Reward("County fee", fee > 0 ? $"${fee}" : "none"); if (cash > 0) Reward("Found in the house", $"${cash}"); foreach (var i in kept) Reward("Equipment", i.Name, Catalog.RarityColors[(int)i.Rarity]); foreach (var vv in verses) Reward("Verse", Catalog.Verses[vv].Name); foreach (var i in lost) Reward("Left behind", i.Name, "#A8361E"); if (reissued > 0) Reward("Re-issued by the county", $"{reissued} standard piece{(reissued > 1 ? "s" : "")}"); if (testing) Reward("Test encounter", "nothing carries over"); else Reward("Fund now", $"${Profile.Funds}");
            var row = b.Box("fates"); foreach (var h in m.Hunters) { var c = row.Box(h.State == Condition.Lost ? "fate lost" : "fate"); c.Box("fportrait").style.backgroundImage = Assets.Portrait(h.Who); c.Text(h.Name, "fname"); c.Text(h.State == Condition.Lost ? "Lost" : h.Hp <= 0 ? "Carried out" : h.Hp < m.Cfg.Health ? "Wounded" : "Unhurt", "fstate"); }
            var foot = b.Box("brief-foot"); foot.Press("Next case", "big", () => { results.Show(false); var seed = NewSeed(); StartCoroutine(Load(() => OpenCase(seed, null))); }); foot.Press("Same case again", "big plain", Again); foot.Press("Main menu", "big plain", () => { results.Show(false); StartCoroutine(Load(null)); });
        }

        void Update()
        {
            hud?.Tick(); var k = Keyboard.current; if (k != null) { if (k.f3Key.wasPressedThisFrame) ToggleFps(); if (k.escapeKey.wasPressedThisFrame) { if (hud is { JournalOpen: true }) hud.ToggleJournal(); else if (State == AppState.Mission) Pause(); else if (State == AppState.Paused) Resume(); } }
            frames++; fpsTime += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (fpsTime >= .5f) { fps.text = $"{frames / fpsTime:0} fps  {fpsTime / frames * 1000:0.0} ms  worst {worst * 1000:0.0} ms"; frames = 0; fpsTime = worst = 0; }
        }
        /// <summary>For automated checks: the current mission view, if any.</summary>
        public MissionView View => view;
    }
}

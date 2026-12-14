using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Architects.Game
{
    public enum AppState { Loading, Menu, Briefing, Mission, Paused, Results }

    /// <summary>
    /// Application shell: loading, menu over the live farmhouse, briefing, pause, results and restart.
    /// Command line: -mission starts immediately, -seed N fixes the night, -fps shows diagnostics, -bench S measures S seconds of the mission unlocked, logs the result with a screenshot and quits.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public ViewAssets Assets { get; private set; } public SoundStage Sound { get; private set; } public AppState State { get; private set; } = AppState.Loading;
        VisualElement root, hudLayer, menu, brief, pause, results, loading, bar; Label fps, loadText; MissionView view; Hud hud; int seed; Tool[][] loadout = Mission.DefaultLoadout.Select(t => t.ToArray()).ToArray(); (int h, int s)? held; float fpsTime, worst; int frames; bool direct;
        static readonly string[] Bio = { "Reads the house before entering it. Former surveyor.", "Keeps the perimeter. Brings twice the batteries.", "Photographs what others describe. Sleeps badly.", "Has done this longest. Does not say how long." };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() { var a = ViewAssets.Load(); if (!a) return; var g = new GameObject("App"); DontDestroyOnLoad(g); g.AddComponent<App>().Init(a); }

        void Init(ViewAssets a)
        {
            Assets = a; var args = Environment.GetCommandLineArgs(); direct = args.Contains("-mission"); int i = Array.IndexOf(args, "-seed"); seed = i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int s) ? s : NewSeed(); Sound = SoundStage.Make(a, transform); Sound.Master = PlayerPrefs.GetFloat("volume", .9f); QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1;
            var d = gameObject.AddComponent<UIDocument>(); d.panelSettings = a.Panel; root = d.rootVisualElement; root.styleSheets.Add(a.Style); root.AddToClassList("root"); root.pickingMode = PickingMode.Ignore; hudLayer = root.Box("fill"); menu = root.Box("fill menu"); brief = root.Box("fill brief", PickingMode.Position); pause = root.Box("fill pause", PickingMode.Position); results = root.Box("fill results", PickingMode.Position); loading = root.Box("fill loading", PickingMode.Position); fps = root.Text("", "fps"); fps.Show(args.Contains("-fps") || PlayerPrefs.GetInt("fps", 0) == 1);
            var lg = loading.Box("load-logo"); lg.style.backgroundImage = a.Logo; loadText = loading.Text("Driving out to the farmhouse", "load-text"); bar = loading.Box("load-track").Box("load-bar"); foreach (var e in new[] { menu, brief, pause, results }) e.Show(false); BuildMenu(); int b = Array.IndexOf(args, "-bench"); if (b >= 0 && b + 1 < args.Length && float.TryParse(args[b + 1], out float secs)) { direct = true; StartCoroutine(Bench(secs)); } StartCoroutine(Load(direct));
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
        static int NewSeed() => UnityEngine.Random.Range(100, 10000);

        // ---- loading -------------------------------------------------------------------------------------------------

        IEnumerator Load(bool straightIn)
        {
            State = AppState.Loading; loading.Show(true); loading.style.opacity = 1; bar.style.width = Length.Percent(4); yield return null; hud?.Remove(); hud = null; view = null; Sound.Attach(() => null); Sound.Tension = 0;
            if (SceneManager.GetActiveScene().name != "Farmhouse" || Time.timeSinceLevelLoad > 1) { var op = SceneManager.LoadSceneAsync("Farmhouse"); while (!op.isDone) { bar.style.width = Length.Percent(5 + 80 * Mathf.Clamp01(op.progress / .9f)); yield return null; } }
            bar.style.width = Length.Percent(90); yield return null; var house = FindAnyObjectByType<HouseView>(); var cam = Camera.main; foreach (var l in FindObjectsByType<AudioListener>()) if (l.transform.root != transform) l.enabled = false; var rig = new GameObject("Camera rig").AddComponent<CameraRig>(); rig.Init(cam); view = new GameObject("Mission").AddComponent<MissionView>(); view.Init(this, house, rig);
            rig.Jump(new Vector3(19.5f, 3.2f, 14), -32, 29, 17); rig.Drift(.5f); for (int i = 0; i < 8; i++) { bar.style.width = Length.Percent(91 + i); yield return null; } if (straightIn) StartMission(); else { State = AppState.Menu; menu.Show(true); } for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 1.6f) { loading.style.opacity = t; yield return null; } loading.Show(false);
        }

        // ---- menu and briefing -----------------------------------------------------------------------------------------

        void BuildMenu()
        {
            menu.Clear(); menu.Box("fill shade").style.backgroundImage = Shade(); var left = menu.Box("menu-col"); left.Box("logo").style.backgroundImage = Assets.Logo; left.Text("Case 1: The Farmhouse", "menu-case"); left.Text("A family of four, a table laid for five. They left on foot. Something in the house did not.", "menu-text"); var b = left.Box("menu-buttons"); b.Press("Prepare the team", "big", () => { Click(); Brief(); }); b.Press("Go straight in", "big plain", () => { Click(); StartMission(); }); b.Press("Quit", "big plain", Quit); Settings(left);
        }
        static Texture2D Shade() { var t = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; for (int i = 0; i < 128; i++) t.SetPixel(i, 0, new Color(.016f, .024f, .032f, .93f * Mathf.SmoothStep(1, 0, i / 127f))); t.Apply(); return t; }
        void Settings(VisualElement p)
        {
            var r = p.Box("settings"); r.Text("Volume", "set-label"); var s = new Slider(0, 1) { value = Sound ? Sound.Master : .9f }; s.AddToClassList("vol"); s.RegisterValueChangedCallback(e => { Sound.Master = e.newValue; PlayerPrefs.SetFloat("volume", e.newValue); }); r.Add(s); r.Press("Full screen", "small", () => Screen.fullScreen = !Screen.fullScreen); r.Press("FPS  F3", "small", ToggleFps);
        }
        void ToggleFps() { bool on = fps.style.display == DisplayStyle.None; fps.Show(on); PlayerPrefs.SetInt("fps", on ? 1 : 0); }
        void Click() => Sound.Ui("ui/click", .4f);

        void Brief()
        {
            State = AppState.Briefing; menu.Show(false); brief.Show(true); brief.Clear(); var top = brief.Box("brief-top"); top.Text("The Farmhouse", "brief-title"); top.Text("Find the object it brought into the house, and learn which of salt, iron or flame it cannot stand. Then seat that object in a circle and refuse it, four times over. Leave whenever you need to: nobody has to die here.", "brief-text");
            brief.Text(held == null ? "Everyone carries a flashlight. Select two items to swap them." : "Select the item to swap with.", "brief-hint"); var row = brief.Box("brief-row");
            for (int h = 0; h < 4; h++)
            {
                var c = row.Box("bcard"); c.Box("bportrait").style.backgroundImage = Assets.Portraits[h]; c.Text(new[] { "Ruth", "Tomas", "Ade", "Harald" }[h], "bname"); c.Text(Bio[h], "bbio");
                for (int s = 0; s < 2; s++) { int hh = h, ss = s; var spec = Assets.Config.Spec(loadout[h][s]); var slot = c.Press(null, held == (h, s) ? "slot held" : "slot", () => Swap(hh, ss)); slot.Text(spec.Name + (spec.Charges > 0 ? $"  ×{spec.Charges}" : ""), "slot-name"); slot.Text(spec.Help, "slot-help"); }
            }
            var foot = brief.Box("brief-foot"); foot.Press("Back", "big plain", () => { Click(); held = null; brief.Show(false); menu.Show(true); State = AppState.Menu; }); foot.Text($"Night {seed}", "seed"); foot.Press("Another night", "small", () => { seed = NewSeed(); Click(); Brief(); }); foot.Box("grow"); foot.Press("Enter the property", "big", () => { Click(); StartMission(); });
        }
        void Swap(int h, int s) { Click(); if (held is { } o) { (loadout[o.h][o.s], loadout[h][s]) = (loadout[h][s], loadout[o.h][o.s]); held = null; } else held = (h, s); Brief(); }

        void StartMission()
        {
            foreach (var e in new[] { menu, brief, pause, results }) e.Show(false); hudLayer.Clear(); held = null; hud = new Hud(this, view, hudLayer); view.Begin(loadout, seed, hud); hud.Ready(); State = AppState.Mission; view.Refresh();
        }

        // ---- pause and results -------------------------------------------------------------------------------------------

        public void Pause()
        {
            if (State != AppState.Mission) return; State = AppState.Paused; pause.Show(true); pause.Clear(); var b = pause.Box("sheet"); b.Text("Paused", "sheet-title"); b.Press("Continue", "big", Resume); b.Press("Restart this night", "big plain", () => Again(false)); b.Press("Main menu", "big plain", () => { pause.Show(false); StartCoroutine(Load(false)); }); b.Press("Quit", "big plain", Quit);
            var k = b.Box("keys"); foreach (var (a, t) in new[] { ("Left click", "select, walk, use"), ("Right click", "face a direction"), ("1 to 4, Tab", "choose hunter"), ("W A S D", "move the view"), ("Q E, middle drag", "turn the view"), ("Wheel", "zoom"), ("R F", "storey up, down"), ("T", "flashlight"), ("J", "journal"), ("Space", "end turn, hurry events"), ("F3", "frame rate") }) { var r = k.Box("row key-row"); r.Text(a, "key"); r.Text(t, "key-text"); } Settings(b);
        }
        void Resume() { pause.Show(false); State = AppState.Mission; }
        void Again(bool fresh) { if (fresh) seed = NewSeed(); pause.Show(false); results.Show(false); StartCoroutine(Load(true)); }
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
            State = AppState.Results; var m = v.M; results.Show(true); results.Clear(); var b = results.Box("sheet wide"); bool won = m.Outcome == Outcome.Banished; int home = m.Hunters.Count(h => h.State != Condition.Lost); b.Text(won ? "The Guest has been refused" : m.Outcome == Outcome.Withdrawn ? home == 4 ? "Everyone came home" : "You got out" : "Nobody came home", "sheet-title");
            b.Text(won ? "There are four chairs at the table. The house is only a house." : m.Outcome == Outcome.Withdrawn ? "The lights are still on out there. It still lives in the house." : "The van was found at first light with its doors open.", "sheet-text"); var (f, t) = m.EvidenceCount; var g = b.Box("facts"); void Fact(string a, string c) { var r = g.Box("row key-row"); r.Text(a, "key"); r.Text(c, "key-text"); }
            Fact("Turns", m.Turn.ToString()); Fact("Evidence", $"{f} of {t}"); 
            // the same night can be played again, so only give away what the team worked out
            bool knewObject = won || m.Keepsakes.Any(k => k.Confirmed), knewElement = won || m.Minds.Contains(true); Fact("It had brought", knewObject ? "the " + m.Anchor.Name.ToLowerInvariant() : "never established"); Fact("It could not stand", knewElement ? Mission.ElementName[(int)m.Refuses] : "never established"); if (won) Fact("Its temper", m.Guest.Temper switch { Temper.Patient => "patient", Temper.Restless => "restless", _ => "jealous" }); Fact("Night", seed.ToString());
            var row = b.Box("fates"); foreach (var h in m.Hunters) { var c = row.Box(h.State == Condition.Lost ? "fate lost" : "fate"); c.Box("fportrait").style.backgroundImage = Assets.Portraits[h.Id]; c.Text(h.Name, "fname"); c.Text(h.State == Condition.Lost ? "Lost" : h.Hp <= 0 ? "Carried out" : h.Hp < m.Cfg.Health ? "Wounded" : "Unhurt", "fstate"); }
            var foot = b.Box("brief-foot"); foot.Press("Another night", "big", () => Again(true)); foot.Press("Same night again", "big plain", () => Again(false)); foot.Press("Main menu", "big plain", () => { results.Show(false); seed = NewSeed(); StartCoroutine(Load(false)); });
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

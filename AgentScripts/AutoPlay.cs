// Lets the test bot play the running game through the real presentation. Temp/auto.txt: "<seed> <timescale>". Captures go to Temp/auto/.
using System.IO; using System.Linq; using System.Reflection; using Architects.Game; using Architects.Tactics; using UnityEngine; using UnityEditor;
var a = File.ReadAllText("Temp/auto.txt").Split(' '); const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var app = Object.FindAnyObjectByType<App>(); typeof(App).GetField("seed", F).SetValue(app, int.Parse(a[0])); if (app.State == AppState.Results || app.State == AppState.Mission) { typeof(App).GetMethod("Again", F).Invoke(app, new object[] { false }); await Wait.Until(() => app.State == AppState.Mission); } else typeof(App).GetMethod("StartMission", F).Invoke(app, null); Time.timeScale = float.Parse(a[1]);
var v = app.View; var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var bot = System.Activator.CreateInstance(t, v.M); var act = t.GetMethod("Act", F); var play = typeof(MissionView).GetMethod("Playback", F); var guestF = typeof(MissionView).GetField("guest", F); Directory.CreateDirectory("Temp/auto"); int who = 0, guard = 0, shots = 0, lastTurn = 0, lastVerse = 0; bool shown = false; float due = 0; string tag = "";
EditorApplication.CallbackFunction tick = null; tick = () =>
{
    if (!EditorApplication.isPlaying || !v) { EditorApplication.update -= tick; return; }
    void Snap(string n, float s) { if (due <= 0 && shots < 26) { due = Time.time + s; tag = n; } } var g = (GuestView)guestF.GetValue(v); if (g.Shown != shown) { shown = g.Shown; if (shown) Snap("guest", .75f); } if (v.M.Circle is { } ci && ci.Verses != lastVerse) { lastVerse = ci.Verses; Snap("verse" + ci.Verses, 1.2f); } if (v.M.Turn != lastTurn) { lastTurn = v.M.Turn; if (lastTurn % 3 == 0) Snap("turn", .2f); }
    if (due > 0 && Time.time > due) { due = 0; ScreenCapture.CaptureScreenshot($"Temp/auto/{shots++:00}_t{v.M.Turn}_{tag}.png"); }
    if (app.State == AppState.Results) { ScreenCapture.CaptureScreenshot("Temp/auto/results.png"); Time.timeScale = 1; EditorApplication.update -= tick; File.AppendAllText("Temp/auto/log.txt", $"seed {a[0]}: {v.M.Outcome} turn {v.M.Turn} D{v.M.Disturbance:0}\n"); return; }
    if (v.Busy || v.M.Over || app.State != AppState.Mission) return;
    for (; who < 4; who++, guard = 0) { var h = v.M.Hunters[who]; if (!h.Active || guard++ > 13) continue; v.Select(h, false); if ((bool)act.Invoke(bot, new object[] { h })) { v.StartCoroutine((System.Collections.IEnumerator)play.Invoke(v, null)); return; } } who = 0; guard = 0; v.EndTurn();
};
EditorApplication.update += tick; return "started";

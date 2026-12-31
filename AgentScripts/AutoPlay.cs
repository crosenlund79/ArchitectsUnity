// Lets the test bot play the running game through the real presentation. Temp/auto.txt: "<seed> <timescale> [Entity] [team size] [Aim] [Site] [bound|meeting]". Captures go to Temp/auto/.
using System.IO; using System.Linq; using System.Reflection; using Architects.Game; using Architects.Tactics; using UnityEngine; using UnityEngine.UIElements; using UnityEditor;
var a = File.ReadAllText("Temp/auto.txt").Trim().Split(' '); const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var app = Object.FindAnyObjectByType<App>();
EntityKind? kind = a.Length > 2 && System.Enum.TryParse<EntityKind>(a[2], out var k) ? k : null; if (a.Length > 3) typeof(App).GetField("testTeam", F).SetValue(app, int.Parse(a[3])); void Set(string f, object x) => typeof(App).GetField(f, F).SetValue(app, x); Set("testAim", a.Length > 4 ? System.Enum.Parse<Aim>(a[4]) : Aim.Neutralize);
Set("belongs", a.Length > 6 && a[6] == "bound"); Set("meeting", a.Length > 6 && a[6] == "meeting"); if (a.Length > 6) Set("teaching", true); if (kind is { } taught) Set("lesson", taught);
if (a.Length > 5) { Set("testSite", Architects.World.Sites.Get(a[5])); app.StopAllCoroutines(); typeof(App).GetMethod("Drive", F).Invoke(app, new object[] { kind, int.Parse(a[0]) }); } else typeof(App).GetMethod("Test", F).Invoke(app, new object[] { kind, int.Parse(a[0]) });
await Wait.Until(() => app.State == AppState.Mission && app.View && app.View.M != null && !app.View.Busy); Time.timeScale = float.Parse(a[1]);
var v = app.View; var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var bot = System.Activator.CreateInstance(t, v.M); var act = t.GetMethod("Act", F); var play = typeof(MissionView).GetMethod("Playback", F);
Directory.CreateDirectory("Temp/auto"); int who = 0, guard = 0, shots = 0, lastTurn = 0, lastEv = 0; float due = 0; string tag = "";
var arrive = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q(className: "arrive"); arrive.style.display = DisplayStyle.None; typeof(MissionView).GetMethod("Arrive", F).Invoke(v, null);
EditorApplication.CallbackFunction tick = null; tick = () =>
{
    if (!EditorApplication.isPlaying || !v) { EditorApplication.update -= tick; return; }
    void Snap(string n, float s) { if (due <= 0 && shots < 30) { due = Time.time + s; tag = n; } }
    var m = v.M; for (; lastEv < m.Journal.Count; lastEv++) Snap("j" + m.Journal[lastEv].Title.Split(' ')[0].Replace(":", ""), 1f);
    if (m.Entity.Hostile && tag != "hostile" && shots < 30 && m.Entity.HostileTurns == 0) Snap("hostile", .8f);
    if (m.Turn != lastTurn) { lastTurn = m.Turn; if (lastTurn % 3 == 0) Snap("turn", .2f); }
    if (due > 0 && Time.time > due) { due = 0; ScreenCapture.CaptureScreenshot($"Temp/auto/{shots++:00}_t{m.Turn}_{tag}.png"); }
    if (app.State == AppState.Results) { ScreenCapture.CaptureScreenshot("Temp/auto/results.png"); Time.timeScale = 1; EditorApplication.update -= tick; File.AppendAllText("Temp/auto/log.txt", $"seed {a[0]} {m.Entity.Kind} {m.Case.Site.Key} {m.Primary} team {m.Hunters.Count}: {m.Outcome} turn {m.Turn} presence {m.Aggression:0}\n"); return; }
    if (v.Busy || m.Over || app.State != AppState.Mission) return;
    var order = m.Hunters.OrderBy(x => m.Entity.Hostile && x.Find(m.Entity.Def.Tool) != null ? 1 : 0).ToList(); for (; who < order.Count; who++, guard = 0) { var h = order[who]; if (!h.Active || guard++ > 13) continue; v.Select(h, false); if ((bool)act.Invoke(bot, new object[] { h })) { v.StartCoroutine((System.Collections.IEnumerator)play.Invoke(v, null)); return; } } who = 0; guard = 0; v.EndTurn();
};
EditorApplication.update += tick; return "started " + v.M.Entity.Kind;

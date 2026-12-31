// In Play Mode: plays campaign nights through the real application (map, case file, team, drive, encounter by the test bot, debriefing, station), saving to Temp/campaign so no real save is touched.
// Temp/campaign.txt: "<seed> <nights> <timescale> [meeting]"; meeting lets the weeks pass until the last part of the reading room is open, and starts there. Progress goes to Temp/campaign/log.txt (last line "done"), screenshots next to it.
using System.IO; using System.Linq; using System.Reflection; using Architects.Game; using Architects.Strategy; using Architects.Tactics; using UnityEngine; using UnityEngine.UIElements; using UnityEditor;
var a = File.ReadAllText("Temp/campaign.txt").Trim().Split(' '); const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var app = Object.FindAnyObjectByType<App>(); int nights = int.Parse(a[1]), played = 0; float speed = float.Parse(a[2]);
if (Directory.Exists("Temp/campaign")) Directory.Delete("Temp/campaign", true); Directory.CreateDirectory("Temp/campaign"); void Log(string s) => File.AppendAllText("Temp/campaign/log.txt", s + "\n");
var store = new CampaignStore(Path.GetFullPath("Temp/campaign/saves")); typeof(App).GetProperty("Saves").SetValue(app, store); var ui = Object.FindAnyObjectByType<UIDocument>().rootVisualElement; int shot = 0; void Snap(string n) => ScreenCapture.CaptureScreenshot($"Temp/campaign/{shot++:00}_{n}.png");
bool Click(string text) { var l = ui.Query<TextElement>().ToList().LastOrDefault(t => t.text != null && t.text.StartsWith(text) && Shown(t)); if (l == null) return false; VisualElement e = l; while (e != null && !e.ClassListContains("press")) e = e.parent; if (e == null) e = l.parent; using (var ev = ClickEvent.GetPooled()) { ev.target = e; e.SendEvent(ev); } return true; } bool Shown(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return false; return true; }
typeof(App).GetField("volatileRun", F).SetValue(app, false); app.NewCampaign(int.Parse(a[0])); int day = 0, people = 0; object bot = null; MethodInfo act = null, play = typeof(MissionView).GetMethod("Playback", F); var botType = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); act = botType.GetMethod("Act", F); int who = 0, guard = 0, step = 0; float wait = 0, began = Time.realtimeSinceStartup;
void Weeks()
{
    var t = System.Type.GetType("Architects.Tests.ArchitectTests, Architects.Tests.EditMode"); var c = app.Campaign; void Days(System.Func<bool> until) => t.GetMethod("Days", F | BindingFlags.Static).Invoke(null, new object[] { c, 140, true, until });
    Days(() => c.Unanswered.Any(x => x.Letter == "invitation")); c.Answer(c.Unanswered.First(x => x.Letter == "invitation"), 0); for (int part = 0; part < 3; part++) { Incident i = null; Days(() => (i = c.Live.FirstOrDefault(x => x.Thread == InquiryCatalog.Reading && x.Step == part)) != null); if (part < 2) t.GetMethod("End", F | BindingFlags.Static).Invoke(null, new object[] { c, i, false, false }); }
    foreach (var x in c.Living) { x.Wounds = 0; x.Burden = 0; x.Duty = Duty.Standby; } Architects.World.Layout.Use(Architects.World.Sites.Farmhouse); Log($"day {c.Day}: the reading room is open");
}
EditorApplication.CallbackFunction tick = null; void Stop(string s, bool end = true) { Log(s); if (!end) return; Log("done"); Time.timeScale = 1; EditorApplication.update -= tick; }
tick = () =>
{
    try
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= tick; return; } if (Time.realtimeSinceStartup < wait) return; if (Time.realtimeSinceStartup - began > 540) { Stop("TOO LONG in state " + app.State); return; } var c = app.Campaign; void Next(float s) { step++; wait = Time.realtimeSinceStartup + s; }
        switch (step)
        {
            case 0: if (app.State != AppState.Station) return; if (a.Length > 3 && played == 0) Weeks(); Next(1.2f); return;
            case 1: Snap("station"); if (Click("Continue")) { } Next(.4f); return;
            case 2: { if (played >= nights) { var b = store.Load(CampaignStore.Auto); Stop($"day {c.Day}, saved day {b?.Day}, agents {c.Living.Count()}/{b?.Living.Count()}, exhibits {c.Exhibits.Count}/{b?.Exhibits.Count}, fund {c.Stores.Funds}/{b?.Stores.Funds}", false); day = c.Day; people = c.Living.Count(); app.BackToMenu(); step = 19; wait = Time.realtimeSinceStartup + .5f; return; }
                if (!c.Live.Any() || c.Ready.Count() < 2) { c.Advance(); return; } var used = c.Debriefs.Select(d => c.Find(d.Incident).Site).ToList(); app.Station.Go("operations"); var i = c.Live.OrderByDescending(x => x.Thread == InquiryCatalog.Reading).ThenBy(x => used.Contains(x.Site)).ThenByDescending(x => x.Stage).First(); typeof(Station).GetField("picked", F).SetValue(app.Station, i); typeof(Station).GetMethod("Draw", F).Invoke(app.Station, null); Next(.4f); return; }
            case 3: Snap("map"); Next(.3f); return;
            case 4: if (!Click("Open the file")) { Stop("no file button"); return; } Next(.4f); return;
            case 5: Click("Request:"); Next(.4f); return;
            case 6: Snap("casefile"); Next(.3f); return;
            case 7: if (!Click("Choose the team")) { Stop("no team button"); return; } Next(.4f); return;
            case 8: Snap("team"); Next(.3f); return;
            case 9: if (!Click("Drive out with")) { Stop("cannot drive out"); return; } Next(.5f); return;
            case 10: { var v = app.View; if (app.State != AppState.Mission || !v || v.M == null || v.Busy) return; Log($"night {played + 1}: {v.M.Case.Title} ({v.M.Entity.Kind}), team {v.M.Hunters.Count}, scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}"); Next(1.6f); return; }
            case 11: Snap("arrival"); bot = System.Activator.CreateInstance(botType, app.View.M); ui.Q(className: "arrive").style.display = DisplayStyle.None; typeof(MissionView).GetMethod("Arrive", F).Invoke(app.View, null); who = guard = 0; Time.timeScale = speed; Next(.5f); return;
            case 12: { if (app.State == AppState.Results) { Time.timeScale = 1; Next(.8f); return; } var v = app.View; var m = v.M; if (v.Busy || m.Over || app.State != AppState.Mission) return; if (m.Turn > 60) { Log("   called off after 60 turns: the bot found no way to end it"); app.Abandon(v); return; } for (; who < m.Hunters.Count; who++, guard = 0) { var h = m.Hunters[who]; if (!h.Active || guard++ > 13) continue; v.Select(h, false); if ((bool)act.Invoke(bot, new object[] { h })) { v.StartCoroutine((System.Collections.IEnumerator)play.Invoke(v, null)); return; } } who = 0; guard = 0; v.EndTurn(); return; }
            case 13: { Snap("debrief"); var d = c.Debriefs[^1]; Log($"   {d.Outcome} in {d.Turns} turns, {d.Found}/{d.Total} evidence, fee {d.Fee}, " + string.Join(", ", d.People.Select(p => p.Name + " " + p.State))); Next(.4f); return; }
            case 19: if (app.State != AppState.Menu) return; Next(1.5f); return;
            case 20: Snap("menu"); Next(.3f); return;
            case 21: if (!Click("Continue")) { Stop("no continue"); return; } Next(.5f); return;
            case 22: if (app.State != AppState.Station) return; Log($"continued: day {c.Day} (was {day}), {c.Living.Count()} people (was {people})"); { var i = c.Live.FirstOrDefault(); if (i == null || c.Ready.Count() < 2) { Stop("nothing to abandon"); return; } app.OpenCase(i); Click("Choose the team"); } Next(.5f); return;
            case 23: if (!Click("Drive out with")) { Stop("cannot drive out again"); return; } Next(.5f); return;
            case 24: if (app.State != AppState.Mission || !app.View || app.View.M == null || app.View.Busy) return; typeof(App).GetMethod("Pause", F).Invoke(app, null); Next(.6f); return;
            case 25: Snap("paused"); Next(.3f); return;
            case 26: if (!Click("Call the team back")) { Stop("cannot call back"); return; } Next(1f); return;
            case 27: if (app.State != AppState.Results) return; Snap("calledback"); Next(.4f); return;
            case 28: Click("Back to the station"); Next(1f); return;
            case 29: if (app.State != AppState.Station) return; Next(1.2f); return;
            case 30: Click("Station menu"); Next(.4f); return;
            case 31: Click("Save here"); Next(.4f); return;
            case 32: Snap("stationmenu"); Log($"copies on disk: {store.All().Count}"); Stop("called back: " + c.Debriefs[^1].Outcome + ", day " + c.Day); return;
            case 14: played++; if (!Click("Back to the station")) { Stop("no way back"); return; } step = 0; wait = Time.realtimeSinceStartup + .5f; return;
        }
    }
    catch (System.Exception e) { Stop("EXCEPTION " + e); }
};
EditorApplication.update += tick; return "started";

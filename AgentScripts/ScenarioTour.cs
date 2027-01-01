// In Play Mode: starts the developer scenarios named in Temp/scenarios.txt (all when empty) as the menu does and photographs the station pages in Temp/tour.txt (room[:tab], file, escape). Touches no saves.
using System.IO; using System.Linq; using System.Reflection; using Architects.Game; using Architects.Strategy; using UnityEngine;
var app = Object.FindAnyObjectByType<App>(); var f = BindingFlags.NonPublic | BindingFlags.Instance; Directory.CreateDirectory("Temp/shots"); string R(string p) => File.Exists(p) ? File.ReadAllText(p).Trim() : ""; var want = R("Temp/scenarios.txt").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries); var pages = R("Temp/tour.txt").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries); var log = "";
foreach (var s in CampaignScenarios.All.Where(s => want.Length == 0 || want.Contains(s.Id)))
{
    app.Stage(s); await Wait.Until(() => app.State == AppState.Loading); await Wait.Until(() => app.State == AppState.Station); float t0 = Time.realtimeSinceStartup; await Wait.Until(() => Time.realtimeSinceStartup > t0 + 1.2f); int k = 0;
    async System.Threading.Tasks.Task Shot(string name) { int n = Time.frameCount; await Wait.Until(() => Time.frameCount > n + 6); string file = $"Temp/shots/sc_{s.Id}_{name}.png"; File.Delete(file); ScreenCapture.CaptureScreenshot(file); await Wait.Until(() => File.Exists(file)); }
    await Shot("0open"); app.Station.Escape(); foreach (var p in pages) { k++; var q = p.Split(':'); if (q[0] == "escape") app.Station.Escape(); else if (q[0] == "file") app.Station.ShowFile(app.Campaign.Living.First(), q.Length > 1 ? q[1] : "record"); else app.Station.Open(q[0], null, q.Length > 1 ? q[1] : ""); await Shot(k + p.Replace(":", "_")); } log += $"{s.Id}: {app.Scenario}, day {app.Campaign.Day}, volatile {typeof(App).GetField("volatileRun", f).GetValue(app)}\n";
}
return log;

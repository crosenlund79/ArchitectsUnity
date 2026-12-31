// In Play Mode: a campaign (never saved) three months in, with both correspondents known, photographed. Temp/tour.txt: shots as listening:post, personnel, archive, operations, laboratory, intel, page:<article>; empty for all.
using System.IO; using System.Linq; using System.Reflection; using Architects.Game; using Architects.Strategy; using Architects.Tactics; using UnityEngine;
var app = Object.FindAnyObjectByType<App>(); var f = BindingFlags.NonPublic | BindingFlags.Instance; Directory.CreateDirectory("Temp/shots"); var log = new System.Collections.Generic.List<string>();
if (app.Campaign == null || app.Campaign.Seed != 8 || !app.Campaign.AnyNoticed)
{
    typeof(App).GetField("volatileRun", f).SetValue(app, true); app.NewCampaign(8); await Wait.Until(() => app.State == AppState.Station); var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Architects.Tests.ArchitectTests")).First(x => x != null); var days = t.GetMethod("Days", BindingFlags.NonPublic | BindingFlags.Static);
    days.Invoke(null, new object[] { app.Campaign, 84, true, null }); days.Invoke(null, new object[] { app.Campaign, 40, false, (System.Func<bool>)(() => app.Campaign.Live.Any(i => i.PatronKnown) && app.Campaign.Unanswered.Any()) });
}
var c = app.Campaign; var bound = c.Live.FirstOrDefault(i => i.PatronKnown); log.Add($"day {c.Day}, contacts {string.Join(" ", c.Contacts.Select(x => x.Letter))}, waiting {c.Unanswered.Count()}, bound case {bound?.Truth} {bound?.Site}");
var want = File.Exists("Temp/tour.txt") ? File.ReadAllText("Temp/tour.txt").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries) : new string[0]; if (want.Length == 0) want = new[] { "station", "listening:post", "personnel", "archive", "operations", "laboratory", "intel", "page:correspondents", "page:who-cataloguer", "page:bound-graftedwolf" };
var st = app.Station; var prep = typeof(App).GetField("prep", f).GetValue(app); foreach (var w in want)
{
    var p = w.Split(':'); if (p[0] == "page") app.Read(p[1]); else if (p[0] == "intel") { if (bound == null) continue; app.OpenCase(bound); typeof(Prep).GetMethod("Intelligence", f).Invoke(prep, null); }
    else { if (app.State == AppState.Briefing) app.BackToStation(p[0]); st.Open(p[0], null); if (p[0] == "personnel") { var a = c.Living.OrderByDescending(a => Patrons.All.Sum(x => c.Seen(x, a).Count())).First(); typeof(Station).GetMethod("Turn", f).Invoke(st, new object[] { a }); } if (p.Length == 2) typeof(Station).GetMethod("Tab", f).Invoke(st, new object[] { p[1] }); }
    int n = Time.frameCount; await Wait.Until(() => Time.frameCount > n + 8); string file = $"Temp/shots/ct_{w.Replace(':', '_')}.png"; File.Delete(file); ScreenCapture.CaptureScreenshot(file); await Wait.Until(() => File.Exists(file)); if (p[0] == "page") app.Reader.Close();
}
return string.Join("\n", log);

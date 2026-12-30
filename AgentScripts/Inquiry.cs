// Starts an unsaved campaign in Play Mode in which the investigation named in Temp/play.txt ("nightward 0") has reached the given part. Never touches real saves.
using System.IO; using System.Linq; using System.Reflection; using Architects.Game; using Architects.Strategy; using Architects.Tactics; using UnityEngine;
const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
var app = Object.FindAnyObjectByType<App>(); var a = File.ReadAllText("Temp/play.txt").Trim().Split(' '); int step = a.Length > 1 ? int.Parse(a[1]) : 0; Campaign c = null; Incident i = null;
for (int s = 1; s < 80 && i == null; s++) { c = Campaign.Begin(s); for (int d = 0; d < 12 && i == null; d++) { c.Advance(); i = c.Live.FirstOrDefault(x => x.Thread == a[0]); if (c.Inquiries.Any(q => q.Id != a[0])) break; } }
for (int k = 0; k < step; k++)
{
    i.Established = true; typeof(Campaign).GetMethod("Follow", B).Invoke(c, new object[] { i, true, null }); typeof(Campaign).GetMethod("End", B).Invoke(c, new object[] { i, IncidentState.Followed });
    int id = i.Id; for (int d = 0; d < 25; d++) { foreach (var o in c.Live.Where(x => x.Thread == "").ToList()) if (c.Live.Count() > 1) o.State = IncidentState.Faded; c.Advance(); var n = c.Live.FirstOrDefault(x => x.Thread == a[0] && x.Id != id); if (n != null) { i = n; break; } }
}
typeof(App).GetField("volatileRun", B).SetValue(app, true); typeof(App).GetProperty("Campaign").SetValue(app, c); typeof(App).GetMethod("ToStation", B).Invoke(app, new object[] { null, "operations" }); return $"{i.Site} {i.Truth} part {i.Step + 1}, day {c.Day}, case {c.Live.ToList().IndexOf(i)}, prepared {c.Prepared(i)}";

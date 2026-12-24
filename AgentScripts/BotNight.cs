// The test bot plays many cases in memory and summarises the results. Temp/night.txt: "<first seed> <count> <team sizes, e.g. 234> <entities or All> [notools]" (default 200 8 4 All).
using System.IO; using System.Linq; using System.Text; using Architects.Tactics; using Architects.World; using UnityEditor; using UnityEngine;
var a = File.Exists("Temp/night.txt") ? File.ReadAllText("Temp/night.txt").Trim().Split(' ') : new[] { "200", "8", "4", "All" }; int first = int.Parse(a[0]), n = int.Parse(a[1]); string sizes = a.Length > 2 ? a[2] : "4", which = a.Length > 3 ? a[3] : "All"; bool tools = a.Length < 5;
var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var cfg = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); var map = AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset"); var sb = new StringBuilder();
foreach (EntityKind k in System.Enum.GetValues(typeof(EntityKind))) foreach (char size in sizes)
{
    if (which != "All" && !which.Contains(k.ToString())) continue; int F(object b, string f) => (int)t.GetField(f).GetValue(b);
    var r = Enumerable.Range(first, n).Select(seed => { var m = new Mission(cfg, map, Setup.Quick(Case.Make(seed, k), Profile.Fresh(), size - '0')); var b = System.Activator.CreateInstance(t, m); t.GetField("UseTools").SetValue(b, tools); t.GetMethod("Play").Invoke(b, new object[] { 45 }); return (o: m.Outcome, turn: m.Turn, lost: m.Hunters.Count(h => h.State == Condition.Lost), wounds: F(b, "Wounds"), seized: F(b, "Seized"), freed: F(b, "Freed"), rounds: F(b, "Rounds"), used: F(b, "Tools"), id: m.Identified == k); }).ToList();
    sb.Append($"{k} team {size}: {string.Join(" ", r.GroupBy(x => x.o).Select(g => $"{g.Key} {g.Count()}"))} | turns {r.Average(x => x.turn):0.0} fight rounds {r.Average(x => x.rounds):0.0} lost {r.Average(x => x.lost):0.00} wounds {r.Average(x => x.wounds):0.0} taken {r.Average(x => x.seized):0.00} freed {r.Average(x => x.freed):0.00} tools {r.Average(x => x.used):0.0} identified {r.Count(x => x.id)}\n");
}
return sb.ToString();

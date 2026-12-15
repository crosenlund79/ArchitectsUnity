// The test bot plays many cases of each entity in memory and summarises the results. Temp/night.txt: "<first seed> <count>" (default 200 24).
using System.IO; using System.Linq; using System.Text; using Architects.Tactics; using Architects.World; using UnityEditor; using UnityEngine;
var a = File.Exists("Temp/night.txt") ? File.ReadAllText("Temp/night.txt").Trim().Split(' ') : new[] { "200", "24" }; int first = int.Parse(a[0]), n = int.Parse(a[1]);
var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var cfg = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); var map = AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset"); var sb = new StringBuilder();
foreach (EntityKind k in System.Enum.GetValues(typeof(EntityKind)))
{
    var r = Enumerable.Range(first, n).Select(seed => { var m = new Mission(cfg, map, Setup.Quick(Case.Make(seed, k), Profile.Fresh())); var b = System.Activator.CreateInstance(t, m); t.GetMethod("Play").Invoke(b, new object[] { 45 }); return (o: m.Outcome, turn: m.Turn, lost: m.Hunters.Count(h => h.State == Condition.Lost), wounds: (int)t.GetField("Wounds").GetValue(b), early: m.Entity.Hostile && m.Identified == null); }).ToList();
    sb.Append($"{k}: {string.Join(" ", r.GroupBy(x => x.o).Select(g => $"{g.Key} {g.Count()}"))} | turns {r.Average(x => x.turn):0.0} lost {r.Average(x => x.lost):0.00} wounds {r.Average(x => x.wounds):0.0} struck before identified {r.Count(x => x.early)}\n");
}
return sb.ToString();

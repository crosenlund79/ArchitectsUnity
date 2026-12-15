// Plays one case per entity with the test bot and prints what was learned when. Temp/trace.txt: "<seed> [kind]"
using System.IO; using System.Linq; using System.Text; using Architects.Tactics; using Architects.World; using UnityEditor; using UnityEngine;
var a = File.Exists("Temp/trace.txt") ? File.ReadAllText("Temp/trace.txt").Trim().Split(' ') : new[] { "300" }; int seed = int.Parse(a[0]); var sb = new StringBuilder();
var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var cfg = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); var map = AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset");
foreach (EntityKind k in System.Enum.GetValues(typeof(EntityKind)))
{
    if (a.Length > 1 && a[1] != k.ToString()) continue; var c = Case.Make(seed, k); var m = new Mission(cfg, map, Setup.Quick(c, Profile.Fresh())); var b = System.Activator.CreateInstance(t, m); t.GetMethod("Play").Invoke(b, new object[] { 45 });
    sb.Append($"== {k} seed {seed}: {m.Outcome} turn {m.Turn} occupant {m.Occupant?.Name}/{m.Occupant?.Def.Role} suspects {string.Join(",", c.Suspects)}\n");
    foreach (var j in m.Journal) sb.Append($"  t{j.Turn} {j.Title} @{j.Where}\n");
    foreach (var x in m.AggressionLog.Where(x => x.why != null)) sb.Append($"  agg t{x.turn} {x.delta:+0;-0} {x.why}\n");
}
return sb.ToString();

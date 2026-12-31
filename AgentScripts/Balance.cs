// How the test bot fares against each entity, by team size: wins, turns, wounds. Rules only, no scene. Tools/ucmd.sh eval AgentScripts/Balance.cs
using System; using System.Linq; using System.Collections.Generic; using System.Reflection; using Architects.Tactics; using Architects.World; using UnityEditor;
var cfg = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); var bot = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Architects.Tests.Bot")).First(t => t != null);
var sb = new System.Text.StringBuilder(); var watch = System.Diagnostics.Stopwatch.StartNew();
var only = (EntityKind[])null; foreach (EntityKind k in only ?? (EntityKind[])Enum.GetValues(typeof(EntityKind))) foreach (int team in new[] { 2, 4 })
{
    int won = 0, n = 0, lost = 0, downs = 0, wounds = 0; float turns = 0; var bad = new List<string>();
    foreach (var s in Sites.All) { n++; int seed = 20 + n * 3 + team; var m = new Mission(cfg, AssetDatabase.LoadAssetAtPath<MapData>($"Assets/Architects/Settings/{s.Key}Map.asset"), Setup.Quick(Case.Make(seed, k, s), Profile.Fresh(), team)); var b = Activator.CreateInstance(bot, m); bot.GetMethod("Play").Invoke(b, new object[] { 45 }); if (m.Entity.Neutralized) { won++; turns += m.Turn; } else bad.Add($"{s.Key}/{seed}:{m.Outcome}:{m.Turn}:{(m.Identified == k ? "known" : "?")}:{(m.Entity.Hostile ? "out" : "calm")}"); lost += m.Hunters.Count(h => h.State == Condition.Lost); downs += (int)bot.GetField("Downs").GetValue(b); wounds += (int)bot.GetField("Wounds").GetValue(b); }
    sb.AppendLine($"{k,-12} team {team}: {won}/{n}, {turns / Math.Max(1, won):0.0} turns, {wounds} wounds, {downs} down, {lost} lost. {string.Join(" ", bad)}");
}
Layout.Use(Sites.Farmhouse); return sb + $"{watch.Elapsed.TotalSeconds:0} s";

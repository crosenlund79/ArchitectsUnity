// Checks the compendium: every reference resolves, every linked word leads somewhere, and prints what the glossary does to real texts.
using System.Linq; using Architects.Knowledge; using Architects.Tactics; using Architects.Strategy; using UnityEngine; using UnityEditor;
var cfg = AssetDatabase.FindAssets("t:MissionConfig").Select(g => AssetDatabase.LoadAssetAtPath<MissionConfig>(AssetDatabase.GUIDToAssetPath(g))).First(); var o = new System.Text.StringBuilder();
foreach (var c in new[] { null, Campaign.Begin(7) })
{
    var k = new Compendium(cfg, c); o.AppendLine($"{(c == null ? "general" : "campaign")}: {k.Articles.Count} articles, {k.Unwritten} unwritten"); foreach (var g in k.Articles.GroupBy(a => a.Shelf)) o.AppendLine($"  {g.Key}: {string.Join(", ", g.Select(a => a.Title))}");
    foreach (var a in k.Articles) { foreach (var s in a.See) if (k.Get(s) == null) o.AppendLine($"  DEAD {a.Id} -> {s}"); if (a.Body == null || a.Body.Count == 0) o.AppendLine("  EMPTY " + a.Id); }
}
var kk = new Compendium(cfg); foreach (var t in new[] { "Bring silver, or a .38 that has been loaded with silver.", "It is off balance and restrained: finish it while it is exposed.", "The ghost manifests in one room. Use a capture camera with a ready plate.", "The front door is open and the full moon is up.", "He had a good reading of the room and took a turn around the yard." }) o.AppendLine(kk.Words.Link(t, true)); return o.ToString();

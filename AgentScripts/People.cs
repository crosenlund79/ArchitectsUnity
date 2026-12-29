using System.Linq; using System.Text; using System.Collections.Generic; using Architects.Strategy; using Architects.Tactics; using Architects.World;
// How relations unfold over 150 days in twelve campaigns: nights every fifth day with rotating teams, some shared bench work.
var o = new StringBuilder(); int f = 0, cl = 0, co = 0, cp = 0, q = 0; var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset");
for (int s = 1; s <= 12; s++)
{
    var c = Campaign.Begin(s); while (c.Living.Count() < 9) { c.Stores.Funds = 999; if (c.Candidates.Count > 0) c.Hire(c.Candidates[0]); else c.Advance(); }
    for (int d = 0; d < 150; d++) { if (d % 5 == 0 && c.Live.FirstOrDefault() is { } i) { var t = c.Ready.OrderBy(a => (a.Id * 7 + d) % 11).Take(4).Select(a => (a, new List<Item>(), (ItemKind[])null)).ToList(); if (t.Count > 1) { var m = new Mission(cfg, UnityEditor.AssetDatabase.LoadAssetAtPath<MapData>($"Assets/Architects/Settings/{i.Site}Map.asset"), c.Prepare(i, t)); m.Outcome = Outcome.Withdrawn; c.Settle(m, i); } } c.Advance(); }
    q += c.Agents.Sum(a => a.Memories.Count(m => m.Kind == MemoryKind.Quarrel)) / 2; f += c.Bonds.Count(b => b.Stage == BondStage.Friend); cl += c.Bonds.Count(b => b.Stage == BondStage.Close); co += c.Bonds.Count(b => b.Stage == BondStage.Courting); cp += c.Bonds.Count(b => b.Stage == BondStage.Couple);
    o.AppendLine($"{s}: friends first on {c.Agents.SelectMany(a => a.Memories).Where(m => m.Kind == MemoryKind.Friendship).Select(m => m.Day).DefaultIfEmpty(-1).Min()}; " + string.Join(", ", c.Agents.SelectMany(a => a.Memories.Where(m => m.Kind is MemoryKind.Love or MemoryKind.Home && m.With > a.Id).Select(m => $"{a.First}+{c.Person(m.With).First} {m.Kind} day {m.Day}"))));
    if (s == 1) foreach (var m in c.Moments.TakeLast(5)) o.AppendLine("   " + m.Text);
}
o.AppendLine($"friends {f} close {cl} courting {co} couples {cp} quarrels {q}"); Architects.World.Layout.Use(Architects.World.Sites.Farmhouse); return o.ToString();

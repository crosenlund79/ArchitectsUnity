// Builds the developer scenarios named in Temp/scenarios.txt (all when empty) without a scene and says what state each is in. Touches no saves.
using System.IO; using System.Linq; using System.Text; using Architects.Strategy; using Architects.Tactics; using Architects.World; using UnityEditor;
var cfg = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); var b = new StringBuilder(); var want = File.Exists("Temp/scenarios.txt") ? File.ReadAllText("Temp/scenarios.txt") : "";
foreach (var s in CampaignScenarios.All.Where(s => want.Trim() == "" || want.Contains(s.Id)))
{
    var t = System.Diagnostics.Stopwatch.StartNew(); var r = CampaignScenarios.Make(s.Id, cfg, x => AssetDatabase.LoadAssetAtPath<MapData>($"Assets/Architects/Settings/{x.Key}Map.asset")); var c = r.Campaign;
    b.AppendLine($"{s.Id}: {t.ElapsedMilliseconds} ms, day {c.Day}, ${c.Stores.Funds}, standing {c.Standing}, people {c.Living.Count()} ready {c.Ready.Count()} ranks {string.Join("", c.Living.Select(a => a.Rank))} lost {c.Fallen.Count()}, nights {c.Debriefs.Count}, live {string.Join(" | ", c.Live.Select(i => $"{i.Truth} {i.Site} s{i.Stage} {i.Thread}{i.Step} {i.Patron}"))}");
    b.AppendLine($"   studies {string.Join(",", c.Studies.Where(w => w.Finished).Select(w => w.Id))}; built {string.Join(",", c.Buildings.Where(w => w.Finished).Select(w => w.Id))}; tapes {c.Recordings.Count} unread {c.Unread.Count()} watched {c.Observations.Count} silent {c.Silent} repairs {c.Repairs} desk {c.CanObserve(c.Living.First(), "carrier", Depth.Deep) ?? "ok"} learned {string.Join(",", c.Learned)} list {c.List?.Phase}");
    b.AppendLine($"   letters {string.Join(",", c.Contacts.Select(x => $"{x.Day}:{x.Letter}{(x.Reply < 0 ? "?" : "")}"))}; bonds {c.Bonds.Count(x => x.Stage != 0)}; gear {string.Join(",", c.Stores.Items.Where(x => x.Rarity > 0).Select(x => x.Name))}; case {(r.Case == null ? "-" : $"{r.Case.Truth} {r.Case.Site} {r.Case.Patron} {string.Join("/", c.AimsFor(r.Case))}")}");
}
return b.ToString();

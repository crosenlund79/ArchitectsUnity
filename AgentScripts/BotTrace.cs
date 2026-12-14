using System.Linq; using System.Text; using Architects.Tactics; using Architects.World; using UnityEditor; using UnityEngine;
var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var sb = new StringBuilder();
foreach (int seed in new[]{202,203,204}) { var m = new Mission(MissionConfig.Default(), AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset"), seed); var b = System.Activator.CreateInstance(t, m);
 sb.AppendLine($"== {seed} anchor {m.Anchor.Cell}");
 for (int i=1;i<=18 && !m.Over;i++) { t.GetMethod("Play").Invoke(b, new object[]{i}); 
 sb.AppendLine($"t{m.Turn} D{m.Disturbance:0} {m.Guest.Mode}{m.Guest.Dormant} om{m.Guest.Omen} g{m.Guest.Cell} {m.LightAt(m.Guest.Cell)} bel{m.Guest.Beliefs.Count} | {string.Join(" ", m.Hunters.Select(h=>h.Cell+"a"+h.Ap+"h"+h.Hp+(h.Torch?"T":"")))} | {string.Join(",", m.Events.Where(e=>e.Type is not (Ev.Step or Ev.PlayerTurn or Ev.WorldTurn or Ev.Journal or Ev.GuestStep)).Select(e=>e.Type+(e.Type==Ev.Heard?":"+e.Text:"")))} steps {m.Events.Count(e=>e.Type==Ev.GuestStep)}"); } }
return sb.ToString();

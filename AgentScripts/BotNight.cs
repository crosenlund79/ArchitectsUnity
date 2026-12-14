using System.Linq; using System.Text; using System.Collections.Generic; using Architects.Tactics; using Architects.World; using UnityEditor; using UnityEngine;
var t = System.Type.GetType("Architects.Tests.Bot, Architects.Tests.EditMode"); var sb = new StringBuilder(); var tally = new Dictionary<Outcome,int>(); float turns=0,w=0,d=0,l=0; int n=40;
for (int seed=200; seed<200+n; seed++) {
 var cfg = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); if (!cfg) cfg = MissionConfig.Default();
 var m = new Mission(cfg, AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset"), seed); var b = System.Activator.CreateInstance(t, m);
 t.GetMethod("Play").Invoke(b, new object[]{50}); int wo=(int)t.GetField("Wounds").GetValue(b), dn=(int)t.GetField("Downs").GetValue(b), lo=m.Hunters.Count(h=>h.State==Condition.Lost);
 tally[m.Outcome]=tally.GetValueOrDefault(m.Outcome)+1; turns+=m.Turn; w+=wo; d+=dn; l+=lo; sb.Append($"{m.Outcome.ToString()[0]}{m.Turn}:w{wo}d{dn}l{lo}D{m.Disturbance:0} ");
}
return string.Join(" ",tally)+$" turns {turns/n} wounds {w/n} downs {d/n} lost {l/n}\n"+sb;

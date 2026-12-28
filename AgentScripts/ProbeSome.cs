// Sizes and parts of the models named in Temp/probe.txt, for placing them.
using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
var sb = new StringBuilder();
foreach (var n in System.IO.File.ReadAllText("Temp/probe.txt").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries)) {
  var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Architects/ThirdParty/PolyHaven/Models/{n}/{n}.fbx"); if (!go) { sb.AppendLine(n + " missing"); continue; }
  var i = Object.Instantiate(go); var rs = i.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var names = rs.Length > 1 ? string.Join(";", rs.Select(r => r.name).Take(10)) : ""; Object.DestroyImmediate(i);
  sb.AppendLine($"{n} {b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00} {names}");
}
return sb.ToString();

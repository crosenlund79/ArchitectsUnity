using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
var sb = new StringBuilder();
foreach (var g in AssetDatabase.FindAssets("t:Model", new[]{"Assets/Architects/ThirdParty/PolyHaven/Models","Assets/Architects/ThirdParty/Rocketbox/Avatars"})) {
  var p = AssetDatabase.GUIDToAssetPath(g); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!go) continue;
  var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { sb.AppendLine(p+" NO RENDERERS"); continue; }
  var inst = (GameObject)Object.Instantiate(go); var b = new Bounds(); bool f = true; foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (f) b = r.bounds; else b.Encapsulate(r.bounds); f = false; } Object.DestroyImmediate(inst);
  sb.AppendLine($"{go.name} size {b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00} c {b.center.x:0.0},{b.min.y:0.00},{b.center.z:0.0} r{rs.Length} [{string.Join("|", rs.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name).Distinct())}] {(rs.Length>1?string.Join(";",rs.Select(r=>r.name).Take(9)):"")}");
}
return sb.ToString();

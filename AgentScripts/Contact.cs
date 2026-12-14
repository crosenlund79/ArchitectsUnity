// Renders every fetched model in a lit grid for orientation and quality checks.
using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
var l = new GameObject("sun").AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(45, 30, 0); l.shadows = LightShadows.Soft;
RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.gray * .9f;
var dirs = System.IO.Directory.GetDirectories("Assets/Architects/ThirdParty/PolyHaven/Models").Select(d => System.IO.Path.GetFileName(d)).OrderBy(s => s).ToList();
int n = 0; foreach (var d in dirs) { var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Architects/ThirdParty/PolyHaven/Models/{d}/{d}.fbx"); var i = (GameObject)PrefabUtility.InstantiatePrefab(go);
  var rs = i.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); float s = 1.7f / Mathf.Max(b.size.x, b.size.y, b.size.z); i.transform.localScale *= s;
  i.transform.position = new Vector3(n % 14 * 2.1f, 0, -(n / 14) * 2.3f) - new Vector3(b.center.x, b.min.y, b.center.z) * s; n++; }
var c = new GameObject("cam").AddComponent<Camera>(); c.tag = "MainCamera"; c.orthographic = true; c.orthographicSize = 8.6f; c.transform.rotation = Quaternion.Euler(38, 0, 0); c.transform.position = new Vector3(13.6f, 0, -8) - c.transform.forward * 30; c.backgroundColor = new Color(.3f,.32f,.35f); c.clearFlags = CameraClearFlags.SolidColor;
return string.Join(" ", dirs.Select((x, k) => (k % 14 == 0 ? "\n" : "") + x));

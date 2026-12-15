// Resets Assets/Architects/Settings/MissionConfig.asset to the code defaults (keeps its GUID). Run after changing defaults in MissionConfig.cs.
using Architects.Tactics; using UnityEditor; using UnityEngine;
var c = AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset"); var d = ScriptableObject.CreateInstance<MissionConfig>(); EditorUtility.CopySerialized(d, c); c.name = "MissionConfig"; EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); return $"reset: AP {c.ActionPoints} behaviour {c.BehaviourRange}";

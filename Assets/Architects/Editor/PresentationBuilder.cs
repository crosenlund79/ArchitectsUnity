using System.IO;
using System.Linq;
using Architects.Game;
using Architects.Tactics;
using Architects.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using L = Architects.Editor.ArtLibrary;

namespace Architects.Editor
{
    /// <summary>Animator controllers, portraits, the view asset catalogue, panel settings and the start scene.</summary>
    public static class PresentationBuilder
    {
        const string Out = L.Root + "Generated/";
        static T At<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p);

        [MenuItem("Architects/3 Build Presentation")]
        public static string Build()
        {
            L.EnsureFolder(Out); L.EnsureFolder(L.Root + "Resources"); string path = L.Root + "Resources/ViewAssets.asset"; var v = At<ViewAssets>(path); if (!v) { v = ScriptableObject.CreateInstance<ViewAssets>(); AssetDatabase.CreateAsset(v, path); }
            string cp = L.Root + "Settings/MissionConfig.asset"; v.Config = At<MissionConfig>(cp); if (!v.Config) { v.Config = ScriptableObject.CreateInstance<MissionConfig>(); AssetDatabase.CreateAsset(v.Config, cp); } v.Map = At<MapData>(L.Root + "Settings/FarmhouseMap.asset");
            string[] who = { "Ruth", "Tomas", "Ade", "Harald" }; v.Hunters = who.Select(w => At<GameObject>(L.Avatars + $"{w}/{w}.fbx")).ToArray(); v.Guest = At<GameObject>(L.Avatars + "Guest/Guest.fbx");
            v.MaleMoves = Controller("Male", "m"); v.FemaleMoves = Controller("Female", "f"); v.Fx = Shader.Find("Architects/Fx");
            v.GuestBody = L.Asset(L.Mats + "Characters/TheGuest_body.mat", m => { m.SetTexture("_BaseMap", At<Texture2D>(L.Avatars + "Guest/body_diff.jpg")); m.SetColor("_Tint", new Color(.34f, .35f, .38f)); m.SetFloat("_Blur", 2.5f); }, Shader.Find("Architects/Guest"));
            v.GuestHead = L.Asset(L.Mats + "Characters/TheGuest_head.mat", m => { m.SetTexture("_BaseMap", At<Texture2D>(L.Avatars + "Guest/head_diff.jpg")); m.SetColor("_Tint", new Color(.5f, .48f, .47f)); m.SetFloat("_Blur", 7); m.SetFloat("_Face", .8f); }, Shader.Find("Architects/Guest"));
            v.Props.Clear(); foreach (var p in new[] { "mantel_clock_01", "standing_picture_frame_02", "vintage_oil_lamp", "marble_bust_01", "carved_wooden_elephant", "cassette_player", "alarm_clock_01", "jug_01", "rubber_duck_toy", "small_plastic_torch", "wooden_lantern_01", "medical_box", "vintage_video_camera", "wooden_candlestick", "retro_multimeter" }) v.Props.Add(new ViewAssets.NamedPrefab { Name = p, Prefab = Prop(p) });
            v.Textures = AssetDatabase.FindAssets("t:Texture2D", new[] { L.Gen.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("clapboard") && !p.Contains("wallpaper")).Select(p => new ViewAssets.NamedTexture { Name = Path.GetFileNameWithoutExtension(p), Texture = At<Texture2D>(p) }).ToList();
            string audio = L.Root + "Audio/"; v.Sounds = AssetDatabase.FindAssets("t:AudioClip", new[] { audio.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Select(p => new ViewAssets.NamedClip { Name = p[audio.Length..^Path.GetExtension(p).Length], Clip = At<AudioClip>(p) }).ToList();
            v.Logo = At<Texture2D>(L.Root + "Branding/logo.png"); v.Splash = At<Texture2D>(L.Root + "Branding/splash.png"); v.Style = At<StyleSheet>(L.Root + "UI/Architects.uss"); v.Panel = Panel();
            v.Portraits = who.Select((w, i) => Portrait(v, i, w)).ToArray(); EditorUtility.SetDirty(v); AssetDatabase.SaveAssets(); Quality(); Scenes(); return $"{v.Sounds.Count} sounds, {v.Textures.Count} textures, {v.Props.Count} props";
        }

        static AnimatorController Controller(string name, string s)
        {
            string p = Out + name + ".controller"; AssetDatabase.DeleteAsset(p); var c = AnimatorController.CreateAnimatorControllerAtPath(p); var layers = c.layers; layers[0].iKPass = true; c.layers = layers; var sm = c.layers[0].stateMachine;
            void St(string state, string clip, float speed = 1, bool first = false)
            {
                string f = L.Anims + $"{s}_{clip}.fbx"; if (!File.Exists(f)) f = L.Anims + $"m_{clip}.fbx"; var a = AssetDatabase.LoadAllAssetsAtPath(f).OfType<AnimationClip>().First(x => !x.name.StartsWith("__")); var st = sm.AddState(state); st.motion = a; st.speed = speed; st.iKOnFeet = false; if (first) sm.defaultState = st;
            }
            St("Idle", "idle_neutral_01", 1, true); St("Look", "idle_look_around_01"); St("Nervous", s == "m" ? "idle_nervous_01" : "idle_look_around_01"); St("Walk", "walk_fast_01"); St("Hurt", s == "m" ? "walk_bruised" : "walk_injured"); St("Run", "run_slow_01"); St("Crouch", "crouch_idle"); St("Kneel", "crouch_gestic"); St("Work", "work_mid"); St("Note", "documents_note"); St("Photo", "take_picture", 1.6f); St("Listen", "listen_door"); St("Still", "idle_neutral_03", 0); return c;
        }

        /// <summary>A prop prefab whose origin is its bottom centre.</summary>
        static GameObject Prop(string model)
        {
            var src = At<GameObject>($"{L.Models}{model}/{model}.fbx"); if (!src) return null; var root = new GameObject(model); var o = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); var rs = o.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); o.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            string p = Out + "Prop_" + model + ".prefab"; var prefab = PrefabUtility.SaveAsPrefabAsset(root, p); Object.DestroyImmediate(root); return prefab;
        }

        static PanelSettings Panel()
        {
            string tss = L.Root + "UI/Runtime.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            string p = L.Root + "UI/Panel.asset"; var s = At<PanelSettings>(p); if (!s) { s = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(s, p); } s.themeStyleSheet = At<ThemeStyleSheet>(tss); s.scaleMode = PanelScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2Int(1920, 1080); s.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; s.match = 1; EditorUtility.SetDirty(s); return s;
        }

        static Texture2D Portrait(ViewAssets v, int i, string who)
        {
            string p = Out + $"Portrait_{who}.png"; var scene = EditorSceneManager.NewPreviewScene(); var g = Object.Instantiate(v.Hunters[i]); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene); g.transform.position = new Vector3(0, 0, 0); var an = g.GetComponent<Animator>(); an.runtimeAnimatorController = i == 0 ? v.FemaleMoves : v.MaleMoves; an.Update(0); an.Update(.5f); var head = an.GetBoneTransform(HumanBodyBones.Head).position;
            var cam = new GameObject("cam").AddComponent<Camera>(); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cam.gameObject, scene); cam.scene = scene; cam.transform.position = head + new Vector3(.32f, .06f, 1.05f); cam.transform.LookAt(head + new Vector3(0, .015f, 0)); cam.fieldOfView = 24; cam.nearClipPlane = .05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.02f, .026f, .032f);
            void Li(Vector3 from, Color c, float k) { var l = new GameObject("l").AddComponent<Light>(); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(l.gameObject, scene); l.type = LightType.Directional; l.transform.position = from; l.transform.rotation = Quaternion.LookRotation(-from); l.color = c; l.intensity = k; } Li(new Vector3(1.2f, .9f, .8f), new Color(1, .78f, .55f), 1.7f); Li(new Vector3(-1.4f, .5f, -.6f), new Color(.45f, .62f, 1), 1.6f); Li(new Vector3(-.6f, .2f, 1), new Color(.5f, .6f, .7f), .25f);
            var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(512, 512, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); RenderTexture.active = null; File.WriteAllBytes(p, t.EncodeToPNG()); EditorSceneManager.ClosePreviewScene(scene); AssetDatabase.ImportAsset(p); return At<Texture2D>(p);
        }

        static void Quality()
        {
            var rp = At<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); var so = new SerializedObject(rp); so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096; so.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 1024; so.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue = 512; so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8; so.FindProperty("m_ShadowDistance").floatValue = 70; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rp);
        }

        static void Scenes()
        {
            string start = L.Root + "Scenes/Start.unity"; var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var c = new GameObject("Camera").AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0; c.gameObject.AddComponent<AudioListener>(); EditorSceneManager.SaveScene(s, start);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(start, true), new EditorBuildSettingsScene(FarmhouseBuilder.ScenePath, true) }; EditorSceneManager.OpenScene(FarmhouseBuilder.ScenePath);
        }
    }
}

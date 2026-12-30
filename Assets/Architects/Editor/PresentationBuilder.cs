using System.IO;
using System.Linq;
using Architects.Game;
using Architects.Tactics;
using Architects.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using L = Architects.Editor.ArtLibrary;

namespace Architects.Editor
{
    /// <summary>The tokens, the view asset catalogue, panel settings and the start scene.</summary>
    public static class PresentationBuilder
    {
        const string Out = L.Root + "Generated/";
        static T At<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p);

        [MenuItem("Architects/3 Build Presentation")]
        public static string Build()
        {
            L.EnsureFolder(Out); L.EnsureFolder(L.Root + "Resources"); string path = L.Root + "Resources/ViewAssets.asset"; var v = At<ViewAssets>(path); if (!v) { v = ScriptableObject.CreateInstance<ViewAssets>(); AssetDatabase.CreateAsset(v, path); }
            string cp = L.Root + "Settings/MissionConfig.asset"; v.Config = At<MissionConfig>(cp); if (!v.Config) { v.Config = ScriptableObject.CreateInstance<MissionConfig>(); AssetDatabase.CreateAsset(v.Config, cp); } v.Maps = Sites.All.Select(s => At<MapData>($"{L.Root}Settings/{s.Key}Map.asset")).Where(m => m).ToList();
            v.Tokens = TokenBuilder.Build(Out); v.TokenBase = Surfaces.Flat("TokenBase", new Color(.11f, .075f, .05f), .45f);
            v.Fx = Shader.Find("Architects/Fx"); v.Card = Shader.Find("Architects/Card"); v.FloorText = Shader.Find("Architects/FloorText"); v.Lettering = At<Font>(L.Root + "Fonts/barlow_condensed/BarlowCondensed-SemiBold.ttf");
            v.Props.Clear(); foreach (var p in new[] { "mantel_clock_01", "standing_picture_frame_02", "vintage_oil_lamp", "marble_bust_01", "carved_wooden_elephant", "pocket_watch", "alarm_clock_01", "jug_01", "vintage_lighter", "treasure_chest", "wooden_military_crate", "vintage_suitcase" }) v.Props.Add(new ViewAssets.NamedPrefab { Name = p, Prefab = Prop(p) });
            foreach (var (n, g) in Crafted()) v.Props.Add(new ViewAssets.NamedPrefab { Name = n, Prefab = g });
            v.Textures = AssetDatabase.FindAssets("t:Texture2D", new[] { L.Gen.TrimEnd('/'), L.Root + "Art/Station", L.Root + "Art/Icons" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("clapboard") && !p.Contains("quarry_rock") && !p.Contains("wallpaper")).Select(p => new ViewAssets.NamedTexture { Name = Path.GetFileNameWithoutExtension(p), Texture = At<Texture2D>(p) }).ToList();
            string audio = L.Root + "Audio/"; v.Sounds = AssetDatabase.FindAssets("t:AudioClip", new[] { audio.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).Select(p => new ViewAssets.NamedClip { Name = p[audio.Length..^Path.GetExtension(p).Length], Clip = At<AudioClip>(p) }).ToList();
            v.Logo = At<Texture2D>(L.Root + "Branding/logo.png"); v.Splash = At<Texture2D>(L.Root + "Branding/splash.png"); v.Style = At<StyleSheet>(L.Root + "UI/Architects.uss"); v.Panel = Panel();
            foreach (var g in v.Textures.GroupBy(t => t.Name).Where(g => g.Count() > 1)) Debug.LogWarning($"Two textures are called {g.Key}; only one of them can be shown.");
            EditorUtility.SetDirty(v); AssetDatabase.SaveAssets(); Quality(); Scenes(); return $"{v.Tokens.Count} tokens, {v.Sounds.Count} sounds, {v.Textures.Count} textures, {v.Props.Count} props";
        }

        /// <summary>A prop prefab whose origin is its bottom centre.</summary>
        static GameObject Prop(string model)
        {
            var src = At<GameObject>($"{L.Models}{model}/{model}.fbx"); if (!src) return null; var root = new GameObject(model); var o = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); var rs = o.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); o.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            string p = Out + "Prop_" + model + ".prefab"; var prefab = PrefabUtility.SaveAsPrefabAsset(root, p); Object.DestroyImmediate(root); return prefab;
        }

        /// <summary>Props nobody publishes under a free licence for this period, made from primitives: a coffin, bottled blood, an ash stake, a chrome flashlight.</summary>
        static (string, GameObject)[] Crafted()
        {
            string store = Out + "CraftedMeshes.asset"; AssetDatabase.DeleteAsset(store); var holder = ScriptableObject.CreateInstance<MeshContainer>(); AssetDatabase.CreateAsset(holder, store); MeshKit.Container = holder;
            var dark = Surfaces.Flat("CoffinWood", new Color(.16f, .1f, .07f), .55f); var lining = Surfaces.Flat("CoffinLining", new Color(.36f, .08f, .08f), .2f); var soil = Surfaces.Pile; var glass = Surfaces.Flat("BottleGlass", new Color(.75f, .78f, .76f), .95f); var blood = Surfaces.Flat("Blood", new Color(.22f, .015f, .02f), .85f); var ash = Surfaces.Flat("AshWood", new Color(.62f, .52f, .38f), .35f);
            GameObject Save(string n, MeshKit k) { var g = k.Make(n, null); if (n == "flashlight") foreach (var rr in g.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var prefab = PrefabUtility.SaveAsPrefabAsset(g, Out + "Prop_" + n + ".prefab"); Object.DestroyImmediate(g); return prefab; }
            var c = new MeshKit(); // a six-sided coffin, lid set aside; faces both ways so winding never hides one
            void Q(MeshKit k, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Material m) { k.Quad(p0, p1, p2, p3, m); k.Quad(p3, p2, p1, p0, m); }
            void T(MeshKit k, Vector3 p0, Vector3 p1, Vector3 p2, Material m) { k.Tri(p0, p1, p2, m); k.Tri(p2, p1, p0, m); }
            Vector3[] Hex(float y, float sc) => new[] { new Vector3(-.17f * sc, y, -1.0f * sc), new Vector3(.17f * sc, y, -1.0f * sc), new Vector3(.3f * sc, y, -.55f * sc), new Vector3(.24f * sc, y, 1.0f * sc), new Vector3(-.24f * sc, y, 1.0f * sc), new Vector3(-.3f * sc, y, -.55f * sc) };
            var lo = Hex(0, 1); var hi = Hex(.42f, 1); var inLo = Hex(.06f, .9f); var inHi = Hex(.42f, .9f);
            for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; Q(c, lo[j], hi[j], hi[i], lo[i], dark); Q(c, inLo[i], inHi[i], inHi[j], inLo[j], lining); Q(c, hi[i], hi[j], inHi[j], inHi[i], dark); }
            for (int i = 1; i < 5; i++) { T(c, inLo[0], inLo[i], inLo[i + 1], soil); T(c, lo[0], lo[i], lo[i + 1], dark); }
            c.M = Matrix4x4.TRS(new Vector3(.62f, .02f, .1f), Quaternion.Euler(0, 0, 4), Vector3.one); var lid = Hex(0, 1.02f); var lidT = Hex(.05f, 1.02f); for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; Q(c, lid[j], lidT[j], lidT[i], lid[i], dark); } for (int i = 1; i < 5; i++) T(c, lidT[0], lidT[i], lidT[i + 1], dark);
            var b = new MeshKit(); // milk bottles of blood on a wooden tray
            b.BoxAt(new Vector3(0, .012f, 0), new Vector3(.42f, .024f, .2f), dark); for (int i = 0; i < 4; i++) { var at = new Vector3(-.15f + i * .1f, .024f, (i % 2) * .04f - .02f); b.Lathe(at, blood, 18, new(0, 0), new(.034f, 0), new(.036f, .14f)); b.Lathe(at, glass, 18, new(.038f, 0), new(.04f, .16f), new(.022f, .21f), new(.024f, .24f), new(0, .245f)); }
            var s = new MeshKit(); s.Rod(new Vector3(0, 0, -.22f), new Vector3(0, 0, .14f), .013f, ash, 6); s.M = Matrix4x4.TRS(new Vector3(0, 0, .14f), Quaternion.Euler(90, 0, 0), Vector3.one); s.Lathe(Vector3.zero, ash, 6, new(.013f, 0), new(0, .09f));
            var f = new MeshKit(); f.M = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one); // chrome tube flashlight, lens forward (+Z)
            f.Lathe(new Vector3(0, -.175f, 0), Surfaces.Chrome, 20, new(0, 0), new(.016f, .002f), new(.017f, .11f), new(.022f, .13f), new(.026f, .17f), new(.026f, .19f)); f.Lathe(new Vector3(0, -.175f, 0), Surfaces.Bulb, 20, new(.024f, .19f), new(0, .192f)); f.BoxAt(new Vector3(0, -.1f, .018f), new Vector3(.008f, .03f, .006f), Surfaces.Iron);
            var r = new[] { ("coffin", Save("coffin", c)), ("milk_bottles", Save("milk_bottles", b)), ("stake", Save("stake", s)), ("flashlight", Save("flashlight", f)) }; MeshKit.Container = null; AssetDatabase.SaveAssets(); return r;
        }

        static PanelSettings Panel()
        {
            string tss = L.Root + "UI/Runtime.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            string p = L.Root + "UI/Panel.asset"; var s = At<PanelSettings>(p); if (!s) { s = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(s, p); } s.themeStyleSheet = At<ThemeStyleSheet>(tss); s.scaleMode = PanelScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2Int(1920, 1080); s.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; s.match = 1; EditorUtility.SetDirty(s); return s;
        }

        static void Quality()
        {
            var rp = At<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); var so = new SerializedObject(rp); so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096; so.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 1024; so.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue = 512; so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8; so.FindProperty("m_ShadowDistance").floatValue = 70; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rp);
        }

        static void Scenes()
        {
            string start = L.Root + "Scenes/Start.unity"; var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var c = new GameObject("Camera").AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0; c.gameObject.AddComponent<AudioListener>(); EditorSceneManager.SaveScene(s, start);
            EditorBuildSettings.scenes = Sites.All.Select(x => SiteBuilder.ScenePath(x.Key)).Where(File.Exists).Prepend(start).Select(p => new EditorBuildSettingsScene(p, true)).ToArray(); EditorSceneManager.OpenScene(SiteBuilder.ScenePath("Farmhouse"));
        }
    }
}

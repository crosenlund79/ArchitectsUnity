using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using L = Architects.Editor.ArtLibrary;

namespace Architects.Editor
{
    /// <summary>Builds Assets/Architects/Scenes/&lt;Site&gt;.unity from the site's layout. Re-run after changing the layout or the dressing.</summary>
    public static class SiteBuilder
    {
        public const string Settings = L.Root + "Settings/"; public static string ScenePath(string key) => $"{L.Root}Scenes/{key}.unity"; static string Dir => $"{L.Root}Scenes/{Layout.Site.Key}/";

        [MenuItem("Architects/2 Build Site/Farmhouse")] static void Farmhouse() => Build("Farmhouse");
        [MenuItem("Architects/2 Build Site/Chapel")] static void Chapel() => Build("Chapel");
        [MenuItem("Architects/2 Build Site/Mill")] static void Mill() => Build("Mill");
        [MenuItem("Architects/2 Build Site/Hospital")] static void Hospital() => Build("Hospital");

        [MenuItem("Architects/2 Build Site/Quarry")] static void Quarry() => Build("Quarry");
        [MenuItem("Architects/2 Build Site/Transmitter")] static void Transmitter() => Build("Transmitter");
        [MenuItem("Architects/2 Build Site/Motel")] static void Motel() => Build("Motel");
        [MenuItem("Architects/2 Build Site/Estate")] static void Estate() => Build("Estate");

        public static string Build(string key)
        {
            Layout.Use(Sites.Get(key)); L.EnsureFolder(Dir); L.EnsureFolder(Settings); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string meshes = Dir + "Meshes.asset"; AssetDatabase.DeleteAsset(meshes); var box = ScriptableObject.CreateInstance<MeshContainer>(); AssetDatabase.CreateAsset(box, meshes); MeshKit.Container = box;
            var root = new GameObject(key); var v = root.AddComponent<HouseView>(); Transform T(string n) { var g = new GameObject(n).transform; g.SetParent(root.transform, false); return g; }
            v.Lower = T("Ground floor"); v.Upper = T("Upper floor"); v.Below = T("Below ground"); v.Roof = T("House Roof"); if (key == "Chapel") v.LowRoof = T("Nave Roof"); if (key == "Motel") v.LowRoof = T("Wing Roof"); v.Garage = T("Workshop"); v.GarageRoof = T("Workshop Roof"); v.Grounds = T("Grounds"); v.Trees = T("Woods");
            new HouseShell(v.Lower, v.Upper, v.Below, v.Roof, v.LowRoof, v.Garage, v.GarageRoof).Build(); var dress = new HouseDressing(v.Lower, v.Upper, v.Below, v.Garage, v.Grounds); dress.Furnish(); dress.Lamps(); var land = new Grounds(v.Grounds, v.Trees); land.Terrain(Dir); land.Woods(); land.Yard();
            var solids = new List<HouseDressing.Solid>(dress.Solids); solids.AddRange(land.Solids); int blocked = BakeMap(solids);
            Sky(); Camera(); EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, ScenePath(key)); MeshKit.Container = null; return $"{key}: {blocked} blocked cells, {root.GetComponentsInChildren<Renderer>().Length} renderers";
        }

        static int BakeMap(List<HouseDressing.Solid> solids)
        {
            string path = Settings + Layout.Site.Key + "Map.asset"; var d = AssetDatabase.LoadAssetAtPath<MapData>(path); if (!d) { d = ScriptableObject.CreateInstance<MapData>(); AssetDatabase.CreateAsset(d, path); } d.Flags = new byte[Layout.W * Layout.H * Layout.Levels]; int n = 0;
            for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++)
            {
                float cover = 0, tall = 0; foreach (var s in solids) { if (s.Level != l) continue; float w = Mathf.Min(s.Box.max.x, x + .92f) - Mathf.Max(s.Box.min.x, x + .08f), h = Mathf.Min(s.Box.max.z, z + .92f) - Mathf.Max(s.Box.min.z, z + .08f); if (w <= 0 || h <= 0) continue; cover += w * h / .7f; if (s.Height > 1.7f) tall += w * h / .7f; }
                byte f = 0; if (cover > .34f) { f |= MapData.Blocked; n++; } if (tall > .5f) f |= MapData.Opaque; d.Flags[MapData.Index(x, z, l)] = f;
            }
            foreach (var t in Layout.Site.Stairs) if (t.Foot.L == Layout.Below && t.Mouth != "door")
            {   // the open hatch over the last two steps
                char over = Layout.RoomAt(t.Top.X, t.Top.Z, 0), at = Layout.RoomAt(t.Exit.X, t.Exit.Z, 0); if (over == at || Layout.IsOutdoors(over) && Layout.IsOutdoors(at)) for (int i = 0; i < 2; i++) d.Flags[MapData.Index(t.Top.X - t.Dx * i, t.Top.Z - t.Dz * i, 0)] |= MapData.Blocked;
            }
            // Pockets nobody can stand in: boxed in by furniture. A large number means a room was sealed by mistake.
            var map = new Architects.Tactics.TacticalMap(d); var reach = map.Reach(Layout.Starts[0], 999); int sealedCells = 0; var where = new List<string>();
            for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { var c = new Architects.Tactics.Cell(x, z, l); if (map.Walkable(c) && !map.Outdoors(c) && !reach.Cost.ContainsKey(c)) { d.Flags[MapData.Index(x, z, l)] |= MapData.Blocked; sealedCells++; where.Add($"{Layout.NameOf(c)} {c.X - Layout.HX},{c.Z - Layout.HZ},{c.L}"); } }
            if (sealedCells > 12) Debug.LogError($"{Layout.Site.Key}: {sealedCells} indoor cells are sealed off by furniture: {string.Join("; ", where)}"); n += sealedCells;
            EditorUtility.SetDirty(d); return n;
        }

        static void Sky()
        {
            var moon = new GameObject("Moon").AddComponent<Light>(); moon.type = LightType.Directional; moon.transform.rotation = Quaternion.Euler(48, 38, 0); moon.color = new Color(.56f, .68f, 1); moon.intensity = .95f; moon.shadows = LightShadows.Soft; moon.shadowStrength = .92f; RenderSettings.sun = moon;
            RenderSettings.skybox = L.Asset(L.Mats + "Surfaces/NightSky.mat", m => { m.SetColor("_SkyTint", new Color(.2f, .25f, .38f)); m.SetColor("_GroundColor", new Color(.02f, .025f, .03f)); m.SetFloat("_Exposure", .12f); m.SetFloat("_SunSize", .03f); m.SetFloat("_AtmosphereThickness", .6f); }, Shader.Find("Skybox/Procedural"));
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.165f, .205f, .3f); RenderSettings.ambientEquatorColor = new Color(.105f, .122f, .165f); RenderSettings.ambientGroundColor = new Color(.062f, .058f, .066f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = .35f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(.03f, .042f, .062f); RenderSettings.fogDensity = .011f;
            string p = Settings + "FarmhouseVolume.asset"; var made = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p); if (made) { var shared = new GameObject("Volume").AddComponent<Volume>(); shared.isGlobal = true; shared.sharedProfile = made; return; }   // one night for every site
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, p);
            T Add<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
            var tone = Add<Tonemapping>(); tone.mode.value = TonemappingMode.ACES; var bloom = Add<Bloom>(); bloom.threshold.value = 1; bloom.intensity.value = .55f; bloom.scatter.value = .72f; bloom.tint.value = new Color(1, .95f, .88f); var col = Add<ColorAdjustments>(); col.postExposure.value = .85f; col.contrast.value = 12; col.saturation.value = -12; col.colorFilter.value = Color.white; col.hueShift.value = 0;
            var vig = Add<Vignette>(); vig.intensity.value = .27f; vig.smoothness.value = .5f; var grain = Add<FilmGrain>(); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = .22f; grain.response.value = .8f; var split = Add<SplitToning>(); split.shadows.value = new Color(.42f, .48f, .6f); split.highlights.value = new Color(.56f, .52f, .46f); split.balance.value = -10;
            var vol = new GameObject("Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;
        }
        static void Camera()
        {
            var g = new GameObject("Main Camera") { tag = "MainCamera" }; var c = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); c.fieldOfView = 34; c.nearClipPlane = .3f; c.farClipPlane = 180; c.clearFlags = CameraClearFlags.Skybox; var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.TemporalAntiAliasing; u.dithering = true; g.transform.position = new Vector3(5, 24, -6); g.transform.LookAt(new Vector3(21.5f, 2, 20));
        }
    }
}

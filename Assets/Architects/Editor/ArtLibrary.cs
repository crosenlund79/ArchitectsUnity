using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Architects.Editor
{
    /// <summary>Creates URP materials for fetched art and remaps them onto the imported models.</summary>
    public static class ArtLibrary
    {
        public const string Root = "Assets/Architects/";
        public const string Models = Root + "ThirdParty/PolyHaven/Models/", Tex = Root + "ThirdParty/PolyHaven/Textures/", Foliage = Root + "ThirdParty/PolyHaven/Foliage/";
        public const string Avatars = Root + "ThirdParty/Rocketbox/Avatars/", Anims = Root + "ThirdParty/Rocketbox/Animations/", Gen = Root + "Art/Generated/", Mats = Root + "Materials/";
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        static readonly HashSet<string> folders = new();   // IsValidFolder cannot see folders created inside an asset-editing batch
        public static void EnsureFolder(string path)
        {
            path = path.TrimEnd('/');
            if (!folders.Add(path) || AssetDatabase.IsValidFolder(path) || Directory.Exists(path)) return;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }

        static readonly Dictionary<string, Material> made = new();   // CreateAsset is invisible to LoadAssetAtPath while a batch is open

        public static Material Asset(string path, System.Action<Material> setup, Shader shader = null)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            if (made.TryGetValue(path, out var done) && done) return done;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader ? shader : Lit); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shader ? shader : Lit;
            setup(m); EditorUtility.SetDirty(m); made[path] = m;
            return m;
        }

        static Texture2D T(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);

        public static void Maps(Material m, string prefix, float smooth = 1f, float bump = 1f)
        {
            bool cut = !File.Exists(prefix + "_diff.jpg");
            m.SetTexture("_BaseMap", T(prefix + (cut ? "_diff.png" : "_diff.jpg")));
            var n = T(prefix + "_nor.jpg");
            m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); CoreUtils.SetKeyword(m, "_NORMALMAP", n);
            var k = T(prefix + "_mask.png");
            m.SetTexture("_MetallicGlossMap", k); m.SetTexture("_OcclusionMap", k); m.SetFloat("_Smoothness", k ? smooth : .3f); m.SetFloat("_OcclusionStrength", k ? 1 : 0);
            CoreUtils.SetKeyword(m, "_METALLICSPECGLOSSMAP", k); CoreUtils.SetKeyword(m, "_OCCLUSIONMAP", k);
            if (cut) Cutout(m);
            m.enableInstancing = true;
        }

        public static void Cutout(Material m, float cutoff = .4f, bool twoSided = true)
        {
            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", cutoff); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout");
            if (twoSided) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
        }

        public static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent; m.SetOverrideTag("RenderType", "Transparent"); m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
        }

        public static Material Glass => Asset(Mats + "Glass.mat", m => { m.SetColor("_BaseColor", new Color(.55f, .62f, .62f, .16f)); m.SetFloat("_Smoothness", .93f); Transparent(m); });

        [MenuItem("Architects/1 Build Art Library")]
        public static void Run()
        {
            made.Clear(); EnsureFolder(Mats + "Props"); EnsureFolder(Mats + "Characters"); EnsureFolder(Mats + "Surfaces");
            AssetDatabase.StartAssetEditing();
            var todo = new List<(string path, Dictionary<string, Material> map)>();
            try
            {
                foreach (var dir in Directory.GetDirectories(Models).Select(d => d.Replace('\\', '/')))
                {
                    string model = Path.GetFileName(dir), fbx = $"{dir}/{model}.fbx";
                    if (!File.Exists(fbx)) continue;
                    var sets = Directory.GetFiles(dir, "*_diff.*").Where(f => !f.EndsWith(".meta")).Select(f => Path.GetFileNameWithoutExtension(f)[..^5]).OrderByDescending(s => s.Length).ToList();
                    todo.Add((fbx, Remap(fbx, dir + "/", sets)));
                }
                foreach (var who in new[] { "Ruth", "Tomas", "Ade", "Harald", "Margaret", "Evelyn", "Guest", "Farmer", "Housewife", "Girl", "Nora", "Clara", "Wilma", "Colm", "Jack", "Otto" })
                {
                    string d = Avatars + who + "/", fbx = d + who + ".fbx"; var map = new Dictionary<string, Material>();
                    foreach (var name in SlotNames(fbx))
                    {
                        string part = name.Split('_').Last();
                        map[name] = Asset(Mats + $"Characters/{who}_{part}.mat", m => { Maps(m, d + part, .8f); if (part == "opacity") { m.SetFloat("_Smoothness", .25f); Cutout(m, .35f); } if (part == "glasses") { m.SetFloat("_Smoothness", .85f); Cutout(m, .3f); } });
                    }
                    todo.Add((fbx, map));
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var (path, map) in todo)
                {
                    var mi = (ModelImporter)AssetImporter.GetAtPath(path); var now = mi.GetExternalObjectMap(); bool dirty = false;
                    foreach (var kv in map) { var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key); if (now.TryGetValue(id, out var cur) && cur == kv.Value) continue; mi.RemoveRemap(id); mi.AddRemap(id, kv.Value); dirty = true; }
                    if (dirty) mi.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        /// <summary>Material slots of a model. Slots that are already remapped no longer appear as sub-assets, so ask the importer as well.</summary>
        static List<string> SlotNames(string fbx) => AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(m => m.name).Concat(AssetImporter.GetAtPath(fbx).GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToList();

        static Dictionary<string, Material> Remap(string fbx, string dir, List<string> sets)
        {
            var map = new Dictionary<string, Material>();
            foreach (var name in SlotNames(fbx))
            {
                string n = name, set = sets.FirstOrDefault(s => s == n) ?? (n.Contains("glass") ? null : sets.FirstOrDefault(s => n.StartsWith(s)) ?? sets.FirstOrDefault(s => s.StartsWith(n)) ?? sets.LastOrDefault());
                if (set == null || set.EndsWith("glass")) { map[n] = Glass; continue; }
                map[n] = Asset(Mats + $"Props/{set}.mat", m => Maps(m, dir + set));
            }
            return map;
        }
    }
}

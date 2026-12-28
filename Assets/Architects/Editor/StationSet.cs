using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Architects.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using L = Architects.Editor.ArtLibrary;
using Object = UnityEngine.Object;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>
    /// A stage set of The Old Station, only ever photographed: seven furnished rooms in a cutaway building. The renders go to Temp/station, where Tools/station_art.py
    /// paints the illustrations of the headquarters from them. Nothing of the set ships with the game.
    /// </summary>
    public static class StationSet
    {
        const string Out = "Temp/station/"; const float H = 3.3f, D = 5, Floor = 3.55f;
        /// <summary>Name, left edge, floor height and width of every room, seen from the street.</summary>
        static readonly (string n, float x, float y, float w)[] Rooms = { ("workshop", 0, 0, 8.4f), ("infirmary", 8.65f, 0, 6.6f), ("personnel", 15.5f, 0, 6.6f), ("operations", 0, Floor, 8.4f), ("archive", 8.65f, Floor, 6.6f), ("laboratory", 15.5f, Floor, 6.6f), ("listening", 1.6f, Floor * 2, 5.4f) };
        static Transform room; static readonly Dictionary<string, List<Light>> lights = new(); static List<Light> lit; static Camera cam;

        public static string Render()
        {
            Directory.CreateDirectory(Out); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); MeshKit.Container = null; lights.Clear();
            try { Light0(); foreach (var r in Rooms) Build(r.n, r.x, r.y, r.w); Building(); Shoot(); } finally { EditorSceneManager.OpenScene(SiteBuilder.ScenePath("Farmhouse")); }
            return "rendered " + Rooms.Length;
        }

        // ---- helpers: coordinates are metres inside the room, x from the left wall, z from the open front to the back wall -----------------

        static GameObject P(string model, float x, float y, float z, float yaw = 180, float s = 1, string only = null, string without = null, float tilt = 0, bool hang = false)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{L.Models}{model}/{model}.fbx"); if (!src) { Debug.LogWarning("Missing model " + model); return new GameObject(model); } var h = new GameObject(model); var o = Object.Instantiate(src, h.transform);
            foreach (var r in o.GetComponentsInChildren<Renderer>().ToList()) if (only != null && !only.Split('|').Any(r.name.Contains) || without != null && without.Split('|').Any(r.name.Contains) || r.name.Contains("_LOD") && !r.name.EndsWith("LOD0")) Object.DestroyImmediate(r.gameObject);
            o.transform.localScale *= s; var rs = o.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); o.transform.position -= new Vector3(b.center.x, hang ? b.max.y : b.min.y, b.center.z); h.transform.SetParent(room, false); h.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt, 0, 0)); return h;
        }
        static void K(Action<MeshKit> f, float x = 0, float y = 0, float z = 0, float yaw = 0, bool shadow = true) { var k = new MeshKit(); f(k); var g = k.Make("kit", room); g.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); if (!shadow) g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        static void Box(float x, float y, float z, float w, float h, float d, Material m, float yaw = 0) => K(k => k.BoxAt(new Vector3(0, h / 2, 0), new Vector3(w, h, d), m), x, y, z, yaw);
        static Material Dusk => S.Emissive("DuskHouses", new Color(.02f, .025f, .035f), new Color(.012f, .016f, .026f), 0);
        static readonly Dictionary<string, Material> prints = new();
        static Material Print(string path) { if (prints.TryGetValue(path, out var m) && m) return m; m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path)); m.SetFloat("_Smoothness", .1f); m.SetFloat("_Cull", 0); return prints[path] = m; }
        static void Sheet(string path, float x, float y, float z, float w, float h, float yaw = 0, float roll = 0, bool flat = false) { var k = new MeshKit(); k.Card(Vector3.zero, Vector3.right * w / 2, Vector3.up * h / 2, Print(path)); var g = k.Make("sheet", room); g.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), flat ? Quaternion.Euler(90, yaw, 0) : Quaternion.Euler(0, yaw, roll)); }
        const string St = L.Root + "Art/Station/", Tk = L.Root + "Art/Tokens/", Gn = L.Gen;
        static void Lamp(float x, float y, float z, float power, float range, Color? c = null, bool shadow = true) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(room, false); l.transform.localPosition = new Vector3(x, y, z); l.type = LightType.Point; l.color = c ?? new Color(1, .72f, .42f); l.intensity = power; l.range = range; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; lit.Add(l); }
        /// <summary>An enamelled shade on a rod, with its light.</summary>
        static void Pendant(float x, float z, float drop, float power = 9, float range = 7) { K(k => { k.Rod(new(0, 0, 0), new(0, drop, 0), .008f, S.Iron); k.Lathe(new(0, -.16f, 0), S.CabinetPaint, 28, new(.24f, 0), new(.2f, .06f), new(.06f, .15f), new(.03f, .2f)); k.Lathe(new(0, -.161f, 0), S.Enamel, 28, new(.03f, .19f), new(.06f, .14f), new(.235f, 0)); k.Lathe(new(0, -.12f, 0), S.Bulb, 14, new(0, 0), new(.035f, .03f), new(.03f, .08f)); }, x, H - drop, z, 0, false); Lamp(x, H - drop - .24f, z, power, range); }
        /// <summary>A banker's lamp for a desk.</summary>
        static void DeskLamp(float x, float y, float z, float yaw = 0, float power = 2.2f) { K(k => { k.Lathe(Vector3.zero, S.Brass, 24, new(0, 0), new(.08f, 0), new(.075f, .018f), new(.012f, .03f), new(.012f, .30f)); k.Soft(new Vector3(0, .33f, 0), new Vector3(.27f, .075f, .12f), .03f, S.CabinetPaint); k.BoxAt(new Vector3(0, .291f, 0), new Vector3(.22f, .004f, .08f), S.Bulb); }, x, y, z, yaw); Lamp(x, y + .25f, z - .05f, power, 3.2f, new Color(1, .76f, .46f), false); }
        static void Window(float x, float y, float w, float h) { K(k => { k.BoxAt(new(0, 0, .03f), new(w, h, .02f), S.DarkGlass); foreach (var (a, b, c, d) in new[] { (-w / 2, 0f, .07f, h + .07f), (w / 2, 0f, .07f, h + .07f), (0f, h / 2, w, .07f), (0f, -h / 2, w + .14f, .09f), (0f, 0f, w, .035f), (0f, 0f, .035f, h) }) k.BoxAt(new(a, b, 0), new(c, d, .09f), S.Trim); }, x, y, D - .05f); Lamp(x, y, D - .7f, 1.1f, 4.5f, new Color(.42f, .56f, .9f), false); }
        /// <summary>A cabinet of dials, knobs and pilot lamps.</summary>
        static void Rack(float x, float y, float z, float w, float h, float yaw, int seed, bool scope = false) => K(k =>
        {
            var r = new System.Random(seed); float d = .42f; k.Soft(new(0, h / 2, 0), new(w, h, d), .02f, S.CabinetPaint); int rows = Mathf.Max(1, Mathf.RoundToInt(h / .3f)); float rh = h / rows; var glow = S.Emissive("PilotAmber", new Color(1, .6f, .2f), new Color(5, 2.2f, .5f), .5f); var dial = S.Emissive("DialFace", new Color(.9f, .82f, .6f), new Color(1.3f, .95f, .5f), .4f); var green = S.Emissive("ScopeGreen", new Color(.1f, .5f, .25f), new Color(.25f, 2.6f, .9f), .7f);
            for (int i = 0; i < rows; i++)
            {
                float cy = rh * (i + .5f), f = -d / 2 - .001f; k.BoxAt(new(0, cy, f), new(w - .05f, rh - .03f, .012f), i % 2 == 0 ? S.Iron : S.VanPaint); void Disc(float px, float py, float rad, float t, Material m) { var o = k.M; k.M = Matrix4x4.TRS(new Vector3(px, py, f - .004f), Quaternion.Euler(-90, 0, 0), Vector3.one); k.Lathe(Vector3.zero, m, 22, new(0, t), new(rad * .9f, t), new(rad, 0)); k.M = o; }
                if (scope && i == rows - 1) { Disc(-w * .2f, cy, rh * .40f, .012f, S.Chrome); Disc(-w * .2f, cy, rh * .33f, .02f, green); for (int j = 0; j < 4; j++) Disc(w * .2f + (j % 2) * .09f, cy + (j / 2 - .5f) * .1f, .022f, .03f, S.Rubber); continue; }
                int n = Mathf.Max(2, Mathf.RoundToInt(w / .16f)); for (int j = 0; j < n; j++) { float px = (j + .5f) / n * (w - .08f) - w / 2 + .04f; int t = r.Next(5); if (t == 0) { k.BoxAt(new(px, cy, f - .012f), new(.115f, rh * .5f, .02f), S.Iron); k.BoxAt(new(px, cy + .005f, f - .024f), new(.095f, rh * .36f, .004f), dial); k.BoxAt(new(px + .01f * (r.Next(5) - 2), cy - .005f, f - .028f), new(.003f, rh * .3f, .002f), S.Rubber); } else if (t < 3) { Disc(px, cy, .032f, .03f, S.Rubber); Disc(px, cy + rh * .27f, .008f, .014f, r.Next(3) == 0 ? glow : S.Chrome); } else { Disc(px, cy + rh * .16f, .018f, .025f, S.Chrome); Disc(px, cy - rh * .16f, .018f, .025f, S.Chrome); } }
            }
        }, x, y, z, yaw);
        static void Reels(float x, float y, float z, float yaw) => K(k =>
        {
            k.Soft(new(0, .25f, 0), new(.62f, .5f, .24f), .02f, S.VanPaint); k.BoxAt(new(0, .1f, -.125f), new(.56f, .1f, .012f), S.Chrome);
            foreach (int s in new[] { -1, 1 }) { var o = k.M; k.M = Matrix4x4.TRS(new Vector3(.15f * s, .32f, -.125f), Quaternion.Euler(-90, 0, 0), Vector3.one); k.Lathe(Vector3.zero, S.Chrome, 30, new(0, .03f), new(.022f, .03f), new(.025f, .012f), new(.13f, .012f), new(.13f, .006f)); k.Lathe(Vector3.zero, S.Leather, 30, new(.04f, .026f), new(s > 0 ? .11f : .075f, .026f), new(s > 0 ? .11f : .075f, .0f)); k.M = o; }
            for (int i = 0; i < 5; i++) k.BoxAt(new(-.18f + i * .09f, .1f, -.137f), new(.05f, .045f, .02f), S.Rubber);
        }, x, y, z, yaw);
        static void Table(float x, float z, float w, float d, float h = .8f, float yaw = 0, Material top = null) => K(k => { k.Soft(new(0, h - .02f, 0), new(w, .045f, d), .01f, top ? top : S.Counter); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.BoxAt(new(a * (w / 2 - .06f), h / 2 - .02f, b * (d / 2 - .06f)), new(.06f, h - .04f, .06f), S.Walnut); k.BoxAt(new(0, h - .09f, 0), new(w - .12f, .09f, d - .12f), S.Walnut); }, x, 0, z, yaw);
        static void Books(float x, float y, float z, float w, int seed) => K(k => { var r = new System.Random(seed); var m = new[] { S.Leather, S.VanPaint, S.CabinetPaint, S.Walnut, S.Iron, S.VanStripe }; for (float p = 0; p < w;) { float t = .025f + (float)r.NextDouble() * .035f, h = .2f + (float)r.NextDouble() * .09f; k.BoxAt(new(p + t / 2, h / 2, 0), new(t * .94f, h, .19f), m[r.Next(m.Length)]); p += t; } }, x, y, z);
        static void Phone(float x, float y, float z, float yaw) => K(k => { k.Moulded(Vector3.zero, S.Rubber, new Vector2(.11f, .1f), 3, 20, new(0, 0), new(1, 0), new(.95f, .04f), new(.55f, .095f), new(0, .1f)); k.Soft(new(0, .135f, .01f), new(.24f, .035f, .045f), .015f, S.Rubber); k.Soft(new(-.1f, .115f, .01f), new(.05f, .05f, .055f), .015f, S.Rubber); k.Soft(new(.1f, .115f, .01f), new(.05f, .05f, .055f), .015f, S.Rubber); var o = k.M; k.M = Matrix4x4.TRS(new Vector3(0, .062f, -.062f), Quaternion.Euler(-48, 0, 0), Vector3.one); k.Lathe(Vector3.zero, S.Chrome, 20, new(0, .008f), new(.034f, .008f), new(.036f, 0)); k.M = o; }, x, y, z, yaw);

        // ---- the building --------------------------------------------------------------------------------------------------------------------

        static void Build(string n, float x, float y, float w)
        {
            room = new GameObject(n).transform; room.position = new Vector3(x, y, 0); lights[n] = lit = new();
            var (wall, dado, floor) = n switch { "workshop" => (S.Brick, S.Brick, S.Concrete), "infirmary" => (S.Plaster, S.BathTile, S.Lino), "personnel" => (S.KitchenWall, S.Walnut, S.WoodFloor), "operations" => (S.Plaster, S.Walnut, S.Parquet), "archive" => (S.Plaster, S.DarkTrim, S.WoodFloor), "laboratory" => (S.KitchenWall, S.BathTile, S.Lino), _ => (S.DarkTrim, S.DarkTrim, S.Parquet) };
            K(k =>
            {
                k.Quad(new(0, 0, D), new(0, H, D), new(w, H, D), new(w, 0, D), wall); k.Quad(new(0, 0, 0), new(0, H, 0), new(0, H, D), new(0, 0, D), wall); k.Quad(new(w, 0, D), new(w, H, D), new(w, H, 0), new(w, 0, 0), wall); k.Quad(new(0, 0, 0), new(0, 0, D), new(w, 0, D), new(w, 0, 0), floor); k.Quad(new(0, H, D), new(0, H, 0), new(w, H, 0), new(w, H, D), S.Ceiling);
                if (dado != wall) { float dh = n is "infirmary" or "laboratory" ? 1.5f : 1.05f; k.BoxAt(new(w / 2, dh / 2, D - .015f), new(w, dh, .03f), dado); k.BoxAt(new(.015f, dh / 2, D / 2), new(.03f, dh, D), dado); k.BoxAt(new(w - .015f, dh / 2, D / 2), new(.03f, dh, D), dado); k.BoxAt(new(w / 2, dh, D - .03f), new(w, .05f, .06f), S.Trim); k.BoxAt(new(.03f, dh, D / 2), new(.06f, .05f, D), S.Trim); k.BoxAt(new(w - .03f, dh, D / 2), new(.06f, .05f, D), S.Trim); }
                k.BoxAt(new(w / 2, H - .06f, D - .04f), new(w, .12f, .08f), S.Trim);
            });
            switch (n) { case "workshop": Workshop(w); break; case "infirmary": Infirmary(w); break; case "personnel": Personnel(w); break; case "operations": Operations(w); break; case "archive": Archive(w); break; case "laboratory": Laboratory(w); break; default: Listening(w); break; }
        }

        static void Operations(float w)
        {
            K(k => { k.BoxAt(new(0, 0, 0), new(2.75f, 2.02f, .05f), S.Walnut); }, 3.3f, 2.0f, D - .05f); Sheet(St + "county_map.jpg", 3.3f, 2.0f, D - .082f, 2.6f, 1.88f); K(k => k.BoxAt(Vector3.zero, new(1.75f, 1.25f, .05f), S.Walnut), 5.95f, 2.05f, D - .05f); Sheet(St + "cork.jpg", 5.95f, 2.05f, D - .082f, 1.64f, 1.14f);
            var ph = new[] { "photo_Writing", "photo_ClawMarks", "photo_GraveSoil", "photo_Photograph", "photo_Emf" }; for (int i = 0; i < 5; i++) Sheet(St + ph[i] + ".jpg", 5.4f + (i % 3) * .5f, 2.3f - (i / 3) * .48f + (i % 2) * .06f, D - .09f, .36f, .27f, 0, i * 7 - 12);
            Window(.95f, 1.95f, 1.0f, 1.5f); P("wall_clock", 7.5f, 2.35f, D - .06f); P("metal_office_desk", 1.35f, 0, 3.7f, 180); DeskLamp(.8f, .79f, 3.8f); Phone(1.6f, .79f, 3.65f, 10); P("binder_notebook", 1.3f, .79f, 3.5f, 170); P("SchoolChair_01", 1.5f, 0, 2.75f, 20); P("vintage_radio_transceiver", 2.1f, .79f, 3.85f, 180);
            Table(4.4f, 2.55f, 2.7f, 1.35f, .84f); Sheet(St + "county_map.jpg", 4.35f, .848f, 2.6f, 1.45f, 1.05f, 8, 0, true); Phone(5.45f, .84f, 2.75f, -20); P("clipboard", 5.3f, .84f, 2.25f, 25); P("vintage_binocular", 3.35f, .84f, 2.3f, 40); P("tea_set_01", 3.5f, .84f, 2.95f, 10, .8f, "cup_small|saucer"); P("office_notepads", 4.9f, .842f, 2.15f, -12, .6f);
            P("GreenChair_01", 2.75f, 0, 2.2f, 75); P("GreenChair_01", 5.95f, 0, 3.55f, 215); P("SchoolChair_01", 4.7f, 0, 3.75f, 175); P("drawer_cabinet", 7.6f, 0, 4.4f, 180); P("cardboard_box_01", 7.35f, 1.88f, 4.4f, 100, .8f); Books(7.6f, 1.88f, 4.45f, .4f, 4); P("potted_plant_01", 2.75f, 0, 4.55f, 0, .8f);
            K(k => k.BoxAt(new(0, .008f, 0), new(3.6f, .016f, 2.4f), S.RugRed), 4.4f, 0, 2.55f); Pendant(4.4f, 2.6f, 1.05f, 12, 8);
        }
        static void Archive(float w)
        {
            P("steel_frame_shelves_03", 1.35f, 0, 4.55f, 180); P("steel_frame_shelves_01", 3.15f, 0, 4.65f, 180); foreach (float y in new[] { .28f, .78f, 1.28f, 1.78f }) { P("cardboard_box_01", 2.95f, y - .06f, 4.6f, 92, .82f); Books(3.2f, y - .06f, 4.62f, .42f, (int)(y * 10)); }
            foreach (var (x, y) in new[] { (.55f, 1.55f), (1.3f, 1.55f), (2.05f, 1.55f) }) P("cardboard_box_01", x, y, 4.5f, 88, .85f); P("drawer_cabinet", 4.45f, 0, 4.65f, 180); P("drawer_cabinet", 5.65f, 0, 4.65f, 180); P("cardboard_box_01", 4.3f, 1.88f, 4.6f, 95, .8f); P("wooden_crate_01", 5.7f, 1.88f, 4.6f, 180, .9f);
            K(k => k.BoxAt(Vector3.zero, new(.05f, 1.5f, 2.5f), S.Walnut), w - .05f, 1.95f, 2.9f); Sheet(St + "cork.jpg", w - .09f, 1.95f, 2.9f, 2.38f, 1.38f, 90); var ph = new[] { "Fur", "Coffin", "Carcass", "Writing", "Photograph", "GraveSoil", "Keepsake", "ClawMarks" }; for (int i = 0; i < 8; i++) Sheet(St + $"photo_{ph[i]}.jpg", w - .1f, 2.3f - i / 4 * .62f + i % 2 * .1f, 3.8f - i % 4 * .58f, .42f, .31f, 90, i * 5 - 14);
            Table(2.9f, 2.5f, 2.3f, 1.05f, .8f, 4); P("filmstrip_projector_8mm", 3.65f, .8f, 2.6f, 250); P("vintage_microscope", 2.1f, .8f, 2.7f, 160); Sheet(St + "photo_BloodVials.jpg", 2.75f, .808f, 2.35f, .3f, .22f, 14, 0, true); Sheet(St + "photo_Coffin.jpg", 3.05f, .81f, 2.55f, .3f, .22f, -20, 0, true); P("binder_notebook", 2.4f, .8f, 2.25f, 190); DeskLamp(2.95f, .8f, 2.85f, 10, 3); P("SchoolChair_01", 2.8f, 0, 1.65f, 12); P("wooden_ladder", 5.4f, 0, 3.55f, 200, 1.1f); P("vintage_suitcase", .75f, 0, 3.4f, 80); P("wooden_military_crate", .7f, 0, 2.3f, 88); P("cardboard_box_01", .7f, .46f, 2.3f, 80); Pendant(3.0f, 2.7f, .95f, 9, 7);
        }
        static void Laboratory(float w)
        {
            Table(2.7f, 4.35f, 4.2f, .95f, .9f, 0, S.Porcelain); P("chemistry_set", 1.5f, .9f, 4.35f); P("bunsen_burner", 2.3f, .9f, 4.25f); P("vintage_microscope", 3.0f, .9f, 4.2f, 200); P("retro_multimeter", 3.6f, .9f, 4.35f, 190); Rack(4.35f, .9f, 4.45f, .7f, .5f, 0, 5, true); foreach (float y in new[] { 1.75f, 2.15f }) { K(k => k.BoxAt(Vector3.zero, new(2.5f, .035f, .24f), S.Walnut), 1.9f, y, D - .14f); K(k => { var r = new System.Random((int)(y * 9)); for (int i = 0; i < 15; i++) { float s = .7f + (float)r.NextDouble() * .5f; k.Lathe(new(-1.15f + i * .16f, .018f, 0), r.Next(3) switch { 0 => S.Leather, 1 => S.CabinetPaint, _ => S.Porcelain }, 14, new(0, 0), new(.045f * s, 0), new(.045f * s, .13f * s), new(.018f, .17f * s), new(.02f, .2f * s), new(0, .2f * s)); } }, 1.9f, y, D - .14f); }
            Window(4.35f, 2.15f, 1.3f, 1.2f); P("GothicCabinet_01", 5.75f, 0, 4.4f, 180, .92f); P("standing_chalkboard_01", 5.4f, 0, 2.6f, 215, 1.15f); P("metal_stool_01", 2.6f, 0, 3.5f); P("metal_stool_01", 3.75f, 0, 3.4f, 30); Table(1.15f, 2.4f, 1.0f, 1.9f, .85f); P("medical_box", 1.1f, .85f, 2.9f, 100); P("clipboard", 1.2f, .85f, 2.0f, 70); P("vintage_flashlight", .9f, .85f, 1.7f, 30); Sheet(St + "photo_Fur.jpg", 1.2f, .858f, 2.45f, .3f, .22f, 60, 0, true); P("metal_trash_can", 4.95f, 0, 3.8f, 0, .8f, "metal_trash_can", "lid|handle"); DeskLamp(1.0f, .85f, 2.35f, 90, 2.6f); Pendant(2.9f, 3.0f, .8f, 10, 7); Lamp(2.3f, 1.25f, 4.05f, .8f, 1.6f, new Color(.45f, .65f, 1), false);
        }
        static void Workshop(float w)
        {
            K(k => { k.BoxAt(new(0, 1.35f, 0), new(3.3f, 2.7f, .08f), S.CabinetPaint); for (int i = 0; i < 4; i++) k.BoxAt(new(-1.24f + i * .82f, 1.35f, -.05f), new(.05f, 2.7f, .03f), S.Iron); for (int i = 0; i < 4; i++) k.BoxAt(new(-1.24f + i * .82f, 2.05f, -.045f), new(.6f, .5f, .02f), S.DarkGlass); }, 2.15f, 0, D - .05f);
            P("covered_car", 2.2f, 0, 2.75f, 12, .92f); Table(6.15f, 4.35f, 3.4f, .95f, .92f); P("bench_vice_01", 5.0f, .92f, 4.05f, 180); P("old_drill_press", 7.35f, .92f, 4.35f, 180); P("metal_tool_chest", 6.3f, .92f, 4.4f, 180, .75f); P("service_pistol", 5.65f, .95f, 4.1f, 20, 1, "service_pistol", "bullet|magazine", 90); P("vintage_flashlight", 5.75f, .92f, 4.4f, 120); P("handsaw_wood", 5.45f, 1.5f, 4.92f, 180);
            K(k => { k.BoxAt(Vector3.zero, new(2.7f, 1.05f, .04f), S.Counter); }, 6.25f, 2.15f, D - .04f); K(k => { foreach (var (x, y, l) in new[] { (-1.1f, .1f, .5f), (-.85f, .12f, .42f), (-.62f, .05f, .6f), (.2f, .15f, .36f), (.4f, .15f, .3f), (.6f, .12f, .44f), (.95f, .05f, .62f) }) { k.Rod(new(x, y - l / 2, 0), new(x, y + l / 2, 0), .018f, S.Walnut); k.BoxAt(new(x, y + l / 2, 0), new(.11f, .05f, .04f), S.Iron); } k.Rod(new(-.45f, -.3f, 0), new(.75f, -.3f, 0), .02f, S.Iron); k.BoxAt(new(-.1f, -.3f, 0), new(.4f, .09f, .05f), S.Walnut); }, 6.25f, 2.2f, D - .1f);
            P("wooden_ladder", 7.95f, 0, 3.0f, 80, 1.2f); P("metal_jerrycan", 4.4f, 0, 4.45f, 170); P("metal_jerrycan", 4.05f, 0, 4.5f, 190); P("old_tyre", 4.1f, 0, 3.8f, 10, 1, null, null, 90); P("hand_truck", 7.75f, 0, 1.9f, 250); P("wooden_military_crate", 6.5f, 0, 3.0f, 170); P("wooden_axe", 6.2f, .46f, 3.0f, 80, 1, null, null, 90); P("metal_stool_01", 5.3f, 0, 3.45f); P("wooden_crate_01", 7.0f, .46f, 3.0f, 175, .8f);
            K(k => { k.Rod(new(0, 0, 0), new(0, H, 0), .045f, S.Brass, 16); k.Lathe(Vector3.zero, S.Iron, 20, new(0, 0), new(.16f, 0), new(.15f, .03f), new(.05f, .05f)); }, 4.65f, 0, 3.0f); Pendant(6.1f, 3.6f, .85f, 11, 7.5f); Pendant(2.3f, 1.7f, .55f, 7, 7);
        }
        static void Infirmary(float w)
        {
            foreach (var (x, i) in new[] { (1.2f, 0), (3.0f, 1), (4.8f, 2) }) { P("old_bed_frame", x, 0, 3.75f, 180); K(k => { k.Soft(new(0, .52f, 0), new(.84f, .18f, 1.86f), .06f, S.Porcelain); k.Soft(new(0, .60f, -.3f), new(.89f, .1f, 1.2f), .045f, S.Blanket); k.Soft(new(0, .66f, .68f), new(.6f, .13f, .36f), .06f, S.Porcelain); }, x, 0, 3.75f); if (i < 2) { P("painted_wooden_nightstand", x + .9f, 0, 4.55f, 180); } }
            DeskLamp(2.1f, .62f, 4.55f, 0, 2.4f); P("jug_01", 3.9f, .62f, 4.55f, 0, .8f); P("wheelchair_01", 5.75f, 0, 2.5f, 215); P("vintage_crutches_01", 6.2f, 0, 4.6f, 160); P("medical_box", 1.15f, .84f, 2.35f, 200);
            K(k => { k.BoxAt(new(0, .82f, 0), new(.75f, .02f, .5f), S.Chrome); k.BoxAt(new(0, .35f, 0), new(.75f, .02f, .5f), S.Chrome); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Rod(new(a * .36f, .04f, b * .23f), new(a * .36f, .86f, b * .23f), .012f, S.Chrome); k.Lathe(new(-.2f, .36f, 0), S.Porcelain, 24, new(0, 0), new(.08f, 0), new(.14f, .09f), new(.13f, .09f), new(.07f, .01f)); for (int i = 0; i < 4; i++) k.Lathe(new(.1f + (i % 2) * .1f, .36f, -.08f + i / 2 * .14f), i == 1 ? S.Leather : S.Enamel, 14, new(0, 0), new(.035f, 0), new(.035f, .1f), new(.015f, .13f), new(0, .15f)); }, 1.15f, 0, 2.35f);
            K(k => { k.Rod(new(-.9f, 0, 0), new(-.9f, 1.85f, 0), .014f, S.Chrome); k.Rod(new(.9f, 0, 0), new(.9f, 1.85f, 0), .014f, S.Chrome); k.Rod(new(-.9f, 1.85f, 0), new(.9f, 1.85f, 0), .014f, S.Chrome); for (int i = 0; i < 24; i++) k.BoxAt(new(-.86f + i * .075f, 1.02f, i % 2 * .03f), new(.078f, 1.6f, .012f), S.WardCloth); }, 5.7f, 0, 4.2f, 78); K(k => { k.BoxAt(Vector3.zero, new(.7f, .85f, .2f), S.Enamel); k.BoxAt(new(0, 0, -.105f), new(.62f, .77f, .01f), S.Porcelain); k.BoxAt(new(0, 0, -.112f), new(.1f, .34f, .01f), S.Cross); k.BoxAt(new(0, 0, -.112f), new(.34f, .1f, .01f), S.Cross); }, 5.55f, 2.2f, D - .12f); Window(2.1f, 2.3f, 1.1f, 1.15f); P("wall_clock", 3.9f, 2.45f, D - .05f); Pendant(3.1f, 2.7f, .7f, 9, 7);
        }
        static void Personnel(float w)
        {
            var who = new[] { "Ruth", "Tomas", "Ade", "Harald", "Margaret", "Evelyn" }; for (int i = 0; i < 6; i++) { float x = 1.55f + i % 3 * .62f, y = 2.4f - i / 3 * .68f; K(k => k.BoxAt(Vector3.zero, new(.5f, .56f, .03f), S.Walnut), x, y, D - .03f); Sheet(Tk + who[i] + "_portrait.png", x, y, D - .055f, .42f, .48f); }
            K(k => { for (int i = 0; i < 5; i++) { k.Soft(new(i * .4f, .95f, 0), new(.385f, 1.9f, .48f), .012f, S.CabinetPaint); for (int j = 0; j < 4; j++) k.BoxAt(new(i * .4f, 1.62f - j * .05f, -.243f), new(.2f, .014f, .006f), S.Iron); k.BoxAt(new(i * .4f + .13f, 1.0f, -.25f), new(.02f, .09f, .02f), S.Chrome); } }, 4.2f, 0, 4.7f); P("vintage_suitcase", 4.7f, 1.9f, 4.7f, 180, .8f); P("cardboard_box_01", 5.6f, 1.9f, 4.7f, 90, .85f);
            P("metal_office_desk", 1.6f, 0, 3.85f, 180, .95f); DeskLamp(2.2f, .75f, 3.95f, 0, 2.8f); Phone(.95f, .75f, 3.85f, 15); P("binder_notebook", 1.55f, .75f, 3.7f, 185); P("office_notepads", 1.7f, .752f, 4.0f, 5, .55f); P("SchoolChair_01", 1.6f, 0, 2.9f, 10); P("sofa_02", 4.75f, 0, 3.2f, 180); P("CoffeeTable_01", 4.6f, 0, 2.1f, 4, .8f); P("tea_set_01", 4.6f, .42f, 2.1f, 20, .9f); P("ArmChair_01", 6.0f, 0, 2.2f, 265); P("vintage_electric_kettle", 5.1f, .42f, 2.2f, 30, .8f); K(k => k.BoxAt(new(0, .008f, 0), new(3.2f, .016f, 2.3f), S.RugBlue), 4.6f, 0, 2.4f); P("potted_plant_01", .5f, 0, 2.6f, 0, .85f); Pendant(3.4f, 2.7f, .85f, 9, 7);
        }
        static void Listening(float w)
        {
            Table(2.6f, 4.3f, 4.4f, .85f, .78f); Rack(.75f, .78f, 4.5f, .75f, .95f, 6, 11); Rack(1.6f, .78f, 4.52f, .8f, .62f, 2, 23, true); Reels(2.5f, .78f, 4.45f, 0); Rack(3.35f, .78f, 4.52f, .8f, .62f, -3, 37); Rack(4.25f, .78f, 4.48f, .75f, 1.25f, -8, 41); P("vintage_radio_transceiver", 1.6f, 1.4f, 4.5f, 180); P("vintage_radio_transceiver", 3.35f, 1.4f, 4.5f, 185); Rack(5.05f, 0, 3.3f, .8f, 1.9f, 90, 53); P("power_box_01", .1f, 1.9f, 3.9f, 90);
            P("GreenChair_01", 2.55f, 0, 3.15f, 12); P("binder_notebook", 2.45f, .78f, 4.05f, 182); DeskLamp(3.0f, .78f, 4.1f, 0, 1.8f); P("tea_set_01", 1.95f, .78f, 4.05f, 0, .8f, "cup_small_01|saucer"); K(k => { k.Lathe(new(-.09f, 0, 0), S.Rubber, 18, new(0, 0), new(.045f, 0), new(.045f, .035f), new(0, .04f)); k.Lathe(new(.09f, 0, 0), S.Rubber, 18, new(0, 0), new(.045f, 0), new(.045f, .035f), new(0, .04f)); for (int i = 0; i < 10; i++) { float a = i / 10f * Mathf.PI, b = (i + 1) / 10f * Mathf.PI; k.Rod(new(-.09f * Mathf.Cos(a), .02f, .12f * Mathf.Sin(a)), new(-.09f * Mathf.Cos(b), .02f, .12f * Mathf.Sin(b)), .007f, S.Chrome); } }, 2.95f, .78f, 3.98f, 200);
            Sheet(St + "county_map.jpg", .06f, 1.95f, 2.6f, 1.5f, 1.08f, -90); Window(2.5f, 2.45f, 1.5f, .8f); P("vintage_telephone_wall_clock", 4.6f, 2.45f, D - .1f); P("wooden_crate_01", .6f, 0, 2.6f, 85); P("cassette_player", 3.75f, .78f, 4.1f, 200); K(k => { for (int i = 0; i < 4; i++) { var p = new Vector3(.7f + i * .95f, 2.55f, 0); for (int j = 0; j < 8; j++) { float a = j / 8f, b = (j + 1) / 8f; k.Rod(p + new Vector3(a * .95f, -Mathf.Sin(a * Mathf.PI) * .16f, 0), p + new Vector3(b * .95f, -Mathf.Sin(b * Mathf.PI) * .16f, 0), .012f, S.Rubber, 6); } } }, 0, 0, D - .08f);
            Pendant(2.7f, 3.0f, .55f, 3.2f, 6); Lamp(2.4f, 1.4f, 3.9f, 1.4f, 3, new Color(1, .6f, .28f), false); Lamp(1.6f, 1.3f, 4.05f, .5f, 1.2f, new Color(.3f, 1, .5f), false);
        }

        static void Building()
        {
            room = new GameObject("building").transform; lit = lights["street"] = new(); float w = 22.1f, t = .25f, top = Floor * 2;
            K(k =>
            {
                var cut = S.Cap; const float e = .008f; void Wall(float x0, float x1, float y0, float y1, float z0, float z1, Material m) => k.Box(new(x0 + e, y0 + e, z0), new(x1 - e, y1 - e, z1 + e), m, m, m, m, cut, m);   // a hair clear of the rooms inside
                Wall(-t, 0, -.4f, top, 0, D + t, S.Brick); Wall(w, w + t, -.4f, top, 0, D + t, S.Brick); foreach (var r in Rooms.Where(r => r.x > 2)) Wall(r.x - t, r.x, r.y, r.y + H + .01f, 0, D, S.Brick); Wall(-t, w + t, -.4f, 0, 0, D + t, S.Concrete); Wall(-t, w + t, H, Floor, 0, D + t, S.Concrete); Wall(-t, w + t, Floor + H, top, 0, D + t, S.Concrete);
                foreach (var (a, b) in new[] { (-t, 1.35f), (7.25f, w + t) }) Wall(a, b, top, top + .55f, 0, .3f, S.Brick); Wall(-t - .06f, 1.35f, top + .55f, top + .65f, -.06f, .36f, S.Trim); Wall(7.25f, w + t + .06f, top + .55f, top + .65f, -.06f, .36f, S.Trim);
                float lx = 1.6f, lw = 5.4f, ly = top + H; Wall(lx - t, lx, top, ly, 0, D + t, S.Brick); Wall(lx + lw, lx + lw + t, top, ly, 0, D + t, S.Brick); Wall(lx - t - .15f, lx + lw + t + .15f, ly, ly + .3f, -.15f, D + t, S.Trim);
                for (int i = 0; i < 4; i++) { float s = (i + .0f) / 4; k.Box(new(lx + .5f + s * 1.4f, ly + .3f + i * .32f, .6f + s), new(lx + lw - .5f - s * 1.4f, ly + .62f + i * .32f, D - .6f - s), S.Tin); } var c = new Vector3(lx + lw / 2, ly + 1.6f, 2.5f); k.Rod(c, c + Vector3.up * 1.1f, .04f, S.Iron); for (int i = 0; i < 28; i++) { float a = i / 28f * Mathf.PI * 2, b = (i + 1) / 28f * Mathf.PI * 2; k.Rod(c + new Vector3(Mathf.Cos(a) * .62f, 1.72f + Mathf.Sin(a) * .62f, 0), c + new Vector3(Mathf.Cos(b) * .62f, 1.72f + Mathf.Sin(b) * .62f, 0), .03f, S.Iron); }
                k.Rod(new(13.5f, top, 3), new(13.5f, top + 2.6f, 3), .035f, S.Iron); k.Rod(new(12.7f, top + 2.3f, 3), new(14.3f, top + 2.3f, 3), .02f, S.Iron); k.Rod(new(12.9f, top + 2.0f, 3), new(14.1f, top + 2.0f, 3), .02f, S.Iron); k.Box(new(17.6f, top, 2), new(18.6f, top + 1.5f, 3), S.Brick); k.Lathe(new(18.1f, top + 1.5f, 2.5f), S.Brick, 14, new(.17f, 0), new(.14f, .5f), new(0, .5f));
                k.Box(new(-16, -.55f, -9), new(40, -.4f, 30), S.Tar); k.Box(new(-16, -.4f, -1.9f), new(40, -.32f, 0), S.Concrete);
                foreach (float x in new[] { -4.2f, 26.4f }) { k.Rod(new(x, -.4f, -1.2f), new(x, 4.3f, -1.2f), .055f, S.Iron); k.Rod(new(x, 4.3f, -1.2f), new(x + (x < 0 ? .9f : -.9f), 4.45f, -1.2f), .035f, S.Iron); k.Lathe(new(x + (x < 0 ? .9f : -.9f), 4.2f, -1.2f), S.Bulb, 16, new(0, 0), new(.11f, .05f), new(.13f, .2f), new(0, .26f)); }
                var r2 = new System.Random(4); for (int i = 0; i < 30; i++) { float x = -15 + i * 1.8f, h = 3 + (float)r2.NextDouble() * 4.5f; k.Box(new(x, -.4f, 16), new(x + 1.7f, h, 20), Dusk); }
            });
            P("fire_hydrant", 24.2f, -.32f, -.9f, 200, 1, "fire_hydrant", "aged"); foreach (float x in new[] { -3.3f, 25.5f }) Lamp(x, 4.0f, -1.6f, 34, 16, new Color(1, .64f, .32f)); foreach (var l in new[] { (4.3f, 14f), (15f, 10.5f) }) Lamp(l.Item1, l.Item2, -4f, 16, 14, new Color(.45f, .58f, .9f), false);
        }

        // ---- light and camera ----------------------------------------------------------------------------------------------------------------

        static void Light0()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.17f, .19f, .25f); RenderSettings.ambientEquatorColor = new Color(.15f, .14f, .15f); RenderSettings.ambientGroundColor = new Color(.10f, .085f, .075f); RenderSettings.fog = false; RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(L.Mats + "Surfaces/NightSky.mat");
            cam = new GameObject("Camera").AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 120; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.055f, .075f, .115f); var u = cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; var vol = new GameObject("Volume").AddComponent<Volume>(); vol.isGlobal = true; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); var tone = prof.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES; var bloom = prof.Add<Bloom>(true); bloom.threshold.value = 1.1f; bloom.intensity.value = .35f; var col = prof.Add<ColorAdjustments>(true); col.postExposure.value = .7f; col.contrast.value = 8; vol.sharedProfile = prof;
        }
        static void Shoot()
        {
            ShaderUtil.allowAsyncCompilation = false; try
            {
                foreach (var r in Rooms) { foreach (var (n, l) in lights) foreach (var x in l) x.enabled = n == r.n; float yaw = r.n switch { "workshop" => -5, "operations" => 3, "archive" => 7, "laboratory" => -4, "listening" => 0, "personnel" => 4, _ => -5 }, fov = r.w > 8 ? 48 : r.w < 6 ? 41 : 46; Shot(r.n, new Vector3(r.x + r.w / 2 - Mathf.Tan(yaw * Mathf.Deg2Rad) * 4.5f, r.y + 1.72f, -1.75f), Quaternion.Euler(4.5f, yaw, 0), fov); }
                foreach (var (n, l) in lights) foreach (var x in l) { x.enabled = true; if (n != "street" && x.shadows == LightShadows.None) x.enabled = x.color.b < .6f; } cam.backgroundColor = new Color(.055f, .075f, .115f); Shot("overview", new Vector3(11.05f, 6.15f, -27), Quaternion.Euler(0, 0, 0), 30.5f);
                var sb = new System.Text.StringBuilder(); foreach (var r in Rooms) { var a = cam.WorldToViewportPoint(new Vector3(r.x, r.y, 0)); var b = cam.WorldToViewportPoint(new Vector3(r.x + r.w, r.y + H, 0)); sb.AppendLine(FormattableString.Invariant($"{r.n} left {a.x * 100:0.0} top {(1 - b.y) * 100:0.0} width {(b.x - a.x) * 100:0.0} height {(b.y - a.y) * 100:0.0}")); } File.WriteAllText(Out + "rooms.txt", sb.ToString());
            } finally { ShaderUtil.allowAsyncCompilation = true; }
        }
        static void Shot(string n, Vector3 at, Quaternion r, float fov)
        {
            cam.transform.SetPositionAndRotation(at, r); cam.fieldOfView = fov; var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; for (int i = 0; i < 3; i++) cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); File.WriteAllBytes(Out + n + ".png", t.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }

        /// <summary>A photograph of every real site as it stands in the game, for the case folders.</summary>
        public static string Photographs()
        {
            Directory.CreateDirectory(Out); foreach (var s in Sites.All)
            {
                EditorSceneManager.OpenScene(SiteBuilder.ScenePath(s.Key)); Layout.Use(s); cam = Camera.main; var v = Object.FindAnyObjectByType<HouseView>(); typeof(HouseView).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(v, null); v.Set(2, false); var mid = new Vector3(Layout.HX + Layout.HouseW / 2f, 4.2f, Layout.HZ + 2);
                var sun = RenderSettings.sun; sun.intensity = 2.6f; sun.color = Color.white; sun.transform.rotation = Quaternion.Euler(34, 48, 0); RenderSettings.ambientSkyColor = Color.gray * 1.1f; RenderSettings.ambientEquatorColor = Color.gray * .7f; RenderSettings.ambientGroundColor = Color.gray * .4f; RenderSettings.fogDensity = .018f; RenderSettings.fogColor = new Color(.5f, .52f, .55f); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.62f, .64f, .66f); var u = cam.GetUniversalAdditionalCameraData(); u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var at = new Vector3(Layout.HX + s.Key switch { "Farmhouse" => 5, "Mill" => 22, _ => -7 }, 2.6f, Layout.HZ - 17); Shot("case_" + s.Key, at, Quaternion.LookRotation(mid - at), 40);
            }
            EditorSceneManager.OpenScene(SiteBuilder.ScenePath("Farmhouse")); return "photographed " + Sites.All.Count;
        }
    }
}

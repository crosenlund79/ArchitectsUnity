using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEditor;
using UnityEngine;
using L = Architects.Editor.ArtLibrary;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>Furnishes a site. House coordinates are metres from its south-west corner; yaw 0 faces north.</summary>
    sealed partial class HouseDressing
    {
        public sealed class Solid { public Bounds Box; public int Level; public float Height; }
        public readonly List<Solid> Solids = new();
        readonly Transform l0, l1, below, garage, grounds; Transform into; float baseY; int level;
        public HouseDressing(Transform l0, Transform l1, Transform below, Transform garage, Transform grounds) { this.below = below; this.l0 = l0; this.l1 = l1; this.garage = garage; this.grounds = grounds; }

        // ---- placing -----------------------------------------------------------------------------------------

        static Bounds BoundsOf(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

        /// <summary>Puts a model with its bottom centre at the point. only/without filter the parts of multi-object models.</summary>
        public GameObject P(string model, float x, float y, float z, float yaw, float scale = 1, string only = null, string without = null, bool solid = true, bool hang = false, float tilt = 0)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{L.Models}{model}/{model}.fbx"); if (!src) { Debug.LogWarning("Missing model " + model); return new GameObject(model); }
            var holder = new GameObject(model); holder.transform.SetParent(into, false); var o = (GameObject)PrefabUtility.InstantiatePrefab(src, holder.transform); PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (only != null || without != null || o.GetComponentsInChildren<Renderer>().Any(r => r.name.Contains("_LOD")))
                foreach (var r in o.GetComponentsInChildren<Renderer>().ToList()) if (only != null && !only.Split('|').Any(r.name.Contains) || without != null && without.Split('|').Any(r.name.Contains) || r.name.Contains("_LOD") && !r.name.EndsWith("LOD0")) Object.DestroyImmediate(r.gameObject);
            holder.transform.position = Vector3.zero; o.transform.localScale *= scale; var b = BoundsOf(o); o.transform.position -= new Vector3(b.center.x, hang ? b.max.y : b.min.y, b.center.z);
            holder.transform.SetLocalPositionAndRotation(new Vector3(x, baseY + y, z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt, 0, 0));
            if (solid && y < .4f && !hang) Block(BoundsOf(holder)); return holder;
        }
        void Block(Bounds b) { if (b.size.y > .3f) Solids.Add(new Solid { Box = b, Level = level, Height = b.size.y }); }
        GameObject Make(MeshKit k, string name, float x, float y, float z, float yaw, bool solid = true) { var g = k.Make(name, into); g.transform.SetLocalPositionAndRotation(new Vector3(x, baseY + y, z), Quaternion.Euler(0, yaw, 0)); if (solid) Block(BoundsOf(g)); return g; }
        void House(int l) { into = l == 0 ? l0 : l == 1 ? l1 : below; level = l; baseY = .3f + Layout.Height(l) * Layout.Storey; }
        /// <summary>Furnishing one of the sheds, in the property's own coordinates.</summary>
        void Shed(char room) { into = garage; level = 0; foreach (var s in Layout.Site.Sheds) if (s.Room == room) baseY = .05f + Layout.Rise(s.At.xMin, s.At.yMin); }
        void Outside() { into = grounds; level = 0; baseY = 0; }
        static float X(float x) => Layout.HX + x; static float Z(float z) => Layout.HZ + z;
        GameObject H(string m, float x, float y, float z, float yaw, float s = 1, string only = null, string without = null, bool solid = true, float tilt = 0) => P(m, X(x), y, Z(z), yaw, s, only, without, solid, false, tilt);
        GameObject Hm(MeshKit k, string n, float x, float y, float z, float yaw, bool solid = true) => Make(k, n, X(x), y, Z(z), yaw, solid);

        /// <summary>Hangs a picture on the nearest wall and lets the cutaway hide it along with that wall.</summary>
        void Wall(string m, float x, float y, float z, float yaw, float s = 1, string only = null, string without = null) { var g = P(m, X(x), y, Z(z), yaw, s, only, without, false); Attach(g, yaw); }
        void Attach(GameObject g, float yaw)
        {
            var back = Quaternion.Euler(0, yaw, 0) * Vector3.back; WallPiece best = null; float bd = .6f; var p = g.transform.position; bool alongX = Mathf.Abs(back.z) > .5f;
            foreach (var w in into.GetComponentsInChildren<WallPiece>()) { if (w.Corner != default || w.AlongX != alongX) continue; var b = w.Full[0].bounds; float d = Mathf.Sqrt(b.SqrDistance(p)); if (d < bd) { bd = d; best = w; } }
            if (best) g.transform.SetParent(best.Full[0].transform, true);
        }
        void Rug(Material m, float x, float z, float w, float d, float yaw) { var k = new MeshKit(); k.Soft(new Vector3(0, .008f, 0), new Vector3(w, .016f, d), .007f, m, 1); k.Box(new Vector3(-w / 2 - .02f, 0, -d / 2 - .02f), new Vector3(w / 2 + .02f, .006f, d / 2 + .02f), S.Leather); Hm(k, "Rug", x, .001f, z, yaw, false); }
        void Paper(string tex, Vector3 at, Vector3 normal, float w, float h, float yaw)
        {
            var k = new MeshKit(); k.Card(Vector3.zero, Vector3.right * w / 2, Vector3.up * h / 2, S.Print(tex)); var g = k.Make(tex, into); g.transform.position = at + normal * .006f; g.transform.rotation = normal.y > .5f ? Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0) : Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, 2.5f);
            if (normal.y < .5f && tex != "note_fridge") Attach(g, Quaternion.LookRotation(normal).eulerAngles.y);
        }

        // ---- rooms -------------------------------------------------------------------------------------------

        public void Furnish() { switch (Layout.Site.Key) { case "Chapel": Chapel(); break; case "Mill": Mill(); break; case "Hospital": Hospital(); break; case "Quarry": Quarry(); break; case "Transmitter": Transmitter(); break; case "Motel": Motel(); break; case "Estate": Estate(); break; default: Farmhouse(); break; } }

        void Farmhouse()
        {
            House(0);
            // living room: everyone's chair faces the television except one
            Rug(S.RugRed, 2.3f, 2.3f, 3.2f, 2.3f, 0); H("sofa_02", 2.2f, 0, .62f, 0); H("throw_pillows_01", 1.55f, .40f, .66f, 8, .8f, "pillow01", solid: false); H("CoffeeTable_01", 2.3f, 0, 2.35f, 0); H("mid_century_lounge_chair", .7f, 0, 2.35f, 78); H("Rockingchair_01", 3.75f, 0, 1.15f, -40);
            H("side_table_01", .42f, 0, 4.5f, 90); H("side_table_01", 4.4f, 0, 4.42f, 215, 1.1f); H("Television_01", 4.4f, .6f, 4.42f, 215); H("vintage_grandfather_clock_01", 1.35f, 0, 4.68f, 180); H("wooden_bookshelf_worn", 3.5f, 0, 4.63f, 180, .82f); H("book_encyclopedia_set_01", 3.5f, .83f, 4.6f, 180, .8f, solid: false); H("potted_plant_01", .5f, 0, .5f, 40);
            H("tea_set_01", 2.75f, .52f, 2.2f, 90, .7f, "cup_small_01|saucer_circular_03", solid: false); H("Ottoman_01", 1.25f, 0, 3.55f, 20, .8f); Wall("hanging_picture_frame_01", .09f, 1.35f, 1.1f, 90); Wall("fancy_picture_frame_01", .09f, 1.45f, 3.9f, 90, 1.2f); Wall("hanging_picture_frame_03", 4.91f, 1.5f, .9f, 270); Wall("hanging_picture_frame_02", 2.2f, 1.55f, .1f, 0);
            // hall
            Rug(S.RugBlue, 6.1f, 2.2f, 1.0f, 2.6f, 0); H("painted_wooden_bench", 5.34f, 0, 1.0f, 90, .92f); H("rubber_boots", 5.35f, .02f, .98f, 90, .8f, "rubber_boots_l|rubber_boots_r", solid: false); Wall("ornate_mirror_01", 5.09f, 1.25f, 1.05f, 90, 1.1f); H("ceramic_vase_01", 5.3f, 0, 4.72f, 0); H("vintage_suitcase", 7.45f, 0, .35f, 200, .9f, "suitcase_01", solid: false); Wall("hanging_picture_frame_03", 5.09f, 1.5f, 4.55f, 90, .9f);
            // dining room: the table is laid for five
            H("dining_table", 10.5f, 0, 2.0f, 0); H("lantern_chandelier_01", 10.5f, -.0f, 2.0f, 0, solid: false).transform.localPosition += Vector3.up * 1.8f;
            foreach (var (x, z, yaw) in new[] { (9.95f, 1.0f, 4f), (11.05f, 1.05f, -3f), (9.95f, 3.02f, 176f), (11.05f, 2.98f, 183f) }) H("dining_chair_02", x, 0, z, yaw); H("dining_chair_02", 9.0f, 0, 2.0f, 97, 1.08f);
            H("painted_wooden_cabinet", 8.75f, 0, 4.62f, 180, 1, null, "zz"); H("vintage_cabinet_01", 12.6f, 0, 3.75f, 270, .9f); H("tea_set_01", 10.6f, .885f, 2.0f, 10, 1.1f, solid: false); H("wooden_candlestick", 9.6f, .885f, 2.1f, 0, solid: false); Wall("hanging_picture_frame_02", 8.09f, 1.45f, 2.3f, 90); H("potted_plant_02", 12.45f, 0, .5f, 10); Wall("fancy_picture_frame_01", 12.1f, 1.5f, .1f, 0, 1.2f);
            // study
            Rug(S.RugRed, 2.2f, 7.7f, 2.2f, 1.6f, 0); H("metal_office_desk", 1.35f, 0, 9.38f, 180); H("SchoolChair_01", 1.35f, 0, 8.45f, 12); H("vintage_radio_transceiver", .6f, .79f, 9.45f, 180, .9f, solid: false); H("binder_notebook", 1.0f, .79f, 9.2f, 160, 1, "binder_notebook_closed", solid: false); H("wooden_bookshelf_worn", 4.62f, 0, 8.95f, 270); H("wooden_bookshelf_worn", 4.62f, 0, 7.5f, 270); H("book_encyclopedia_set_01", 4.6f, 1.02f, 7.5f, 270, 1, solid: false); H("book_encyclopedia_set_01", 4.6f, 1.02f, 8.95f, 270, 1, solid: false); H("ArmChair_01", 3.7f, 0, 5.8f, -35); H("cardboard_box_01", .45f, 0, 5.45f, 12); H("cardboard_box_01", .46f, .34f, 5.47f, 34, .85f, solid: false); Wall("hanging_picture_frame_01", 4.91f, 1.4f, 6.55f, 270, .8f);
            var board = new MeshKit(); board.BoxAt(Vector3.zero, new Vector3(1.5f, .95f, .03f), S.DarkTrim); var bg = Hm(board, "Corkboard", 1.2f, 1.75f, 9.895f, 0, false); Attach(bg, 180);
            // utility room
            Counter(5.52f, 9.45f, 0, .9f, .62f, .93f, false); Wardrobe(5.4f, 8.05f, 90, 1.0f, .62f, 2.05f, S.CabinetPaint); Wall("power_box_01", 7.9f, 1.35f, 8.5f, 270); H("wooden_broom", 7.75f, 0, 9.4f, 250, solid: false, tilt: -4); H("wooden_bucket_01", 7.6f, 0, 8.95f, 20, .8f); H("rubber_boots", 7.6f, 0, 6.45f, 270, 1, "dirt", solid: false); WashingMachine(5.45f, 7.1f, 90); H("wicker_basket_01", 5.45f, .86f, 7.1f, 90, solid: false); H("watering_can_metal_01", 5.35f, .93f, 9.62f, 130, solid: false);
            // kitchen
            Fridge(8.42f, 8.5f, 90); H("electric_stove", 8.42f, 0, 9.6f, 180, 1.0f); Counter(10.85f, 9.6f, 0, 4.1f, .64f, .91f, true); Shelf(12.1f, 1.55f, 9.82f, 180, 1.3f); H("pot_enamel_01", 8.3f, .86f, 9.65f, 30, solid: false); H("vintage_electric_kettle", 9.3f, .91f, 9.65f, 160, .9f, solid: false); H("wooden_bowl_01", 11.0f, .91f, 9.6f, 0, solid: false); H("brass_pan_01", 12.3f, .91f, 9.62f, 70, solid: false);
            H("painted_wooden_table", 10.4f, 0, 7.0f, 0, .9f); H("painted_wooden_chair_01", 9.8f, 0, 6.1f, 4); H("painted_wooden_chair_01", 11.1f, 0, 6.0f, -14); H("painted_wooden_chair_01", 10.1f, 0, 7.95f, 178); H("wicker_basket_01", 11.0f, .864f, 7.05f, 15, solid: false); Wall("wall_clock", 8.09f, 1.85f, 5.6f, 90); H("metal_trash_can", 12.65f, 0, 8.75f, 0, .75f, "metal_trash_can|lid|handle", "rust"); Rug(S.RugBlue, 12.45f, 6.4f, .7f, 1.1f, 0);
            Paper("note_fridge", Layout.Notes[0].At + Vector3.right * .01f, Layout.Notes[0].Normal, .15f, .2f, 0); Paper("note_radio", Layout.Notes[2].At, Vector3.up, .22f, .28f, Layout.Notes[2].Yaw);

            House(1);
            // main bedroom
            Rug(S.RugRed, 2.4f, 2.6f, 2.4f, 2.0f, 90); H("GothicBed_01", 1.12f, 0, 2.6f, 90); H("painted_wooden_nightstand", .32f, 0, 3.82f, 90); H("painted_wooden_nightstand", .32f, 0, 1.4f, 90); H("vintage_wooden_drawer_01", 2.0f, 0, .62f, 0, 1, null, "zz"); Wardrobe(4.42f, .72f, 270, 1.2f, .68f, 2.15f, S.Walnut); H("Ottoman_01", 3.1f, 0, 3.4f, 70, .8f); Wall("ornate_mirror_01", 2.05f, 1.35f, .1f, 0, 1.15f); Wall("hanging_picture_frame_01", .09f, 1.6f, 2.6f, 90); H("standing_picture_frame_01", .25f, .62f, 1.35f, 80, solid: false); Paper("note_diary", Layout.Notes[1].At, Vector3.up, .15f, .21f, Layout.Notes[1].Yaw);
            // girl's room
            Rug(S.RugBlue, 2.3f, 7.4f, 2.2f, 2.2f, 0); H("vintage_day_bed", 4.48f, 0, 8.35f, 270, .94f); H("ClassicNightstand_01", 3.75f, 0, 9.68f, 180, 1); H("painted_wooden_shelves", .36f, 0, 9.55f, 90, 1); H("painted_wooden_chair_01", 1.6f, 0, 8.2f, 200, .62f); H("painted_wooden_chair_01", 2.7f, 0, 8.3f, 160, .62f); H("painted_wooden_chair_01", 1.7f, 0, 6.9f, 20, .62f); H("painted_wooden_chair_01", 2.8f, 0, 6.8f, -20, .62f); H("painted_wooden_chair_01", 3.3f, 0, 7.6f, 270, .98f); H("tea_set_01", 2.25f, .02f, 7.5f, 0, .9f, solid: false); H("wicker_basket_01", .5f, 0, 8.6f, 70, 1.2f, solid: false); Wall("hanging_picture_frame_03", 3.9f, 1.5f, 9.9f, 180); Paper("child_drawing", Layout.Notes[3].At, Layout.Notes[3].Normal, .42f, .3f, 0);
            // landing and bathroom
            Rug(S.RugRed, 5.9f, 3.4f, 1.0f, 3.6f, 0); H("ClassicNightstand_01", 5.35f, 0, 1.0f, 90, 1); H("ceramic_vase_01", 5.35f, .7f, 1.0f, 0, .8f, solid: false); Wall("hanging_picture_frame_01", 5.09f, 1.35f, 3.6f, 90, .8f); Wall("hanging_picture_frame_02", 5.09f, 1.45f, 4.5f, 90, .8f); Wall("fancy_picture_frame_01", 5.09f, 1.5f, 5.4f, 90, .9f); H("wooden_broom", 7.85f, 0, 7.7f, 100, solid: false, tilt: -4);
            Bathtub(5.52f, 9.05f); Toilet(7.45f, 9.55f, 180); Basin(7.68f, 8.45f, 270); Wall("ornate_mirror_01", 7.9f, 1.3f, 8.45f, 270, .85f); Rug(S.RugBlue, 6.5f, 9.0f, .6f, .9f, 0);
            // guest room: nobody has slept here, and the bed is made every morning
            Rug(S.RugRed, 10.6f, 2.4f, 1.8f, 2.4f, 0); H("old_bed_frame", 12.42f, 0, 2.45f, 0, 1); Bedding(12.42f, 2.45f, .86f, 1.9f, S.RugBlue); H("ClassicNightstand_01", 12.55f, 0, 1.0f, 270); H("ClassicNightstand_01", 8.5f, 0, 4.66f, 180); H("dining_chair_02", 9.7f, 0, 2.4f, 90, 1.1f); H("vintage_suitcase", 9.1f, 0, .5f, 8, 1, "suitcase_02"); Wall("hanging_picture_frame_01", 12.91f, 1.5f, 3.9f, 270); Wall("ornate_mirror_01", 8.09f, 1.2f, 4.3f, 90, 1.2f);
            // boy's room
            Rug(S.RugBlue, 10.3f, 7.4f, 2, 1.6f, 10); H("old_bed_frame", 12.42f, 0, 8.6f, 180, 1); Bedding(12.42f, 8.6f, .86f, 1.9f, S.Curtain); H("SchoolDesk_01", 9.0f, 0, 9.58f, 180); H("SchoolChair_01", 9.05f, 0, 8.85f, 10); H("vintage_binocular", 9.2f, .76f, 9.6f, 150, 1, solid: false); H("dirty_football", 10.7f, 0, 8.2f, 0, solid: false); H("wooden_crate_01", 8.35f, 0, 8.0f, 90); H("drawer_cabinet", 9.1f, 0, 5.36f, 0, .75f); H("vintage_flashlight", 12.0f, .0f, 6.9f, 60, solid: false); Wall("hanging_picture_frame_02", 12.91f, 1.5f, 6.1f, 270, .9f); H("cardboard_box_01", 12.6f, 0, 5.5f, 20);

            // workshop
            into = garage; level = 0; baseY = .05f;
            P("covered_car", 37.4f, 0, 22.2f, 0); Workbench(38f, 26.5f, 5.2f); P("bench_vice_01", 36.0f, .9f, 26.4f, 180, 1, solid: false); P("metal_tool_chest", 38.6f, .9f, 26.6f, 175, .8f, solid: false); P("retro_multimeter", 37.4f, .9f, 26.5f, 200, 1, solid: false); P("handsaw_wood", 37.0f, .9f, 26.3f, 80, 1, solid: false);
            P("steel_frame_shelves_03", 34.42f, 0, 21.3f, 90, .9f, without: "drawer"); P("cardboard_box_01", 34.45f, .62f, 20.9f, 80, 1, solid: false); P("metal_jerrycan", 34.45f, .62f, 21.7f, 95, 1, solid: false); P("propane_tank", 40.5f, 0, 19.6f, 0); P("old_tyre", 40.55f, 0, 25.3f, 0, 1, solid: false); P("rusted_wheel_rim_01", 40.8f, 0, 24.6f, 90, 1, solid: false); P("wooden_ladder", 34.5f, 0, 26.4f, 90, 1.2f); P("wooden_barrels_01", 40.3f, 0, 20.8f, 0, 1, "barrel02"); P("sledgehammer_01", 40.8f, 0, 22.1f, 270, 1, solid: false, tilt: -6); P("rusted_spade_01", 40.8f, 0, 23.9f, 270, 1, solid: false, tilt: -6); P("metal_trash_can", 34.5f, 0, 19.6f, 0, .8f, "rust", "lid");

            Shed('X');
            Stall(29.6f, 36.5f, 2.4f, 2.6f); Stall(32.4f, 36.5f, 2.4f, 2.6f); Hay(29.1f, 31.2f, 0, 3); Hay(29.2f, 32.8f, 0, 2); Make(Vehicles.Pickup(), "Pickup", 36.3f, 0, 33.2f, 90); P("wooden_barrels_01", 28.6f, 0, 33.7f, 0, 1, "barrel01"); P("wooden_bucket_01", 32.3f, 0, 36.9f, 0, 1); P("rusted_spade_01", 28.3f, 0, 30.4f, 90, 1, solid: false, tilt: -6); P("wooden_ladder", 34.4f, 0, 37.7f, 180, 1.4f, solid: false); P("wooden_lantern_01", 34.6f, 0, 35.0f, 20, 1, solid: false);
            Shed('Y');
            Rack(6.6f, 15.55f, 180, 2.4f); P("wooden_barrels_01", 5.6f, 0, 12.7f, 0, 1, "barrel02"); P("barrel_stove", 5.7f, 0, 14.4f, 90, .9f); P("wooden_axe", 8.6f, 0, 12.3f, 30, 1, solid: false, tilt: -8);
            House(2);
            Furnace(18.9f, 18.3f, 90); Coal(15.55f, 19.8f, 1.0f, 1.9f); P("rusted_spade_01", 15.3f, 0, 16.6f, 90, 1, solid: false, tilt: -6); Workbench(18.3f, 15.5f, 2.2f); P("metal_tool_chest", 18.0f, .9f, 15.5f, 5, .8f, solid: false); Pipes(17.2f, 21.8f, 19.4f); Rack(27.5f, 17.6f, 270, 3, true); Rack(25.4f, 20.6f, 180, 3, true); P("wine_barrel_01", 23.6f, 0, 20.4f, 0); P("wooden_crate_01", 24.0f, 0, 17.2f, 12);
            Rack(15.45f, 22.6f, 90, 2.6f, true); P("wooden_barrels_01", 20.4f, 0, 24.4f, 0, 1, "barrel01"); P("wooden_barrels_01", 20.5f, 0, 23.4f, 0, 1, "barrel02"); Crates(18.9f, 24.5f, 0, 2); P("wicker_basket_01", 20.4f, 0, 21.4f, 0, 1, solid: false);

            Outside();
            P("wooden_picnic_table", 14.4f, 0, 29.2f, 90, .95f); P("wooden_lantern_01", 14.0f, .72f, 29.9f, 30, .9f, solid: false); P("stone_fire_pit", 18.5f, 0, 31.5f, 0); P("tree_stump_01", 20.2f, 0, 32.6f, 70, .7f); P("dead_tree_trunk", 17.2f, 0, 33.4f, 25); P("wooden_axe", 20.2f, .36f, 32.6f, 20, 1, solid: false); P("garden_gnome", 11.4f, 0, 32.5f, 110); P("watering_can_metal_01", 10.6f, 0, 28.4f, 50, solid: false); P("wooden_barrels_01", 14.2f, 0, 16.2f, 0, 1.1f, "barrel01"); P("wooden_bucket_01", 14.3f, 0, 17.2f, 0);
            P("metal_trash_can", 29.0f, 0, 23.6f, 270, 1, "metal_trash_can|handle", "rust"); P("planter_box_01", 19.4f, .18f, 14.7f, 0, 1, solid: false); P("planter_box_01", 22.9f, .18f, 14.7f, 0, 1, solid: false); P("Rockingchair_01", 18.6f, .18f, 13.8f, 190, solid: false); P("wooden_crate_01", 31.6f, 0, 26.4f, 15); P("old_tyre", 32.4f, 0, 20.3f, 15, 1, solid: false, tilt: 80); P("propane_tank", 13.9f, 0, 21.0f, 0, 1.2f);
        }

        // ---- made furniture ----------------------------------------------------------------------------------

        void Counter(float x, float z, float yaw, float w, float d, float h, bool sink)
        {
            var k = new MeshKit(); k.Box(new Vector3(-w / 2, .1f, -d / 2 + .02f), new Vector3(w / 2, h - .04f, d / 2), S.CabinetPaint); k.Box(new Vector3(-w / 2 + .02f, 0, -d / 2 + .08f), new Vector3(w / 2 - .02f, .1f, d / 2), S.DarkTrim); int n = Mathf.Max(1, Mathf.RoundToInt(w / .5f)); float cw = w / n;
            for (int i = 0; i < n; i++) { float cx = -w / 2 + cw * (i + .5f); k.Soft(new Vector3(cx, h - .13f, -d / 2 + .012f), new Vector3(cw - .02f, .13f, .022f), .006f, S.CabinetPaint, 1); k.Soft(new Vector3(cx, (h - .22f + .12f) / 2, -d / 2 + .012f), new Vector3(cw - .02f, h - .35f, .022f), .006f, S.CabinetPaint, 1); k.BoxAt(new Vector3(cx, h - .13f, -d / 2 - .012f), new Vector3(.1f, .014f, .022f), S.Brass); k.BoxAt(new Vector3(cx + cw * .34f, h - .34f, -d / 2 - .012f), new Vector3(.014f, .1f, .022f), S.Brass); }
            if (!sink) k.Soft(new Vector3(0, h - .02f, -.01f), new Vector3(w + .03f, .04f, d + .03f), .012f, S.Counter, 2);
            else
            {
                float s = .34f, sx = -.15f; k.Soft(new Vector3((-w / 2 + sx - s) / 2, h - .02f, -.01f), new Vector3(w / 2 + sx - s, .04f, d + .03f), .012f, S.Counter, 2); k.Soft(new Vector3((w / 2 + sx + s) / 2, h - .02f, -.01f), new Vector3(w / 2 - sx - s, .04f, d + .03f), .012f, S.Counter, 2);
                k.Moulded(new Vector3(sx, h - .2f, -.01f), S.Porcelain, new Vector2(.36f, .3f), 6, 32, new(0, .03f), new(.8f, .03f), new(.9f, .05f), new(.93f, .19f), new(.97f, .212f), new(1, .205f), new(1, .0f)); k.Rod(new Vector3(sx, h, .25f), new Vector3(sx, h + .24f, .25f), .014f, S.Chrome); k.Rod(new Vector3(sx, h + .24f, .25f), new Vector3(sx, h + .2f, .05f), .012f, S.Chrome);
            }
            Hm(k, "Counter", x, 0, z, yaw);
        }
        void Shelf(float x, float y, float z, float yaw, float w)
        {
            var k = new MeshKit(); k.BoxAt(new Vector3(0, 0, 0), new Vector3(w, .03f, .24f), S.Counter); k.BoxAt(new Vector3(0, .34f, 0), new Vector3(w, .03f, .24f), S.Counter); foreach (float s in new[] { -.45f, .45f }) k.BoxAt(new Vector3(s * w, .17f, -.09f), new Vector3(.03f, .5f, .03f), S.Iron);
            var r = new System.Random(4); for (int i = 0; i < 8; i++) { float cx = -w / 2 + .12f + i * (w - .2f) / 8, hh = .12f + (float)r.NextDouble() * .12f; k.Lathe(new Vector3(cx, .015f + (i % 3 == 0 ? .34f : 0), .01f), i % 3 == 1 ? S.Porcelain : i % 3 == 2 ? S.Brass : S.Window, 14, new(0, 0), new(.045f, 0), new(.048f, hh * .8f), new(.036f, hh), new(0, hh)); } var g = Hm(k, "Shelf", x, y, z, yaw, false); Attach(g, yaw);
        }
        void Wardrobe(float x, float z, float yaw, float w, float d, float h, Material m)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, h / 2 + .04f, 0), new Vector3(w, h - .08f, d), .01f, m, 1); k.Soft(new Vector3(0, h + .01f, 0), new Vector3(w + .08f, .06f, d + .06f), .018f, m); k.Box(new Vector3(-w / 2 - .02f, 0, -d / 2 - .01f), new Vector3(w / 2 + .02f, .09f, d / 2 + .02f), m);
            foreach (int s in new[] { -1, 1 }) { float cx = s * w / 4; k.Soft(new Vector3(cx, h / 2 + .03f, d / 2 + .008f), new Vector3(w / 2 - .025f, h - .28f, .026f), .006f, m, 1); k.Soft(new Vector3(cx, h * .68f, d / 2 + .02f), new Vector3(w / 2 - .16f, h * .38f, .02f), .008f, m, 1); k.Soft(new Vector3(cx, h * .27f, d / 2 + .02f), new Vector3(w / 2 - .16f, h * .26f, .02f), .008f, m, 1); k.Rod(new Vector3(s * .035f, h * .47f, d / 2 + .02f), new Vector3(s * .035f, h * .47f, d / 2 + .05f), .013f, S.Brass); }
            Hm(k, "Wardrobe", x, 0, z, yaw);
        }
        void Fridge(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, .86f, -.02f), new Vector3(.7f, 1.62f, .62f), .07f, S.Enamel, 5); k.Soft(new Vector3(0, .95f, .3f), new Vector3(.68f, 1.4f, .07f), .034f, S.Enamel, 4); k.Box(new Vector3(-.3f, 0, -.28f), new Vector3(.3f, .09f, .26f), S.Iron); k.Soft(new Vector3(.27f, 1.1f, .36f), new Vector3(.03f, .26f, .03f), .013f, S.Chrome); k.Soft(new Vector3(-.05f, 1.5f, .338f), new Vector3(.2f, .035f, .012f), .005f, S.Chrome, 1); Hm(k, "Refrigerator", x, 0, z, yaw);
        }
        void WashingMachine(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, .43f, 0), new Vector3(.6f, .86f, .6f), .03f, S.Enamel, 3); var old = k.M; k.M = Matrix4x4.TRS(new Vector3(0, .42f, .3f), Quaternion.Euler(90, 0, 0), Vector3.one); k.Lathe(Vector3.zero, S.Chrome, 32, new(.21f, -.01f), new(.215f, .02f), new(.17f, .035f), new(.165f, .01f)); k.Lathe(Vector3.zero, S.DarkGlass, 32, new(.166f, .012f), new(.1f, .035f), new(0, .045f)); k.M = old; k.BoxAt(new Vector3(0, .77f, .301f), new Vector3(.5f, .07f, .006f), S.Iron); Hm(k, "Washing machine", x, 0, z, yaw);
        }
        void Workbench(float x, float z, float w)
        {
            var k = new MeshKit(); float d = .72f, h = .85f; k.Soft(new Vector3(0, h + .02f, 0), new Vector3(w, .06f, d), .012f, S.Counter, 1); k.BoxAt(new Vector3(0, .25f, .04f), new Vector3(w - .2f, .03f, d - .16f), S.Boards); for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(-w / 2 + .1f + i * (w - .2f) / 3, h / 2, s * (d / 2 - .07f)), new Vector3(.09f, h, .09f), S.BarnWood); Make(k, "Workbench", x, 0, z, 0);
        }
        void Bathtub(float x, float z)
        {
            var k = new MeshKit(); k.Moulded(new Vector3(0, .12f, 0), S.Porcelain, new Vector2(.37f, .78f), 3.2f, 48, new(0, .02f), new(.72f, .02f), new(.86f, .1f), new(.97f, .4f), new(1.02f, .46f), new(1.06f, .45f), new(1.05f, .43f), new(.98f, .38f)); k.Moulded(new Vector3(0, .12f, 0), S.Porcelain, new Vector2(.37f, .78f), 3.2f, 48, new(.94f, .41f), new(.82f, .12f), new(.7f, .06f), new(0, .06f));
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) k.Lathe(new Vector3(sx * .24f, 0, sz * .52f), S.Brass, 12, new(0, 0), new(.045f, .01f), new(.03f, .06f), new(.05f, .14f), new(.03f, .18f)); k.Rod(new Vector3(0, .5f, .82f), new Vector3(0, .78f, .82f), .015f, S.Chrome); k.Rod(new Vector3(0, .78f, .82f), new Vector3(0, .74f, .66f), .014f, S.Chrome); Hm(k, "Bathtub", x, 0, z, 0);
        }
        void Toilet(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Moulded(new Vector3(0, 0, .14f), S.Porcelain, new Vector2(.19f, .25f), 2.3f, 36, new(0, 0), new(.62f, 0), new(.58f, .12f), new(.7f, .24f), new(1, .37f), new(1.02f, .4f), new(0, .4f)); k.Moulded(new Vector3(0, .4f, .14f), S.Porcelain, new Vector2(.195f, .25f), 2.3f, 36, new(1, 0), new(1.02f, .015f), new(.98f, .035f), new(0, .04f)); k.Soft(new Vector3(0, .58f, -.2f), new Vector3(.42f, .36f, .19f), .03f, S.Porcelain); k.Soft(new Vector3(0, .775f, -.2f), new Vector3(.44f, .035f, .21f), .015f, S.Porcelain); k.Rod(new Vector3(.14f, .69f, -.1f), new Vector3(.2f, .68f, -.09f), .008f, S.Chrome); Hm(k, "Toilet", x, 0, z, yaw);
        }
        void Basin(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Lathe(Vector3.zero, S.Porcelain, 20, new(0, 0), new(.12f, 0), new(.11f, .05f), new(.07f, .2f), new(.07f, .55f), new(.12f, .66f)); k.Moulded(new Vector3(0, .64f, 0), S.Porcelain, new Vector2(.28f, .21f), 2.8f, 36, new(.3f, 0), new(.8f, .06f), new(1, .16f), new(1.02f, .18f), new(.94f, .185f), new(.82f, .12f), new(.5f, .07f), new(0, .06f)); k.Rod(new Vector3(0, .81f, -.17f), new Vector3(0, .9f, -.16f), .012f, S.Chrome); k.Rod(new Vector3(0, .9f, -.16f), new Vector3(0, .88f, -.06f), .01f, S.Chrome); Hm(k, "Basin", x, 0, z, yaw);
        }
        void Bedding(float x, float z, float w, float d, Material cover, bool? headNorth = null)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, .47f, 0), new Vector3(w, .2f, d), .07f, S.Porcelain, 4); k.Soft(new Vector3(0, .535f, -.22f), new Vector3(w + .05f, .13f, d * .74f), .05f, cover, 4); k.Soft(new Vector3(0, .62f, d / 2 - .2f), new Vector3(w * .72f, .13f, .32f), .06f, S.Trim, 5); Hm(k, "Bedding", x, 0, z, headNorth ?? z > 5 ? 0 : 180, false);
        }

        // ---- lamps -------------------------------------------------------------------------------------------

        public void Lamps()
        {
            foreach (var s in Layout.Lamps)
            {
                int i = System.Array.IndexOf(Layout.Lamps, s); into = s.Cell.L == 0 && Layout.IsShed(Layout.RoomAt(s.Cell.X, s.Cell.Z, 0)) ? garage : s.Cell.L == 0 ? l0 : s.Cell.L == 1 ? l1 : below; var g = new GameObject("Lamp " + s.Name).transform; g.SetParent(into, false); g.position = s.At; var k = new MeshKit(); var glow = new MeshKit(); float drop = 0, range = s.Radius + 2.2f, power = 1; var warm = new Color(1, .74f, .46f); bool north = s.Cell.Z >= Layout.HZ + Layout.HouseD;
                switch (s.Kind)
                {
                    case Layout.Fixture.Pendant: k.Rod(Vector3.up * .15f, Vector3.down * .1f, .006f, S.Iron); glow.Lathe(Vector3.down * .26f, S.Shade, 24, new(0, 0), new(.1f, .015f), new(.15f, .06f), new(.15f, .1f), new(.1f, .15f), new(.04f, .165f)); k.Lathe(Vector3.down * .11f, S.Brass, 16, new(.045f, 0), new(.05f, .03f), new(.01f, .05f)); drop = -.32f; break;
                    case Layout.Fixture.Bulb: k.Rod(Vector3.up * .15f, Vector3.down * .25f, .004f, S.Iron); k.Rod(Vector3.down * .25f, Vector3.down * .32f, .018f, S.Iron); glow.Lathe(Vector3.down * .43f, S.Bulb, 16, new(0, 0), new(.025f, .008f), new(.034f, .04f), new(.028f, .075f), new(.014f, .11f)); drop = -.48f; warm = new Color(1, .82f, .6f); power = .85f; break;
                    case Layout.Fixture.TableLamp: k.Lathe(Vector3.zero, S.Porcelain, 20, new(0, 0), new(.075f, 0), new(.07f, .02f), new(.03f, .045f), new(.085f, .13f), new(.075f, .2f), new(.02f, .25f), new(.012f, .33f)); glow.Lathe(Vector3.up * .3f, S.Shade, 28, new(.15f, 0), new(.09f, .19f)); glow.Lathe(Vector3.up * .3f, S.Shade, 28, new(.088f, .19f), new(.148f, 0)); drop = .42f; power = .8f; warm = new Color(1, .68f, .38f); break;
                    case Layout.Fixture.DeskLamp: k.Lathe(Vector3.zero, S.Brass, 20, new(0, 0), new(.085f, 0), new(.08f, .018f), new(.012f, .03f), new(.01f, .34f)); k.Moulded(new Vector3(0, .33f, 0), S.Emissive("BankerGlass", new Color(.05f, .22f, .13f), new Color(.05f, .22f, .1f), .9f), new Vector2(.15f, .07f), 3, 28, new(1, 0), new(.95f, .05f), new(.5f, .09f), new(0, .095f)); glow.BoxAt(new Vector3(0, .335f, 0), new Vector3(.2f, .012f, .04f), S.Bulb); drop = .27f; power = .7f; break;
                    case Layout.Fixture.Chandelier: glow.Lathe(Vector3.down * .75f, S.Bulb, 12, new(0, 0), new(.02f, .02f), new(.01f, .07f)); drop = -.95f; power = .95f; break;
                    case Layout.Fixture.Wall: k.BoxAt(Vector3.zero, new Vector3(.1f, .2f, .05f), S.Iron); glow.Lathe(new Vector3(0, -.14f, north ? .12f : -.12f), S.Bulb, 16, new(0, 0), new(.045f, .02f), new(.05f, .11f), new(.03f, .14f)); k.Lathe(new Vector3(0, 0, north ? .12f : -.12f), S.Iron, 16, new(.07f, 0), new(.02f, .05f), new(0, .06f)); drop = -.12f; power = 1.1f; break;
                    case Layout.Fixture.Industrial: g.position += Vector3.down * .25f; var lamp = AssetDatabase.LoadAssetAtPath<GameObject>(L.Models + "hanging_industrial_lamp/hanging_industrial_lamp.fbx"); var o = (GameObject)PrefabUtility.InstantiatePrefab(lamp, g); o.transform.localScale *= .6f; var bb = BoundsOf(o); o.transform.position += g.position + Vector3.up * .3f - new Vector3(bb.center.x, bb.max.y, bb.center.z); glow.Lathe(Vector3.down * .58f, S.Bulb, 12, new(0, 0), new(.05f, .03f), new(.04f, .08f)); drop = -.68f; warm = new Color(.9f, .95f, 1); power = 1.2f; break;
                    case Layout.Fixture.Night: glow.Lathe(Vector3.zero, S.Emissive("NightLight", new Color(.8f, .6f, .6f), new Color(2.4f, 1.1f, .8f), .3f), 20, new(0, 0), new(.06f, 0), new(.07f, .05f), new(.05f, .1f), new(0, .12f)); drop = .2f; power = .4f; warm = new Color(1, .55f, .4f); break;
                    case Layout.Fixture.Neon:   // a board on a pole, lettered on both sides
                        k.Soft(Vector3.zero, new Vector3(3.3f, 1.9f, .3f), .06f, S.Turquoise, 2); k.Soft(new Vector3(0, -1.32f, 0), new Vector3(2.2f, .56f, .22f), .04f, S.Enamel, 2); foreach (int f in new[] { -1, 1 }) k.Card(new Vector3(0, -1.32f, f * .125f), Vector3.left * f * 1.0f, Vector3.up * .22f, S.Print("sign_vacancy"), Vector3.forward * f);
                        foreach (int f in new[] { -1, 1 }) glow.Card(new Vector3(0, 0, f * .165f), Vector3.left * f * 1.55f, Vector3.up * .87f, S.Neon("sign_halfway"), Vector3.forward * f); drop = -1.75f; power = 1.5f; warm = new Color(1, .4f, .3f); break;
                }
                if (!k.Empty) k.Make("Fixture", g); var v = g.gameObject.AddComponent<LampView>(); v.Id = i; v.Glow = glow.Empty ? new Renderer[0] : new[] { glow.Make("Glow", g).GetComponent<Renderer>() }; if (v.Glow.Length > 0) { var gm = v.Glow[0].sharedMaterials[0]; v.Emission = gm.GetColor("_EmissionColor"); v.Glow[0].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                var light = new GameObject("Light").AddComponent<Light>(); light.transform.SetParent(g, false); light.transform.localPosition = new Vector3(0, drop, s.Kind == Layout.Fixture.Wall ? (north ? .2f : -.2f) : 0); light.type = LightType.Point; light.range = range + 1.5f; light.color = warm; light.intensity = 9f * power; light.shadows = LightShadows.Soft; light.shadowStrength = 1; light.shadowBias = .04f; light.shadowNearPlane = .12f; v.Lights = new[] { light };
            }
        }
    }
}

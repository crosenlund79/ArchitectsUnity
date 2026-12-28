using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>The mill: two runs of stones and the gears that drove them, sacks and hoists, and the few rooms somebody still lives in.</summary>
    sealed partial class HouseDressing
    {
        void Mill()
        {
            House(0);
            // grinding floor
            Millstones(1.6f, 1.5f); Millstones(1.6f, 3.6f); foreach (var (x, z, yaw) in new[] { (4.7f, .55f, 10f), (5.3f, .7f, 80f), (4.9f, 4.4f, -20f) }) Sack(x, z, yaw, false); Post(3.0f, .5f); Post(3.0f, 5.5f); H("wooden_barrels_01", 5.4f, 0, 4.4f, 0, .9f, "barrel01"); H("wooden_broom", .3f, 0, 5.3f, 80, solid: false, tilt: -4); H("wooden_bucket_01", 3.3f, 0, 5.5f, 0, .8f);
            // gear room: the great spur wheel fills it
            Gears(1.75f, 8.8f); H("wooden_ladder", 4.55f, 0, 6.6f, 270, 1.3f); H("metal_jerrycan", 4.6f, 0, 10.4f, 200, solid: false); Wall("power_box_01", 4.91f, 1.35f, 9.7f, 270);
            // loading hall
            H("hand_truck", 7.5f, 0, 5.55f, 180); H("painted_wooden_bench", 6.36f, 0, 4.1f, 90, .85f); Wall("clipboard", 6.09f, 1.35f, .9f, 90); H("rubber_boots", 6.4f, 0, .4f, 90, .9f, "rubber_boots_l|rubber_boots_r", solid: false); Rug(S.RugBlue, 7f, 1.7f, 1.0f, 1.8f, 0);
            // counting house
            Rug(S.RugRed, 11.4f, 2.8f, 2.4f, 2.2f, 0); H("metal_office_desk", 12.0f, 0, 2.5f, 90, .9f); H("ArmChair_01", 13.2f, 0, 2.6f, 270); H("binder_notebook", 12.1f, .72f, 2.2f, 80, 1, "binder_notebook_closed", solid: false); H("drawer_cabinet", 9.4f, 0, 2.4f, 90, .85f); H("wooden_bookshelf_worn", 10.0f, 0, 5.65f, 180, .85f); H("book_encyclopedia_set_01", 10.0f, .88f, 5.63f, 180, .85f, solid: false); Wall("wall_clock", 9.09f, 1.85f, 4.2f, 90); H("vintage_telephone_wall_clock", 9.15f, 1.3f, 1.4f, 90, solid: false); H("GreenChair_01", 10.1f, 0, .55f, 20); Wall("hanging_picture_frame_02", 13.91f, 1.5f, 1.4f, 270);
            // store
            foreach (var (x, z, yaw) in new[] { (5.55f, 10.4f, 0f), (5.5f, 9.5f, 12f), (5.6f, 8.0f, -8f), (7.9f, 10.35f, 90f) }) { Sack(x, z, yaw, true); } H("wooden_crate_01", 8.5f, 0, 7.4f, 88, .95f); H("wooden_crate_01", 8.5f, .33f, 7.4f, 95, .9f, solid: false); H("steel_frame_shelves_01", 8.68f, 0, 9.9f, 270, .85f);
            // kitchen
            Counter(11.9f, 10.6f, 0, 3.2f, .64f, .91f, true); H("electric_stove", 9.6f, 0, 10.6f, 180); H("pot_enamel_01", 9.5f, .86f, 10.6f, 30, solid: false); Fridge(13.55f, 6.8f, 270); H("painted_wooden_table", 11.4f, 0, 8.1f, 90, .82f); H("painted_wooden_chair_01", 10.5f, 0, 7.9f, 85); H("painted_wooden_chair_01", 12.3f, 0, 8.3f, 275); H("vintage_electric_kettle", 12.7f, .91f, 10.65f, 160, .9f, solid: false); H("wooden_bowl_01", 11.4f, .79f, 8.4f, 0, solid: false); Shelf(11.9f, 1.55f, 10.82f, 180, 1.2f); H("barrel_stove", 9.55f, 0, 6.5f, 90, .8f); Wall("hanging_picture_frame_03", 13.91f, 1.5f, 9.6f, 270, .9f);

            House(1);
            // grain floor: bins, sacks and the hoist trap
            foreach (float z in new[] { .75f, 5.2f }) Bin(1.2f, z); foreach (var (x, z, yaw) in new[] { (5.3f, 5.3f, 0f), (4.4f, 5.35f, 25f), (3.4f, 5.4f, -10f) }) Sack(x, z, yaw, true); H("wooden_crate_01", 4.5f, 0, .7f, 4); H("wooden_crate_01", 4.5f, .33f, .7f, -8, .9f, solid: false); Post(3.0f, 1.9f); Post(3.0f, 4.4f); H("rusted_spade_01", 5.7f, 0, 1.4f, 270, 1, solid: false, tilt: -6);
            // bolting loft: the long sifting box and its silk
            Bolter(2.6f, 9.7f); Bin(.95f, 6.7f); Sack(5.2f, 10.3f, 40, false); H("wooden_barrels_01", 5.4f, 0, 8.6f, 0, .9f, "barrel02"); Post(3.0f, 7.6f); H("wicker_basket_01", 4.7f, 0, 10.4f, 0, solid: false);
            // sack loft
            foreach (var (x, z, yaw) in new[] { (6.6f, 10.3f, 0f), (7.5f, 10.35f, 15f), (8.5f, 9.6f, 90f), (8.45f, 8.6f, 84f) }) Sack(x, z, yaw, true); H("wooden_ladder", 6.4f, 0, 8.7f, 90, 1.3f);
            // landing
            H("painted_wooden_nightstand", 6.35f, 0, 1.2f, 90); H("ceramic_vase_01", 6.35f, .62f, 1.2f, 0, .8f, solid: false); Wall("hanging_picture_frame_01", 6.09f, 1.45f, 4.6f, 90, .8f); Rug(S.RugRed, 7f, 3.2f, 1, 3, 0);
            // miller's bedroom
            Rug(S.RugRed, 11.4f, 2.6f, 2.2f, 2.2f, 0); H("GothicBed_01", 12.9f, 0, 2.6f, 270); H("painted_wooden_nightstand", 13.62f, 0, 4.2f, 270); H("painted_wooden_nightstand", 13.62f, 0, 1.0f, 270); H("vintage_wooden_drawer_01", 11.9f, 0, .5f, 0, .95f, null, "zz"); Wardrobe(9.5f, 5.55f, 180, 1.0f, .66f, 2.1f, S.Walnut); H("Rockingchair_01", 10.2f, 0, 2.5f, 60); Wall("ornate_mirror_01", 12.1f, 1.35f, .1f, 0); Wall("fancy_picture_frame_01", 13.91f, 1.6f, 2.6f, 270); H("standing_picture_frame_01", 13.6f, .62f, .95f, 280, solid: false);
            // washroom
            Bathtub(13.45f, 9.8f); Toilet(11.3f, 10.5f, 180); Basin(9.4f, 9.6f, 90); Wall("ornate_mirror_01", 9.09f, 1.3f, 9.6f, 90, .85f); WashingMachine(9.45f, 8.3f, 90); H("wicker_basket_01", 13.5f, 0, 6.6f, 0, 1.1f, solid: false); Rug(S.RugBlue, 11.4f, 8.6f, 1.6f, .9f, 0); H("painted_wooden_chair_01", 11.0f, 0, 6.5f, 10, .95f);

            into = garage; level = 0; baseY = .05f;
            Wagon(36.6f, 25.4f); Workbench(40.4f, 27.4f, 2.6f); P("bench_vice_01", 41.2f, .9f, 27.3f, 180, 1, solid: false); P("old_drill_press", 39.5f, .9f, 27.5f, 180, .7f, solid: false); P("rusted_wheel_rim_01", 34.4f, 0, 22.2f, 90, 1, solid: false); P("old_tyre", 41.5f, 0, 23.4f, 0, 1, solid: false); P("metal_trash_can", 34.6f, 0, 21.6f, 0, .8f, "rust", "lid"); P("wooden_ladder", 34.4f, 0, 23.6f, 90, 1.2f); P("sledgehammer_01", 41.8f, 0, 24.4f, 270, 1, solid: false, tilt: -6); P("propane_tank", 40.4f, 0, 21.5f, 0);

            into = grounds; baseY = 0;
            P("wooden_barrels_01", 29.0f, 0, 17.2f, 0, 1.1f, "barrel01"); P("wooden_barrels_01", 29.0f, 0, 18.3f, 0, 1.1f, "barrel02"); P("wooden_crate_01", 18.3f, .18f, 15.4f, 8, 1, solid: false); P("hand_truck", 23.7f, .18f, 15.3f, 200, 1, solid: false); P("wooden_picnic_table", 30.6f, 0, 30.4f, 20, .95f); P("dead_tree_trunk", 17.0f, 0, 36.0f, 80); P("tree_stump_01", 28.4f, 0, 34.8f, 0, .8f); P("old_tyre", 32.8f, 0, 22.4f, 15, 1, solid: false, tilt: 80); P("propane_tank", 29.0f, 0, 25.6f, 0, 1.2f);
        }

        // ---- made for it -------------------------------------------------------------------------------------

        void Post(float x, float z) { var k = new MeshKit(); k.BoxAt(new Vector3(0, 1.35f, 0), new Vector3(.22f, 2.7f, .22f), S.BarnWood); foreach (int s in new[] { -1, 1 }) { k.M = Matrix4x4.TRS(new Vector3(0, 2.35f, s * .32f), Quaternion.Euler(s * 45, 0, 0), Vector3.one); k.BoxAt(Vector3.zero, new Vector3(.12f, .12f, .8f), S.BarnWood); } Hm(k, "Post", x, 0, z, 0); }
        void Sack(float x, float z, float yaw, bool stack)
        {
            var k = new MeshKit(); int n = stack ? 5 : 2; for (int i = 0; i < n; i++) { float a = i * 1.7f; k.M = Matrix4x4.TRS(new Vector3(i % 2 == 0 ? -.02f : .03f, .14f + i * .23f, Mathf.Sin(a) * .04f), Quaternion.Euler(0, Mathf.Sin(a) * 9, 0), Vector3.one); k.Soft(Vector3.zero, new Vector3(.82f, .27f, .52f), .12f, S.Sacking, 4); } Hm(k, "Sacks", x, 0, z, yaw);
        }
        void Millstones(float x, float z)
        {
            var k = new MeshKit(); k.Lathe(Vector3.zero, S.Boards, 28, new(0, 0), new(.88f, 0), new(.88f, .9f), new(.84f, .94f), new(0, .95f)); foreach (float y in new[] { .16f, .74f }) k.Lathe(new Vector3(0, y, 0), S.Iron, 28, new(.885f, 0), new(.9f, .01f), new(.9f, .05f), new(.885f, .06f)); k.Rod(new Vector3(0, .9f, 0), new Vector3(0, 2.7f, 0), .05f, S.Iron, 10); foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) k.Rod(new Vector3(s * .46f, .92f, t * .46f), new Vector3(s * .4f, 1.5f, t * .4f), .03f, S.BarnWood, 6);
            foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 3), (3, 0) }) { Vector3 P(int i, float w, float y) => new((i is 0 or 3 ? -1 : 1) * w, y, (i < 2 ? -1 : 1) * w); k.Quad(P(b, .2f, 1.25f), P(a, .2f, 1.25f), P(a, .46f, 1.9f), P(b, .46f, 1.9f), S.Boards); k.Quad(P(a, .2f, 1.25f), P(b, .2f, 1.25f), P(b, .46f, 1.9f), P(a, .46f, 1.9f), S.Boards); } Hm(k, "Millstones", x, 0, z, 0);
        }
        void Gears(float x, float z)
        {
            var k = new MeshKit(); k.BoxAt(new Vector3(0, 1.35f, 0), new Vector3(.34f, 2.7f, .34f), S.BarnWood);
            void Wheel(Vector3 at, float r, Quaternion q, int teeth, Material m) { var o = k.M; k.M = o * Matrix4x4.TRS(at, q, Vector3.one); k.Lathe(Vector3.zero, m, 48, new(r - .16f, -.07f), new(r, -.07f), new(r, .07f), new(r - .16f, .07f), new(r - .16f, -.07f)); for (int i = 0; i < teeth; i++) { float a = i * Mathf.PI * 2 / teeth; k.BoxAt(new Vector3(Mathf.Cos(a) * (r + .03f), 0, Mathf.Sin(a) * (r + .03f)), new Vector3(.07f, .11f, .07f), S.Boards); } for (int i = 0; i < 3; i++) { var p = k.M; k.M = p * Matrix4x4.Rotate(Quaternion.Euler(0, i * 60, 0)); k.BoxAt(Vector3.zero, new Vector3(r * 1.86f, .1f, .13f), m); k.M = p; } k.M = o; }
            Wheel(new Vector3(0, 1.95f, 0), 1.25f, Quaternion.identity, 44, S.BarnWood); Wheel(new Vector3(0, .75f, 0), .8f, Quaternion.identity, 30, S.Iron); Wheel(new Vector3(-.92f, .82f, 0), .72f, Quaternion.Euler(0, 0, 90), 28, S.Iron); k.Rod(new Vector3(-1.7f, .82f, 0), new Vector3(-.1f, .82f, 0), .09f, S.BarnWood, 10); Hm(k, "Great spur wheel", x, 0, z, 0);
        }
        void Bin(float x, float z) { var k = new MeshKit(); foreach (var (a, b) in new[] { (new Vector3(-.95f, 0, -.5f), new Vector3(.95f, 1.1f, -.44f)), (new Vector3(-.95f, 0, .44f), new Vector3(.95f, 1.1f, .5f)), (new Vector3(-.95f, 0, -.5f), new Vector3(-.89f, 1.1f, .5f)), (new Vector3(.89f, 0, -.5f), new Vector3(.95f, 1.1f, .5f)) }) k.Box(a, b, S.Boards); k.Box(new Vector3(-.9f, .1f, -.45f), new Vector3(.9f, .82f, .45f), S.Grain); Hm(k, "Grain bin", x, 0, z, 0); }
        void Bolter(float x, float z)
        {
            var k = new MeshKit(); k.Box(new Vector3(-1.7f, .75f, -.42f), new Vector3(1.7f, .82f, .42f), S.Boards); foreach (int s in new[] { -1, 1 }) { k.Box(new Vector3(-1.7f, .82f, s * .4f - .02f), new Vector3(1.7f, 1.0f, s * .4f + .02f), S.Boards); foreach (float x0 in new[] { -1.55f, 0, 1.55f }) k.BoxAt(new Vector3(x0, .4f, s * .34f), new Vector3(.09f, .8f, .09f), S.BarnWood); } var o = k.M; k.M = Matrix4x4.TRS(new Vector3(-1.5f, 1.2f, 0), Quaternion.Euler(0, 0, -90), Vector3.one); k.Lathe(Vector3.zero, S.Trim, 6, new(0, 0), new(.34f, 0), new(.3f, 3.0f), new(0, 3.0f)); k.M = o; k.Rod(new Vector3(-1.8f, 1.2f, 0), new Vector3(1.85f, 1.2f, 0), .03f, S.Iron); Hm(k, "Bolting reel", x, 0, z, 0);
        }
        void Wagon(float x, float z)
        {
            var k = new MeshKit(); k.Box(new Vector3(-1.5f, .72f, -.75f), new Vector3(1.5f, .8f, .75f), S.Boards); foreach (int s in new[] { -1, 1 }) { k.Box(new Vector3(-1.5f, .8f, s * .75f - .03f), new Vector3(1.5f, 1.25f, s * .75f + .03f), S.BarnWood); foreach (float x0 in new[] { -1f, 1f }) { var o = k.M; float r = x0 < 0 ? .6f : .5f; k.M = Matrix4x4.TRS(new Vector3(x0, r, s * .88f), Quaternion.Euler(90, 0, 0), Vector3.one); k.Lathe(Vector3.zero, S.BarnWood, 28, new(r - .08f, -.035f), new(r, -.035f), new(r, .035f), new(r - .08f, .035f), new(r - .08f, -.035f)); k.Lathe(Vector3.zero, S.Iron, 12, new(0, -.09f), new(.1f, -.09f), new(.1f, .09f), new(0, .09f)); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6; k.Rod(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * -(r - .04f), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (r - .04f), .022f, S.BarnWood, 5); } k.M = o; } } k.Box(new Vector3(-1.53f, .8f, -.75f), new Vector3(-1.47f, 1.25f, .75f), S.BarnWood); k.Rod(new Vector3(1.4f, .62f, 0), new Vector3(2.5f, .1f, 0), .045f, S.BarnWood); Make(k, "Wagon", x, 0, z, 90);
        }
    }
}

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
            // machine hall: two rows of frames under their shafts, aisles between, and one casing of stones by the wall
            foreach (float z in new[] { 24.4f, 26.7f }) { LineShaft(14.4f, 25.6f, z); Rollers(16.1f, z, 0, z < 25 ? 0 : 1); Rollers(18.6f, z, 0, z < 25 ? 0 : 1); Rollers(23.2f, z, z < 25 ? 0 : 180, z < 25 ? 1 : 0); } Millstones(10.9f, 6.95f); Post(6.6f, 8.4f); Post(6.6f, 10.7f); Sack(.55f, 6.5f, 0, true); H("hand_truck", 11.5f, 0, 8.5f, 270); H("wooden_barrels_01", 11.5f, 0, 12.4f, 0, .9f, "barrel01"); H("wooden_broom", 8.4f, 0, 12.8f, 180, solid: false, tilt: -4); H("wooden_ladder", 4.2f, 0, 12.75f, 180, 1.2f, solid: false);
            // engine house
            Engine(15.95f, 19.7f, 0); Drums(14.7f, 21.4f, 2); H("metal_jerrycan", 4.5f, 0, .4f, 200, solid: false); H("metal_tool_chest", 3.0f, 0, .5f, 0); Pipes(14.2f, 18.8f, 21.5f);
            // loading hall
            H("hand_truck", 7.4f, 0, 5.4f, 180); H("painted_wooden_bench", 5.36f, 0, 2.9f, 90, .85f); Wall("clipboard", 5.09f, 1.35f, 1.6f, 90); H("rubber_boots", 5.4f, 0, .4f, 90, .9f, "rubber_boots_l|rubber_boots_r", solid: false); Rug(S.RugBlue, 6.5f, 1.7f, 1.0f, 1.8f, 0);
            // counting house
            Rug(S.RugRed, 10.9f, 2.4f, 2.2f, 2.2f, 0); H("metal_office_desk", 11.6f, 0, 1.7f, 90, .9f); H("ArmChair_01", 10.6f, 0, 1.6f, 80); H("binder_notebook", 11.6f, .72f, 1.2f, 80, 1, "binder_notebook_closed", solid: false); H("drawer_cabinet", 9.4f, 0, 4.7f, 90, .85f); H("wooden_bookshelf_worn", 10.4f, 0, 5.65f, 180, .85f); H("book_encyclopedia_set_01", 10.4f, .88f, 5.63f, 180, .85f, solid: false); Wall("wall_clock", 9.09f, 1.85f, 2.2f, 90);
            // pattern store
            Rack(31.65f, 18.4f, 270, 2.6f); Rack(31.65f, 21.4f, 270, 2.4f); Rack(29.4f, 16.35f, 0, 2.6f); Crates(28.0f, 21.6f, 0, 2); Drums(29.7f, 19.6f, 4); H("steel_frame_shelves_01", 15.6f, 0, 6.65f, 180, .85f);
            // service passage
            Pipes(22.2f, 28.8f, 26.25f, 2.5f, true); H("wooden_bucket_01", 12.75f, 0, 12.6f, 0, .7f, solid: false);
            // kitchen
            Counter(16.1f, 12.6f, 0, 3.2f, .64f, .91f, true); H("electric_stove", 13.6f, 0, 12.6f, 180); H("pot_enamel_01", 13.5f, .86f, 12.6f, 30, solid: false); Fridge(17.55f, 7.7f, 270); H("painted_wooden_table", 15.3f, 0, 9.3f, 90, .82f); H("painted_wooden_chair_01", 14.4f, 0, 9.1f, 85); H("painted_wooden_chair_01", 16.2f, 0, 9.5f, 275); H("vintage_electric_kettle", 17.0f, .91f, 12.65f, 160, .9f, solid: false); H("wooden_bowl_01", 15.3f, .79f, 9.6f, 0, solid: false); Shelf(16.1f, 1.55f, 12.82f, 180, 1.2f); H("barrel_stove", 14.1f, 0, 7.5f, 0, .8f); Wall("hanging_picture_frame_03", 17.91f, 1.5f, 10.3f, 270, .9f);

            House(1);
            // grain floor
            foreach (float z in new[] { .75f, 6.3f }) Bin(1.2f, z); foreach (var (x, z, yaw) in new[] { (4.4f, 6.4f, 0f), (3.4f, 6.45f, 25f) }) Sack(x, z, yaw, true); H("wooden_crate_01", 4.5f, 0, .7f, 4); H("wooden_crate_01", 4.5f, .33f, .7f, -8, .9f, solid: false); Post(3.0f, 1.9f); Post(3.0f, 4.7f);
            // bolting loft
            Bolter(3.4f, 11.3f); Bin(3.6f, 7.7f); Sack(7.3f, 12.3f, 40, false); H("wooden_barrels_01", 7.4f, 0, 11.0f, 0, .9f, "barrel02"); Post(5.6f, 9.6f); H("wicker_basket_01", 6.2f, 0, 12.4f, 0, solid: false);
            // sack loft
            foreach (var (x, z, yaw) in new[] { (8.6f, 12.4f, 0f), (9.6f, 12.4f, 8f), (11.5f, 12.4f, -5f), (12.45f, 11.6f, 90f), (8.55f, 8.6f, 90f) }) Sack(x, z, yaw, true); Post(10.4f, 10.4f);
            // weighing loft
            H("wooden_table_02", 11.4f, 0, 1.5f, 0); H("binder_notebook", 11.7f, .8f, 1.5f, 20, 1, "binder_notebook_closed", solid: false); Sack(9.6f, 5.3f, 0, true); Sack(10.7f, 5.35f, 10, true); H("wooden_crate_01", 12.4f, 0, 5.4f, 8); H("wooden_stool_01", 10.7f, 0, 2.4f, 0);
            // landing
            H("painted_wooden_nightstand", 5.35f, 0, 2.6f, 90); H("ceramic_vase_01", 5.35f, .62f, 2.6f, 0, .8f, solid: false); Wall("hanging_picture_frame_01", 5.09f, 1.45f, 4.9f, 90, .8f); Rug(S.RugRed, 6.5f, 3.2f, 1, 3, 0);
            // miller's bedroom
            Rug(S.RugRed, 15.4f, 2.6f, 2.2f, 2.2f, 0); H("GothicBed_01", 16.9f, 0, 2.6f, 270); H("painted_wooden_nightstand", 17.62f, 0, 4.2f, 270); H("painted_wooden_nightstand", 17.62f, 0, 1.0f, 270); H("vintage_wooden_drawer_01", 15.2f, 0, .5f, 0, .95f, null, "zz"); Wardrobe(13.4f, 1.6f, 90, 1.0f, .66f, 2.1f, S.Walnut); H("Rockingchair_01", 14.4f, 0, 2.9f, 60); Wall("fancy_picture_frame_01", 17.91f, 1.6f, 2.6f, 270);
            // washroom
            Bathtub(17.45f, 11.7f); Toilet(14.4f, 12.5f, 180); Basin(13.4f, 11.2f, 90); Wall("ornate_mirror_01", 13.09f, 1.3f, 11.2f, 90, .85f); WashingMachine(17.6f, 7.9f, 270); H("wicker_basket_01", 13.5f, 0, 7.6f, 0, 1.1f, solid: false); Rug(S.RugBlue, 15.4f, 10.4f, 1.6f, .9f, 0);

            House(2);
            // wheel pit: the great spur wheel fills it
            Gears(2.2f, 3.9f); Rubble(18.2f, 16.7f, 1.2f, 1.1f, .7f); H("wooden_barrels_01", .6f, 0, .7f, 0, .9f, "barrel02"); Rack(22.5f, 22.5f, 180, 2.4f); Pillar(19.6f, 21.6f, S.Brick, .5f); H("wooden_crate_01", 5.5f, 0, .6f, 10); foreach (float z in new[] { 24.4f, 25.6f }) Timbers(16.5f, z, false, 2.8f);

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

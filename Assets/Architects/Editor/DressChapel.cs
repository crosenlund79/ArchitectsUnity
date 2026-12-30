using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>The chapel: pews, altar, font and harmonium, the parish rooms in front, the bell ropes above them and the sexton's shed.</summary>
    sealed partial class HouseDressing
    {
        void Chapel()
        {
            House(0);
            // nave: five rows of pews either side of the aisle, one of them pushed askew
            Rug(S.RugRed, 5.5f, 11, 1.1f, 7.4f, 0);
            for (int i = 0; i < 4; i++) { float z = 8.5f + i * 1.5f; Pew(2.75f, z, i == 2 ? 6 : 0, 3.1f); Pew(8.25f, z, i == 3 ? -9 : 0, 3.1f); }
            Confessional(.62f, 13.4f, 90); Harmonium(10.3f, 13.1f, 270); H("wooden_stool_01", 9.5f, 0, 13.1f, 0); H("GothicCabinet_01", 1.4f, 0, 7.64f, 0, .8f); H("painted_wooden_bench", 9.3f, 0, 7.45f, 0, .9f); H("wooden_candlestick", 3.4f, 0, 14.6f, 0, 3.4f, solid: false); H("wooden_candlestick", 7.6f, 0, 14.6f, 0, 3.4f, solid: false);
            H("lantern_chandelier_01", 5.5f, 1.85f, 9f, 0, solid: false); H("lantern_chandelier_01", 5.5f, 1.85f, 13f, 0, solid: false); Wall("fancy_picture_frame_01", .09f, 1.6f, 11.5f, 90, 1.3f); Wall("fancy_picture_frame_01", 10.91f, 1.6f, 12.2f, 270, 1.3f); Wall("hanging_picture_frame_02", 10.91f, 1.55f, 8.3f, 270);
            // chancel
            Rug(S.RugRed, 5.5f, 16.2f, 3.4f, 1.6f, 0); Altar(5.5f, 17.4f); H("gothic_statue", 3.75f, .0f, 17.3f, 160, .72f); H("ArmChair_01", 7.4f, 0, 17.2f, 200); H("wooden_candlestick", 4.75f, .98f, 17.45f, 0, 1.3f, solid: false); H("wooden_candlestick", 6.75f, .98f, 17.45f, 0, 1.3f, solid: false); H("brass_vase_01", 6.75f, .98f, 17.15f, 0, .5f, solid: false); Lectern(7.3f, 15.35f, 200);
            // sacristy and baptistery
            Counter(2.55f, 15.4f, 180, .8f, .6f, .93f, true); Wardrobe(.45f, 15.6f, 90, 1.0f, .64f, 2.1f, S.Walnut); H("wooden_bucket_01", 2.6f, 0, 17.55f, 0, .8f); H("wooden_broom", .3f, 0, 16.7f, 80, solid: false, tilt: -4); H("wicker_basket_01", 2.5f, .93f, 15.5f, 0, .7f, solid: false);
            Font(9.7f, 16.0f); H("painted_wooden_nightstand", 10.55f, 0, 17.5f, 215); H("wooden_stool_01", 8.6f, 0, 17.4f, 20); Wall("hanging_picture_frame_03", 9.4f, 1.5f, 17.91f, 180);
            // parish office
            Rug(S.RugBlue, 1.8f, 3, 2, 2, 0); H("wooden_table_02", 1.4f, 0, 5.45f, 180); H("SchoolChair_01", 1.4f, 0, 4.7f, 8); H("binder_notebook", 1.6f, .79f, 5.35f, 160, 1, "binder_notebook_closed", solid: false); H("wooden_bookshelf_worn", .42f, 0, 2.6f, 90, .95f); H("book_encyclopedia_set_01", .42f, .98f, 2.6f, 90, .95f, solid: false); H("GreenChair_01", 3.2f, 0, 1.0f, 330); H("drawer_cabinet", 2.6f, 0, .35f, 0, .8f); Wall("wall_clock", 3.91f, 1.85f, 1.8f, 270); Wall("hanging_picture_frame_01", .09f, 1.5f, 4.5f, 90, .9f); H("mantel_clock_01", 2.6f, 1.52f, .35f, 0, .8f, solid: false);
            // vestibule
            Rug(S.RugRed, 5f, 3, 1.1f, 3.2f, 0); H("painted_wooden_bench", 4.36f, 0, 1.9f, 90, .85f); Wall("hanging_picture_frame_02", 4.09f, 1.5f, 1.4f, 90, .9f); H("ceramic_vase_01", 5.6f, 0, 6.6f, 0); Wall("clipboard", 4.09f, 1.3f, 5.6f, 90);
            // vestry: robes, a table, tea nobody finishes
            H("painted_wooden_table", 9.1f, 0, 2.2f, 90, .78f); H("dining_chair_02", 8.25f, 0, 2.2f, 92); H("dining_chair_02", 10.0f, 0, 2.7f, 265); H("tea_set_01", 9.1f, .75f, 1.8f, 20, .9f, solid: false); Wardrobe(10.55f, 5.0f, 270, 1.3f, .66f, 2.1f, S.Walnut); Counter(8.6f, .4f, 180, 1.8f, .6f, .91f, true); H("vintage_electric_kettle", 9.2f, .91f, .4f, 20, .9f, solid: false); H("ornate_mirror_01", 7.75f, 0, 6.6f, 170, 1.1f, tilt: 8, solid: false); H("cardboard_box_01", 10.5f, 0, 6.5f, 24); Wall("hanging_picture_frame_03", 10.91f, 1.5f, 1.4f, 270, .9f);

            House(1);
            // the priest's room: one of everything
            Rug(S.RugBlue, 2.1f, 2.9f, 1.8f, 2.2f, 0); H("old_bed_frame", .55f, 0, 1.85f, 0); Bedding(.55f, 1.85f, .86f, 1.9f, S.RugBlue, true); H("ClassicNightstand_01", .4f, 0, 3.45f, 90, .88f); H("vintage_wooden_drawer_01", 3.3f, 0, .5f, 0, .9f, null, "zz"); Wardrobe(.5f, 6.5f, 180, .9f, .62f, 2.1f, S.Walnut); H("painted_wooden_chair_01", 2.6f, 0, 4.0f, 215); H("standing_picture_frame_01", .3f, .62f, 3.25f, 80, solid: false); Wall("fancy_picture_frame_01", .09f, 1.5f, 1.2f, 90); H("wooden_bookshelf_worn", .4f, 0, 5.0f, 90, .72f);
            // landing
            Rug(S.RugRed, 5f, 3.6f, 1.0f, 3.4f, 0); H("painted_wooden_nightstand", 4.32f, 0, 2.6f, 90); H("brass_vase_01", 4.32f, .62f, 2.6f, 0, .7f, solid: false); Wall("hanging_picture_frame_01", 4.09f, 1.45f, 1.6f, 90, .8f);
            // ringing room: three ropes through the ceiling, one of them still swinging
            BellRopes(8.4f, 4.3f); H("wooden_crate_01", 10.45f, 0, 1.2f, 90); H("wooden_crate_01", 10.45f, .35f, 1.15f, 84, .8f, solid: false); H("wooden_ladder", 10.5f, 0, 3.0f, 90, 1.4f); H("wooden_stool_01", 7.5f, 0, .55f, 10); H("dry_branches_medium_01", 9.9f, 0, 5.4f, 40, .6f, solid: false); H("wooden_lantern_01", 7.5f, .44f, .55f, 40, .8f, solid: false);

            House(2);
            // undercroft: what a chapel keeps and never uses
            Rack(17.5f, 15.4f, 90, 2.4f); Crates(18.8f, 18.4f, 5, 3); P("painted_wooden_bench", 26.9f, 0, 18.9f, 180, .9f); P("wooden_barrels_01", 27.4f, 0, 14.0f, 0, 1, "barrel01"); P("gothic_statue", 25.2f, 0, 14.2f, 200, .9f); P("wooden_candlestick", 18.4f, .72f, 18.4f, 0, 1, solid: false); foreach (var (x, z) in new[] { (20.6f, 16.5f), (25.4f, 17.3f) }) Pillar(x, z, S.Plinth);
            // crypt: two rows of squat pillars and the dead between them
            foreach (float x in new[] { 19.9f, 25.1f }) foreach (float z in new[] { 21.5f, 25.5f }) Pillar(x, z, S.Plinth, .62f); Tomb(18.2f, 23.2f, 0); Tomb(25.6f, 25.0f - 1.6f, 0, true); Tomb(22.5f, 25.6f, 90); foreach (float x in new[] { 20.6f, 24.4f }) P("wooden_candlestick", x, 0, 26.6f, 0, 1.3f, solid: false);
            Niches(19.9f, 30.72f, 180, 5); Niches(17.32f, 29.0f, 90, 2); P("wooden_crate_01", 22.4f, 0, 28.3f, 14);
            // the passage and the founder's tomb
            for (int i = 0; i < 5; i++) Timbers(30.5f + i * 2.6f, 22.5f, true, .96f); Tomb(33.4f, 19.6f, 0); Niches(34.6f, 17.32f, 0, 4); P("gothic_statue", 36.3f, 0, 20.4f, 230, .8f);

            into = garage; level = 0; baseY = .05f;
            Workbench(6.4f, 25.5f, 3.2f); P("bench_vice_01", 7.4f, .9f, 25.4f, 180, 1, solid: false); P("handsaw_wood", 6.9f, .9f, 25.4f, 70, 1, solid: false); P("hand_truck", 4.7f, 0, 20.6f, 60); P("rusted_spade_01", 10.7f, 0, 20.3f, 270, 1, solid: false, tilt: -6); P("rusted_spade_01", 10.7f, 0, 20.7f, 268, 1, solid: false, tilt: -7); P("sledgehammer_01", 10.7f, 0, 21.2f, 270, 1, solid: false, tilt: -6); P("wooden_ladder", 9.9f, 0, 19.6f, 0, 1.2f);
            P("wine_barrel_01", 4.7f, 0, 23.0f, 0, .9f); P("old_tyre", 9.6f, 0, 25.6f, 0, 1, solid: false); P("cardboard_box_01", 8.2f, 0, 19.6f, 15); P("metal_jerrycan", 10.5f, 0, 23.4f, 260);

            into = grounds; baseY = 0;
            P("dead_tree_trunk", 13.0f, 0, 33.6f, 60); P("painted_wooden_bench", 29.6f, 0, 18.0f, 270, 1.05f); P("stone_fire_pit", 13.6f, 0, 27.4f, 0, .8f); P("gothic_statue", 29.3f, 0, 25.4f, 250, 1.05f); P("wooden_bucket_01", 15.9f, 0, 30.6f, 0); P("planter_box_01", 17.4f, 0, 12.3f, 0, 1, solid: false); P("planter_box_01", 27.2f, 0, 12.3f, 0, 1, solid: false); P("wooden_barrels_01", 11.9f, 0, 24.4f, 0, 1.1f, "barrel01");
        }

        // ---- made for it -------------------------------------------------------------------------------------

        void Pew(float x, float z, float yaw, float w)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, .44f, 0), new Vector3(w, .05f, .42f), .012f, S.Walnut, 1); var o = k.M; k.M = Matrix4x4.TRS(new Vector3(0, .72f, -.23f), Quaternion.Euler(-8, 0, 0), Vector3.one); k.Soft(Vector3.zero, new Vector3(w, .56f, .04f), .01f, S.Walnut, 1); k.M = o; k.BoxAt(new Vector3(0, .86f, -.36f), new Vector3(w, .03f, .16f), S.Walnut);
            foreach (int s in new[] { -1, 1 }) { k.Soft(new Vector3(s * w / 2, .48f, -.06f), new Vector3(.06f, .96f, .52f), .02f, S.Walnut, 2); k.Soft(new Vector3(s * w / 2, .99f, -.1f), new Vector3(.09f, .08f, .36f), .03f, S.Walnut, 2); } Hm(k, "Pew", x, 0, z, yaw);
        }
        void Altar(float x, float z)
        {
            var k = new MeshKit(); k.Box(new Vector3(-1.25f, 0, -.34f), new Vector3(1.25f, .92f, .34f), S.Walnut); k.Soft(new Vector3(0, .95f, 0), new Vector3(2.7f, .07f, .8f), .015f, S.Counter, 1); k.Box(new Vector3(-1.3f, .955f, -.415f), new Vector3(1.3f, .99f, .36f), S.Trim); k.Box(new Vector3(-.5f, .35f, -.42f), new Vector3(.5f, .985f, -.4f), S.RugRed); for (int i = -2; i <= 2; i++) if (i != 0) k.BoxAt(new Vector3(i * .5f, .46f, -.35f), new Vector3(.06f, .8f, .03f), S.Brass);
            k.BoxAt(new Vector3(0, 1.45f, .3f), new Vector3(.055f, .9f, .055f), S.Brass); k.BoxAt(new Vector3(0, 1.62f, .3f), new Vector3(.5f, .055f, .055f), S.Brass); k.Lathe(new Vector3(0, .98f, .3f), S.Brass, 16, new(0, 0), new(.11f, 0), new(.09f, .03f), new(.03f, .06f), new(0, .07f)); Hm(k, "Altar", x, 0, z, 0);
        }
        void Lectern(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Lathe(Vector3.zero, S.Walnut, 8, new(0, 0), new(.24f, 0), new(.22f, .06f), new(.06f, .12f), new(.05f, .95f), new(.09f, 1.02f), new(0, 1.03f)); k.M = Matrix4x4.TRS(new Vector3(0, 1.1f, 0), Quaternion.Euler(-24, 0, 0), Vector3.one); k.BoxAt(Vector3.zero, new Vector3(.52f, .03f, .4f), S.Walnut); k.BoxAt(new Vector3(0, .035f, 0), new Vector3(.42f, .035f, .3f), S.Trim); Hm(k, "Lectern", x, 0, z, yaw);
        }
        void Font(float x, float z)
        {
            var k = new MeshKit(); k.Lathe(Vector3.zero, S.Plinth, 8, new(0, 0), new(.42f, 0), new(.42f, .12f), new(.2f, .2f), new(.17f, .6f), new(.4f, .78f), new(.44f, 1.0f), new(.34f, 1.0f), new(.28f, .86f), new(0, .84f)); k.Lathe(new Vector3(0, .95f, 0), S.DarkGlass, 24, new(.33f, 0), new(0, .002f)); Hm(k, "Font", x, 0, z, 0);
        }
        void Harmonium(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, .5f, -.05f), new Vector3(1.3f, 1.0f, .5f), .015f, S.Walnut, 1); k.Soft(new Vector3(0, .76f, .3f), new Vector3(1.24f, .1f, .34f), .012f, S.Walnut, 1); k.BoxAt(new Vector3(0, .825f, .34f), new Vector3(1.08f, .02f, .2f), S.Trim); for (int i = 0; i < 26; i++) if (i % 7 is not (2 or 6)) k.BoxAt(new Vector3(-.51f + i * .041f, .845f, .3f), new Vector3(.02f, .025f, .12f), S.Rubber);
            k.M = Matrix4x4.TRS(new Vector3(0, 1.17f, .02f), Quaternion.Euler(-14, 0, 0), Vector3.one); k.BoxAt(Vector3.zero, new Vector3(.9f, .34f, .025f), S.Walnut); k.BoxAt(new Vector3(.05f, 0, .02f), new Vector3(.4f, .28f, .012f), S.Trim); k.M = Matrix4x4.identity; foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(s * .16f, .1f, .28f), new Vector3(.22f, .03f, .28f), S.Iron); Hm(k, "Harmonium", x, 0, z, yaw);
        }
        void Confessional(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Box(new Vector3(-.85f, 0, -.5f), new Vector3(.85f, 2.15f, -.44f), S.Walnut); foreach (float s in new[] { -.85f, 0, .8f }) k.Box(new Vector3(s, 0, -.5f), new Vector3(s + .05f, 2.15f, .4f), S.Walnut); k.Soft(new Vector3(0, 2.2f, -.05f), new Vector3(1.86f, .12f, 1.05f), .02f, S.Walnut, 1); k.Box(new Vector3(-.82f, .05f, .3f), new Vector3(0, 2.1f, .34f), S.Curtain); k.Box(new Vector3(.05f, 0, .3f), new Vector3(.8f, 1.0f, .36f), S.Walnut); k.Box(new Vector3(-.8f, .42f, -.44f), new Vector3(.8f, .47f, -.05f), S.Walnut); Hm(k, "Confessional", x, 0, z, yaw);
        }
        void BellRopes(float x, float z)
        {
            var k = new MeshKit(); foreach (var (dx, dz, sway) in new[] { (0f, 0f, 0f), (1.3f, .2f, .22f), (.6f, -1.1f, 0f) }) { var top = new Vector3(dx, 2.72f, dz); var end = new Vector3(dx + sway, .75f, dz + sway * .5f); k.Rod(top, end, .016f, S.Boards, 6); k.Rod(end + Vector3.up * .15f, end + Vector3.up * .75f, .032f, S.RugRed, 8); k.Lathe(top - Vector3.up * .04f, S.Iron, 12, new(.02f, 0), new(.1f, .02f), new(.1f, .05f)); } Hm(k, "Bell ropes", x, 0, z, 0, false);
        }
    }
}

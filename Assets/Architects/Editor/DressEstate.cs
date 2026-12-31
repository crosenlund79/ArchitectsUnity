using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>Aldermoor House, furnished twice: once by the family, with what could not be sold, and once by the school, with what was not worth taking away.</summary>
    sealed partial class HouseDressing
    {
        void Estate()
        {
            House(0);
            // great hall: a chandelier, a dead fire, and the family watching the door
            H("lantern_chandelier_01", 11f, 0, 4.5f, 0, 1.3f, solid: false).transform.localPosition += Vector3.up * 1.75f; Rug(S.RugRed, 10.9f, 3.6f, 2.0f, 5.4f, 0); Hm(Hearth(1.7f, true), "Hall fireplace", 13.68f, 0, 6.2f, 270); H("vintage_grandfather_clock_01", 8.45f, 0, 9.6f, 180); H("painted_wooden_bench", 12.6f, 0, .45f, 0, .9f); H("side_table_01", 8.5f, 0, .5f, 45); H("marble_bust_01", 8.5f, .6f, .5f, 30, 1, solid: false); Wall("fancy_picture_frame_01", 13.91f, 2.05f, 6.2f, 270, 1.6f); Wall("fancy_picture_frame_01", 13.91f, 1.7f, 1.6f, 270, 1.3f); Wall("ornate_mirror_01", 8.09f, 1.4f, 1.7f, 90, 1.1f); H("gothic_statue", 13.45f, 0, 9.4f, 225, .8f);
            // refectory: laid once a day, for one
            foreach (float z in new[] { 1.9f, 4.7f }) { Hm(Trestle(4.6f), "Refectory table", 3.4f, 0, z, 0); foreach (int s in new[] { -1, 1 }) Hm(Form(4.2f), "Bench", 3.4f, 0, z + s * .72f, 0, false); }
            H("tea_set_01", 4.6f, .78f, 1.9f, 10, .9f, solid: false); H("wooden_candlestick", 3.2f, .78f, 1.9f, 0, solid: false); H("vintage_cabinet_01", .45f, 0, 5.4f, 90, .9f); Hm(Hearth(1.4f, false), "Refectory fireplace", .32f, 0, 1.6f, 90); Wall("hanging_picture_frame_02", 5.6f, 1.6f, 6.91f, 180); Wall("wall_clock", 7.91f, 2.0f, 3.4f, 270);
            // library
            H("wooden_table_02", 17.4f, 0, 3.0f, 0, 1.1f); H("dining_chair_02", 17.4f, 0, 3.95f, 180, solid: false); H("decorative_book_set_01", 16.6f, .8f, 2.9f, 20, 1, solid: false); foreach (float x in new[] { 15.0f, 16.4f }) Bookcase(x, 6.72f, 180); Bookcase(21.72f, 5.2f, 270); Bookcase(21.72f, 1.3f, 270); Bookcase(14.28f, 5.2f, 90); Bookcase(14.28f, 1.4f, 90); H("ArmChair_01", 19.9f, 0, 1.3f, 320); H("ArmChair_01", 16.0f, 0, 1.0f, 30); H("wooden_ladder", 21.3f, 0, 3.9f, 270, .9f, solid: false); Rug(S.RugBlue, 18.2f, 3.2f, 3.4f, 2.6f, 0); H("side_table_01", 18.8f, 0, .7f, 0);
            // schoolroom: eight desks and a board that has been written on
            for (int r = 0; r < 2; r++) for (int c = 0; c < 3; c++) { H("SchoolDesk_01", 15.5f + c * 1.5f, 0, 8.3f + r * 1.7f, 90, .9f); H("SchoolChair_01", 14.9f + c * 1.5f, 0, 8.3f + r * 1.7f, 90, .9f, solid: false); } H("standing_chalkboard_01", 21.35f, 0, 7.9f, 270, .95f); H("metal_office_desk", 20.6f, 0, 9.5f, 270, .85f); H("binder_notebook", 20.6f, .69f, 9.9f, 80, 1, "binder_notebook_closed", solid: false); Bookcase(20.6f, 11.72f, 180); Wall("hanging_picture_frame_03", 14.09f, 1.6f, 10.6f, 90);
            // study
            H("wooden_table_02", 18.2f, 0, 14.05f, 0); H("dining_chair_02", 18.2f, 0, 14.95f, 180, solid: false); H("GothicCabinet_01", 14.45f, 0, 15.0f, 90, .85f); Bookcase(20.0f, 12.28f, 0); H("mid_century_lounge_chair", 20.4f, 0, 13.9f, 240); Rug(S.RugRed, 17.8f, 14.0f, 2.6f, 2.0f, 0); H("vintage_microscope", 17.5f, .8f, 14.3f, 160, 1, solid: false); Wall("fancy_picture_frame_01", 21.91f, 1.55f, 14.9f, 270, 1.1f);
            // garden room: the piano, and chairs for an audience that is not coming
            Piano(8.6f, 11.4f, 90); foreach (var (x, z, y) in new[] { (10.6f, 13.8f, 250f), (11.7f, 13.4f, 262f), (12.6f, 14.6f, 240f) }) H("dining_chair_02", x, 0, z, y, solid: false); H("sofa_02", 13.3f, 0, 12.0f, 270, .85f); H("potted_plant_01", 13.4f, 0, 15.4f, 0, 1.2f); H("potted_plant_02", 8.6f, 0, 15.4f, 0, 1.2f); Rug(S.RugBlue, 11.0f, 12.8f, 2.6f, 3.2f, 0);
            // kitchen and the passage with its bells
            Hm(RangeStove(), "Kitchen range", .5f, 0, 11.3f, 90); H("painted_wooden_table", 3.0f, 0, 11.3f, 90, 1.15f); foreach (float x in new[] { 2.2f, 3.8f }) H("wooden_stool_01", x, 0, 11.3f, 0, 1, solid: false); Counter(3.2f, 15.6f, 0, 3.2f, .62f, .91f, true); H("painted_wooden_cabinet", 4.2f, 0, 8.4f, 0, .95f, null, "zz"); Shelf(3.4f, 1.55f, 15.84f, 180, 2.2f); H("brass_pan_01", 2.2f, .91f, 15.6f, 70, solid: false); H("wooden_barrels_01", 5.4f, 0, 15.3f, 0, .9f, "barrel02"); H("wicker_basket_01", 3.0f, .9f, 11.7f, 15, solid: false);
            var bells = new MeshKit(); bells.BoxAt(Vector3.zero, new Vector3(1.9f, .16f, .04f), S.DarkTrim); for (int i = 0; i < 9; i++) { float x = -.82f + i * .205f; bells.Rod(new Vector3(x, 0, .02f), new Vector3(x, -.05f, .13f), .006f, S.Iron, 4); bells.Lathe(new Vector3(x, -.13f, .13f), S.Brass, 12, new(.045f, 0), new(.03f, .05f), new(0, .08f)); } Attach(Hm(bells, "Servants' bells", 4.9f, 2.25f, 7.95f, 180, false), 180); H("painted_wooden_bench", 1.0f, 0, 7.68f, 180, .7f, solid: false); H("rubber_boots", 6.3f, 0, 15.6f, 200, 1, "dirt", solid: false);

            House(1);
            // dormitory
            for (int i = 0; i < 4; i++) { if (i != 3) Bed(1.0f + i * 1.75f, 1.2f, false, i == 1); Bed(new[] { 1.0f, 2.35f, 5.1f, 6.5f }[i], 5.75f, true, false); if (i < 3) Locker(1.85f + i * 1.75f, .4f, 0); } Locker(.36f, 6.6f, 180); Locker(1.8f, 6.6f, 180); Rug(S.RugBlue, 3.8f, 3.4f, 4.6f, .9f, 0); H("painted_wooden_chair_01", 6.9f, 0, .7f, 300, solid: false); Wall("hanging_picture_frame_03", .09f, 1.6f, 1.9f, 90);
            // gallery
            Rug(S.RugRed, 11.2f, 5.0f, 1.3f, 7.4f, 0); foreach (float z in new[] { 1.2f, 5.2f }) Wall("fancy_picture_frame_01", 13.91f, 1.65f, z, 270, 1.35f); H("ceramic_vase_01", 13.4f, 0, 9.4f, 0, 1.2f); H("painted_wooden_bench", 13.4f, 0, 5.2f, 270, .8f); H("vintage_grandfather_clock_01", 10.0f, 0, .4f, 0, .9f); H("gothic_statue", 13.4f, 0, .6f, 320, .75f);
            // sanatorium
            Bed(15.2f, 1.25f, false); Bed(17.6f, 1.25f, false, true); Bed(20.3f, 1.25f, false); Locker(16.4f, .4f, 0); Locker(18.7f, .4f, 0); Screen(19.0f, 1.8f, 90); Trolley(20.2f, 4.2f, 0); H("wheelchair_01", 15.2f, 0, 5.8f, 140); Wardrobe(16.8f, 6.68f, 180, 1.0f, .55f, 1.95f, S.CabinetPaint); H("metal_stool_01", 17.0f, 0, 3.2f, 0, .7f, solid: false);
            // state bedroom: the only bed in the house that is made
            H("GothicBed_01", 20.7f, 0, 9.5f, 270); H("ClassicNightstand_01", 21.6f, 0, 11.0f, 270); H("ClassicNightstand_01", 21.6f, 0, 8.0f, 270); Hm(Hearth(1.4f, false), "Bedroom fireplace", 16.4f, 0, 11.7f, 180).transform.localPosition += new Vector3(2.4f, 0, 0); Wardrobe(14.4f, 10.9f, 90, 1.3f, .65f, 2.2f, S.Walnut); H("ArmChair_01", 17.3f, 0, 10.4f, 20); Rug(S.RugRed, 18.0f, 9.4f, 2.4f, 2.8f, 0); Wall("ornate_mirror_01", 15.6f, 1.4f, 7.09f, 0, 1.1f); H("vintage_wooden_drawer_01", 15.6f, 0, 7.45f, 0, .85f, null, "zz");
            // matron, washroom
            H("old_bed_frame", 1.0f, 0, 10.7f, 180, .95f); Bedding(1.0f, 10.7f, .82f, 1.8f, S.Blanket); H("ClassicNightstand_01", .4f, 0, 8.45f, 90, .95f); H("Rockingchair_01", 3.4f, 0, 9.0f, 210); Wardrobe(4.8f, 11.65f, 180, 1.0f, .6f, 2.0f, S.Walnut); Rug(S.RugBlue, 2.9f, 10.2f, 1.6f, 1.6f, 0);
            Bathtub(.6f, 14.8f); Bathtub(2.0f, 14.8f); Toilet(5.2f, 12.5f, 0); foreach (float x in new[] { .8f, 1.7f, 2.6f }) Basin(x, 12.3f, 0); Wall("ornate_mirror_01", 1.7f, 1.35f, 12.09f, 0, .6f); Screen(3.4f, 14.9f, 90);
            // prayer room
            Hm(Trestle(1.7f), "Altar table", 11f, 0, 14.9f, 0); H("wooden_candlestick", 10.4f, .78f, 14.9f, 0, solid: false); H("wooden_candlestick", 11.6f, .78f, 14.9f, 0, solid: false); foreach (float z in new[] { 12.2f, 13.3f }) { Pew(9.4f, z, 0, 1.7f); Pew(12.6f, z, 0, 1.7f); } Hm(Cross(), "Cross", 11f, 1.5f, 15.88f, 0, false);
            // box room: trunks, a school play, and the dolls
            foreach (var (x, z, y) in new[] { (14.6f, 15.4f, 10f), (15.5f, 15.5f, -6f), (21.3f, 13.2f, 80f), (14.6f, 14.6f, 92f) }) H("vintage_suitcase", x, 0, z, y, 1.15f, "suitcase_02"); H("cardboard_box_01", 19.2f, 0, 15.5f, 12, 1.1f); H("cardboard_box_01", 21.4f, 0, 14.4f, 70, 1.1f); H("wooden_crate_01", 17.6f, 0, 12.5f, 5); H("painted_wooden_shelves", 21.6f, 0, 12.6f, 270, 1); H("Rockingchair_01", 19.8f, 0, 13.6f, 200, .7f, solid: false); H("carved_wooden_elephant", 17.6f, .35f, 12.5f, 30, 1, solid: false); H("filmstrip_projector_8mm", 14.55f, .34f, 15.4f, 30, 1, solid: false);
            H("wooden_bucket_01", 6.4f, 0, 15.6f, 0, .8f, solid: false); H("wooden_broom", 1.2f, 0, 7.8f, 190, solid: false, tilt: -4);

            House(2);
            Hm(RangeStove(), "Old range", .5f, 0, 4.0f, 90); H("wooden_table_02", 3.4f, 0, 3.8f, 0, 1.15f); H("wooden_barrels_01", 6.9f, 0, .9f, 0); H("wooden_barrels_01", 1.0f, 0, .9f, 60); Rack(X(3.8f), Z(.45f), 0, 2.4f, true); H("wooden_bucket_01", 5.3f, 0, 7.6f, 0); Pillar(X(5.2f), Z(5.6f), S.Stone, .45f, 2.75f);
            foreach (float z in new[] { 1.5f, 6.4f }) foreach (float x in new[] { 10.4f, 13.9f }) if (!(z < 2 && x > 13)) Hm(WineRack(), "Wine rack", x, 0, z, 0); H("wine_barrel_01", 8.6f, 0, 8.3f, 0); H("wine_barrel_01", 9.5f, 0, 8.4f, 30); H("wine_barrel_01", 8.6f, 0, .7f, 60); Pillar(X(12.2f), Z(4.2f), S.Stone, .45f, 2.75f);
            Furnace(X(3.2f), Z(13.4f), 0); Coal(X(5.9f), Z(14.1f), 1.4f, 1.4f); H("rusted_spade_01", 5.4f, 0, 12.6f, 200, 1, solid: false, tilt: -6); H("power_box_01", .12f, 1.25f, 11.4f, 90, 1, solid: false); Pipes(X(16.1f), X(27.6f), Z(4.86f), 2.4f); foreach (float x in new[] { 18.5f, 21.5f, 24.5f }) Timbers(X(x), Z(4.5f), false, 1);
            foreach (float z in new[] { 6.0f, 7.0f }) H("drawer_cabinet", 16.45f, 0, z, 90, .9f); Bookcase(18.6f, 9.7f, 180); H("wooden_table_02", 21.1f, 0, 7.5f, 90, .75f); H("wooden_crate_01", 21.4f, 0, 5.6f, 5); H("wooden_candlestick", 21.1f, .8f, 7.9f, 0, solid: false); H("cardboard_box_01", 20.6f, 0, 9.5f, 12);

            Shed('W');
            Stall(42.6f, 20.4f, 2.4f, 2.6f); Stall(37.6f, 16.0f, 2.4f, 2.4f); Hay(42.9f, 17.2f, 90, 3); Hay(37.2f, 21.3f, 0, 2); P("covered_car", 40.0f, 0, 17.3f, 0, .96f); P("wooden_barrels_01", 43.4f, 0, 14.7f, 0, 1, "barrel01"); P("wooden_bucket_01", 41.0f, 0, 21.4f, 0); Workbench(39.4f, 21.5f, 1.6f);
            Shed('Q');
            foreach (var (x, z) in new[] { (2.6f, 18.7f), (2.6f, 20.4f), (2.6f, 25.4f), (7.4f, 18.6f), (7.4f, 25.6f), (7.4f, 20.6f) }) Make(Tub(), "Orange tree", x, 0, z, x * 60 + z * 40); P("painted_wooden_table", 4.6f, 0, 23.6f, 0, .85f); P("watering_can_metal_01", 5.0f, .76f, 23.6f, 130, solid: false); P("painted_wooden_bench", 4.6f, 0, 18.5f, 0, .9f); P("planter_box_01", 2.6f, 0, 23.2f, 90, 1);

            Outside();
            Make(Vehicles.Sedan(Vehicles.PaintNight, false, Vehicles.PaintNight), "The family car", 31.4f, 0, 11.4f, 176); foreach (float x in new[] { 17.4f, 26.6f }) { var p = new MeshKit(); p.Box(new Vector3(-.4f, 0, -.4f), new Vector3(.4f, 1.0f, .4f), S.Stone); p.Box(new Vector3(-.48f, 1, -.48f), new Vector3(.48f, 1.12f, .48f), S.Concrete); Make(p, "Plinth", x, 0, 10.0f, 0); P("gothic_statue", x, 1.12f, 10.0f, 180, .8f, solid: false); }
            P("painted_wooden_bench", 25.8f, 0, 30.5f, 180, 1.0f); P("painted_wooden_bench", 18.0f, 0, 30.5f, 180, 1.0f); P("wooden_bucket_01", 35.4f, 0, 21.4f, 0); P("hand_truck", 35.3f, 0, 16.4f, 120, 1); P("planter_box_01", 35.0f, 0, 24.0f, 90);
        }

        // ---- made for it -------------------------------------------------------------------------------------

        /// <summary>A stone chimneypiece, its opening to +z. laid: logs in the grate.</summary>
        MeshKit Hearth(float w, bool laid)
        {
            var k = new MeshKit(); float o = w * .3f; foreach (int s in new[] { -1, 1 }) { k.Box(new Vector3(s > 0 ? o : -w / 2, 0, -.22f), new Vector3(s > 0 ? w / 2 : -o, 1.12f, .2f), S.Porcelain); k.BoxAt(new Vector3(s * (w / 2 - .12f), .56f, .22f), new Vector3(.16f, 1.0f, .05f), S.Trim); } k.Box(new Vector3(-w / 2, .86f, -.22f), new Vector3(w / 2, 1.14f, .2f), S.Porcelain); k.Soft(new Vector3(0, 1.18f, .02f), new Vector3(w + .24f, .08f, .56f), .025f, S.Porcelain, 2); k.Box(new Vector3(-o, 0, -.22f), new Vector3(o, .86f, -.14f), S.Rubber); k.Box(new Vector3(-w / 2 - .1f, 0, .2f), new Vector3(w / 2 + .1f, .03f, .5f), S.Flags); foreach (int s in new[] { -1, 1 }) k.Rod(new Vector3(s * o * .7f, 0, .12f), new Vector3(s * o * .7f, .34f, .12f), .02f, S.Iron, 6); k.Rod(new Vector3(-o * .7f, .2f, .12f), new Vector3(o * .7f, .2f, .12f), .014f, S.Iron, 5); if (laid) for (int i = 0; i < 4; i++) k.Rod(new Vector3(-o * .7f + i * .03f, .14f + i % 2 * .13f, -.06f + i * .04f), new Vector3(o * .7f - i * .05f, .16f + i % 2 * .1f, .02f + i * .02f), .055f, S.Bark, 8);
            k.Soft(new Vector3(-w * .36f, 1.34f, 0), new Vector3(.12f, .24f, .1f), .03f, S.Brass, 2); return k;
        }
        MeshKit Trestle(float w) { var k = new MeshKit(); k.Soft(new Vector3(0, .75f, 0), new Vector3(w, .06f, .82f), .015f, S.Counter, 2); foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 - .4f); k.BoxAt(new Vector3(x, .38f, 0), new Vector3(.09f, .7f, .16f), S.DarkTrim); k.BoxAt(new Vector3(x, .05f, 0), new Vector3(.12f, .1f, .74f), S.DarkTrim); k.BoxAt(new Vector3(x, .69f, 0), new Vector3(.12f, .08f, .7f), S.DarkTrim); } k.BoxAt(new Vector3(0, .3f, 0), new Vector3(w - .8f, .1f, .05f), S.DarkTrim); return k; }
        MeshKit Form(float w) { var k = new MeshKit(); k.Soft(new Vector3(0, .43f, 0), new Vector3(w, .045f, .28f), .012f, S.Counter, 1); foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(s * (w / 2 - .35f), .21f, 0), new Vector3(.05f, .42f, .24f), S.DarkTrim); return k; }
        /// <summary>Shelves to the ceiling, books on all of them. Its back at -z.</summary>
        void Bookcase(float x, float z, float yaw)
        {
            var k = new MeshKit(); var r = new System.Random((int)(x * 31 + z * 7)); const float w = 1.3f, h = 2.5f, d = .32f; foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(s * w / 2, h / 2, 0), new Vector3(.05f, h, d), S.DarkTrim); k.Box(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, h, -d / 2 + .02f), S.DarkTrim); k.Soft(new Vector3(0, h + .04f, .01f), new Vector3(w + .12f, .1f, d + .08f), .02f, S.DarkTrim, 2); k.Box(new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, .16f, d / 2 + .01f), S.DarkTrim);
            var ms = new[] { S.Leather, S.RustRed, S.CabinetPaint, S.Walnut, S.Counter, S.RugBlue }; for (int i = 0; i < 6; i++) { float y = .16f + i * .38f; k.Box(new Vector3(-w / 2, y, -d / 2), new Vector3(w / 2, y + .025f, d / 2), S.DarkTrim); for (float c = -w / 2 + .04f; c < w / 2 - .08f;) { float t = .025f + (float)r.NextDouble() * .035f, b = .2f + (float)r.NextDouble() * .1f; if (r.NextDouble() < .06) { c += .12f; continue; } k.Box(new Vector3(c, y + .025f, -d / 2 + .03f), new Vector3(c + t - .003f, y + .025f + b, d / 2 - .05f - (float)r.NextDouble() * .03f), ms[r.Next(ms.Length)]); c += t; } }
            Hm(k, "Bookcase", x, 0, z, yaw);
        }
        /// <summary>A cottage piano with its candle brackets, the keys to +z.</summary>
        void Piano(float x, float z, float yaw)
        {
            var k = new MeshKit(); k.Soft(new Vector3(0, .6f, -.12f), new Vector3(1.5f, 1.18f, .36f), .02f, S.Walnut, 2); k.Soft(new Vector3(0, 1.22f, -.1f), new Vector3(1.58f, .05f, .44f), .015f, S.Walnut, 2); k.Soft(new Vector3(0, .68f, .2f), new Vector3(1.5f, .1f, .34f), .02f, S.Walnut, 2); k.Box(new Vector3(-.68f, .735f, .1f), new Vector3(.68f, .752f, .34f), S.Porcelain); for (int i = 0; i < 35; i++) if (i % 7 is not (2 or 6)) k.Box(new Vector3(-.668f + i * .0385f, .75f, .1f), new Vector3(-.65f + i * .0385f, .768f, .25f), S.Rubber); foreach (int s in new[] { -1, 1 }) { k.Lathe(new Vector3(s * .66f, 0, .3f), S.Walnut, 12, new(.05f, 0), new(.03f, .1f), new(.05f, .4f), new(.035f, .63f)); k.Rod(new Vector3(s * .5f, 1.0f, .07f), new Vector3(s * .5f, .98f, .2f), .01f, S.Brass, 6); k.Lathe(new Vector3(s * .5f, .99f, .2f), S.Trim, 8, new(.014f, 0), new(.014f, .13f), new(0, .13f)); } k.BoxAt(new Vector3(0, 1.0f, .075f), new Vector3(.6f, .28f, .012f), S.DarkTrim); foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(s * .07f, .06f, .12f), new Vector3(.05f, .03f, .16f), S.Brass); Hm(k, "Piano", x, 0, z, yaw); H("wooden_stool_01", x + .75f, 0, z, 0, 1, solid: false);
        }
        MeshKit RangeStove() { var k = new MeshKit(); k.Soft(new Vector3(0, .45f, 0), new Vector3(1.7f, .86f, .72f), .02f, S.Iron, 2); k.Soft(new Vector3(0, .9f, .02f), new Vector3(1.8f, .05f, .8f), .015f, S.Iron, 2); for (int i = 0; i < 4; i++) { k.Lathe(new Vector3(-.6f + i * .4f, .925f, 0), S.RadioGrey, 20, new(.14f, 0), new(.13f, .012f), new(0, .012f)); } foreach (float x in new[] { -.52f, .1f, .6f }) { k.Soft(new Vector3(x, .5f, .37f), new Vector3(.46f, .46f, .03f), .012f, S.RadioGrey, 1); k.Rod(new Vector3(x - .14f, .68f, .4f), new Vector3(x + .14f, .68f, .4f), .012f, S.Brass, 6); } k.Rod(new Vector3(-.85f, .82f, .43f), new Vector3(.85f, .82f, .43f), .014f, S.Brass, 6); k.Rod(new Vector3(.5f, .9f, -.2f), new Vector3(.5f, 2.6f, -.2f), .09f, S.Iron, 12); k.Box(new Vector3(-.9f, .9f, -.38f), new Vector3(.9f, 1.7f, -.34f), S.BathTile); return k; }
        MeshKit WineRack() { var k = new MeshKit(); const float w = 2.0f, h = 1.85f; for (int i = 0; i <= 6; i++) k.Box(new Vector3(-w / 2, i * h / 6, -.2f), new Vector3(w / 2, i * h / 6 + .03f, .2f), S.BarnWood); for (int i = 0; i <= 4; i++) k.Box(new Vector3(-w / 2 + i * w / 4 - .02f, 0, -.2f), new Vector3(-w / 2 + i * w / 4 + .02f, h, .2f), S.BarnWood); var r = new System.Random(8); for (int j = 0; j < 6; j++) for (int i = 0; i < 20; i++) if (r.NextDouble() < .55) k.Rod(new Vector3(-w / 2 + .06f + i * .099f, j * h / 6 + .075f, -.16f), new Vector3(-w / 2 + .06f + i * .099f, j * h / 6 + .075f, .22f), .036f, r.Next(3) == 0 ? S.DarkGlass : S.CabinetPaint, 8); return k; }
        MeshKit Cross() { var k = new MeshKit(); k.BoxAt(new Vector3(0, .1f, 0), new Vector3(.08f, .95f, .05f), S.Walnut); k.BoxAt(new Vector3(0, .3f, 0), new Vector3(.52f, .08f, .05f), S.Walnut); return k; }
        /// <summary>A small orange tree in a painted box, not quite dead.</summary>
        static MeshKit Tub()
        {
            var k = new MeshKit(); k.Box(new Vector3(-.3f, .05f, -.3f), new Vector3(.3f, .58f, .3f), S.FencePaint); foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) { k.BoxAt(new Vector3(s * .3f, .33f, t * .3f), new Vector3(.07f, .66f, .07f), S.Trim); } k.Box(new Vector3(-.27f, .55f, -.27f), new Vector3(.27f, .57f, .27f), S.Pile); k.Rod(new Vector3(0, .5f, 0), new Vector3(.03f, 1.35f, .02f), .035f, S.Bark, 7); var leaf = S.Card("fir_bough", new Color(.55f, .8f, .45f)); var r = new System.Random(4); float F(float a) => ((float)r.NextDouble() - .5f) * a;
            for (int i = 0; i < 42; i++) { var o = new Vector3(F(.8f), 1.6f + F(.8f), F(.8f)); if ((o - new Vector3(0, 1.6f, 0)).magnitude > .5f) continue; k.Card(o, new Vector3(F(1), F(.5f), F(1)).normalized * .13f, new Vector3(F(1), F(1), F(1)).normalized * .16f, leaf, (o - new Vector3(0, 1.4f, 0)).normalized); } return k;
        }
    }
}

using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>The Halfway: a reception with every key on its hook but one, five rooms furnished from the same catalogue in the same week, and under it all a laundry, a boiler and a shelter stocked for a fortnight.</summary>
    sealed partial class HouseDressing
    {
        void Motel()
        {
            House(0);
            // reception: the counter across the back, the keys behind it
            Hm(Desk(3.3f), "Reception counter", 1.95f, 0, 3.2f, 0); Hm(Keys(), "Key rack", 1.9f, 1.25f, 4.88f, 0, false); H("binder_notebook", 1.6f, 1.08f, 3.2f, 185, 1, "binder_notebook_closed", solid: false); H("alarm_clock_01", 3.2f, 1.08f, 3.25f, 180, 1, solid: false); H("sofa_02", 1.6f, 0, .62f, 0, .85f); H("potted_plant_02", 5.5f, 0, .5f, 0); H("side_table_01", .42f, 0, 1.55f, 90, .9f); H("metal_stool_01", 1.0f, 0, 4.25f, 0, .75f, solid: false); Wall("wall_clock", 5.91f, 1.95f, 1.2f, 270); Wall("hanging_picture_frame_02", .09f, 1.5f, 4.2f, 90); Rug(S.RugRed, 3.6f, 1.3f, 2.4f, 1.3f, 0);
            // office
            H("metal_office_desk", 7.3f, 0, 3.75f, 180, .95f); H("SchoolChair_01", 7.3f, 0, 4.45f, 180, solid: false); H("drawer_cabinet", 8.55f, 0, 1.9f, 270, .85f); H("vintage_radio_transceiver", 6.6f, .77f, 3.9f, 170, .8f, solid: false); Wall("vintage_telephone_wall_clock", 8.91f, 1.4f, 3.4f, 270); Wall("clipboard", 6.09f, 1.4f, 3.6f, 90);
            // coffee room: three tables, a counter and a pie case nobody has opened
            Counter(2.4f, 10.55f, 0, 3.6f, .62f, .93f, true); H("vintage_electric_kettle", 3.6f, .93f, 10.6f, 160, .9f, solid: false); H("pot_enamel_01", 1.1f, .93f, 10.6f, 30, solid: false); Shelf(2.4f, 1.55f, 10.82f, 180, 1.8f); Diner(1.2f, 7.3f); Diner(1.2f, 5.9f); Hm(Vending(S.RustRed), "Soda machine", 3.6f, 0, 5.5f, 180); Wall("hanging_picture_frame_01", 4.91f, 1.5f, 9.4f, 270);
            // back hall, staff room, linen room
            H("painted_wooden_bench", 5.36f, 0, 6.6f, 90, .75f); Lockers(X(.35f), Z(12.7f), 90, 3); H("painted_wooden_table", 1.9f, 0, 12.6f, 0, .7f); H("painted_wooden_chair_01", 1.9f, 0, 11.7f, 0, solid: false); Counter(7.1f, 13.58f, 0, 1.5f, .6f, .93f, false); H("wicker_basket_01", 7.6f, .93f, 13.6f, 20, solid: false); H("steel_frame_shelves_01", 4.4f, 0, 11.45f, 90, .8f); H("plastic_broom", 5.2f, 0, 13.8f, 10, solid: false, tilt: -4);
            for (int i = 0; i < 5; i++) Guestroom(9 + i * 4, i + 1);
            // the pipes behind the bathrooms: somebody has put a stool there
            Pipes(X(9.1f), X(28.6f), Z(13.72f), 2.45f); H("metal_stool_01", 15.7f, 0, 13.75f, 0, .7f, solid: false); H("cardboard_box_01", 20.4f, 0, 13.75f, 8, .7f, solid: false);

            House(1);
            Rug(S.RugBlue, 2.6f, 2.3f, 2.6f, 2.0f, 0); H("sofa_02", 2.5f, 0, .62f, 0); H("CoffeeTable_01", 2.4f, 0, 2.3f, 0, .9f); H("mid_century_lounge_chair", 4.3f, 0, 2.4f, 270); H("side_table_01", .45f, 0, 3.9f, 90); H("Television_01", 7.9f, .62f, 3.9f, 215); H("side_table_01", 7.9f, 0, 3.9f, 215, 1.1f); H("wooden_bookshelf_worn", 8.6f, 0, .8f, 270, .8f); Wall("hanging_picture_frame_03", .09f, 1.5f, 1.4f, 90); Wall("wall_clock", 4.2f, 1.9f, 4.91f, 180);
            Counter(.4f, 6.6f, 270, 1.6f, .62f, .91f, true); H("electric_stove", 1.4f, 0, 7.6f, 180, .9f); H("painted_wooden_table", 3.2f, 0, 7.45f, 0, .62f);
            H("GothicBed_01", 2.6f, 0, 12.75f, 180, .9f); H("ClassicNightstand_01", .35f, 0, 12.3f, 90); H("ClassicNightstand_01", .35f, 0, 9.1f, 90); Wardrobe(4.35f, 13.62f, 180, .95f, .6f, 2.05f, S.Walnut); H("vintage_wooden_drawer_01", 2.3f, 0, 8.5f, 0, .85f, null, "zz"); Wall("ornate_mirror_01", 2.3f, 1.35f, 8.09f, 0, .9f); Rug(S.RugRed, 2.4f, 10.4f, 2.0f, 1.3f, 0);
            H("painted_wooden_bench", 5.35f, 0, 7.8f, 90, .8f); H("cardboard_box_01", 7.6f, 0, 13.4f, 12); H("cardboard_box_01", 6.9f, 0, 13.55f, -8, .85f); Wall("hanging_picture_frame_02", 5.09f, 1.5f, 12.6f, 90);

            House(2);
            foreach (float x in new[] { 1.0f, 1.9f, 2.8f }) WashingMachine(x, .5f, 0); H("painted_wooden_table", 2.4f, 0, 3.2f, 0, 1.0f); H("wicker_basket_01", 3.0f, .84f, 3.2f, 20, solid: false); H("wicker_basket_01", 4.2f, 0, 1.0f, 60, 1.2f); H("wicker_basket_01", 6.4f, 0, .7f, 10, 1.3f); Bathtub(7.6f, 1.6f); Pipes(X(.2f), X(8.6f), Z(5.3f), 2.5f);
            Hm(Line(), "Washing line", 5.0f, 0, 2.6f, 0, false);
            Boiler(X(4.0f), Z(11.8f), 0, 2.8f); Coal(X(6.9f), Z(7.0f), 1.5f, 1.4f); H("rusted_spade_01", 6.9f, 0, 8.2f, 200, 1, solid: false, tilt: -6); H("power_box_01", .12f, 1.25f, 8.4f, 90, 1, solid: false); H("metal_jerrycan", .6f, 0, 6.6f, 20); Pipes(X(8.2f), X(28.8f), Z(13.78f), 2.35f);
            // the shelter: bunks, tins and a wireless
            Bunk(X(28.45f), Z(9.2f), 0); Bunk(X(20.55f), Z(11.4f), 0); Rack(X(24.0f), Z(8.35f), 0, 3.0f, true); Rack(X(26.9f), Z(8.3f), 0, 1.9f); H("painted_wooden_table", 22.4f, 0, 10.4f, 0, .9f); H("painted_wooden_chair_01", 21.9f, 0, 9.6f, 10, solid: false); H("vintage_radio_transceiver", 22.6f, .77f, 10.5f, 190, .9f, solid: false); Drums(X(26.5f), Z(12.3f), 2, S.CabinetPaint);

            Shed('W');
            Make(Vehicles.TowTruck(), "Tow truck", 41.0f, 0, 17.4f, 270); Workbench(39.7f, 21.5f, 2.6f); P("metal_tool_chest", 39.4f, .9f, 21.55f, 178, .8f, solid: false); P("bench_vice_01", 40.6f, .9f, 21.4f, 180, .9f, solid: false); foreach (var (x, z, y) in new[] { (43.4f, 21.3f, 0f), (43.4f, 21.3f, .22f), (43.4f, 21.3f, .44f) }) P("old_tyre", x, y, z, x * 40 + y * 90, 1, solid: y == 0); P("propane_tank", 43.5f, 0, 15.6f, 0);
            Shed('Q');
            DoubleBed(42.1f - Layout.HX, 32.0f - Layout.HZ, 90, S.RugRed, true); P("ClassicNightstand_01", 43.6f, 0, 30.4f, 270); Dresser(38.36f - Layout.HX, 33.6f - Layout.HZ, 90); P("barrel_stove", 39.0f, 0, 30.0f, 0, .75f); P("ArmChair_01", 40.4f, 0, 34.1f, 200, .9f); P("vintage_suitcase", 43.4f, 0, 34.4f, 200, 1, "suitcase_02"); Rug(S.RugBlue, 40.2f - Layout.HX, 31.8f - Layout.HZ, 1.6f, 2.0f, 0);

            Outside();
            // what stands along the walk, and in the court
            baseY = .18f; Make(IceMachine(), "Ice machine", X(28.4f), 0, Z(6.65f), 180); foreach (float x in new[] { 11.9f, 19.9f }) { P("painted_wooden_chair_01", X(x + .1f), 0, Z(6.6f), 184, .95f, solid: false); } baseY = 0;
            foreach (var (paint, x, z, yaw) in new[] { (Vehicles.PaintSea, 18.2f, 21.0f, 88f), (Vehicles.PaintRose, 25.9f, 21.1f, 92f) }) Make(Vehicles.Sedan(paint), "Saloon car", x, 0, z, -yaw); Make(Vehicles.Sedan(Vehicles.PaintSand, true), "Station wagon", 33.4f, 0, 20.9f, -94);
            foreach (float z in new[] { 24.8f, 25.7f }) P("metal_trash_can", 35.6f, 0, z, z * 50, 1, "metal_trash_can|lid|handle", "rust"); P("propane_tank", 36.6f, 0, 31.4f, 0, 1.3f); P("wooden_crate_01", 36.7f, 0, 20.6f, 12);
            Make(Booth(), "Telephone box", 14.6f, 0, 16.9f, 0);
        }

        /// <summary>One guest room, x0 its west side: bed, dresser, chair, wardrobe, bathroom. What differs is what the last guest left.</summary>
        void Guestroom(int x0, int n)
        {
            var cover = n % 2 == 1 ? S.RugRed : S.RugBlue; DoubleBed(x0 + 2.92f, 9.15f, 90, cover, n is 2 or 5); H("ClassicNightstand_01", x0 + 3.68f, 0, 8.1f, 270, .95f); Dresser(x0 + .33f, n == 5 ? 8.6f : 9.5f, 90); if (n is 1 or 2 or 4) H("Television_01", x0 + .36f, .82f, 9.35f, 90, .78f, solid: false); H("GreenChair_01", x0 + 2.75f, 0, 7.62f, n * 20 - 40, .85f, solid: false); Rug(n % 2 == 1 ? S.RugBlue : S.RugRed, x0 + 1.4f, 8.9f, .9f, 1.7f, 0); Wall(n % 2 == 0 ? "hanging_picture_frame_01" : "hanging_picture_frame_03", x0 + 3.91f, 1.55f, 9.5f, 270, .9f);
            if (n is 1 or 3) Wardrobe(x0 + 3.45f, 12.6f, 180, .9f, .58f, 2.0f, S.Walnut); else H("painted_wooden_shelves", x0 + 3.75f, 0, 12.4f, 270, .8f);
            Bathtub(x0 + .42f, 11.95f); Toilet(x0 + 1.5f, 12.62f, 180); Basin(x0 + 1.15f, 12.75f, 180); Wall("ornate_mirror_01", x0 + 1.15f, 1.35f, 12.91f, 180, .5f);
            switch (n)
            {
                case 2: H("vintage_suitcase", x0 + 3.4f, 0, 10.55f, 200, .9f, "suitcase_01", solid: false); H("rubber_duck_toy", x0 + .4f, .6f, 12.6f, 60, 1, solid: false); break;
                case 3: H("standing_picture_frame_01", x0 + .35f, .82f, 9.1f, 100, 1, solid: false); H("alarm_clock_01", x0 + 3.62f, .6f, 8.35f, 270, 1, solid: false); break;
                case 4: H("cardboard_box_01", x0 + 1.6f, 0, 10.6f, 30, .8f, solid: false); break;
                case 5: Paper("child_drawing", new Vector3(X(x0 + .085f), .3f + 1.5f, Z(9.9f)), Vector3.right, .42f, .3f, 0); H("vintage_binocular", x0 + .35f, .82f, 8.2f, 70, 1, solid: false); H("dirty_football", x0 + 2.9f, 0, 12.3f, 0, solid: false); break;
            }
        }

        // ---- made for it -------------------------------------------------------------------------------------

        /// <summary>A double bed with a padded headboard, its head to +z.</summary>
        void DoubleBed(float x, float z, float yaw, Material cover, bool slept)
        {
            var k = new MeshKit(); const float w = 1.38f, d = 1.95f; k.Box(new Vector3(-w / 2, .1f, -d / 2), new Vector3(w / 2, .3f, d / 2), S.Walnut); k.Soft(new Vector3(0, .42f, 0), new Vector3(w, .26f, d - .02f), .06f, S.Porcelain, 3); k.Soft(new Vector3(0, .72f, d / 2 + .02f), new Vector3(w + .12f, .7f, .1f), .045f, S.Leather, 3); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++) k.Rod(new Vector3(s * w * .24f, .62f + i * .22f, d / 2 - .035f), new Vector3(s * w * .24f, .62f + i * .22f, d / 2 - .02f), .018f, S.Brass, 8);
            foreach (int s in new[] { -1, 1 }) k.Soft(new Vector3(s * .33f, .6f, d / 2 - .3f), new Vector3(.58f, .15f, .38f), .07f, S.Trim, 4);
            if (slept) { k.M = Matrix4x4.TRS(new Vector3(.16f, .6f, -.42f), Quaternion.Euler(0, 17, 4), Vector3.one); k.Soft(Vector3.zero, new Vector3(w * .9f, .14f, 1.0f), .065f, cover, 4); k.M = Matrix4x4.identity; } else { k.Soft(new Vector3(0, .5f, -.24f), new Vector3(w + .08f, .16f, d - .46f), .07f, cover, 4); foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * (w / 2 + .035f) - .012f, .16f, -d / 2), new Vector3(s * (w / 2 + .035f) + .012f, .5f, d / 2 - .48f), cover); }
            Hm(k, "Motel bed", x, 0, z, yaw);
        }
        /// <summary>A long low dresser on splayed legs.</summary>
        void Dresser(float x, float z, float yaw) { var k = new MeshKit(); k.Soft(new Vector3(0, .52f, 0), new Vector3(1.15f, .58f, .46f), .018f, S.Walnut, 2); for (int i = -1; i <= 1; i += 2) for (int j = 0; j < 2; j++) { k.Soft(new Vector3(i * .28f, .38f + j * .27f, .235f), new Vector3(.53f, .24f, .018f), .006f, S.Counter, 1); k.Rod(new Vector3(i * .28f, .38f + j * .27f, .24f), new Vector3(i * .28f, .38f + j * .27f, .27f), .014f, S.Brass, 8); } foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) k.Rod(new Vector3(s * .54f, 0, t * .2f), new Vector3(s * .46f, .25f, t * .15f), .018f, S.DarkTrim, 6); Hm(k, "Dresser", x, 0, z, yaw); }
        MeshKit Desk(float w) { var k = new MeshKit(); k.Box(new Vector3(-w / 2, .08f, -.24f), new Vector3(w / 2, 1.0f, .24f), S.Walnut); for (float x = -w / 2 + .1f; x < w / 2; x += .16f) k.Rod(new Vector3(x, .1f, -.255f), new Vector3(x, .98f, -.255f), .03f, S.Walnut, 6); k.Box(new Vector3(-w / 2 + .03f, 0, -.2f), new Vector3(w / 2 - .03f, .08f, .2f), S.Rubber); k.Soft(new Vector3(0, 1.03f, 0), new Vector3(w + .1f, .05f, .62f), .02f, S.Turquoise, 2); k.Rod(new Vector3(-w / 2 - .05f, 1.03f, -.315f), new Vector3(w / 2 + .05f, 1.03f, -.315f), .012f, S.Chrome, 6); return k; }
        /// <summary>Nine hooks with eight keys on them.</summary>
        MeshKit Keys() { var k = new MeshKit(); k.BoxAt(Vector3.zero, new Vector3(1.5f, .75f, .03f), S.Walnut); for (int i = 0; i < 9; i++) { var c = new Vector3(-.56f + i % 5 * .28f, i < 5 ? .2f : -.14f, -.03f); k.Rod(c, c + new Vector3(0, .01f, -.03f), .006f, S.Brass, 5); k.BoxAt(c + new Vector3(0, .09f, .012f), new Vector3(.09f, .05f, .004f), S.Enamel); if (i == 4) continue; k.Rod(c + new Vector3(0, -.01f, -.02f), c + new Vector3(0, -.09f, -.02f), .006f, S.Brass, 5); k.Soft(c + new Vector3(.01f, -.15f, -.02f), new Vector3(.05f, .1f, .012f), .004f, S.Turquoise, 1); } return k; }
        /// <summary>A booth table with a bench on either side of it.</summary>
        void Diner(float x, float z) { var k = new MeshKit(); k.Soft(new Vector3(0, .77f, 0), new Vector3(1.0f, .045f, .62f), .02f, S.Enamel, 2); k.Rod(new Vector3(0, 0, 0), new Vector3(0, .76f, 0), .04f, S.Chrome); k.Lathe(Vector3.zero, S.Chrome, 20, new(.24f, 0), new(.22f, .03f), new(.04f, .06f)); k.Lathe(new Vector3(-.36f, .79f, .2f), S.Chrome, 10, new(.03f, 0), new(.035f, .1f), new(.015f, .13f), new(0, .13f)); Hm(k, "Coffee room table", x, 0, z, 0); foreach (float s in new[] { -.5f, .5f }) H("metal_stool_01", x + s * 1.5f, 0, z, 0, .68f, solid: false); }
        MeshKit Vending(Material paint) { var k = new MeshKit(); k.Soft(new Vector3(0, .9f, 0), new Vector3(.78f, 1.78f, .62f), .09f, paint, 4); k.Soft(new Vector3(0, 1.4f, .3f), new Vector3(.62f, .5f, .05f), .02f, S.Enamel, 2); k.Soft(new Vector3(.2f, .85f, .315f), new Vector3(.18f, .4f, .03f), .01f, S.Chrome, 1); k.Soft(new Vector3(-.12f, .5f, .3f), new Vector3(.34f, .2f, .06f), .02f, S.Rubber, 1); for (int i = 0; i < 5; i++) k.Lathe(new Vector3(-.24f + i * .12f, 1.22f, .3f), S.Brass, 8, new(0, 0), new(.03f, 0), new(.03f, .18f), new(.012f, .25f), new(0, .25f)); foreach (int s in new[] { -1, 1 }) k.Rod(new Vector3(s * .37f, .12f, .29f), new Vector3(s * .37f, 1.68f, .29f), .016f, S.Chrome, 6); return k; }
        MeshKit IceMachine() { var k = new MeshKit(); k.Soft(new Vector3(0, .68f, 0), new Vector3(1.0f, 1.32f, .66f), .05f, S.Enamel, 3); k.Soft(new Vector3(0, 1.02f, .3f), new Vector3(.86f, .46f, .12f), .03f, S.Chrome, 2); k.BoxAt(new Vector3(0, .86f, .38f), new Vector3(.4f, .035f, .04f), S.Iron); k.Card(new Vector3(0, .48f, .342f), Vector3.left * .36f, Vector3.up * .18f, S.Print("sign_ice"), Vector3.forward); return k; }
        /// <summary>A telephone box: a steel frame, glass on three sides, a light nobody has replaced.</summary>
        MeshKit Booth()
        {
            var k = new MeshKit(); k.Box(new Vector3(-.48f, 0, -.48f), new Vector3(.48f, .1f, .48f), S.Concrete); foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) k.BoxAt(new Vector3(s * .44f, 1.15f, t * .44f), new Vector3(.07f, 2.1f, .07f), S.Tin); k.Soft(new Vector3(0, 2.26f, 0), new Vector3(1.0f, .2f, 1.0f), .04f, S.Turquoise, 2); foreach (float y in new[] { .55f, 1.2f }) foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(s * .44f, y, 0), new Vector3(.04f, .05f, .84f), S.Tin); foreach (int s in new[] { -1, 1 }) { k.Quad(new Vector3(s * .44f, .12f, -.42f), new Vector3(s * .44f, 2.15f, -.42f), new Vector3(s * .44f, 2.15f, .42f), new Vector3(s * .44f, .12f, .42f), S.Window); k.Quad(new Vector3(s * .44f, .12f, .42f), new Vector3(s * .44f, 2.15f, .42f), new Vector3(s * .44f, 2.15f, -.42f), new Vector3(s * .44f, .12f, -.42f), S.Window); }
            k.Box(new Vector3(-.42f, .1f, .4f), new Vector3(.42f, 2.15f, .45f), S.Tin); k.Soft(new Vector3(.08f, 1.38f, .33f), new Vector3(.26f, .5f, .14f), .02f, S.Rubber, 2); k.Rod(new Vector3(-.12f, 1.24f, .3f), new Vector3(-.12f, 1.5f, .3f), .03f, S.Rubber, 8); k.Rod(new Vector3(-.12f, 1.24f, .3f), new Vector3(.02f, .92f, .3f), .008f, S.Chrome, 5); k.BoxAt(new Vector3(0, 1.0f, .33f), new Vector3(.7f, .03f, .2f), S.Tin); return k;
        }
        MeshKit Line() { var k = new MeshKit(); k.Rod(new Vector3(-2.6f, 2.2f, 1.7f), new Vector3(2.6f, 2.2f, 1.7f), .008f, S.Trim, 4); for (int i = 0; i < 4; i++) k.Box(new Vector3(-2.3f + i * 1.15f, 1.0f + i % 2 * .25f, 1.69f), new Vector3(-1.35f + i * 1.15f, 2.2f, 1.71f), S.WardCloth); return k; }
    }
}

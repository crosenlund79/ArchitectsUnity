using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>The closed wing: beds still made on both floors, an operating theatre, the dispensary and records nobody collected, and the mortuary across the yard.</summary>
    sealed partial class HouseDressing
    {
        void Hospital()
        {
            House(0);
            // day ward: four beds and somewhere to sit
            Bed(1.0f, 10.75f, true); Bed(2.9f, 10.75f, true); Bed(4.8f, 10.75f, true); Locker(1.95f, 11.6f, 180); Locker(5.6f, 11.6f, 180); H("wheelchair_01", 5.9f, 0, 9.0f, 215); H("Television_01", .6f, .68f, 8.5f, 90, .9f, solid: false); H("side_table_01", .5f, 0, 8.5f, 90, 1.1f); Screen(3.85f, 10.6f, 90); H("GreenChair_01", 1.6f, 0, 8.6f, 60); Wall("wall_clock", 5.6f, 1.95f, 8.09f, 0);
            // sluice
            Counter(9.55f, 10.4f, 270, 1.6f, .64f, .93f, true); Wardrobe(7.45f, 11.55f, 180, .85f, .6f, 2.05f, S.CabinetPaint); WashingMachine(9.6f, 8.5f, 270); H("wooden_bucket_01", 7.3f, 0, 8.4f, 0, .8f); H("plastic_broom", 7.25f, 0, 10.5f, 80, solid: false, tilt: -4);
            // theatre
            Table(14.5f, 10.1f); TheatreLamp(14.5f, 10.1f); Counter(17.4f, 11.6f, 0, 2.4f, .62f, .91f, true); Counter(11.4f, 11.6f, 0, 2.2f, .62f, .91f, false); Trolley(13.1f, 9.4f, 80); Trolley(16.0f, 9.0f, 10); H("chemistry_set", 11.3f, .91f, 11.6f, 180, .9f, solid: false); H("metal_stool_01", 15.7f, 0, 10.6f, 0, .75f); H("steel_frame_shelves_01", 18.68f, 0, 10.2f, 270, .9f); H("medical_box", 17.7f, .91f, 11.55f, 170, solid: false); GasBottles(10.4f, 8.5f);
            // corridor
            H("wheelchair_01", 1.0f, 0, 6.6f, 80); Trolley(16.8f, 7.6f, 90); H("painted_wooden_bench", 13.6f, 0, 6.36f, 0, .9f); Wall("vintage_telephone_wall_clock", 5.6f, 1.35f, 7.91f, 180); Wall("clipboard", 12.6f, 1.35f, 7.91f, 180); H("potted_plant_02", .55f, 0, 7.5f, 0); H("metal_trash_can", 17.7f, 0, 6.4f, 0, .7f, "metal_trash_can|handle", "rust");
            // entrance
            H("painted_wooden_bench", 5.36f, 0, 2.0f, 90, .9f); Wall("hanging_picture_frame_02", 5.09f, 1.5f, 3.5f, 90); H("potted_plant_01", 5.5f, 0, .5f, 0); Rug(S.RugRed, 7f, 2.2f, 1.2f, 3, 0);
            // admissions
            H("metal_office_desk", 2.0f, 0, 2.4f, 180, 1.0f); H("SchoolChair_01", 2.0f, 0, 3.3f, 180); H("binder_notebook", 2.1f, .79f, 2.3f, 20, 1, "binder_notebook_closed", solid: false); H("drawer_cabinet", .4f, 0, 1.0f, 90, .8f); H("drawer_cabinet", .4f, 0, 5.0f, 90, .8f); H("steel_frame_shelves_01", 2.4f, 0, 5.68f, 180, .9f); Wall("wall_clock", 4.91f, 1.9f, 1.8f, 270); H("vintage_radio_transceiver", 1.3f, .79f, 2.2f, 10, .7f, solid: false); H("potted_plant_02", 4.4f, 0, .5f, 0, .9f);
            // dispensary
            Counter(13.6f, 1.6f, 90, 2.6f, .62f, .91f, true); H("chemistry_set", 13.6f, .91f, 2.3f, 270, .9f, solid: false); H("GothicCabinet_01", 13.45f, 0, 4.3f, 270, .86f); H("vintage_cabinet_01", 10.4f, 0, 3.4f, 90, .84f); H("bunsen_burner", 13.55f, .91f, .8f, 0, solid: false); H("metal_stool_01", 12.6f, 0, 2.0f, 0, .75f); Shelf(12.0f, 1.55f, .16f, 0, 1.2f); H("cardboard_box_01", 12.9f, 0, 5.5f, 12);
            // records
            foreach (float z in new[] { .95f, 2.2f, 3.45f }) H("drawer_cabinet", 18.6f, 0, z, 270, .95f); H("steel_frame_shelves_03", 14.42f, 0, 3.9f, 90, .9f, without: "drawer"); H("wooden_table_02", 16.4f, 0, 1.8f, 0); H("SchoolChair_01", 16.4f, 0, 2.6f, 185); H("cardboard_box_01", 14.5f, .62f, 3.4f, 80, 1, solid: false); H("cardboard_box_01", 14.5f, .62f, 4.4f, 95, 1, solid: false); H("cardboard_box_01", 14.5f, 0, .6f, 12); H("cardboard_box_01", 18.4f, 0, 5.4f, -14); H("office_notepads", 16.3f, .8f, 1.8f, 12, .6f, solid: false);

            House(1);
            // isolation: two beds, too far apart to talk
            Bed(1.0f, 10.75f, true, true); Bed(5.6f, 10.75f, true); Locker(2.0f, 11.6f, 180); Locker(6.55f, 11.6f, 180); Screen(3.3f, 10.4f, 90); H("painted_wooden_chair_01", 5.8f, 0, 8.7f, 330); Wall("hanging_picture_frame_03", 4.3f, 1.5f, 8.09f, 0, .8f);
            // washroom
            Bathtub(7.5f, 10.9f); Toilet(9.4f, 11.5f, 180); Basin(9.7f, 10.6f, 270); Basin(7.25f, 8.8f, 90); Wall("ornate_mirror_01", 7.09f, 1.3f, 8.8f, 90, .75f);
            // night ward
            Bed(11.0f, 10.75f, true); Bed(12.7f, 10.75f, true); Bed(15.4f, 10.75f, true, true); Bed(17.1f, 10.75f, true); Locker(11.85f, 11.6f, 180); Locker(13.55f, 11.6f, 180); Locker(16.25f, 11.6f, 180); Screen(14.3f, 10.6f, 90); H("metal_stool_01", 17.9f, 0, 8.6f, 0, .7f); Trolley(11.2f, 8.5f, 0); Wall("wall_clock", 17.4f, 1.95f, 8.09f, 0);
            // corridor
            Trolley(5.7f, 7.6f, 90); H("wheelchair_01", 17.8f, 0, 6.7f, 260); H("painted_wooden_bench", 2.4f, 0, 7.6f, 180, .9f); H("potted_plant_01", .5f, 0, 6.4f, 0, .9f); H("vintage_crutches_01", 8.2f, .55f, .16f, 0, 1, solid: false); H("painted_wooden_bench", 5.36f, 0, 2.0f, 90, .9f); Wall("clipboard", 9.7f, 1.35f, 7.91f, 180);
            // nurses' sitting room
            Rug(S.RugRed, 2.3f, 2.6f, 2.6f, 2.4f, 0); H("sofa_02", 2.4f, 0, .55f, 0); H("CoffeeTable_01", 2.3f, 0, 2.3f, 0, .9f); H("ArmChair_01", .6f, 0, 3.0f, 80); H("side_table_01", .45f, 0, 5.3f, 90); H("tea_set_01", 2.4f, .46f, 2.2f, 90, .8f, solid: false); H("wooden_bookshelf_worn", 2.4f, 0, 5.66f, 180, .85f); H("book_encyclopedia_set_01", 2.4f, .88f, 5.63f, 180, .8f, solid: false); Wall("hanging_picture_frame_01", .09f, 1.5f, 3.9f, 90); H("boombox", 3.9f, 0, 5.6f, 200, .8f, solid: false);
            // the long ward: beds eight to eleven
            Bed(11.0f, 1.25f, false); Bed(12.9f, 1.25f, false, true); Bed(15.3f, 1.25f, false); Bed(17.2f, 1.25f, false); Locker(11.95f, .4f, 0); Locker(14.2f, .4f, 0); Locker(16.25f, .4f, 0); Screen(14.75f, 1.6f, 90); Screen(17.6f, 2.95f, 0); Bed(16.3f, 4.75f, true); Locker(17.3f, 5.6f, 180); H("GreenChair_01", 11.0f, 0, 5.3f, 160); Trolley(14.6f, 4.9f, 0); Wall("hanging_picture_frame_02", 10.09f, 1.5f, 2.0f, 90);

            House(0); Rack(32.6f, 26.4f, 270, 1.0f); Rack(31.4f, 26.55f, 180, 1.2f);
            House(1); Rack(31.45f, 24.6f, 90, 2.0f);
            House(2);
            // boiler room
            Boiler(13.9f, 16.9f, 0, 3.2f); Boiler(13.9f, 19.3f, 0, 3.2f); Coal(19.3f, 19.3f, 1.6f, 1.8f); P("rusted_spade_01", 20.3f, 0, 18.2f, 200, 1, solid: false, tilt: -6); P("wooden_ladder", 18.6f, 0, 15.3f, 0, 1.3f); P("metal_trash_can", 12.5f, 0, 15.5f, 0, .9f, "rust"); Pipes(12.2f, 32.6f, 21.15f, 2.55f);
            // stores
            foreach (float x in new[] { 23.6f, 25.6f, 27.6f }) Rack(x, 17.2f, 90, 3.0f); Crates(30.3f, 16.0f, 90, 2); Drums(22.9f, 19.9f, 4); P("wheelchair_01", 30.3f, 0, 19.2f, 210); P("vintage_crutches_01", 30.75f, .55f, 17.0f, 270, 1, solid: false);
            // laundry
            foreach (float x in new[] { 18.6f, 19.5f, 20.4f }) WashingMachine(x - 12, 11.6f, 180); P("wooden_table_02", 14.6f, 0, 25.4f, 0, 1.1f); Bathtub(1.1f, 9.6f); P("wicker_basket_01", 16.6f, 0, 26.3f, 0, 1.3f); P("wicker_basket_01", 21.9f, 0, 23.7f, 30, 1.2f); P("wooden_barrels_01", 22.3f, 0, 26.4f, 0, 1, "barrel02");
            // cold store
            Drawers(29.0f, 26.6f); Slab(28.4f, 24.4f); Crates(24.0f, 26.4f, 0, 3); Crates(24.0f, 23.7f, 4, 2); Trolley(30.6f, 23.7f, 0); P("wheelchair_01", 25.2f, 0, 21.4f, 100); Trolley(13.4f, 21.5f, 0);

            into = garage; level = 0; baseY = .05f;
            Slab(40.9f, 22.4f); Slab(40.9f, 23.9f); Drawers(38.5f, 25.65f); Make(Sink(), "Mortuary sink", 41.6f, 0, 25.5f, 0); P("metal_trash_can", 36.5f, 0, 18.6f, 0, .8f, "metal_trash_can|lid|handle", "rust"); P("medical_box", 41.5f, .92f, 25.4f, 185, .8f, solid: false); P("wheelchair_01", 36.7f, 0, 25.2f, 60); P("metal_stool_01", 41.8f, 0, 21.0f, 0, .75f); P("propane_tank", 42.5f, 0, 20.4f, 0);

            into = grounds; baseY = 0;
            Ambulance(36.4f, 11.4f, 78); P("fire_hydrant", 31.6f, 0, 9.6f, 0, .9f, "fire_hydrant_aged|cap_01_aged|cap_02_aged|cap_03_aged|chain_aged"); P("metal_trash_can", 33.5f, 0, 17.2f, 90, 1, "metal_trash_can|handle", "rust"); P("painted_wooden_bench", 9.5f, 0, 33.3f, 0, 1.05f); P("painted_wooden_bench", 26.0f, 0, 13.0f, 180, 1.0f); P("planter_box_01", 15.9f, 0, 13.5f, 0, 1, solid: false); P("planter_box_01", 23.0f, 0, 13.5f, 0, 1, solid: false); P("wheelchair_01", 12.5f, 0, 33.4f, 140); P("propane_tank", 32.0f, 0, 23.6f, 0, 1.3f); P("wooden_crate_01", 32.4f, 0, 25.0f, 80);
        }

        // ---- made for it -------------------------------------------------------------------------------------

        /// <summary>A white iron ward bed. head: the pillow end faces north. slept: the blanket has been thrown back.</summary>
        void Bed(float x, float z, bool head, bool slept = false)
        {
            var k = new MeshKit(); const float w = .92f, d = 2.0f; k.Box(new Vector3(-w / 2, .4f, -d / 2), new Vector3(w / 2, .45f, d / 2), S.Iron); foreach (int s in new[] { -1, 1 }) { float h = s > 0 ? 1.05f : .82f, zz = s * d / 2; foreach (int t in new[] { -1, 1 }) { k.Rod(new Vector3(t * w / 2, .06f, zz), new Vector3(t * w / 2, h, zz), .02f, S.Enamel); k.Lathe(new Vector3(t * w / 2, 0, zz), S.Rubber, 10, new(0, 0), new(.035f, .01f), new(.035f, .06f), new(0, .07f)); } k.Rod(new Vector3(-w / 2, h, zz), new Vector3(w / 2, h, zz), .02f, S.Enamel); for (int i = 1; i < 5; i++) k.Rod(new Vector3(-w / 2 + i * w / 5, .45f, zz), new Vector3(-w / 2 + i * w / 5, h, zz), .01f, S.Enamel, 6); }
            k.Soft(new Vector3(0, .53f, 0), new Vector3(w - .04f, .17f, d - .08f), .05f, S.Porcelain, 3); if (slept) { k.M = Matrix4x4.TRS(new Vector3(.12f, .64f, -.45f), Quaternion.Euler(0, 14, 3), Vector3.one); k.Soft(Vector3.zero, new Vector3(w, .12f, .8f), .055f, S.Blanket, 4); k.M = Matrix4x4.identity; } else k.Soft(new Vector3(0, .6f, -.22f), new Vector3(w + .03f, .1f, d * .74f), .04f, S.Blanket, 3); k.Soft(new Vector3(0, .67f, d / 2 - .28f), new Vector3(w * .72f, .13f, .36f), .06f, S.Trim, 4); k.BoxAt(new Vector3(0, .72f, -d / 2 - .03f), new Vector3(.24f, .32f, .012f), S.Trim); Hm(k, "Ward bed", x, 0, z, head ? 0 : 180);
        }
        void Locker(float x, float z, float yaw) { var k = new MeshKit(); k.Soft(new Vector3(0, .36f, 0), new Vector3(.42f, .7f, .4f), .015f, S.Enamel, 1); k.BoxAt(new Vector3(0, .5f, .205f), new Vector3(.36f, .2f, .01f), S.CabinetPaint); k.BoxAt(new Vector3(0, .22f, .205f), new Vector3(.36f, .3f, .01f), S.CabinetPaint); k.BoxAt(new Vector3(0, .5f, .22f), new Vector3(.1f, .015f, .02f), S.Chrome); Hm(k, "Bedside locker", x, 0, z, yaw); }
        void Screen(float x, float z, float yaw) { var k = new MeshKit(); for (int i = -1; i <= 1; i++) { k.M = Matrix4x4.TRS(new Vector3(i * .62f, 0, 0), Quaternion.Euler(0, i == 0 ? 0 : i * 18, 0), Vector3.one); foreach (int s in new[] { -1, 1 }) k.Rod(new Vector3(s * .3f, .03f, 0), new Vector3(s * .3f, 1.75f, 0), .014f, S.Enamel, 6); k.Rod(new Vector3(-.3f, 1.75f, 0), new Vector3(.3f, 1.75f, 0), .014f, S.Enamel, 6); k.BoxAt(new Vector3(0, 1.0f, 0), new Vector3(.57f, 1.38f, .012f), S.WardCloth); } Hm(k, "Ward screen", x, 0, z, yaw); }
        void Trolley(float x, float z, float yaw) { var k = new MeshKit(); foreach (float y in new[] { .3f, .82f }) k.Soft(new Vector3(0, y, 0), new Vector3(.8f, .03f, .46f), .01f, S.Chrome, 1); foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) { k.Rod(new Vector3(s * .38f, .08f, t * .2f), new Vector3(s * .38f, .9f, t * .2f), .012f, S.Chrome, 6); k.Lathe(new Vector3(s * .38f, 0, t * .2f), S.Rubber, 10, new(0, 0), new(.04f, .02f), new(.04f, .06f), new(0, .08f)); } k.BoxAt(new Vector3(-.12f, .85f, 0), new Vector3(.34f, .03f, .24f), S.Enamel); k.Lathe(new Vector3(.22f, .835f, .05f), S.Porcelain, 16, new(0, 0), new(.07f, .01f), new(.11f, .07f), new(.1f, .07f), new(0, .02f)); Hm(k, "Trolley", x, 0, z, yaw); }
        void Table(float x, float z) { var k = new MeshKit(); k.Lathe(Vector3.zero, S.Chrome, 20, new(0, 0), new(.38f, 0), new(.36f, .08f), new(.12f, .14f), new(.1f, .74f), new(.2f, .78f), new(0, .8f)); k.Soft(new Vector3(0, .85f, -.18f), new Vector3(.56f, .1f, 1.45f), .035f, S.Rubber, 3); k.Soft(new Vector3(0, .87f, .78f), new Vector3(.5f, .1f, .42f), .035f, S.Rubber, 3); k.Rod(new Vector3(-.4f, .8f, .1f), new Vector3(.4f, .8f, .1f), .015f, S.Chrome); Hm(k, "Operating table", x, 0, z, 0); }
        void TheatreLamp(float x, float z) { var k = new MeshKit(); k.Rod(new Vector3(-.5f, 2.72f, .3f), new Vector3(-.5f, 2.35f, .3f), .03f, S.Enamel); k.Rod(new Vector3(-.5f, 2.35f, .3f), new Vector3(0, 2.3f, 0), .022f, S.Enamel); k.Lathe(new Vector3(0, 2.08f, 0), S.Enamel, 32, new(.42f, 0), new(.4f, .1f), new(.2f, .22f), new(0, .24f)); k.Lathe(new Vector3(0, 2.08f, 0), S.Chrome, 32, new(0, .06f), new(.2f, .05f), new(.41f, .0f)); Hm(k, "Theatre lamp", x, 0, z, 0, false); }
        void GasBottles(float x, float z) { var k = new MeshKit(); foreach (float s in new[] { -.14f, .14f }) { k.Lathe(new Vector3(s, .06f, 0), s < 0 ? S.Enamel : S.Iron, 18, new(0, 0), new(.11f, .01f), new(.11f, .95f), new(.05f, 1.08f), new(.02f, 1.1f), new(.02f, 1.18f), new(0, 1.18f)); } k.BoxAt(new Vector3(0, .04f, 0), new Vector3(.56f, .05f, .34f), S.Iron); k.Rod(new Vector3(-.26f, .05f, -.14f), new Vector3(-.26f, 1.25f, -.14f), .014f, S.Chrome); k.Rod(new Vector3(.26f, .05f, -.14f), new Vector3(.26f, 1.25f, -.14f), .014f, S.Chrome); k.Rod(new Vector3(-.26f, 1.25f, -.14f), new Vector3(.26f, 1.25f, -.14f), .014f, S.Chrome); Hm(k, "Gas bottles", x, 0, z, 0); }
        void Slab(float x, float z) { var k = new MeshKit(); foreach (float s in new[] { -.62f, .62f }) k.BoxAt(new Vector3(s, .4f, 0), new Vector3(.3f, .8f, .5f), S.Porcelain); k.Soft(new Vector3(0, .86f, 0), new Vector3(2.05f, .13f, .8f), .04f, S.Porcelain, 3); Make(k, "Slab", x, 0, z, 0); }
        void Drawers(float x, float z) { var k = new MeshKit(); k.Box(new Vector3(-2.2f, 0, -.32f), new Vector3(1.5f, 2.1f, .32f), S.Enamel); for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) { var c = new Vector3(-1.83f + i * .74f, .36f + j * .68f, -.335f); float out0 = i == 3 && j == 1 ? .1f : 0; k.Soft(c - Vector3.forward * out0, new Vector3(.68f, .62f, .04f), .012f, S.Chrome, 1); k.BoxAt(c + new Vector3(0, 0, -.045f - out0), new Vector3(.22f, .035f, .04f), S.Iron); k.BoxAt(c + new Vector3(0, .17f, -.024f - out0), new Vector3(.18f, .08f, .008f), S.Trim); } Make(k, "Mortuary drawers", x, 0, z, 0); }
        MeshKit Sink() { var k = new MeshKit(); k.Box(new Vector3(-.75f, 0, -.28f), new Vector3(.75f, .84f, .3f), S.CabinetPaint); k.Soft(new Vector3(0, .88f, 0), new Vector3(1.55f, .07f, .64f), .015f, S.Porcelain, 1); k.Rod(new Vector3(.3f, .9f, .22f), new Vector3(.3f, 1.2f, .22f), .014f, S.Chrome); k.Rod(new Vector3(.3f, 1.2f, .22f), new Vector3(.3f, 1.16f, 0), .012f, S.Chrome); return k; }
        /// <summary>A county ambulance of the period, parked and never moved again.</summary>
        void Ambulance(float x, float z, float yaw)
        {
            var k = Vehicles.Ambulance(); Make(k, "Ambulance", x, 0, z, yaw - 90);
        }
    }
}

using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>Harmon Quarry: the crusher and its screens, the motor room, the watchman's office, a truck shed, a powder magazine, a pump house, and the old workings.</summary>
    sealed partial class HouseDressing
    {
        /// <summary>A sloping screen deck on springs.</summary>
        void ScreenDeck(float x, float z, float yaw)
        {
            var k = new MeshKit(); foreach (int s in new[] { -1, 1 }) { foreach (float e in new[] { -.95f, .95f }) k.Rod(new Vector3(e, 0, s * .55f), new Vector3(e, e < 0 ? 1.4f : .9f, s * .55f), .06f, S.RustRed, 7); k.Rod(new Vector3(-1.15f, 1.5f, s * .6f), new Vector3(1.15f, .95f, s * .6f), .09f, S.RustRed, 6); } var o = k.M; k.M = At(0, 1.22f, 0, 0, 0, -13.4f); k.BoxAt(Vector3.zero, new Vector3(2.3f, .06f, 1.1f), S.Iron); for (int i = 0; i < 11; i++) k.BoxAt(new Vector3(-1.1f + i * .22f, .06f, 0), new Vector3(.03f, .05f, 1.1f), S.Tin); for (int i = 0; i < 9; i++) k.Soft(new Vector3(-.9f + i * .21f, .13f, Mathf.Sin(i * 2.4f) * .35f), new Vector3(.2f, .15f, .18f), .03f, S.Rock, 1); k.M = o; Wheel(k, new Vector3(0, 1.2f, .75f), .32f, .1f, S.Iron, false, 5); Make(k, "Screen", x, 0, z, yaw);
        }
        void Quarry()
        {
            House(0);
            Crusher(17.6f, 14.6f, 0); H("wooden_barrels_01", .7f, 0, .7f, 0, .9f, "barrel01"); H("sledgehammer_01", .3f, 0, 5.4f, 90, solid: false); H("hand_truck", 6.6f, 0, 7.4f, 200); Rubble(20.4f, 17.6f, 1.2f, 1.0f, .5f); H("metal_tool_chest", 7.2f, 0, .5f, 0); H("old_tyre", .5f, 0, 1.9f, 0, solid: false);
            Workbench(24.5f, 11.5f, 1.9f); Generator(25.0f, 17.0f, 90); Drums(25.3f, 13.0f, 1); H("power_box_01", 9.2f, 1.2f, 3.4f, 90, 1, solid: false);

            House(1);
            ScreenDeck(16.1f, 13.5f, 0); ScreenDeck(19.4f, 17.3f, 180); Crates(15.3f, 17.5f, 0, 2); H("wooden_bucket_01", 7.6f, 0, 7.4f, 0, .8f, solid: false); H("sledgehammer_01", .3f, 0, 5.6f, 90, solid: false); Rubble(20.4f, 11.8f, 1.1f, .9f, .4f);
            H("wooden_table_02", 10.6f, 0, 1.1f, 0); H("SchoolChair_01", 10.5f, 0, 2.0f, 185, solid: false); Lockers(25.65f, 15.4f, 270, 3); H("drawer_cabinet", 9.5f, 0, 3.7f, 90, .8f); Wall("clipboard", 9.09f, 1.4f, 2.4f, 90); H("wooden_stool_01", 10.6f, 0, 7.4f, 20, solid: false);

            Shed('O');
            P("wooden_table_02", 32.9f, 0, 11.4f, 0); P("ArmChair_01", 32.9f, 0, 12.4f, 180, .9f); P("painted_wooden_nightstand", 31.0f, 0, 8.6f, 0); P("drawer_cabinet", 33.4f, 0, 8.45f, 0, .85f); P("barrel_stove", 35.4f, 0, 8.6f, 0, .8f); P("wooden_bookshelf_worn", 30.8f, 0, 12.6f, 180, .8f); P("binder_notebook", 33.3f, .79f, 11.5f, 170, 1, "binder_notebook_closed", solid: false);
            Shed('W');
            Make(Vehicles.Pickup(), "Works truck", 36.0f, 0, 19.9f, 90); Workbench(36.2f, 23.5f, 1.8f); Drums(31.7f, 23.2f, 2); P("old_tyre", 31.5f, 0, 17.0f, 0, solid: false); P("old_tyre", 31.6f, .22f, 17.05f, 40, solid: false); P("old_drill_press", 31.6f, 0, 19.5f, 90);
            Shed('E');
            Crates(20.5f, 30.5f, 90, 2); Rack(16.35f, 30.0f, 90, 1.9f); P("wooden_barrels_01", 16.6f, 0, 28.6f, 0, .9f, "barrel02");
            Shed('T');
            P("wooden_crate_01", 31.3f, 0, 39.4f, 5); P("wooden_crate_01", 31.3f, .33f, 39.4f, -6, 1, solid: false); { var k = new MeshKit(); Drum(k, new Vector3(0, .55f, 0), .34f, .9f, S.EngineGreen); Wheel(k, new Vector3(.65f, .6f, 0), .45f, .1f, S.Iron, true, 5); k.Rod(new Vector3(-.3f, .8f, 0), new Vector3(-.3f, 1.8f, 0), .08f, S.Iron, 10); k.Rod(new Vector3(-.3f, 1.8f, 0), new Vector3(-1.4f, 1.8f, 1.6f), .08f, S.Iron, 10); Make(k, "Pump", 30.4f, 0, 36.6f, 0); }

            House(2);
            // adit, drifts and rails
            foreach (float z in new[] { 31.4f, 33.9f }) Timbers(9.5f, z, false, 2.8f); foreach (float x in new[] { 12f, 14f, 16f }) Timbers(x, 33.5f, true, .98f); foreach (float x in new[] { 25.6f, 28.0f, 30.4f, 32.4f }) Timbers(x, 34.5f, true, .98f); Rails(9.5f, 31.2f, 9.5f, 33.5f); Rails(9.5f, 33.5f, 24.4f, 33.5f); Rails(24.6f, 34.5f, 35.6f, 34.5f);
            // the great stope: pillars of rock left standing to hold the roof
            foreach (var (x, z, w) in new[] { (19.5f, 35.7f, 1.5f), (22.4f, 35.5f, 1.3f), (19.6f, 31.7f, 1.3f) }) { var k = new MeshKit(); k.Soft(new Vector3(0, 1.45f, 0), new Vector3(w, 2.95f, w), w * .22f, S.Rock, 3); k.Soft(new Vector3(.1f, .3f, .05f), new Vector3(w * 1.2f, .7f, w * 1.2f), .2f, S.Rock, 2); Make(k, "Rock pillar", x, 0, z, 0); }
            MineCart(22.3f, 33.4f, 4); Rubble(23.9f, 34.9f, 1.3f, 1.2f, .8f); Crates(18.2f, 36.6f, 90, 2); P("wooden_ladder", 21.4f, 0, 37.7f, 180, 1.4f, solid: false); P("wooden_lantern_01", 18.0f, 0, 32.3f, 30, 1, solid: false);
            // old powder store, sump and bay
            Crates(11.9f, 38.3f, 0, 2); Rack(8.35f, 36.4f, 90, 1.8f); { var k = new MeshKit(); k.Box(new Vector3(-1.1f, .0f, -.9f), new Vector3(1.1f, .03f, .9f), S.Water); foreach (int s in new[] { -1, 1 }) { k.BoxAt(new Vector3(s * 1.15f, .12f, 0), new Vector3(.12f, .24f, 2), S.BarnWood); k.BoxAt(new Vector3(0, .12f, s * .95f), new Vector3(2.4f, .24f, .12f), S.BarnWood); } k.BoxAt(new Vector3(0, .2f, 0), new Vector3(2.2f, .34f, .02f), S.BarnWood); Make(k, "Sump", 30.4f, 0, 36.1f, 0); }
            MineCart(35.4f, 32.6f, 90, false); Drums(33.7f, 30.0f, 1); Timbers(34.5f, 33.6f, false, 2.8f);

            Outside();
            Belt(new Vector3(7.9f, .9f, 12.4f), new Vector3(13.9f, 4.7f, 12.4f)); Solids.Add(new Solid { Box = new Bounds(new Vector3(9, .8f, 12.4f), new Vector3(2.4f, 1.6f, 1)), Level = 0, Height = 1.6f });
        }
    }
}

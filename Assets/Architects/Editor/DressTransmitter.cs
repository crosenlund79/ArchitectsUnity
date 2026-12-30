using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>The Pine Ridge station: transmitter bays, control desk, generator, the engineer's rooms, the tuning hut with its coils, the keeper's cabin, and the batteries and cables underneath.</summary>
    sealed partial class HouseDressing
    {
        /// <summary>A tuning coil: turns of copper pipe on porcelain legs.</summary>
        void Coil(float x, float z, float r, float h) { var k = new MeshKit(); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; k.Rod(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), .03f, S.Porcelain, 8); } for (float y = .35f; y < h - .1f; y += .13f) for (int i = 0; i < 20; i++) { Vector3 P(int q) => new(Mathf.Cos(q * Mathf.PI / 10) * r, y + q * .0065f, Mathf.Sin(q * Mathf.PI / 10) * r); k.Rod(P(i), P(i + 1), .022f, S.Brass, 5); } Make(k, "Tuning coil", x, 0, z, 0); }
        /// <summary>Glass accumulators in rows, each full of acid.</summary>
        void Batteries(float x, float z, float yaw, int n) { var k = new MeshKit(); float w = n * .34f; foreach (var (y, d) in new[] { (.12f, .1f), (.58f, -.1f) }) { k.BoxAt(new Vector3(0, y, d), new Vector3(w + .1f, .06f, .4f), S.BarnWood); for (int i = 0; i < n; i++) { float cx = -w / 2 + .17f + i * .34f; k.Soft(new Vector3(cx, y + .19f, d), new Vector3(.28f, .3f, .3f), .02f, S.DarkGlass, 1); foreach (int s in new[] { -1, 1 }) k.Rod(new Vector3(cx + s * .07f, y + .33f, d), new Vector3(cx + s * .07f, y + .4f, d), .015f, S.Brass, 5); } k.Rod(new Vector3(-w / 2, y + .4f, d), new Vector3(w / 2, y + .4f, d), .012f, S.Brass, 4); } foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(s * w / 2, .3f, 0), new Vector3(.06f, .6f, .5f), S.BarnWood); Make(k, "Batteries", x, 0, z, yaw); }

        void Transmitter()
        {
            House(0);
            // transmitter hall: two rows of cabinets, one of them dark
            Bay(17.9f, 21.5f, 180, 4); Bay(23.0f, 21.5f, 180, 3, false); Lockers(16.35f, 19.7f, 90, 2); H("wooden_crate_01", 8.4f, 0, 6.4f, 4); H("wooden_crate_01", 8.4f, .33f, 6.4f, -9, .9f, solid: false); Pipes(16.3f, 24.7f, 23.4f, 2.6f); H("metal_stool_01", 4.6f, 0, 9.4f, 30, solid: false);
            // control room
            ControlDesk(25.45f, 20.3f, 90); H("SchoolChair_01", 10.55f, 0, 6.3f, 268, solid: false); H("painted_wooden_table", 11.65f, 0, 9.5f, 0, .7f); H("vintage_radio_transceiver", 11.3f, .69f, 9.6f, 190, 1, solid: false); Wall("wall_clock", 9.09f, 2.0f, 8.4f, 90);
            // generator room
            Generator(30.5f, 22.5f, 0); Workbench(29.9f, 23.5f, 1.4f); H("metal_jerrycan", 13.4f, 0, 5.4f, 20, solid: false); Pipes(29.2f, 32.8f, 19.3f, 2.6f);
            // lobby and corridor
            H("painted_wooden_bench", 9.62f, 0, 1.0f, 270, .8f); Lockers(22.35f, 15.0f, 90, 3); Wall("clipboard", 6.09f, 1.4f, 2.6f, 90);
            // engineer's office
            H("wooden_table_02", 1.5f, 0, 1.4f, 0); H("SchoolChair_01", 1.5f, 0, 2.2f, 180, solid: false); H("binder_notebook", 1.9f, .79f, 1.3f, 160, 1, "binder_notebook_closed", solid: false); H("drawer_cabinet", 4.4f, 0, .4f, 0, .85f); H("wooden_bookshelf_worn", 3.6f, 0, 3.65f, 180, .85f); Rug(S.RugBlue, 2.6f, 2.2f, 2.0f, 1.4f, 0);
            // mess: two bunks, a stove, a table for three
            Bunk(26.5f, 14.98f, 0); H("painted_wooden_table", 13.4f, 0, 1.6f, 0, .82f); H("painted_wooden_chair_01", 13.1f, 0, 2.5f, 175, solid: false); H("painted_wooden_chair_01", 13.8f, 0, .7f, 5, solid: false); Counter(16.6f, 2.7f, 270, 1.8f, .64f, .91f, true); Shelf(16.82f, 1.55f, 2.4f, 270, 1.2f); H("barrel_stove", 11.6f, 0, .5f, 0, .8f); H("tea_set_01", 13.6f, .78f, 1.7f, 20, .8f, solid: false);

            Shed('W');
            Coil(33.5f, 31.5f, .42f, 1.9f); Coil(30.7f, 33.3f, .38f, 1.6f); P("painted_wooden_table", 34.4f, 0, 33.3f, 90, .75f); P("retro_multimeter", 34.4f, .7f, 33.0f, 200, 1, solid: false); P("power_box_01", 34.75f, 1.2f, 30.6f, 270, 1, solid: false);
            Shed('Q');
            P("old_bed_frame", 4.75f, 0, 30.0f, 0); Bedding(4.75f - 16, 30.0f - 14, .86f, 1.9f, S.Blanket, true); P("painted_wooden_nightstand", 4.45f, 0, 28.4f, 90); P("painted_wooden_table", 5.3f, 0, 26.2f, 90, .8f); P("painted_wooden_chair_01", 6.2f, 0, 26.4f, 270, solid: false); Wardrobe(9.7f - 16, 30.5f - 14, 180, 1.1f, .6f, 2.0f, S.Walnut); P("barrel_stove", 7.4f, 0, 25.6f, 0, .9f); P("Rockingchair_01", 8.4f, 0, 28.8f, 230); P("vintage_radio_transceiver", 5.0f, .77f, 25.9f, 60, 1, solid: false);
            Shed('F');
            Drums(41.3f, 17.2f, 2); Drums(37.7f, 18.3f, 2); P("wooden_crate_01", 41.3f, 0, 20.4f, 8); P("wooden_crate_01", 41.3f, .33f, 20.4f, -6, 1, solid: false); P("metal_jerrycan", 40.4f, 0, 20.6f, 30, solid: false); P("propane_tank", 39.0f, 0, 20.5f, 0);

            House(2);
            Batteries(22.6f, 19.5f, 0, 7); Batteries(22.4f, 22.6f, 180, 6); Pipes(20.3f, 24.7f, 21.0f, 2.6f);
            Rack(29.6f, 21.0f, 270, 2.6f); Pipes(19.2f, 32.6f, 27.12f, 2.5f, true); Crates(28.0f, 19.5f, 0, 2);
            Bay(31.8f, 30.4f, 0, 4, false); P("power_box_01", 33.75f, 1.2f, 32.5f, 270, 1, solid: false); Outside();
        }
    }
}

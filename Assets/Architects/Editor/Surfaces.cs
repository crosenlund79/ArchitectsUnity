using Architects.World;
using UnityEngine;
using L = Architects.Editor.ArtLibrary;

namespace Architects.Editor
{
    /// <summary>Architectural materials. Texture scale is set so one UV unit is one metre.</summary>
    static class Surfaces
    {
        static Material Pbr(string name, string set, float metres, Color tint, float smooth = 1, float bump = 1) => L.Asset(L.Mats + $"Surfaces/{name}.mat", m => { L.Maps(m, L.Tex + set, smooth, bump); m.SetColor("_BaseColor", tint); m.mainTextureScale = Vector2.one / metres; });
        static Material Paper(string room) => L.Asset(L.Mats + $"Surfaces/Wallpaper_{room}.mat", m =>
        {   // printed pattern over the relief of old plaster
            m.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(L.Gen + $"wallpaper_{room}.jpg")); m.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(L.Tex + "worn_plaster_wall_nor.jpg")); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", .5f); m.SetFloat("_Smoothness", .22f); m.mainTextureScale = Vector2.one / 1.1f;
        });
        public static Material Flat(string name, Color c, float smooth, float metal = 0) => L.Asset(L.Mats + $"Surfaces/{name}.mat", m => { m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); });
        static Color G(float v) => new(v, v, v);
        static Color C(float r, float g, float b) => new(r, g, b);

        public static Material Siding => L.Asset(L.Mats + "Surfaces/Siding.mat", m => { L.Maps(m, L.Gen + "clapboard", 1, 1.1f); m.mainTextureScale = Vector2.one / 2.4f; });
        public static Material Boards => Pbr("PorchBoards", "raw_plank_wall", 2, C(.62f, .6f, .58f), .7f);
        public static Material BarnWood => Pbr("BarnWood", "weathered_plank_siding", 2.4f, C(1.05f, .78f, .7f), .6f);
        public static Material Trim => Painted("Trim", C(.66f, .64f, .57f));
        static Material Painted(string name, Color c) => L.Asset(L.Mats + $"Surfaces/{name}.mat", m => { L.Maps(m, L.Tex + "fine_grained_wood", .75f, .8f); m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", c); m.mainTextureScale = Vector2.one / 1.2f; });
        public static Material DarkTrim => Pbr("DarkTrim", "dark_wood", 1.2f, C(.62f, .64f, .6f), .9f);
        public static Material Cap => Flat("WallCut", C(.045f, .045f, .05f), .05f);
        public static Material Plaster => Pbr("Plaster", "painted_plaster_wall", 2.4f, C(.86f, .84f, .78f), .5f);
        public static Material Ceiling => Pbr("Ceiling", "worn_plaster_wall", 2.4f, C(.8f, .79f, .75f), .4f);
        public static Material BathTile => Pbr("BathTile", "long_white_tiles", 1.2f, C(.8f, .88f, .85f), 1);
        public static Material KitchenWall => Pbr("KitchenWall", "painted_plaster_wall", 2, C(.8f, .84f, .68f), .6f);
        public static Material WoodFloor => Pbr("WoodFloor", "wood_floor_worn", 2, C(.74f, .72f, .7f), .95f);
        public static Material Parquet => Pbr("Parquet", "old_wooden_floor_01", 2, C(.46f, .45f, .42f), 1);
        public static Material Lino => Pbr("Linoleum", "old_linoleum_flooring_01", 1.6f, C(.85f, .85f, .8f), 1);
        public static Material HallTile => Pbr("HallTile", "floor_tiles_06", 1.4f, G(.75f), 1);
        public static Material Carpet => Pbr("Carpet", "dirty_carpet", 1.6f, C(.72f, .74f, .85f), .4f);
        public static Material Concrete => Pbr("Concrete", "garage_floor", 3, G(.8f), .9f);
        public static Material Roof => Pbr("Roof", "grey_roof_tiles", 2, C(.55f, .57f, .62f), .7f);
        public static Material Tin => Pbr("TinRoof", "corrugated_iron", 2, C(.75f, .7f, .66f), .8f);
        public static Material Brick => Pbr("Brick", "red_brick", 1.4f, C(.85f, .8f, .78f), .8f);
        public static Material Bark => Pbr("Bark", "pine_bark", 1.2f, G(.8f), .5f);
        public static Material RugRed => Pbr("RugRed", "quatrefoil_jacquard_fabric", .9f, C(.62f, .42f, .4f), .3f);
        public static Material RugBlue => Pbr("RugBlue", "fabric_pattern_05", .8f, C(.75f, .8f, .95f), .3f);
        public static Material Pile => Pbr("Soil", "brown_mud_leaves_01", 1.6f, C(.55f, .48f, .42f), .3f);
        public static Material Curtain => Pbr("Curtain", "fabric_pattern_05", .7f, C(.9f, .82f, .7f), .25f);
        public static Material Counter => Pbr("CounterTop", "wood_table_worn", 1, C(.8f, .72f, .64f), .9f);
        public static Material CabinetPaint => Painted("CabinetPaint", C(.34f, .43f, .38f));
        public static Material Walnut => Pbr("Walnut", "fine_grained_wood", 1, C(.42f, .27f, .18f), .95f);
        public static Material FencePaint => Pbr("FenceWood", "raw_plank_wall", 1.2f, C(.72f, .7f, .68f), .6f);
        public static Material Leather => Pbr("Leather", "fabric_leather_01", .6f, G(.6f), 1);
        public static Material Porcelain => Flat("Porcelain", C(.86f, .85f, .81f), .9f);
        public static Material Enamel => Flat("FridgeEnamel", C(.74f, .73f, .64f), .82f);
        public static Material Chrome => Flat("Chrome", C(.72f, .73f, .75f), .88f, 1);
        public static Material Brass => Flat("Brass", C(.72f, .55f, .28f), .72f, 1);
        public static Material Iron => Flat("BlackIron", C(.07f, .07f, .075f), .5f, .6f);
        public static Material Rubber => Flat("Rubber", C(.035f, .035f, .037f), .35f);
        public static Material VanPaint => Flat("VanPaint", C(.13f, .17f, .19f), .86f, .25f);
        public static Material VanStripe => Flat("VanStripe", C(.62f, .55f, .4f), .8f, .1f);
        public static Material DarkGlass => Flat("DarkGlass", C(.02f, .025f, .03f), .96f);
        public static Material Window => L.Asset(L.Mats + "Surfaces/WindowGlass.mat", m => { m.SetColor("_BaseColor", new Color(.3f, .4f, .46f, .2f)); m.SetFloat("_Smoothness", .95f); L.Transparent(m); });
        public static Material Shade => Emissive("LampShade", C(.82f, .72f, .52f), C(1.5f, .95f, .48f), .2f);
        public static Material Bulb => Emissive("LampBulb", C(.9f, .88f, .8f), C(6, 4.2f, 2.4f), .6f);
        public static Material Emissive(string name, Color c, Color e, float s) => L.Asset(L.Mats + $"Surfaces/{name}.mat", m => { m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", s); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission | MaterialGlobalIlluminationFlags.RealtimeDirectEmission;   // 6.7 drops the keyword without the second flag
                m.SetColor("_EmissionColor", e); });
        public static Material Card(string tex, Color tint) => L.Asset(L.Mats + $"Surfaces/Card_{tex}.mat", m => { m.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(L.Gen + tex + ".png")); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", .12f); m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); L.Cutout(m, .35f); m.enableInstancing = true; });
        public static Material Blade(string name, Color c) => L.Asset(L.Mats + $"Surfaces/{name}.mat", m => { m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .2f); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; m.enableInstancing = true; });
        public static Material Print(string tex) => L.Asset(L.Mats + $"Surfaces/Print_{tex}.mat", m => { m.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(L.Gen + tex + (System.IO.File.Exists(L.Gen + tex + ".png") ? ".png" : ".jpg"))); m.SetFloat("_Smoothness", .1f); });

        /// <summary>What the building is made of outside, and its roof.</summary>
        public static Material Exterior => Layout.Site.Key switch { "Chapel" => Stone, "Mill" => Brick, "Hospital" => Render, _ => Siding };
        public static Material Tiles => Layout.Site.Key switch { "Chapel" => Slate, "Mill" => Tin, "Hospital" => Tar, _ => Roof };
        public static Material Plinth => Layout.Site.Key switch { "Chapel" => Stone, "Hospital" => Concrete, _ => Brick };
        public static Material Deck => Layout.Site.Key switch { "Chapel" => Flags, "Hospital" => Concrete, _ => Boards };
        public static Material AnnexWall => Layout.Site.Key switch { "Hospital" => Render, "Chapel" => Stone, _ => BarnWood };
        public static bool Curtained(char room) => Layout.Site.Key switch { "Farmhouse" => true, "Chapel" => room is 'M' or 'K', "Mill" => room is 'M' or 'K' or 'S', _ => room is 'G' or 'S' };
        public static Material Stone => Pbr("ChurchStone", "old_stone_wall", 2.6f, C(.72f, .71f, .68f), .5f);
        public static Material Flags => Pbr("StoneFlags", "stone_tiles_02", 2.2f, C(.66f, .64f, .6f), .8f);
        public static Material Slate => Pbr("SlateRoof", "roof_slates_03", 2.2f, C(.5f, .53f, .6f), .7f);
        static Material MillFloor => Pbr("MillFloor", "old_planks_02", 2.2f, C(.72f, .66f, .58f), .5f);
        static Material Terrazzo => Pbr("Terrazzo", "terrazzo_tiles", 1.6f, C(.7f, .72f, .68f), 1);
        static Material Render => Pbr("HospitalRender", "painted_plaster_wall", 3, C(.72f, .69f, .58f), .4f);
        public static Material Rock => Pbr("QuarryRock", "old_stone_wall", 2.6f, C(.78f, .76f, .72f), .4f, 1.4f);
        public static Material Tar => Pbr("TarRoof", "asphalt_02", 3, C(.35f, .36f, .4f), .6f);
        static Material Limewash => Pbr("Limewash", "painted_plaster_wall", 2.8f, C(.8f, .79f, .74f), .35f);
        static Material WardGreen => Pbr("WardGreen", "painted_plaster_wall", 2.4f, C(.5f, .64f, .54f), .7f);
        static Material WardCream => Pbr("WardCream", "painted_plaster_wall", 2.4f, C(.82f, .78f, .64f), .6f);
        static Material MillBrick => Pbr("MillBrick", "red_brick", 1.4f, C(.95f, .86f, .8f), .5f);
        public static Material Sacking => Pbr("Sacking", "painted_plaster_wall", .7f, C(.62f, .5f, .33f), .1f, 2);
        public static Material Grain => Pbr("Grain", "gravel_road", .6f, C(.8f, .62f, .32f), .1f);
        public static Material Blanket => Pbr("WardBlanket", "painted_plaster_wall", .8f, C(.36f, .47f, .56f), .15f, 1.5f);
        public static Material WardCloth => Emissive("WardCloth", new Color(.5f, .56f, .5f), Color.black, .1f);
        public static Material Moss => Pbr("GraveTurf", "leafy_grass", 1.4f, C(.5f, .56f, .42f), .05f);
        public static Material Hole => Emissive("OpenGrave", new Color(.004f, .004f, .005f), Color.black, 0);
        public static Material Cross => Emissive("HospitalCross", new Color(.5f, .05f, .05f), Color.black, .4f);
        public static Material Water => L.Asset(L.Mats + "Surfaces/PondWater.mat", m => { m.SetColor("_BaseColor", new Color(.03f, .05f, .055f, .9f)); m.SetFloat("_Smoothness", .96f); m.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(L.Tex + "worn_plaster_wall_nor.jpg")); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", .12f); m.mainTextureScale = Vector2.one / 3; L.Transparent(m); });

        public static Material Wall(char room) => Layout.Site.Key switch
        {
            "Chapel" => room switch { 'W' => Stone, 'M' => Plaster, 'S' => DarkPanel, 'K' => Plaster, _ => Limewash },
            "Mill" => room switch { 'W' => BarnWood, 'M' => Paper("guest"), 'S' => DarkPanel, 'K' => KitchenWall, 'B' => BathTile, 'N' or 'H' or 's' or 'v' => Limewash, _ => MillBrick },
            "Hospital" => room switch { 'W' or 'D' or 'U' or 'B' => BathTile, 'S' or 'G' => WardCream, 'E' or 'K' => Plaster, _ => WardGreen },
            _ => FarmWall(room),
        };
        public static Material Floor(char room) => Layout.Site.Key switch
        {
            "Chapel" => room is 'M' or 'N' or 'G' ? WoodFloor : room == 'W' ? Concrete : Flags, "Mill" => room is 'K' or 'B' ? Lino : room == 'W' ? Concrete : room is 'S' or 'M' ? WoodFloor : MillFloor,
            "Hospital" => room switch { 'W' => Concrete, 'D' or 'U' or 'B' => HallTile, 'G' => Carpet, 'S' or 'E' or 'K' => Lino, _ => Terrazzo }, _ => FarmFloor(room),
        };
        static Material FarmWall(char room) => room switch { 'L' => Paper("living"), 'H' or 's' or 'N' or 'v' => Paper("hall"), 'D' => Paper("dining"), 'M' => Paper("master"), 'E' => Paper("child"), 'O' => Plaster, 'G' => Paper("guest"), 'K' => KitchenWall, 'B' => BathTile, 'W' => BarnWood, 'S' => DarkPanel, 'U' => Plaster, _ => Siding };
        static Material DarkPanel => Pbr("StudyWall", "decrepit_wallpaper", 2.4f, C(.62f, .6f, .5f), .4f);
        static Material FarmFloor(char room) => room switch { 'L' or 'D' or 'S' => Parquet, 'K' or 'U' => Lino, 'H' => HallTile, 'B' => HallTile, 'W' => Concrete, 'E' or 'G' => Carpet, _ => WoodFloor };
    }
}

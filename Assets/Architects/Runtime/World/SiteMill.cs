using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>A brick water mill that stopped in 1955: grinding floor, gear room and lofts, the miller's rooms still furnished, and a pond along its whole west side.</summary>
        static Site BuildMill()
        {
            const int X0 = 14, Z0 = 16; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + l * Storey + .3f, Z0 + z);
            const string North = "DDDDDUUUUKKKKK", South = "LLLLLLHHsSSSSS", Loft = "EEEEEEOOOBBBBB", Floor = "GGGGGGNNvMMMMM";
            return new Site
            {
                Key = "Mill", Place = "mill", Noun = "mill", HX = X0, HZ = Z0,
                // North at the top. D gear room, U sack store, K kitchen, L grinding floor, H loading hall, S counting house
                Ground = new[] { North, North, North, North, North, South, South, South, South, South, "LLLLLLHHHSSSSS" },
                // E bolting loft, O sack loft, B washroom, G grain floor, N landing, M miller's bedroom
                Upper = new[] { Loft, Loft, Loft, Loft, "EEEEEENNNBBBBB", Floor, Floor, Floor, Floor, Floor, "GGGGGGNNNMMMMM" },
                Annex = new(34, 21, 8, 7), Porch = new(X0 + 5, Z0 - 2, 5, 2), StepsFrom = X0 + 6, StepsTo = X0 + 8, PorchRail = false, Water = new(5, 17, 9, 14), Plot = new(16, 29, 12, 8), PlotName = "millstone yard", Extraction = new(19, 2, 11, 6), StairFoot = C(8, 0),
                Names = new() { ['L'] = "grinding floor", ['H'] = "loading hall", ['s'] = "stairs", ['D'] = "gear room", ['S'] = "counting house", ['U'] = "sack store", ['K'] = "kitchen", ['E'] = "bolting loft", ['B'] = "washroom", ['O'] = "sack loft", ['N'] = "landing", ['M'] = "miller's bedroom", ['G'] = "grain floor", ['W'] = "wagon shed", ['P'] = "loading platform", ['R'] = "road", ['~'] = "mill pond" },
                Outside = c => c.Z >= Z0 + 11 ? "ground behind the mill" : c.X < X0 - 1 ? "pond bank" : c.Z > 9 ? "mill yard" : "driveway",
                Arches = new (int, int, int, int)[0],
                Fence = (x, z, dir) => dir == 1 && z == 8 && !(x >= 18 && x <= 26) && !(x >= 35 && x <= 40) && x is not (8 or 9) && x > 3 && x < 43,
                Doors = new DoorSpec[]
                {
                    new("mill door", C(7, 0), 0, -1), new("back door", C(6, 10), 0, 1), new("kitchen door", C(13, 8), 1, 0, true), new("grinding floor door", C(5, 2), 1, 0, true), new("counting house door", C(8, 0), 1, 0), new("store door", C(6, 5), 0, 1, true),
                    new("gear room door", C(4, 8), 1, 0), new("kitchen passage", C(8, 8), 1, 0), new("gear hatch", C(2, 5), 0, 1), new("counting house passage", C(11, 5), 0, 1),
                    new("grain floor door", C(5, 3, 1), 1, 0, true), new("miller's door", C(8, 0, 1), 1, 0), new("bolting loft door", C(5, 6, 1), 1, 0), new("washroom door", C(8, 6, 1), 1, 0), new("sack loft door", C(7, 6, 1), 0, 1, true), new("loft hatch", C(2, 5, 1), 0, 1),
                    new("shed door", new Cell(34, 25), -1, 0), new("shed gate", new Cell(37, 21), 0, -1, true, true), new("shed gate", new Cell(38, 21), 0, -1, true, true),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(4, 0), 0, -1), new(C(0, 3), -1, 0), new(C(0, 8), -1, 0), new(C(2, 10), 0, 1), new(C(11, 0), 0, -1), new(C(12, 0), 0, -1), new(C(13, 3), 1, 0, true), new(C(11, 10), 0, 1), new(C(8, 10), 0, 1),
                    new(C(1, 0, 1), 0, -1), new(C(4, 0, 1), 0, -1), new(C(7, 0, 1), 0, -1), new(C(11, 0, 1), 0, -1), new(C(0, 3, 1), -1, 0), new(C(0, 8, 1), -1, 0), new(C(13, 3, 1), 1, 0), new(C(13, 8, 1), 1, 0), new(C(3, 10, 1), 0, 1), new(C(7, 10, 1), 0, 1), new(C(11, 10, 1), 0, 1), new(new Cell(41, 24), 1, 0),
                },
                Lamps = new LampSpec[]
                {
                    new("platform light", Fixture.Wall, new Cell(X0 + 8, Z0 - 1), new Vector3(X0 + 8.5f, 2.25f, Z0 - .12f), C(6, 0), 5.2f, true, true), new("loading hall light", Fixture.Pendant, C(6, 2), V(6.9f, 2.6f, 2.5f), C(6, 0), 5.2f, true),
                    new("grinding floor lights", Fixture.Industrial, C(3, 2), V(3f, 2.85f, 2.6f), C(5, 1), 5.8f, true), new("gear room bulb", Fixture.Bulb, C(1, 6), V(1.2f, 2.6f, 6.8f), C(4, 7), 5f, false), new("store bulb", Fixture.Bulb, C(6, 8), V(6.8f, 2.6f, 8.4f), C(6, 6), 4.5f, true),
                    new("kitchen light", Fixture.Pendant, C(11, 8), V(11.4f, 2.6f, 8.2f), C(9, 8), 5.4f, true), new("ledger lamp", Fixture.DeskLamp, C(11, 2), V(11.9f, .79f, 2.9f), C(9, 0), 4.6f, false), new("back door light", Fixture.Wall, new Cell(X0 + 7, Z0 + 11), new Vector3(X0 + 7.5f, 2.25f, Z0 + 11.12f), C(6, 10), 5f, false, true),
                    new("landing light", Fixture.Pendant, C(6, 5, 1), V(7f, 2.5f, 5.8f, 1), C(7, 6, 1), 5f, true), new("grain floor bulb", Fixture.Bulb, C(3, 3, 1), V(3.1f, 2.5f, 3.2f, 1), C(5, 3, 1), 5f, false), new("bolting loft bulb", Fixture.Bulb, C(3, 8, 1), V(3.2f, 2.5f, 8.6f, 1), C(5, 6, 1), 4.8f, false),
                    new("miller's bedside lamp", Fixture.TableLamp, C(13, 4, 1), V(13.55f, .62f, 4.2f, 1), C(9, 0, 1), 4.8f, false), new("washroom light", Fixture.Bulb, C(11, 8, 1), V(11.4f, 2.5f, 8.4f, 1), C(9, 6, 1), 4.4f, true),
                    new("shed lamp", Fixture.Industrial, new Cell(38, 24), new Vector3(38f, 3.1f, 24.5f), new Cell(34, 25), 6f, false),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(1, 1), V(1.5f, .98f, 1.5f), 200, "on a millstone casing"), new(C(1, 3), V(1.5f, .98f, 3.6f), 160, "on the second millstone"), new(C(12, 2), V(12.35f, .79f, 2.55f), 200, "on the ledger desk"), new(C(11, 7), V(11.2f, .8f, 7.6f), 180, "on the kitchen table"), new(C(13, 10), V(13.1f, .91f, 10.6f), 200, "on the kitchen counter"),
                    new(C(8, 7), V(8.5f, .62f, 7.4f), 260, "on a crate in the store"), new(C(12, 0, 1), V(12.3f, 1.0f, .5f, 1), 10, "on the miller's dresser"), new(C(13, 4, 1), V(13.6f, .62f, 4.5f, 1), 260, "on the nightstand"), new(C(1, 9, 1), V(1.4f, .92f, 9.6f, 1), 180, "on the bolting bench"),
                    new(new Cell(40, 27), new Vector3(40.4f, .88f, 27.4f), 200, "on the wagon bench"), new(C(4, 1, 1), V(4.5f, .62f, .9f, 1), 20, "on a crate on the grain floor"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(5, 4), V(5.92f, 1.5f, 4.4f), Vector3.left), new(C(0, 6), V(.08f, 1.5f, 6.4f), Vector3.right), new(C(5, 7), V(5.08f, 1.5f, 7.4f), Vector3.right), new(C(9, 5), V(9.08f, 1.5f, 5.4f), Vector3.right), new(C(9, 6), V(9.5f, 1.5f, 6.08f), Vector3.forward),
                    new(C(0, 5, 1), V(.6f, 1.5f, 5.92f, 1), Vector3.back), new(C(6, 1, 1), V(6.08f, 1.5f, 1.4f, 1), Vector3.right), new(C(9, 3, 1), V(9.08f, 1.5f, 3.4f, 1), Vector3.right), new(C(4, 6, 1), V(4.4f, 1.5f, 6.08f, 1), Vector3.forward), new(new Cell(41, 22), new Vector3(41.92f, 1.5f, 22.4f), Vector3.left),
                },
                Hides = new HideSpec[] { new(C(0, 10), "behind the great spur wheel"), new(C(9, 5, 1), "wardrobe"), new(C(5, 9), "among the sacks"), new(new Cell(35, 27), "behind the wagon"), new(new Cell(18, 33), "behind the old millstones") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = new(X0 + 7, Z0 - 1), Hallway = C(6, 2), GraveSide = new(27, 33),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(39, 25), new Cell(40, 25) }, new Vector3(40.0f, .05f, 25.4f), 90, 'W', "behind the wagon in the shed", "shed"),
                    new(new[] { C(1, 2, 1), C(1, 3, 1) }, V(1.5f, 0, 3f, 1), 0, 'G', "under grain sacks on the upper floor", "stairs"),
                },
                Caches = new CacheSpec[]
                {
                    new("Miller's strongbox", "treasure_chest", C(13, 5), V(13.45f, 0, 5.3f), 270, "in the counting house"), new("Blanket chest", "treasure_chest", C(10, 5, 1), V(10.6f, 0, 5.5f, 1), 180, "in the miller's bedroom"),
                    new("Army crate", "wooden_military_crate", new Cell(41, 21), new Vector3(41.3f, .05f, 21.6f), 270, "in the wagon shed"), new("Old suitcase", "vintage_suitcase", C(0, 10, 1), V(.6f, 0, 10.45f, 1), 135, "in the bolting loft"),
                },
                Remains = new Cell[] { new(4, 14), new(31, 31), new(41, 31), new(20, 36) }, HauntRooms = new[] { C(3, 3, 1), C(3, 8, 1), C(11, 3, 1), C(11, 8, 1) }, Haunts = new[] { C(11, 7), C(3, 2), C(10, 2), C(6, 3), C(7, 8), C(7, 6, 1) },
                LairHint = "in the wagon shed", Nests = new[] { ('M', 1), ('B', 1), ('G', 1) }, Wet = new[] { 'U', 'K' }, Stained = new[] { 'S', 'K' }, HostLair = 'M', TrailFrom = C(6, 9), TrailTo = new[] { 'K', 'U', 'S', 'H' }, TrailDoor = "back door", HardFloors = "KBW",
                Gravel = new[] { new Site.Patch(18, 2.6f, 41, 7.6f, 1, .8f), new Site.Patch(17.4f, 6, 27.4f, 14.6f, .8f, .6f), new Site.Patch(35.4f, 3, 40.6f, 21, 1, .6f), new Site.Patch(19.5f, 27, 22, 30, 1, .5f), new Site.Patch(28, 23, 34, 26.4f, 1, .6f) }, Mud = new[] { new Site.Patch(3.6f, 15.6f, 15, 32.4f, .8f, .8f) },
                Trod = new[] { Rect.MinMaxRect(17, -99, 28, 15), Rect.MinMaxRect(17, -99, 199, 8), Rect.MinMaxRect(35, -99, 41, 21) }, Firs = .09f,
                Clear = new[] { Rect.MinMaxRect(14, 0, 42, 9), Rect.MinMaxRect(3, 13, 15, 33), Rect.MinMaxRect(13, 8, 43.5f, 38) },
                Story = new SiteStory
                {
                    Title = "The Old Mill", Man = ("Walter {0}", "Walter {0}, 52, bought the mill to restore it. He sleeps there now, when he sleeps."), Woman = ("Ada {0}", "Ada {0}, 39, runs the accounts and what is left of the house. Her brother moved out in the summer."),
                    Widow = "Ada {0}, 39. Her brother drowned in the race in March. She has asked the county for help.", Guest = ("Corbin Ashe", "Mr. Corbin Ashe has been renting the lofts from the {0} family. Something to do with grain, he says."),
                    Nobody = "The mill has been empty since 1955. The wheel was heard turning on Tuesday night.", Unlatched = "The platform light is burning, though the current was cut off years ago. The mill door has been wedged open with a sack.", Mind = "Watch the hatches. And there's nothing in the wagon shed worth looking at.",
                    Small = new[] { "It's the water you hear. It's always the water.", "There's coffee, if you don't mind the dust in it.", "The stones haven't turned since '55. I'd know.", "You'll tell me what you find? Whatever it is?", "It's always worse after dark.", "Don't lean on that rail, it's older than both of us." },
                    WolfTells = new[] { "Stay out of the wagon shed. The floor's rotten.", "Full moon on Friday. The pond goes bright as day.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "Paw prints the size of a dinner plate in the mud of the race.", "Two swans on the mill pond, or what was left of them.", "A fisherman was chased to his car from the pond bank. He says it was not a dog.", "The rats have left the mill. All of them, in one night." },
                        [EntityKind.Vampire] = new[] { "The lodger settles his rent after dark and in old coin.", "Three field hands from the next farm have been sent home, bloodless and vague.", "A long crate went up on the sack hoist in September. Nobody saw it opened.", "Nobody on this road has seen the lodger before sunset." },
                        [EntityKind.Possession] = new[] { "Someone at the mill shouts over the weir at night, in no language the ferryman knows.", "Every sack in the store was restacked overnight into a ring.", "The doctor was called out to the mill twice and left without a word.", "The mill wheel turned for an hour with the sluice shut." },
                        [EntityKind.Revenant] = new[] { "The river gave him back in March. Neighbours swear they have seen him on the bank since.", "Wet footprints up the platform every morning, and none leading away.", "Something heavy walks the yard at night and does not answer when called.", "The back door has been scratched at shoulder height, as if by someone standing." },
                        [EntityKind.Ghost] = new[] { "Footsteps on the grain floor when the mill is locked.", "A girl in an old-fashioned dress at the loft door, where the hoist is. There is no floor there.", "The hatches close by themselves, always in the same order.", "The date 14 March 1931, written in flour, on a floor that had been swept." },
                    },
                },
            };
        }
    }
}

using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>A brick mill that stopped in 1955: one great machine hall with its engine house, a narrow service passage behind it, stores and offices, lofts above, and the wheel pit and tailrace underneath.</summary>
        static Site BuildMill()
        {
            const int X0 = 14, Z0 = 16; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + Height(l) * Storey + .3f, Z0 + z);
            return new Site
            {
                Key = "Mill", Place = "mill", Noun = "mill", HX = X0, HZ = Z0,
                // L machine hall, D engine house, H loading hall, S counting house, A pattern store, U service passage, K kitchen
                Ground = Site.Plan(18, 13, ('L', 0, 6, 12, 7), ('D', 0, 0, 5, 6), ('H', 5, 0, 4, 6), ('s', 8, 1, 1, 5), ('S', 9, 0, 4, 6), ('A', 13, 0, 5, 7), ('U', 12, 6, 1, 7), ('K', 13, 7, 5, 6)),
                // G grain floor, N landing, Q weighing loft, M miller's bedroom, E bolting loft, O sack loft, B washroom
                Upper = Site.Plan(18, 13, ('G', 0, 0, 5, 7), ('N', 5, 0, 4, 6), ('N', 5, 6, 8, 1), ('v', 8, 1, 1, 5), ('Q', 9, 0, 4, 6), ('M', 13, 0, 5, 7), ('E', 0, 7, 8, 6), ('O', 8, 7, 5, 6), ('B', 13, 7, 5, 6)),
                // p wheel pit, g gear pit, r the tailrace, dry now, that comes up behind the mill
                BX = X0, BZ = Z0, Cellar = Site.Plan(9, 15, ('p', 0, 0, 5, 7), ('g', 5, 0, 4, 7), ('s', 8, 1, 1, 5), ('r', 1, 7, 3, 3), ('s', 2, 10, 1, 5)),
                Stairs = new[] { new StairSpec("stairs", C(8, 0), 0, 1, C(8, 6, 1)), new StairSpec("pit stairs", C(8, 0, 2), 0, 1, C(8, 6)), new StairSpec("tailrace steps", C(2, 9, 2), 0, 1, C(2, 15)) }, Ladders = new[] { ("hoist ladder", C(0, 12), C(0, 12, 1)) },
                Sheds = new[] { new ShedSpec('W', new(34, 21, 8, 7)) }, Porch = new(X0 + 4, Z0 - 2, 5, 2), StepsFrom = X0 + 5, StepsTo = X0 + 7, PorchRail = false, Water = new(5, 17, 9, 14), Plot = new(18, 31, 12, 7), PlotName = "millstone yard", Extraction = new(19, 2, 11, 6),
                Names = new() { ['L'] = "machine hall", ['H'] = "loading hall", ['s'] = "stairs", ['D'] = "engine house", ['S'] = "counting house", ['A'] = "pattern store", ['U'] = "service passage", ['K'] = "kitchen", ['E'] = "bolting loft", ['B'] = "washroom", ['O'] = "sack loft", ['N'] = "landing", ['Q'] = "weighing loft", ['M'] = "miller's bedroom", ['G'] = "grain floor", ['W'] = "wagon shed", ['P'] = "loading platform", ['R'] = "road", ['~'] = "mill pond", ['p'] = "wheel pit", ['g'] = "gear pit", ['r'] = "tailrace" },
                Outside = c => c.Z >= Z0 + 13 ? "ground behind the mill" : c.X < X0 - 1 ? "pond bank" : c.Z > 9 ? "mill yard" : "driveway",
                Arches = new (int, int, int, int)[0],
                Fence = (x, z, dir) => dir == 1 && z == 8 && !(x >= 18 && x <= 26) && !(x >= 35 && x <= 40) && x is not (8 or 9) && x > 3 && x < 43,
                Doors = new DoorSpec[]
                {
                    new("mill door", C(6, 0), 0, -1), new("back door", C(10, 12), 0, 1), new("hall doors", C(6, 5), 0, 1, true), new("engine house door", C(4, 3), 1, 0), new("engine passage", C(2, 5), 0, 1), new("counting house door", C(8, 0), 1, 0),
                    new("service door", C(12, 5), 0, 1), new("pattern store door", C(12, 2), 1, 0), new("store hatch", C(12, 6), 1, 0), new("kitchen door", C(12, 9), 1, 0, true), new("passage door", C(11, 11), 1, 0, true), new("yard door", C(17, 9), 1, 0),
                    new("grain floor door", C(4, 3, 1), 1, 0, true), new("weighing loft door", C(8, 0, 1), 1, 0), new("bolting loft door", C(6, 6, 1), 0, 1), new("sack loft door", C(10, 6, 1), 0, 1, true), new("miller's door", C(12, 6, 1), 1, 0), new("washroom door", C(15, 6, 1), 0, 1), new("washroom passage", C(12, 9, 1), 1, 0), new("loft hatch", C(2, 6, 1), 0, 1), new("dressing room door", C(12, 3, 1), 1, 0),
                    new("pit door", C(4, 3, 2), 1, 0), new("sluice gate", C(2, 6, 2), 0, 1),
                    new("shed door", new Cell(34, 25), -1, 0), new("shed gate", new Cell(37, 21), 0, -1, true, true), new("shed gate", new Cell(38, 21), 0, -1, true, true),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(3, 0), 0, -1), new(C(10, 0), 0, -1), new(C(15, 0), 0, -1), new(C(0, 3), -1, 0), new(C(0, 8), -1, 0), new(C(0, 10), -1, 0), new(C(2, 12), 0, 1), new(C(5, 12), 0, 1), new(C(7, 12), 0, 1), new(C(15, 12), 0, 1), new(C(17, 3), 1, 0, true), new(C(17, 11), 1, 0),
                    new(C(1, 0, 1), 0, -1), new(C(3, 0, 1), 0, -1), new(C(6, 0, 1), 0, -1), new(C(10, 0, 1), 0, -1), new(C(15, 0, 1), 0, -1), new(C(0, 3, 1), -1, 0), new(C(0, 9, 1), -1, 0), new(C(17, 3, 1), 1, 0), new(C(17, 10, 1), 1, 0), new(C(4, 12, 1), 0, 1), new(C(10, 12, 1), 0, 1), new(C(15, 12, 1), 0, 1), new(new Cell(41, 24), 1, 0),
                },
                Lamps = new LampSpec[]
                {
                    new("platform light", Fixture.Wall, C(8, -1), V(8.5f, 1.95f, -.12f), C(7, 0), 5.2f, true, true), new("loading hall light", Fixture.Pendant, C(6, 2), V(6.5f, 2.6f, 2.8f), C(5, 1), 5.2f, true),
                    new("machine hall lights", Fixture.Industrial, C(3, 9), V(3.1f, 2.85f, 9.5f), C(5, 6), 6f, true), new("far hall lights", Fixture.Industrial, C(9, 9), V(9.1f, 2.85f, 9.5f), C(9, 12), 5.8f, false), new("engine house bulb", Fixture.Bulb, C(2, 2), V(2.4f, 2.6f, 1.6f), C(4, 4), 5f, false),
                    new("ledger lamp", Fixture.DeskLamp, C(11, 2), V(11.6f, .79f, 2.1f), C(9, 0), 4.6f, false), new("passage bulb", Fixture.Bulb, C(12, 9), V(12.5f, 2.6f, 9.2f), C(12, 6), 4.6f, true), new("pattern store bulb", Fixture.Bulb, C(15, 3), V(15.2f, 2.6f, 3.2f), C(13, 2), 5f, false), new("kitchen light", Fixture.Pendant, C(15, 9), V(15.3f, 2.6f, 9.6f), C(13, 9), 5.2f, true), new("back door light", Fixture.Wall, C(11, 13), V(11.5f, 1.95f, 13.12f), C(9, 12), 5f, false, true),
                    new("landing light", Fixture.Pendant, C(6, 4, 1), V(6.4f, 2.5f, 4, 1), C(7, 6, 1), 5f, true), new("grain floor bulb", Fixture.Bulb, C(2, 3, 1), V(2.6f, 2.5f, 3.4f, 1), C(4, 3, 1), 5f, false), new("bolting loft bulb", Fixture.Bulb, C(4, 9, 1), V(4.2f, 2.5f, 9.4f, 1), C(6, 7, 1), 5f, false), new("sack loft bulb", Fixture.Bulb, C(10, 9, 1), V(10.4f, 2.5f, 9.5f, 1), C(10, 7, 1), 4.8f, true),
                    new("miller's bedside lamp", Fixture.TableLamp, C(17, 4, 1), V(17.55f, .62f, 4.2f, 1), C(13, 6, 1), 4.8f, false), new("washroom light", Fixture.Bulb, C(15, 10, 1), V(15.4f, 2.5f, 10, 1), C(15, 7, 1), 4.4f, true),
                    new("pit lamp", Fixture.Industrial, C(6, 3, 2), V(6.4f, 2.85f, 3.4f, 2), C(7, 0, 2), 5f, false), new("shed lamp", Fixture.Industrial, new Cell(38, 24), new Vector3(38f, 3.1f, 24.5f), new Cell(34, 25), 6f, false),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(10, 6), V(10.9f, .98f, 7.0f), 200, "on a millstone casing"), new(C(11, 2), V(11.7f, .79f, 1.4f), 200, "on the ledger desk"), new(C(15, 9), V(15.2f, .8f, 9.0f), 180, "on the kitchen table"), new(C(16, 12), V(16.3f, .91f, 12.55f), 200, "on the kitchen counter"), new(C(13, 5), V(14.0f, .72f, 5.6f), 260, "on a crate in the pattern store"),
                    new(C(15, 0, 1), V(15.2f, 1.0f, .5f, 1), 10, "on the miller's dresser"), new(C(17, 4, 1), V(17.6f, .62f, 4.5f, 1), 260, "on the nightstand"), new(C(3, 11, 1), V(3.2f, .92f, 11.4f, 1), 180, "on the bolting bench"), new(C(4, 0, 1), V(4.5f, .62f, .8f, 1), 20, "on a crate on the grain floor"), new(C(11, 1, 1), V(11.4f, .8f, 1.4f, 1), 30, "on the weighing table"),
                    new(new Cell(40, 27), new Vector3(40.4f, .88f, 27.4f), 200, "on the wagon bench"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(0, 7), V(.08f, 1.5f, 7.0f), Vector3.right), new(C(11, 9), V(11.92f, 1.5f, 9.4f), Vector3.left), new(C(5, 4), V(5.08f, 1.5f, 4.4f), Vector3.right), new(C(9, 3), V(9.08f, 1.5f, 3.4f), Vector3.right), new(C(12, 11), V(12.92f, 1.5f, 11.4f), Vector3.left), new(C(13, 4), V(13.08f, 1.5f, 4.0f), Vector3.right),
                    new(C(0, 5, 1), V(.6f, 1.5f, 6.92f, 1), Vector3.back), new(C(5, 1, 1), V(5.08f, 1.5f, 1.4f, 1), Vector3.right), new(C(9, 3, 1), V(9.08f, 1.5f, 3.4f, 1), Vector3.right), new(C(7, 9, 1), V(7.92f, 1.5f, 9.4f, 1), Vector3.left), new(C(13, 4, 1), V(13.08f, 1.5f, 4.6f, 1), Vector3.right), new(C(5, 5, 2), V(5.08f, 1.5f, 5.4f, 2), Vector3.right), new(new Cell(41, 22), new Vector3(41.92f, 1.5f, 22.4f), Vector3.left),
                },
                Hides = new HideSpec[] { new(C(0, 0), "behind the mill engine"), new(C(6, 11), "under the line shaft"), new(C(13, 5, 1), "wardrobe"), new(C(8, 11, 1), "among the sacks"), new(new Cell(35, 27), "behind the wagon"), new(new Cell(20, 33), "behind the old millstones"), new(C(0, 6, 2), "behind the great spur wheel") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = C(6, -1), Hallway = C(6, 2), GraveSide = new(28, 34),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(39, 25), new Cell(40, 25) }, new Vector3(40.0f, .05f, 25.4f), 90, 'W', "behind the wagon in the shed", "shed"), new(new[] { C(1, 2, 1), C(1, 3, 1) }, V(1.5f, 0, 3f, 1), 0, 'G', "under grain sacks on the upper floor", "stairs"), new(new[] { C(6, 1, 2), C(6, 2, 2) }, V(6.5f, 0, 2f, 2), 0, 'g', "down in the gear pit", "pit"),
                },
                Caches = new CacheSpec[]
                {
                    new("Miller's strongbox", "treasure_chest", C(12, 4), V(12.45f, 0, 4.4f), 270, "in the counting house"), new("Blanket chest", "treasure_chest", C(14, 5, 1), V(14.6f, 0, 5.6f, 1), 180, "in the miller's bedroom"),
                    new("Army crate", "wooden_military_crate", new Cell(41, 21), new Vector3(41.3f, .05f, 21.6f), 270, "in the wagon shed"), new("Old suitcase", "vintage_suitcase", C(0, 9, 1), V(.6f, 0, 9.5f, 1), 90, "in the bolting loft"),
                },
                Remains = new Cell[] { new(4, 14), new(33, 32), new(41, 31), new(22, 37) }, HauntRooms = new[] { C(3, 3, 1), C(4, 9, 1), C(11, 3, 1), C(15, 9, 1) }, Haunts = new[] { C(14, 10), C(6, 9), C(10, 3), C(6, 3), C(9, 9), C(7, 6, 1) },
                Lairs = new[] { ('W', 0, "in the wagon shed"), ('D', 0, "in the engine house"), ('p', 2, "in the wheel pit") }, Nests = new[] { ('M', 1), ('B', 1), ('G', 1) }, Wet = new[] { 'U', 'K' }, Stained = new[] { 'S', 'K' }, HostLair = 'M', TrailFrom = C(10, 11), TrailTo = new[] { 'K', 'U', 'L', 'H' }, TrailDoor = "back door", HardFloors = "KBWDLUpgr",
                MayBeShut = new[] { "back door", "yard door", "service door", "engine passage" }, Fuse = new(C(12, 7), V(12.92f, 1.4f, 7.6f), Vector3.left),
                Approaches = new (string, Cell[])[] { ("along the pond bank", new Cell[] { new(4, 11), new(5, 12), new(3, 12), new(6, 11) }), ("across the millstone yard", new Cell[] { new(26, 36), new(27, 37), new(25, 37), new(28, 38) }) },
                Gravel = new[] { new Site.Patch(18, 2.6f, 41, 7.6f, 1, .8f), new Site.Patch(17.4f, 6, 27.4f, 14.6f, .8f, .6f), new Site.Patch(35.4f, 3, 40.6f, 21, 1, .6f), new Site.Patch(22, 29, 27, 33, 1, .5f), new Site.Patch(32, 23, 34, 27.4f, 1, .6f) }, Mud = new[] { new Site.Patch(3.6f, 15.6f, 15, 32.4f, .8f, .8f) },
                Trod = new[] { Rect.MinMaxRect(17, -99, 28, 15), Rect.MinMaxRect(17, -99, 199, 8), Rect.MinMaxRect(35, -99, 41, 21) }, Firs = .09f,
                Clear = new[] { Rect.MinMaxRect(14, 0, 42, 9), Rect.MinMaxRect(3, 10, 15, 33), Rect.MinMaxRect(13, 8, 43.5f, 39) },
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
                        [EntityKind.Shapeshifter] = new[] { "The miller asked the ferryman how long he had worked here. They were at school together.", "Two people saw the lodger at the same hour, on both sides of the river.", "A drowned man's papers turned up at the mill. The man himself had breakfast there.", "The occupant has stopped limping. He limped for thirty years." },
                        [EntityKind.Banshee] = new[] { "A woman is heard over the weir at night. The ferryman says you should not be able to hear anything over the weir.", "The windows on the river side break outwards, one a week.", "There are rings in the mill pond with nothing in the middle of them.", "The day after she was heard they pulled a boy out of the race." },
                        [EntityKind.Shadow] = new[] { "The lamps on the grain floor die one by one, from the hoist inwards.", "A fisherman saw the shadow of the wheel turning. The wheel was not.", "The sacks on the north side are frozen stiff. It has not been below forty.", "The occupant sleeps with every light on, and has started asking for more lamps." },
                    },
                },
            };
        }
    }
}

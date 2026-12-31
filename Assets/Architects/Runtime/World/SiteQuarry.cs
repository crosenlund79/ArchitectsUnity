using System.Collections.Generic;
using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>Harmon Quarry: a crusher house and its sheds on the quarry floor, two benches cut into the hill behind them, and the old workings underneath that nobody has mapped.</summary>
        static Site BuildQuarry()
        {
            const int X0 = 14, Z0 = 11; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + Height(l) * Storey + .3f, Z0 + z);
            const float Bench = 1.8f;
            return new Site
            {
                Key = "Quarry", Place = "quarry", Noun = "quarry", HX = X0, HZ = Z0,
                // C crusher hall, M motor room
                Ground = Site.Plan(12, 8, ('C', 0, 0, 9, 8), ('s', 8, 1, 1, 5), ('M', 9, 0, 3, 8)),
                // S screening floor, N control cabin
                Upper = Site.Plan(12, 8, ('S', 0, 0, 9, 8), ('v', 8, 1, 1, 5), ('N', 9, 0, 3, 8)),
                // a the adit, n and w the drifts, g the great stope, e old powder store, k the loading bay under the truck shed, p the pump sump
                BX = 6, BZ = 24, Cellar = Site.Plan(33, 17, ('a', 2, 7, 3, 4), ('s', 3, 2, 1, 5), ('e', 2, 11, 5, 4), ('n', 5, 9, 6, 1), ('g', 11, 7, 8, 7), ('w', 19, 10, 11, 1), ('k', 27, 5, 3, 5), ('s', 28, 0, 1, 5), ('p', 21, 11, 5, 5)),
                Stairs = new[] { new StairSpec("stairs", C(8, 0), 0, 1, C(8, 6, 1)), new StairSpec("adit", new Cell(9, 31, 2), 0, -1, new Cell(9, 25), "door"), new StairSpec("loading ramp", new Cell(34, 29, 2), 0, -1, new Cell(34, 23), "door") }, Ladders = new[] { ("pump shaft", new Cell(29, 38, 2), new Cell(29, 38)) },
                // the ground: two benches, a haul road up the west side, cut steps in the middle, and a ramp on to the top bench
                Rise = (x, z) =>
                {
                    if (x is >= 3 and <= 5 && z is >= 22 and <= 25) return (z - 21) * .45f - .1f; if (x == 24 && z is 24 or 25) return (z - 23) * .6f;
                    if (x is >= 32 and <= 34 && z is >= 30 and <= 32) return Bench + (z - 29) * .45f; if (x == 13 && z is 31 or 32) return Bench + (z - 30) * .6f;
                    return z >= 33 ? Bench * 2 : z >= 26 ? Bench : x >= 40 && z >= 14 ? Bench : 0;
                },
                Sheds = new[] { new ShedSpec('W', new(31, 16, 7, 8), 1.7f, false), new ShedSpec('O', new(30, 8, 6, 5), 1.5f), new ShedSpec('E', new(16, 28, 5, 4), 1.1f, true, true), new ShedSpec('T', new(28, 36, 4, 4), 1.3f) },
                Porch = new(X0 + 2, Z0 - 2, 5, 2), StepsFrom = X0 + 3, StepsTo = X0 + 5, PorchRail = false, Plot = new(6, 33, 18, 8), PlotName = "top bench", Extraction = new(19, 2, 11, 6),
                Names = new() { ['C'] = "crusher hall", ['M'] = "motor room", ['s'] = "stairs", ['S'] = "screening floor", ['N'] = "control cabin", ['W'] = "truck shed", ['O'] = "quarry office", ['E'] = "powder magazine", ['T'] = "pump house", ['P'] = "crusher platform", ['R'] = "road", ['a'] = "adit", ['n'] = "west drift", ['g'] = "great stope", ['w'] = "east drift", ['e'] = "old powder store", ['k'] = "loading bay", ['p'] = "pump sump" },
                Outside = c => c.Z >= 33 ? "top bench" : c.Z >= 26 ? "lower bench" : c.X >= 40 && c.Z >= 14 ? "east bench" : c.X < 7 && c.Z >= 21 ? "haul road" : c.Z > 19 ? "quarry floor" : c.X < 14 ? "spoil heaps" : "quarry yard",
                Arches = new (int, int, int, int)[] { (10, 33, 2, 0), (16, 33, 2, 0), (24, 34, 2, 0) }, Fence = (x, z, dir) => false,
                Doors = new DoorSpec[]
                {
                    new("crusher house door", C(4, 0), 0, -1), new("back door", C(2, 7), 0, 1), new("motor room door", C(8, 7), 1, 0), new("motor room yard door", C(11, 3), 1, 0), new("west door", C(0, 3), -1, 0, true), new("cabin door", C(8, 6, 1), 1, 0), new("cabin side door", C(8, 0, 1), 1, 0, true),
                    new("shed gate", new Cell(33, 16), 0, -1, true, true), new("shed gate", new Cell(34, 16), 0, -1, true, true), new("shed side door", new Cell(31, 21), -1, 0), new("office door", new Cell(30, 10), -1, 0, true), new("office back door", new Cell(35, 10), 1, 0), new("magazine door", new Cell(18, 28), 0, -1), new("pump house door", new Cell(28, 38), -1, 0),
                    new("powder store door", new Cell(9, 34, 2), 0, 1), new("bay door", new Cell(34, 33, 2), 0, 1), new("sump door", new Cell(29, 34, 2), 0, 1),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(7, 0), 0, -1), new(C(10, 0), 0, -1), new(C(0, 6), -1, 0, true), new(C(6, 7), 0, 1), new(C(11, 6), 1, 0), new(C(1, 0, 1), 0, -1), new(C(4, 0, 1), 0, -1), new(C(10, 0, 1), 0, -1), new(C(11, 2, 1), 1, 0), new(C(11, 5, 1), 1, 0), new(C(0, 3, 1), -1, 0), new(C(3, 7, 1), 0, 1), new(C(10, 7, 1), 0, 1),
                    new(new Cell(32, 8), 0, -1), new(new Cell(34, 8), 0, -1), new(new Cell(32, 12), 0, 1), new(new Cell(37, 19), 1, 0),
                },
                Lamps = new LampSpec[]
                {
                    new("ramp light", Fixture.Wall, C(5, -1), V(5.6f, 1.95f, -.12f), C(5, 0), 5.4f, true, true), new("crusher hall lights", Fixture.Industrial, C(4, 4), V(4.4f, 2.85f, 1.6f), C(3, 0), 5.8f, true), new("motor room bulb", Fixture.Bulb, C(10, 4), V(10.4f, 2.6f, 4.4f), C(9, 7), 4.8f, false), new("screening floor bulb", Fixture.Bulb, C(4, 4, 1), V(4.2f, 2.5f, 4.2f, 1), C(7, 6, 1), 5.2f, false), new("cabin lamp", Fixture.DeskLamp, C(10, 1, 1), V(10.9f, .79f, 1.2f, 1), C(9, 1, 1), 4.4f, true),
                    new("yard floodlight", Fixture.Wall, C(8, -1), V(9.5f, 2.35f, -.12f), C(9, 0), 6.5f, false, true), new("shed lamp", Fixture.Industrial, new Cell(34, 20), new Vector3(34.5f, 3.1f, 20f), new Cell(31, 20), 6f, false), new("office lamp", Fixture.DeskLamp, new Cell(33, 11), new Vector3(33.0f, .84f, 11.2f), new Cell(30, 11), 4.6f, true), new("pump house bulb", Fixture.Bulb, new Cell(30, 38), new Vector3(30.2f, 6.1f, 38f), new Cell(28, 38), 4f, false),
                    new("stope lamp", Fixture.Industrial, new Cell(20, 34, 2), new Vector3(20.6f, .1f, 34.2f), new Cell(17, 33, 2), 5.6f, false), new("bay lamp", Fixture.Bulb, new Cell(34, 31, 2), new Vector3(34.2f, -.1f, 31.4f), new Cell(33, 29, 2), 4.6f, true),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(10, 1), V(10.6f, .9f, .5f), 20, "on the motor room bench"), new(C(10, 1, 1), V(10.3f, .79f, 1.0f, 1), 200, "on the control desk"), new(C(1, 6, 1), V(1.2f, .72f, 6.4f, 1), 60, "on a crate on the screening floor"), new(new Cell(33, 11), new Vector3(32.6f, .84f, 11.5f), 180, "on the foreman's desk"), new(new Cell(31, 8), new Vector3(31.0f, .72f, 8.6f), 20, "on the office side table"),
                    new(new Cell(36, 23), new Vector3(36.2f, .9f, 23.4f), 190, "on the truck shed bench"), new(new Cell(20, 30), new Vector3(20.4f, 2.57f, 30.4f), 250, "on a crate in the magazine"), new(new Cell(31, 39), new Vector3(31.3f, 4.35f, 39.4f), 220, "on the pump house shelf"), new(new Cell(18, 36, 2), new Vector3(18.4f, -2.0f, 36.6f), 140, "on a crate in the stope"), new(new Cell(12, 38, 2), new Vector3(12.3f, -2.0f, 38.3f), 200, "in the old powder store"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(0, 1), V(.08f, 1.5f, 1.4f), Vector3.right), new(C(9, 2), V(9.08f, 1.5f, 2.4f), Vector3.right), new(C(4, 7), V(4.5f, 1.5f, 7.92f), Vector3.back), new(new Cell(31, 18), new Vector3(31.08f, 1.5f, 18.4f), Vector3.right), new(new Cell(30, 9), new Vector3(30.08f, 1.5f, 9.4f), Vector3.right),
                    new(C(0, 6, 1), V(.08f, 1.5f, 5.4f, 1), Vector3.right), new(C(9, 4, 1), V(9.08f, 1.5f, 4.4f, 1), Vector3.right), new(C(6, 7, 1), V(6.6f, 1.5f, 7.92f, 1), Vector3.back), new(new Cell(8, 33, 2), new Vector3(8.08f, -1.2f, 33.4f), Vector3.right), new(new Cell(21, 31, 2), new Vector3(21.5f, -1.2f, 31.08f), Vector3.forward), new(new Cell(33, 31, 2), new Vector3(33.08f, -1.2f, 31.4f), Vector3.right),
                },
                Hides = new HideSpec[] { new(C(0, 7), "behind the crusher"), new(C(0, 0, 1), "behind the screens"), new(new Cell(37, 22), "behind the truck"), new(new Cell(6, 16), "among the spoil heaps"), new(new Cell(24, 37, 2), "in a side cut"), new(new Cell(22, 36), "behind the dressed blocks") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = C(4, -1), Hallway = C(4, 1), GraveSide = new(11, 37),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(9, 37, 2), new Cell(10, 37, 2) }, new Vector3(10f, -2.7f, 37.5f), 90, 'e', "in the old powder store", "adit"), new(new[] { new Cell(17, 30), new Cell(18, 30) }, new Vector3(18f, 1.85f, 30.5f), 90, 'E', "in the powder magazine", "magazine"),
                },
                Caches = new CacheSpec[]
                {
                    new("Paymaster's box", "treasure_chest", new Cell(35, 12), new Vector3(35.5f, .05f, 12.4f), 225, "in the quarry office"), new("Army crate", "wooden_military_crate", new Cell(20, 28), new Vector3(20.4f, 1.85f, 28.6f), 270, "in the powder magazine"), new("Fitter's chest", "wooden_military_crate", new Cell(37, 17), new Vector3(37.4f, .05f, 17.5f), 270, "in the truck shed"), new("Miner's trunk", "treasure_chest", new Cell(23, 32, 2), new Vector3(23.4f, -2.7f, 32.5f), 270, "in the great stope"),
                },
                Remains = new Cell[] { new(11, 16), new(22, 29), new(41, 24), new(17, 38) }, HauntRooms = new[] { C(3, 3, 1), C(10, 4, 1), new Cell(33, 9), new Cell(20, 34, 2) }, Haunts = new[] { C(4, 2), new Cell(33, 9), C(9, 2), C(5, 6), C(5, 3, 1), new Cell(33, 21) },
                Lairs = new[] { ('W', 0, "in the truck shed"), ('g', 2, "down in the great stope") }, Nests = new[] { ('N', 1), ('k', 2), ('T', 0) }, Wet = new[] { 'M', 'C' }, Stained = new[] { 'O', 'M' }, HostLair = 'N', TrailFrom = C(2, 6), TrailTo = new[] { 'C', 'M', 'C', 'M' }, TrailDoor = "back door", HardFloors = "CMWETagwnekp",
                MayBeShut = new[] { "back door", "motor room yard door", "bay door", "west door" }, Fuse = new(C(9, 5), V(9.08f, 1.4f, 5.6f), Vector3.right),
                Approaches = new (string, Cell[])[] { ("down the haul road from the top", new Cell[] { new(4, 30), new(3, 31), new(5, 31), new(4, 32) }), ("round the spoil heaps", new Cell[] { new(4, 8), new(5, 9), new(3, 9), new(6, 8) }) },
                Gravel = new[] { new Site.Patch(-4, 2.6f, 50, 43, 1.2f, .8f) }, Mud = new[] { new Site.Patch(26, 19, 31, 26, 1.4f, .9f) },
                Trod = new[] { new Rect(-60, -60, 170, 170) }, Firs = 0,
                Clear = new[] { Rect.MinMaxRect(-6, 0, 52, 48) },
                Story = new SiteStory
                {
                    Title = "Harmon Quarry", Man = ("Otis {0}", "Otis {0}, 51, watchman at Harmon since the works closed. He says he does not go below any more."), Woman = ("June {0}", "June {0}, 43, keeps the books for what is left of Harmon Quarry, alone in the office most nights."),
                    Widow = "June {0}, 43. Her husband went into the east drift in March and was brought out in April. She has asked the county for help.", Guest = ("Lucian Voss", "Mr. Lucian Voss has bought the mineral rights at Harmon. He prefers to inspect the workings after dark."),
                    Nobody = "The watchman has not telephoned since Tuesday. The crusher was heard running on Wednesday, with the power off.", Unlatched = "The ramp light is burning and the crusher house stands open. There is a lunch pail on the step, full.", Mind = "Keep off the edges. And leave the old workings be, there's bad air down there.",
                    Small = new[] { "Stone talks at night. It's only the cold.", "They shut her in '58. Never said why.", "Kettle's on in the office, if you want it.", "Mind the cut steps, they're slick.", "You'll tell me what you find? Whatever it is?", "There's more under here than on top." },
                    WolfTells = new[] { "The truck shed's locked for a reason.", "Full moon on Friday. You can see the whole pit, white as a plate.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "A driver saw something go up the quarry face where there is no path, faster than a man can run.", "Goats from the Hollis place, dragged in at the adit and not dragged out.", "Boot prints on the haul road that turn into something else halfway up.", "The watchman's dog will not go past the gate." },
                        [EntityKind.Vampire] = new[] { "The new owner has only ever been seen after sunset, and never eating.", "Two night watchmen in a row, sent home bloodless and vague.", "A long crate was signed for in September and taken below. Nobody saw it opened.", "Nobody at the county office can describe the man who bought the rights." },
                        [EntityKind.Possession] = new[] { "Somebody is heard preaching in the crusher house at night, in no language the drivers know.", "Every loose stone on the loading ramp was found laid out in a ring.", "The works doctor came out twice in the autumn and left without a word.", "The crusher ran for an hour with the switches off." },
                        [EntityKind.Revenant] = new[] { "They brought him out of the east drift in April. The drivers have seen him on the top bench since.", "Wet clay on the office step every morning, and prints that only go one way.", "Something heavy walks the lower bench at night and does not answer when hailed.", "The back door is scratched at shoulder height, as if by someone standing." },
                        [EntityKind.Ghost] = new[] { "Knocking from the old workings: eleven, a pause, eleven.", "A girl in an old-fashioned dress on the edge of the top bench. There were no footprints.", "The doors in the crusher house close by themselves, always in the same order.", "The date 14 March 1931, chalked on the stope wall, and chalked again when it was washed off." },
                        [EntityKind.Shapeshifter] = new[] { "The watchman was paid off in June. He has been drawing his rounds since, and the new man says it is him.", "A driver spoke to the foreman at the gate, and again at the crusher. It is a mile, and he drove it.", "The occupant knows everybody's name and gets the ages wrong.", "A hand was reported in the spoil. It turned out to be only the outside of one." },
                        [EntityKind.Banshee] = new[] { "They hear a woman down the east drift before every fall of rock.", "All the lamp glasses in the store were cracked the same way, from the middle.", "The water in the sump has rings in it, and nobody has thrown anything.", "Rooks lying along the top bench on Monday, thirty of them." },
                        [EntityKind.Shadow] = new[] { "The lamps in the adit go out from the inside, one every few yards, as if somebody were walking.", "A blaster saw his own shadow go down the drift without him.", "The men are carrying carbide lamps again. They do not trust the electric ones.", "There is frost on the timbering in the lower level, in one place, the size of a man." },
                    },
                },
            };
        }
    }
}

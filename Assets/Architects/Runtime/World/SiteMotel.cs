using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>The Halfway Motel: a two-storey office with the manager's flat over it, five rooms in a row behind a covered walk, a pipe passage behind the bathrooms, a cabin at the back, and the shelter somebody dug in 1961.</summary>
        static Site BuildMotel()
        {
            const int X0 = 7, Z0 = 18; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + Height(l) * Storey + .3f, Z0 + z);
            // A room is four metres by four, with a bathroom and an alcove behind it. Room 1 is next to the office.
            var ground = new List<(char, int, int, int, int)> { ('.', 9, 0, 20, 6), ('P', 9, 6, 20, 1), ('L', 0, 0, 6, 5), ('S', 6, 0, 3, 5), ('K', 0, 5, 5, 6), ('H', 5, 5, 4, 6), ('s', 8, 6, 1, 5), ('T', 0, 11, 4, 3), ('Y', 4, 11, 5, 3), ('G', 9, 13, 20, 1) };
            for (int i = 0; i < 5; i++) { ground.Add(((char)('1' + i), 9 + i * 4, 7, 4, 6)); ground.Add(((char)('A' + i), 9 + i * 4, 11, 2, 2)); }
            Layout.LampSpec Bedside(int room, bool on) { int x = 9 + (room - 1) * 4; return new($"room {room} lamp", Fixture.TableLamp, C(x + 3, 8), V(x + 3.68f, .62f, 8.1f), C(x + 1, 8), 4.6f, on); }
            return new Site
            {
                Key = "Motel", Place = "motel", Noun = "motel", HX = X0, HZ = Z0,
                Ground = Site.Plan(29, 14, ground.ToArray()), Upper = Site.Plan(29, 14, ('O', 0, 0, 9, 5), ('J', 0, 5, 5, 3), ('M', 0, 8, 5, 6), ('N', 5, 5, 4, 9), ('v', 8, 6, 1, 5)),
                // l laundry, b boiler room, q the pipe tunnel under the passage, d the shelter
                BX = X0, BZ = Z0, Cellar = Site.Plan(29, 14, ('l', 0, 0, 9, 6), ('b', 0, 6, 8, 8), ('s', 8, 6, 1, 5), ('q', 8, 13, 21, 1), ('d', 20, 8, 9, 5)),
                Stairs = new[] { new StairSpec("stairs", C(8, 5), 0, 1, C(8, 11, 1)), new StairSpec("laundry stairs", C(8, 5, 2), 0, 1, C(8, 11)) }, Ladders = new[] { ("shelter hatch", C(27, 13, 2), C(27, 13)) },
                Sheds = new[] { new ShedSpec('W', new(38, 15, 6, 7), 1.0f, true, true), new ShedSpec('Q', new(38, 29, 6, 6), 1.8f) }, Porch = new(X0 + 1, Z0 - 3, 5, 3), StepsFrom = X0 + 2, StepsTo = X0 + 4, PorchRail = false, Plot = new(25, 8, 11, 8), PlotName = "pool terrace", Water = new(27, 10, 7, 4), Extraction = new(19, 2, 11, 6),
                Names = new() { ['L'] = "reception", ['S'] = "motel office", ['K'] = "coffee room", ['H'] = "back hall", ['s'] = "stairs", ['T'] = "staff room", ['Y'] = "linen room", ['G'] = "pipe passage", ['1'] = "room 1", ['2'] = "room 2", ['3'] = "room 3", ['4'] = "room 4", ['5'] = "room 5", ['A'] = "bathroom of room 1", ['B'] = "bathroom of room 2", ['C'] = "bathroom of room 3", ['D'] = "bathroom of room 4", ['E'] = "bathroom of room 5", ['O'] = "manager's parlour", ['J'] = "kitchenette", ['M'] = "manager's bedroom", ['N'] = "landing", ['W'] = "garage", ['Q'] = "cabin nine", ['P'] = "covered walk", ['R'] = "coast road", ['~'] = "swimming pool", ['l'] = "laundry", ['b'] = "boiler room", ['q'] = "pipe tunnel", ['d'] = "fallout shelter" },
                Outside = c => c.Z >= Z0 + 14 && c.X < 37 ? "woods behind the motel" : c.X < X0 ? "roadside verge" : c.X > 35 ? c.Z > 21 ? "back lot" : "driveway" : c.Z >= 8 ? "parking court" : "forecourt",
                Arches = new (int, int, int, int)[0],
                Fence = (x, z, dir) => dir == 0 ? (x == 24 || x == 35) && z >= 8 && z < 16 && !(x == 24 && z is 11 or 12) : (z == 7 || z == 15) && x >= 25 && x < 36 && !(z == 15 && x is 30 or 31),
                Doors = new DoorSpec[]
                {
                    new("reception door", C(3, 0), 0, -1), new("office door", C(5, 2), 1, 0, true), new("hall door", C(5, 4), 0, 1), new("coffee room door", C(4, 7), 1, 0, true), new("coffee room side door", C(0, 8), -1, 0), new("linen room door", C(6, 10), 0, 1), new("staff room door", C(3, 12), 1, 0), new("service door", C(6, 13), 0, 1), new("pipe passage door", C(8, 13), 1, 0), new("night door", C(8, 2), 1, 0),
                    new("door of room 1", C(10, 7), 0, -1), new("door of room 2", C(14, 7), 0, -1), new("door of room 3", C(18, 7), 0, -1, true), new("door of room 4", C(22, 7), 0, -1), new("door of room 5", C(26, 7), 0, -1),
                    new("bathroom door 1", C(10, 11), 1, 0, true), new("bathroom door 2", C(14, 11), 1, 0), new("bathroom door 3", C(18, 11), 1, 0, true), new("bathroom door 4", C(22, 11), 1, 0), new("bathroom door 5", C(26, 11), 1, 0),
                    new("service hatch in room 2", C(15, 12), 0, 1), new("service hatch in room 4", C(23, 12), 0, 1), new("connecting door", C(24, 10), 1, 0), new("passage end door", C(28, 13), 1, 0),
                    new("parlour door", C(6, 5, 1), 0, -1, true), new("kitchenette door", C(5, 6, 1), -1, 0), new("manager's bedroom door", C(5, 11, 1), -1, 0), new("serving door", C(2, 5, 1), 0, -1, true),
                    new("boiler room door", C(3, 5, 2), 0, 1, true), new("tunnel door", C(7, 13, 2), 1, 0), new("shelter door", C(24, 12, 2), 0, 1),
                    new("garage gate", new Cell(40, 15), 0, -1, true, true), new("garage gate", new Cell(41, 15), 0, -1, true, true), new("garage side door", new Cell(38, 19), -1, 0), new("cabin door", new Cell(40, 29), 0, -1), new("cabin back door", new Cell(38, 32), -1, 0),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(5, 0), 0, -1), new(C(0, 2), -1, 0), new(C(7, 0), 0, -1), new(C(0, 6), -1, 0), new(C(0, 10), -1, 0, true), new(C(1, 13), 0, 1),
                    new(C(11, 7), 0, -1), new(C(15, 7), 0, -1), new(C(19, 7), 0, -1, true), new(C(23, 7), 0, -1), new(C(27, 7), 0, -1), new(C(28, 9), 1, 0, true),
                    new(C(1, 0, 1), 0, -1), new(C(4, 0, 1), 0, -1), new(C(7, 0, 1), 0, -1), new(C(8, 2, 1), 1, 0), new(C(0, 6, 1), -1, 0), new(C(0, 11, 1), -1, 0), new(C(2, 13, 1), 0, 1), new(C(6, 13, 1), 0, 1), new(C(8, 12, 1), 1, 0),
                    new(new Cell(43, 18), 1, 0), new(new Cell(43, 31), 1, 0), new(new Cell(41, 34), 0, 1), new(new Cell(42, 29), 0, -1),
                },
                Lamps = new LampSpec[]
                {
                    new("motel sign", Fixture.Neon, new Cell(12, 10), new Vector3(12.5f, 4.4f, 10.5f), C(6, 1), 7.5f, true, true), new("canopy light", Fixture.Wall, C(4, -1), V(4.5f, 1.95f, -.12f), C(4, 0), 5f, true, true), new("west walk light", Fixture.Wall, C(12, 6), V(12.5f, 1.9f, 6.88f), C(13, 6), 5.2f, true, true), new("east walk light", Fixture.Wall, C(24, 6), V(24.5f, 1.9f, 6.88f), C(25, 6), 5.2f, false, true),
                    new("reception light", Fixture.Pendant, C(4, 1), V(4f, 2.6f, 1.9f), C(5, 1), 5.2f, true), new("office lamp", Fixture.DeskLamp, C(7, 3), V(7.0f, .79f, 3.75f), C(6, 2), 4.4f, true), new("coffee room light", Fixture.Pendant, C(2, 7), V(2.5f, 2.6f, 8f), C(4, 6), 5.2f, false), new("back hall bulb", Fixture.Bulb, C(6, 7), V(6.4f, 2.6f, 7.9f), C(6, 5), 4.8f, true), new("linen room bulb", Fixture.Bulb, C(6, 12), V(6.4f, 2.6f, 12.4f), C(7, 11), 4.4f, false),
                    Bedside(1, true), Bedside(2, false), Bedside(3, true), Bedside(4, false), Bedside(5, false), new("passage bulb", Fixture.Bulb, C(13, 13), V(13.5f, 2.6f, 13.5f), C(10, 13), 4.6f, false), new("far passage bulb", Fixture.Bulb, C(24, 13), V(24.5f, 2.6f, 13.5f), C(23, 13), 4.6f, false),
                    new("parlour lamp", Fixture.TableLamp, C(0, 3, 1), V(.45f, .62f, 3.9f, 1), C(5, 4, 1), 5f, true), new("landing light", Fixture.Pendant, C(6, 9, 1), V(6.4f, 2.5f, 9.4f, 1), C(6, 6, 1), 5f, false), new("manager's bedside lamp", Fixture.TableLamp, C(0, 9, 1), V(.4f, .62f, 9.1f, 1), C(4, 10, 1), 4.4f, false),
                    new("garage lamp", Fixture.Industrial, new Cell(41, 18), new Vector3(41f, 3.1f, 18.5f), new Cell(38, 18), 5.6f, false), new("cabin lamp", Fixture.TableLamp, new Cell(43, 30), new Vector3(43.5f, .67f, 30.3f), new Cell(41, 30), 4.8f, true),
                    new("laundry light", Fixture.Pendant, C(4, 3, 2), V(4.5f, 2.6f, 3f, 2), C(7, 5, 2), 5.2f, true), new("boiler room lamp", Fixture.Industrial, C(4, 9, 2), V(4.4f, 2.85f, 9.6f, 2), C(4, 6, 2), 5.4f, false), new("tunnel bulb", Fixture.Bulb, C(15, 13, 2), V(15.5f, 2.6f, 13.5f, 2), C(9, 13, 2), 4.6f, false), new("shelter light", Fixture.Bulb, C(24, 10, 2), V(24.4f, 2.6f, 10.4f, 2), C(24, 11, 2), 5f, false),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(2, 3), V(2.3f, 1.06f, 3.2f), 200, "on the reception counter"), new(C(7, 4), V(7.7f, .79f, 3.9f), 190, "on the office desk"), new(C(2, 8), V(1.2f, .8f, 7.3f), 20, "on a table in the coffee room"), new(C(9, 9), V(9.35f, .84f, 9.6f), 90, "on the dresser in room 1"), new(C(17, 9), V(17.35f, .84f, 9.6f), 90, "on the dresser in room 3"), new(C(25, 9), V(25.35f, .84f, 8.6f), 90, "on the dresser in room 5"),
                    new(C(7, 13), V(7.3f, .93f, 13.6f), 180, "on the linen room counter"), new(C(2, 2, 1), V(2.4f, .5f, 2.4f, 1), 30, "on the parlour table"), new(C(0, 12, 1), V(.4f, .72f, 12.2f, 1), 90, "by the manager's bed"), new(new Cell(38, 33), new Vector3(38.4f, .84f, 33.6f), 90, "on the dresser in cabin nine"), new(C(2, 3, 2), V(2.4f, .84f, 3.2f, 2), 10, "on the folding table in the laundry"), new(C(22, 10, 2), V(22.4f, .84f, 10.4f, 2), 20, "on the shelter table"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(0, 1), V(.08f, 1.5f, 1.2f), Vector3.right), new(C(5, 9), V(5.08f, 1.5f, 9.4f), Vector3.right), new(C(12, 10), V(12.92f, 1.5f, 10.4f), Vector3.left), new(C(14, 10), V(14.0f, 1.5f, 10.92f), Vector3.back), new(C(20, 10), V(20.92f, 1.5f, 10.4f), Vector3.left), new(C(18, 13), V(18.4f, 1.5f, 13.92f), Vector3.back),
                    new(C(5, 9, 1), V(5.08f, 1.5f, 9.0f, 1), Vector3.right), new(C(4, 13, 1), V(4.92f, 1.5f, 13.3f, 1), Vector3.left), new(new Cell(38, 17), new Vector3(38.08f, 1.5f, 17.4f), Vector3.right), new(new Cell(38, 30), new Vector3(38.08f, 1.5f, 30.6f), Vector3.right), new(C(20, 9, 2), V(20.08f, 1.5f, 9.4f, 2), Vector3.right), new(C(0, 4, 2), V(.08f, 1.5f, 4.4f, 2), Vector3.right),
                },
                Hides = new HideSpec[] { new(C(1, 4), "behind the reception counter"), new(C(12, 12), "in the wardrobe in room 1"), new(C(20, 12), "in the wardrobe in room 3"), new(C(4, 13, 1), "in the manager's wardrobe"), new(new Cell(43, 16), "behind the tow truck"), new(C(28, 8, 2), "between the shelter bunks"), new(new Cell(35, 25), "behind the dustbins") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = C(3, -1), Hallway = C(4, 1), GraveSide = new(22, 34),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(42, 19), new Cell(42, 20) }, new Vector3(42.5f, .05f, 20f), 0, 'W', "behind the tyres in the motel garage", "garage"), new(new[] { C(26, 9, 2), C(27, 9, 2) }, V(27f, 0, 9.5f, 2), 90, 'd', "under the ration shelves in the fallout shelter", "shelter"), new(new[] { C(1, 12, 2), C(1, 11, 2) }, V(1.5f, 0, 12f, 2), 0, 'b', "behind the boiler", "basement"),
                },
                Caches = new CacheSpec[]
                {
                    new("Office strongbox", "treasure_chest", C(8, 0), V(8.45f, 0, .6f), 270, "in the motel office"), new("Lost property trunk", "treasure_chest", C(4, 13), V(4.55f, 0, 13.4f), 90, "in the linen room"), new("Civil defence crate", "wooden_military_crate", C(28, 12, 2), V(28.4f, 0, 12.4f, 2), 225, "in the fallout shelter"), new("Salesman's suitcase", "vintage_suitcase", C(17, 10), V(17.45f, 0, 10.5f), 45, "in room 3"),
                },
                Remains = new Cell[] { new(4, 14), new(33, 35), new(16, 35), new(41, 25) }, HauntRooms = new[] { C(18, 9), C(26, 9), C(4, 2, 1), C(3, 11, 1) }, Haunts = new[] { C(4, 2), C(6, 6), C(3, 9), C(14, 8), C(10, 9), C(6, 8, 1), C(5, 3, 2) },
                Lairs = new[] { ('W', 0, "in the garage"), ('d', 2, "in the fallout shelter"), ('Q', 0, "in cabin nine") }, Nests = new[] { ('3', 0), ('5', 0), ('M', 1) }, Wet = new[] { 'K', 'Y' }, Stained = new[] { 'A', 'C', 'E' }, HostLair = 'M', TrailFrom = C(6, 12), TrailTo = new[] { 'Y', 'H', 'L', 'G' }, TrailDoor = "service door", HardFloors = "LKYABCDEGWTlbqd",
                MayBeShut = new[] { "coffee room side door", "service door", "service hatch in room 2", "connecting door", "passage end door", "cabin back door" }, Fuse = new(C(0, 8, 2), V(.08f, 1.4f, 8.4f, 2), Vector3.right),
                Approaches = new (string, Cell[])[] { ("through the woods behind the motel", new Cell[] { new(20, 34), new(22, 35), new(21, 36), new(24, 35) }), ("across the back lot", new Cell[] { new(41, 25), new(42, 24), new(43, 25), new(42, 26) }) },
                Gravel = new[] { new Site.Patch(8, 2.6f, 45, 24, .3f, .4f), new Site.Patch(36, 22, 44.4f, 28.4f, .8f, .6f) }, Mud = new[] { new Site.Patch(9, 32.4f, 36, 33.8f, 1.1f, .7f) },
                Trod = new[] { Rect.MinMaxRect(7, -99, 45, 24), Rect.MinMaxRect(36, 22, 45, 28.5f) }, Firs = .34f, Clear = new[] { Rect.MinMaxRect(5, 0, 46, 33.6f), Rect.MinMaxRect(18, 33, 27, 36.8f), Rect.MinMaxRect(36, 28, 46, 36), Rect.MinMaxRect(2.5f, 12, 6, 17), Rect.MinMaxRect(31, 33, 36, 36.4f), Rect.MinMaxRect(14, 33, 19, 36.4f) },
                Story = new SiteStory
                {
                    Title = "The Halfway Motel", Man = ("Walter {0}", "Walter {0}, 51, manager. He bought the Halfway with an army pension the year before the new road opened."), Woman = ("Doris {0}", "Doris {0}, 46, runs the desk, the coffee room and the laundry. She writes down every number plate."),
                    Widow = "Doris {0}, 46. Her husband went out to turn off the sign in March. She has kept it lit since.", Guest = ("Mr. Ellery", "A Mr. Ellery, in room 5, paid to the end of the year in cash. {0} has not seen his car."),
                    Nobody = "The Halfway has not answered its telephone since Sunday. The sign says there are vacancies.", Unlatched = "The register is open on the counter with a pen in it. Every key is on its hook but one.", Mind = "Sign in, please. And leave the cabin alone, it's let.",
                    Small = new[] { "Ice is round the side. I wouldn't.", "Checkout is at ten. Nobody ever does.", "The pool's closed. It's been closed since the summer.", "You're the first car tonight. You're the first car this week.", "Coffee's fresh, if you're not particular.", "Room four rings down to the desk. Room four is empty." },
                    WolfTells = new[] { "The cabin is let. To me. For the weekend.", "Full moon on Friday. I put the sign out for that.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "A trucker saw something drink from the pool on all fours, and then stand up.", "The door of the ice room was pulled off outwards. The hinges are still in the frame.", "They found a dog's lead tied to the walkway rail, and the collar, still buckled.", "The guest in the cabin pays for a week every month and asks for raw meat to be left on the step." },
                        [EntityKind.Vampire] = new[] { "The guest in room 5 has asked for the window to be painted over, from the inside.", "The chambermaid gave notice. She is nineteen and walks like an old woman.", "Five guests this autumn left without their cars.", "His bed is made every morning. She has never once had to change the sheets." },
                        [EntityKind.Possession] = new[] { "Somebody has filled the register, forty pages, with one name in forty different hands.", "The bibles were taken out of every drawer and left in the pool.", "She answered the telephone before it rang, and told me what I was going to say.", "The guests on both sides of room 3 heard praying, and asked to have it stopped." },
                        [EntityKind.Revenant] = new[] { "A man in a wet suit of clothes asked for his old room. He was buried in it.", "There is earth in the corridor, and it stops at the bed.", "The widow at the desk keeps his key on its hook. Some mornings it is muddy.", "Something walks along the doors at night and tries every handle, slowly." },
                        [EntityKind.Ghost] = new[] { "Room 4 rings down to the desk. The line to room 4 was cut in the spring.", "A guest was woken by somebody tucking in the blanket.", "The shower in room 2 runs at ten past four, and there are footprints leading in.", "The same girl is in the back of every photograph they took by the pool." },
                        [EntityKind.Shapeshifter] = new[] { "The same salesman checked in three times on one evening, a little better at it each time.", "Two couples in room 3 say they had breakfast with each other. They have never met.", "The maid found a glove in the bath. It went up to the shoulder.", "The manager asked me for my name again, and then told it to the next guest as his own." },
                        [EntityKind.Banshee] = new[] { "A woman was crying in the next room all night. There is no next room. It is the boiler.", "Every tooth glass in the place broke at once. They were still in their paper.", "The guest in 2 checked out at midnight. He said the pipes were singing his name. He was dead by Marsworth.", "There were gulls all over the roof in the morning, forty miles inland, and none of them alive." },
                        [EntityKind.Shadow] = new[] { "The sign goes out a letter at a time. The electrician says a sign can't.", "I left the bathroom light on for my boy. In the morning it was off, and he would not say who had asked him.", "There was a man standing behind the curtain, so I pulled it. He stayed on the curtain.", "They have put a new bulb in the passage every day since August." },
                    },
                },
            };
        }
    }
}

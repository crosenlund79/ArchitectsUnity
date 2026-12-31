using System.Collections.Generic;
using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>Aldermoor House: a manor of 1770 that was a school for girls until 1957. State rooms at the front, a servants' passage and back stairs behind the kitchen, dormitories above, old kitchens and wine cellars below, and a tunnel to the stables.</summary>
        static Site BuildEstate()
        {
            const int X0 = 11, Z0 = 14; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + Height(l) * Storey + .3f, Z0 + z);
            return new Site
            {
                Key = "Estate", Place = "country house", Noun = "house", HX = X0, HZ = Z0,
                // D refectory, H great hall, L library, G servants' passage, K kitchen, B garden room, C classroom, S study
                Ground = Site.Plan(22, 16, ('D', 0, 0, 8, 7), ('H', 8, 0, 6, 10), ('L', 14, 0, 8, 7), ('G', 0, 7, 8, 1), ('G', 6, 8, 2, 8), ('K', 0, 8, 6, 8), ('B', 8, 10, 6, 6), ('C', 14, 7, 8, 5), ('S', 14, 12, 8, 4), ('s', 8, 4, 1, 5), ('s', 7, 9, 1, 5)),
                // T dormitory, N gallery, O sanatorium, J servants' corridor, M matron, Z washroom, F prayer room, A the owner's bedroom, E box room
                Upper = Site.Plan(22, 16, ('T', 0, 0, 8, 7), ('N', 8, 0, 6, 10), ('O', 14, 0, 8, 7), ('J', 0, 7, 8, 1), ('J', 6, 8, 2, 8), ('M', 0, 8, 6, 4), ('Z', 0, 12, 6, 4), ('F', 8, 10, 6, 6), ('A', 14, 7, 8, 5), ('E', 14, 12, 8, 4), ('v', 8, 4, 1, 5), ('v', 7, 9, 1, 5)),
                // k the old kitchen, f furnace room, w wine cellar, q the coachman's tunnel, j muniment room
                BX = X0, BZ = Z0, Cellar = Site.Plan(28, 15, ('k', 0, 0, 8, 9), ('s', 7, 9, 1, 5), ('f', 0, 9, 7, 6), ('w', 8, 0, 8, 9), ('q', 16, 4, 12, 1), ('j', 16, 5, 6, 5)),
                Stairs = new[] { new StairSpec("great stairs", C(8, 3), 0, 1, C(8, 9, 1)), new StairSpec("back stairs", C(7, 8), 0, 1, C(7, 14, 1)), new StairSpec("cellar stairs", C(7, 8, 2), 0, 1, C(7, 14)) }, Ladders = new[] { ("stable trapdoor", C(27, 4, 2), C(27, 4)) },
                Sheds = new[] { new ShedSpec('W', new(36, 14, 8, 8), 2.6f, false), new ShedSpec('Q', new(2, 18, 6, 9), 1.5f, false) }, Porch = new(X0 + 8, Z0 - 3, 6, 3), StepsFrom = X0 + 9, StepsTo = X0 + 12, PorchRail = false, Plot = new(11, 31, 22, 9), PlotName = "formal garden", Extraction = new(19, 2, 11, 6),
                Names = new() { ['D'] = "refectory", ['H'] = "great hall", ['L'] = "library", ['G'] = "servants' passage", ['K'] = "kitchen", ['B'] = "garden room", ['C'] = "schoolroom", ['S'] = "study", ['s'] = "stairs", ['T'] = "dormitory", ['N'] = "gallery", ['O'] = "sanatorium", ['J'] = "servants' corridor", ['M'] = "matron's room", ['Z'] = "washroom", ['F'] = "prayer room", ['A'] = "state bedroom", ['E'] = "box room", ['W'] = "stables", ['Q'] = "orangery", ['P'] = "portico", ['R'] = "lodge road", ['k'] = "old kitchen", ['f'] = "furnace room", ['w'] = "wine cellar", ['q'] = "coachman's tunnel", ['j'] = "muniment room" },
                Outside = c => c.Z >= 40 ? "edge of the park" : c.X < X0 ? c.Z > 27 ? "orchard" : "west lawn" : c.X > 33 ? c.Z > 22 ? "kitchen garden" : "stable yard" : c.Z > Z0 + 15 ? "terrace" : c.Z < 9 ? "driveway" : "carriage circle",
                Arches = new (int, int, int, int)[0],
                Fence = (x, z, dir) => dir == 1 && z == 8 && !(x >= 18 && x <= 25) && !(x >= 38 && x <= 41) && x > 1 && x < 44 && x is not (5 or 6),
                Doors = new DoorSpec[]
                {
                    new("front door", C(10, 0), 0, -1), new("refectory door", C(7, 1), 1, 0, true), new("library door", C(13, 3), 1, 0), new("schoolroom door", C(13, 8), 1, 0), new("garden room door", C(11, 9), 0, 1, true), new("serving door", C(3, 6), 0, 1), new("kitchen door", C(5, 11), 1, 0, true), new("baize door", C(7, 14), 1, 0), new("back door", C(6, 15), 0, 1), new("scullery door", C(0, 13), -1, 0), new("terrace door", C(10, 15), 0, 1),
                    new("reading door", C(18, 6), 0, 1), new("study door", C(16, 11), 0, 1), new("study side door", C(13, 13), 1, 0),
                    new("dormitory door", C(7, 1, 1), 1, 0, true), new("sanatorium door", C(13, 3, 1), 1, 0), new("bedroom door", C(13, 8, 1), 1, 0), new("prayer room door", C(11, 9, 1), 0, 1), new("servants' door", C(7, 15, 1), 1, 0), new("dormitory back door", C(3, 6, 1), 0, 1), new("matron's door", C(5, 9, 1), 1, 0), new("washroom door", C(5, 14, 1), 1, 0, true), new("dressing door", C(18, 6, 1), 0, 1), new("box room door", C(16, 11, 1), 0, 1), new("box room side door", C(13, 13, 1), 1, 0),
                    new("wine cellar door", C(7, 3, 2), 1, 0), new("furnace room door", C(3, 8, 2), 0, 1, true), new("tunnel door", C(15, 4, 2), 1, 0), new("muniment room door", C(19, 4, 2), 0, 1),
                    new("coach doors", new Cell(39, 14), 0, -1, true, true), new("coach doors", new Cell(40, 14), 0, -1, true, true), new("stable door", new Cell(36, 19), -1, 0), new("orangery door", new Cell(7, 22), 1, 0, true), new("orangery garden door", new Cell(4, 26), 0, 1),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(3, 0), 0, -1), new(C(6, 0), 0, -1), new(C(8, 0), 0, -1), new(C(13, 0), 0, -1), new(C(15, 0), 0, -1), new(C(18, 0), 0, -1), new(C(20, 0), 0, -1), new(C(0, 3), -1, 0), new(C(0, 10), -1, 0), new(C(2, 15), 0, 1), new(C(8, 15), 0, 1), new(C(12, 15), 0, 1), new(C(16, 15), 0, 1), new(C(19, 15), 0, 1), new(C(21, 3), 1, 0), new(C(21, 9), 1, 0, true), new(C(21, 13), 1, 0),
                    new(C(1, 0, 1), 0, -1), new(C(3, 0, 1), 0, -1), new(C(6, 0, 1), 0, -1), new(C(9, 0, 1), 0, -1), new(C(12, 0, 1), 0, -1), new(C(15, 0, 1), 0, -1), new(C(18, 0, 1), 0, -1), new(C(20, 0, 1), 0, -1), new(C(0, 3, 1), -1, 0), new(C(0, 9, 1), -1, 0), new(C(0, 13, 1), -1, 0), new(C(2, 15, 1), 0, 1), new(C(9, 15, 1), 0, 1), new(C(12, 15, 1), 0, 1), new(C(16, 15, 1), 0, 1), new(C(19, 15, 1), 0, 1), new(C(21, 3, 1), 1, 0), new(C(21, 9, 1), 1, 0), new(C(21, 13, 1), 1, 0),
                    new(new Cell(43, 17), 1, 0), new(new Cell(41, 21), 0, 1), new(new Cell(2, 19), -1, 0), new(new Cell(2, 21), -1, 0), new(new Cell(2, 23), -1, 0), new(new Cell(2, 25), -1, 0), new(new Cell(7, 19), 1, 0), new(new Cell(7, 24), 1, 0), new(new Cell(3, 18), 0, -1), new(new Cell(6, 18), 0, -1),
                },
                Lamps = new LampSpec[]
                {
                    new("portico lamp", Fixture.Wall, C(9, -1), V(9.5f, 1.95f, -.12f), C(9, 0), 5.2f, true, true), new("great hall chandelier", Fixture.Chandelier, C(11, 4), V(11f, 2.95f, 4.5f), C(11, 0), 6f, true), new("refectory light", Fixture.Pendant, C(4, 3), V(4f, 2.6f, 3.3f), C(7, 2), 5.8f, false), new("library lamp", Fixture.DeskLamp, C(17, 3), V(17.2f, .79f, 3.2f), C(14, 3), 5f, true), new("passage bulb", Fixture.Bulb, C(6, 8), V(6.5f, 2.6f, 8.4f), C(6, 7), 4.8f, true),
                    new("kitchen light", Fixture.Pendant, C(2, 11), V(3f, 2.6f, 11.8f), C(5, 12), 5.6f, false), new("garden room light", Fixture.Pendant, C(11, 12), V(11f, 2.6f, 13f), C(11, 10), 5.4f, false), new("schoolroom light", Fixture.Pendant, C(18, 9), V(18f, 2.6f, 9.4f), C(14, 8), 5.6f, false), new("study lamp", Fixture.DeskLamp, C(18, 14), V(17.7f, .79f, 14.2f), C(14, 13), 4.6f, true),
                    new("gallery light", Fixture.Pendant, C(11, 5, 1), V(11.2f, 2.5f, 5.4f, 1), C(10, 9, 1), 5.8f, true), new("dormitory light", Fixture.Pendant, C(4, 3, 1), V(4f, 2.5f, 3.4f, 1), C(7, 2, 1), 5.8f, false), new("dormitory night light", Fixture.Night, C(0, 6, 1), V(.4f, .72f, 6.6f, 1), C(3, 5, 1), 3.6f, true), new("sanatorium light", Fixture.Pendant, C(18, 3, 1), V(18f, 2.5f, 3.4f, 1), C(14, 3, 1), 5.4f, false), new("state bedroom lamp", Fixture.TableLamp, C(21, 10, 1), V(21.5f, .62f, 11f, 1), C(14, 8, 1), 5f, true),
                    new("prayer room bulb", Fixture.Bulb, C(11, 12, 1), V(11f, 2.5f, 12.6f, 1), C(11, 10, 1), 4.8f, false), new("servants' corridor bulb", Fixture.Bulb, C(6, 11, 1), V(6.5f, 2.5f, 11.4f, 1), C(6, 8, 1), 4.8f, false), new("matron's lamp", Fixture.TableLamp, C(0, 8, 1), V(.45f, .62f, 8.5f, 1), C(5, 10, 1), 4.4f, false),
                    new("stable lamp", Fixture.Industrial, new Cell(40, 18), new Vector3(40f, 3.1f, 18f), new Cell(37, 19), 6f, false), new("orangery lamp", Fixture.Bulb, new Cell(5, 22), new Vector3(5f, 2.7f, 22.4f), new Cell(6, 22), 5f, false),
                    new("old kitchen bulb", Fixture.Bulb, C(4, 4, 2), V(4.4f, 2.6f, 4.6f, 2), C(6, 7, 2), 5.4f, false), new("wine cellar bulb", Fixture.Bulb, C(11, 4, 2), V(11.6f, 2.6f, 4.5f, 2), C(8, 3, 2), 5.4f, false), new("tunnel bulb", Fixture.Bulb, C(22, 4, 2), V(22.5f, 2.6f, 4.5f, 2), C(17, 4, 2), 4.8f, true),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(4, 2), V(4.6f, .8f, 1.9f), 10, "on a refectory table"), new(C(17, 3), V(17.8f, .79f, 3.0f), 200, "on the library desk"), new(C(3, 11), V(3.0f, .8f, 11.3f), 20, "on the kitchen table"), new(C(20, 9), V(20.4f, .79f, 9.4f), 260, "on the teacher's desk"), new(C(18, 14), V(18.5f, .79f, 14.0f), 190, "on the study desk"), new(C(9, 11), V(9.3f, 1.02f, 11.3f), 90, "on the piano in the garden room"),
                    new(C(2, 6, 1), V(2.0f, .72f, 6.55f, 1), 180, "on a locker in the dormitory"), new(C(16, 0, 1), V(16.6f, .72f, .45f, 1), 0, "on a locker in the sanatorium"), new(C(21, 7, 1), V(21.5f, .62f, 8.0f, 1), 270, "by the bed in the state bedroom"), new(C(11, 15, 1), V(11f, .95f, 14.6f, 1), 180, "on the altar table in the prayer room"), new(new Cell(5, 24), new Vector3(4.6f, .8f, 23.6f), 90, "on the potting bench in the orangery"), new(C(3, 4, 2), V(3.2f, .8f, 3.6f, 2), 10, "on the table in the old kitchen"), new(C(21, 7, 2), V(21.3f, .8f, 7.4f, 2), 270, "on the reading table in the muniment room"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(8, 1), V(8.08f, 1.5f, 2.4f), Vector3.right), new(C(1, 7), V(1.4f, 1.5f, 7.92f), Vector3.back), new(C(13, 5), V(13.92f, 1.5f, 5.4f), Vector3.left), new(C(12, 10), V(12.6f, 1.5f, 10.08f), Vector3.forward), new(C(14, 10), V(14.08f, 1.5f, 10.4f), Vector3.right), new(C(6, 13), V(6.08f, 1.5f, 13.4f), Vector3.right),
                    new(C(13, 6, 1), V(13.92f, 1.5f, 6.2f, 1), Vector3.left), new(C(8, 12, 1), V(8.08f, 1.5f, 12.4f, 1), Vector3.right), new(C(14, 9, 1), V(14.08f, 1.5f, 10.4f, 1), Vector3.right), new(C(1, 7, 1), V(1.4f, 1.5f, 7.92f, 1), Vector3.back), new(new Cell(36, 16), new Vector3(36.08f, 1.5f, 16.4f), Vector3.right), new(C(8, 6, 2), V(8.08f, 1.5f, 6.4f, 2), Vector3.right), new(C(16, 7, 2), V(16.08f, 1.5f, 7.4f, 2), Vector3.right),
                },
                Hides = new HideSpec[] { new(C(21, 6), "behind the library steps"), new(C(13, 15), "behind the garden room curtain"), new(C(0, 0, 1), "under the end bed in the dormitory"), new(C(21, 12, 1), "among the trunks in the box room"), new(C(15, 0, 2), "behind the wine racks"), new(new Cell(43, 20), "in an empty stall"), new(new Cell(3, 26), "among the orange tubs"), new(new Cell(12, 35), "behind the yews") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = C(10, -1), Hallway = C(11, 2), GraveSide = new(22, 37),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { C(12, 1, 2), C(13, 1, 2) }, V(13f, 0, 1.5f, 2), 90, 'w', "behind the last rack in the wine cellar", "cellar"), new(new[] { new Cell(41, 15), new Cell(42, 15) }, new Vector3(42f, .05f, 15.5f), 90, 'W', "under a horse blanket in the stables", "stables"), new(new[] { C(17, 14, 1), C(18, 14, 1) }, V(18f, 0, 14.6f, 1), 90, 'E', "among the trunks in the box room", "stairs"),
                },
                Caches = new CacheSpec[]
                {
                    new("Bursar's strongbox", "treasure_chest", C(21, 15), V(21.45f, 0, 15.4f), 225, "in the study"), new("Red Cross crate", "wooden_military_crate", C(21, 6, 1), V(21.4f, 0, 6.4f, 1), 225, "in the sanatorium"), new("Deed chest", "treasure_chest", C(16, 9, 2), V(16.5f, 0, 9.4f, 2), 135, "in the muniment room"), new("School trunk", "vintage_suitcase", C(20, 15, 1), V(20.4f, 0, 15.3f, 1), 200, "in the box room"),
                },
                Remains = new Cell[] { new(5, 31), new(40, 27), new(22, 40), new(4, 13) }, HauntRooms = new[] { C(3, 3, 1), C(17, 4, 1), C(17, 9, 1), C(11, 13, 1), C(16, 4) }, Haunts = new[] { C(11, 3), C(3, 3), C(16, 2), C(4, 10), C(11, 12), C(11, 7, 1), C(16, 13) },
                Lairs = new[] { ('W', 0, "in the stables"), ('f', 2, "in the furnace room"), ('Q', 0, "in the orangery") }, Nests = new[] { ('A', 1), ('F', 1), ('O', 1) }, Wet = new[] { 'K', 'G' }, Stained = new[] { 'K', 'D' }, HostLair = 'A', TrailFrom = C(6, 13), TrailTo = new[] { 'G', 'K', 'D', 'H' }, TrailDoor = "back door", HardFloors = "HKGZWQkfwqj",
                MayBeShut = new[] { "scullery door", "terrace door", "back door", "reading door", "servants' door", "box room side door" }, Fuse = new(C(0, 11, 2), V(.08f, 1.4f, 11.4f, 2), Vector3.right),
                Approaches = new (string, Cell[])[] { ("through the formal garden", new Cell[] { new(20, 38), new(22, 39), new(24, 38), new(23, 40) }), ("by the stable yard", new Cell[] { new(39, 11), new(40, 12), new(41, 11), new(38, 12) }), ("through the orchard", new Cell[] { new(4, 29), new(6, 30), new(5, 31), new(7, 29) }) },
                Gravel = new[] { new Site.Patch(17, 2.6f, 27, 13.6f, .7f, .7f), new Site.Patch(27, 9, 42, 12.6f, .8f, .7f), new Site.Patch(35, 10, 44, 14, .6f, .6f), new Site.Patch(11, 30, 33, 31.4f, .3f, .3f), new Site.Patch(21, 31, 23, 40, .3f, .3f), new Site.Patch(12, 34.4f, 32, 35.8f, .3f, .3f) }, Mud = new[] { new Site.Patch(36, 24, 43, 31, .5f, .5f) },
                Trod = new[] { Rect.MinMaxRect(17, -99, 27, 13.6f), Rect.MinMaxRect(17, -99, 199, 7), Rect.MinMaxRect(27, 9, 44, 14), Rect.MinMaxRect(11, 30, 33, 31.4f), Rect.MinMaxRect(21, 31, 23, 40), Rect.MinMaxRect(12, 34.4f, 32, 35.8f), Rect.MinMaxRect(36, 24, 43, 31) }, Firs = .16f,
                Clear = new[] { Rect.MinMaxRect(1, 0, 45, 41) },
                Story = new SiteStory
                {
                    Title = "Aldermoor House", Man = ("Edmund {0}", "Edmund {0}, 63, the last of the family. He took the house back when the school closed and lives in four rooms of it."), Woman = ("Constance {0}", "Miss Constance {0}, 58, was headmistress for nineteen years. The school closed. She did not leave."),
                    Widow = "Constance {0}, 58. Her husband is in the family vault since March. She still has two places laid.", Guest = ("Dr. Adrian Voss", "Dr. Adrian Voss, cataloguing the library for a sale. {0} cannot remember arranging a sale."),
                    Nobody = "Aldermoor has been shut up since the school left. The dormitory bell is rung at six, and the lodge keeper sets his watch by it.", Unlatched = "The front door stands open and the hall fire has been laid. On the visitors' table there is a card with today's date and no name.", Mind = "Do wipe your feet. And the wine cellar is not to be opened. My grandfather was particular about that.",
                    Small = new[] { "It was built for forty people. I find I hear most of them.", "The girls carved their names on everything. I haven't the heart.", "There's a passage behind that wall. There's a passage behind most of them.", "We dine at eight. That is, I do.", "The bells in the kitchen passage aren't connected to anything.", "Mind the third stair. Everybody minds it, in the end." },
                    WolfTells = new[] { "I sleep in the stables now and then. For the quiet.", "Full moon on Friday. The dogs were always sent away for it.", "It runs in the family. I run hot, I mean." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "Six sheep in one night on the park side, and the wall there is nine feet high.", "The portraits stop in 1889. The last one was taken down and has been clawed from behind.", "A poacher came out of the orchard without his gun and will not go back for it.", "There is a door in the stables with the bolts on the outside, and it is new." },
                        [EntityKind.Vampire] = new[] { "He is cataloguing the library by candle. He will not have the shutters opened.", "The daily woman came home faint three Fridays running, with a high collar on.", "The cellar was bricked up in 1911. Somebody has taken out one course of bricks, from inside.", "He knew the house at once. He asked what had become of the blue wallpaper, and that went in 1840." },
                        [EntityKind.Possession] = new[] { "The schoolroom blackboard has been written over from edge to edge, and it is all one word.", "She said grace at dinner in a man's voice, and it was not grace.", "The vicar was asked to bless the prayer room. He says it did not want to be.", "All the dolls in the box room have been turned to look at the door." },
                        [EntityKind.Revenant] = new[] { "The vault was opened for the masons and there was one too few in it.", "Something comes up the drive every night at the pace of a funeral.", "There is clay on the great stairs. The carpet was lifted, and there is clay under that.", "The dog lies down and shows its throat when the master's step is heard. The master is dead." },
                        [EntityKind.Ghost] = new[] { "The dormitory bell is rung at six. There is no rope on it.", "A little girl asked the postman what year it was, and cried when he told her.", "Twelve beds, and every morning one of them has been slept in.", "Footsteps go along the servants' passage with a tray, and stop at a door that was walled up." },
                        [EntityKind.Shapeshifter] = new[] { "She has the portrait's face. She did not, when she came in the spring.", "Old Mrs. Carrow dressed him for school every day for six years, and she says that is not him.", "The masks from the school play are in the box room. One of them is not papier mâché.", "He showed two visitors round on Sunday, at the same hour, in different wings." },
                        [EntityKind.Banshee] = new[] { "They say one follows the family. The family says it was always the pipes.", "Every pane in the orangery came down, on a still night, inwards.", "The piano in the garden room answers. Nobody has sat at it.", "The rooks left Aldermoor all together. Those that could." },
                        [EntityKind.Shadow] = new[] { "The generator is new, the wiring is new, and there is not a room in that house you can read in.", "The girls used to call it Matron. It went along the beds after lights out.", "One candle on the great stairs went out, and then the next one up.", "The painter gave back the money. He said there was somebody in the corner of the canvas and he had not put them there." },
                    },
                },
            };
        }
    }
}

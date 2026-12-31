using System.Collections.Generic;
using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>A two-storey family house over a cellar, a workshop, a barn, a smokehouse, a kitchen garden, and a field of corn that nobody has cut.</summary>
        static Site BuildFarmhouse()
        {
            const int X0 = 15, Z0 = 15; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + l * Storey + .3f, Z0 + z);
            return new Site
            {
                Key = "Farmhouse", Place = "farmhouse", Noun = "house", HX = X0, HZ = Z0,
                // North at the top. L living, H hall, s stairs, D dining, S study, U utility, K kitchen
                Ground = new[]
                {
            "SSSSSUUUKKKKK", "SSSSSUUUKKKKK", "SSSSSUUUKKKKK", "SSSSSUUUKKKKK", "SSSSSHHsKKKKK",
            "LLLLLHHsDDDDD", "LLLLLHHsDDDDD", "LLLLLHHsDDDDD", "LLLLLHHsDDDDD", "LLLLLHHHDDDDD",
        },
                // E daughter, B bathroom, O son, N landing, M master, G guest room, v stairwell
                Upper = new[]
                {
            "EEEEEBBBOOOOO", "EEEEEBBBOOOOO", "EEEEENNNOOOOO", "EEEEENNNOOOOO", "EEEEENNvOOOOO",
            "MMMMMNNvGGGGG", "MMMMMNNvGGGGG", "MMMMMNNvGGGGG", "MMMMMNNvGGGGG", "MMMMMNNNGGGGG",
        },
                Sheds = new[] { new ShedSpec('W', new(34, 19, 7, 8)), new ShedSpec('X', new(28, 30, 10, 8), 3.2f), new ShedSpec('Y', new(5, 12, 4, 4), 1.6f, false) }, Porch = new(X0 + 3, Z0 - 2, 6, 2), StepsFrom = X0 + 5, StepsTo = X0 + 7, Plot = new(3, 27, 9, 9), PlotName = "garden", Extraction = new(19, 2, 11, 6), Stairs = new[] { new StairSpec("stairs", C(7, 0), 0, 1, C(7, 6, 1)), new StairSpec("cellar stairs", new Cell(22, 15, 2), 0, 1, new Cell(22, 21)), new StairSpec("cellar hatch", new Cell(17, 22, 2), 0, 1, new Cell(17, 28)) },
                // f furnace room, k coal store, j still room, c root cellar; one flight comes up behind the main stairs, the other through a hatch in the back yard
                BX = X0, BZ = Z0, Cellar = Site.Plan(13, 13, ('f', 2, 0, 6, 6), ('k', 0, 0, 2, 6), ('j', 8, 0, 5, 6), ('c', 0, 6, 6, 4), ('s', 7, 1, 1, 5), ('s', 2, 8, 1, 5)),
                Names = new()
                {
            ['L'] = "living room", ['H'] = "hall", ['s'] = "stairs", ['D'] = "dining room", ['S'] = "study", ['U'] = "utility room", ['K'] = "kitchen", ['E'] = "girl's room", ['B'] = "bathroom",
            ['O'] = "boy's room", ['N'] = "landing", ['M'] = "main bedroom", ['G'] = "guest room", ['W'] = "workshop", ['X'] = "barn", ['Y'] = "smokehouse", ['f'] = "furnace room", ['k'] = "coal store", ['j'] = "still room", ['c'] = "root cellar", ['P'] = "porch", ['R'] = "road",
        },
                Outside = c => c.X < 13 && c.Z is >= 18 and <= 25 ? "corn field" : c.Z >= Z0 + 10 ? "back yard" : c.X < X0 - 3 ? "west woods" : c.Z > 8 ? "front yard" : "driveway",
                Arches = new[] { (X0 + 4, Z0 + 2, 0, 0), (X0 + 4, Z0 + 3, 0, 0), (X0 + 10, Z0 + 4, 0, 1), (X0 + 11, Z0 + 4, 0, 1) },
                Fence = (x, z, dir) =>
                {
                    if (dir == 0 && z >= 27 && z < 36 && (x == 2 || x == 11)) return !(x == 11 && (z == 30 || z == 31));
                    if (dir == 1 && x >= 3 && x < 12 && (z == 26 || z == 35)) return !(z == 26 && x == 5);
                    if (dir == 1 && z == 8) return !(x >= 20 && x <= 22) && !(x >= 35 && x <= 39) && x != 6 && x != 7 && x > 3 && x < 43;   // front fence with path, drive and a gap
                    return false;
                },
                Doors = new DoorSpec[]
                {
            new("front door", C(6, 0), 0, -1), new("back door", C(6, 9), 0, 1), new("kitchen door", C(12, 7), 1, 0, true),
            new("study door", C(4, 5), 1, 0), new("utility door", C(5, 5), 0, 1, true), new("kitchen passage", C(7, 7), 1, 0), new("dining room door", C(7, 0), 1, 0, true),
            new("living room door", C(2, 4), 0, 1),
            new("main bedroom door", C(4, 2, 1), 1, 0), new("girl's door", C(4, 6, 1), 1, 0, true), new("bathroom door", C(6, 7, 1), 0, 1), new("guest room door", C(7, 0, 1), 1, 0),
            new("boy's door", C(7, 6, 1), 1, 0), new("connecting door", C(1, 4, 1), 0, 1), new("cupboard door", C(11, 4, 1), 0, 1),
            new("workshop door", new Cell(34, 24), -1, 0), new("workshop gate", new Cell(36, 19), 0, -1, true, true), new("workshop gate", new Cell(37, 19), 0, -1, true, true), new("workshop gate", new Cell(38, 19), 0, -1, true, true),
            new("barn gate", new Cell(32, 30), 0, -1, true, true), new("barn gate", new Cell(33, 30), 0, -1, true, true), new("barn side door", new Cell(28, 34), -1, 0), new("smokehouse door", new Cell(8, 13), 1, 0),
            new("cellar door", new Cell(19, 20, 2), 0, 1, true), new("coal store door", new Cell(16, 17, 2), 1, 0), new("still room door", new Cell(22, 15, 2), 1, 0),
        },
                Windows = new WindowSpec[]
                {
            new(C(1, 0), 0, -1), new(C(3, 0), 0, -1), new(C(0, 2), -1, 0), new(C(10, 0), 0, -1), new(C(11, 0), 0, -1), new(C(12, 2), 1, 0), new(C(12, 5), 1, 0), new(C(10, 9), 0, 1), new(C(11, 9), 0, 1),
            new(C(0, 7), -1, 0, true), new(C(2, 9), 0, 1), new(C(1, 0, 1), 0, -1), new(C(3, 0, 1), 0, -1), new(C(0, 2, 1), -1, 0), new(C(0, 7, 1), -1, 0), new(C(2, 9, 1), 0, 1), new(C(6, 9, 1), 0, 1), new(C(6, 0, 1), 0, -1),
            new(C(10, 0, 1), 0, -1), new(C(12, 2, 1), 1, 0), new(C(12, 7, 1), 1, 0), new(C(10, 9, 1), 0, 1), new(new Cell(40, 22), 1, 0), new(new Cell(40, 23), 1, 0), new(new Cell(37, 26), 0, 1), new(new Cell(37, 32), 1, 0), new(new Cell(30, 37), 0, 1),
        },
                Lamps = new LampSpec[]
                {
            new("living room lamp", Fixture.TableLamp, C(0, 4), V(.42f, .56f, 4.5f), C(4, 3), 5.2f, false),
            new("hall light", Fixture.Pendant, C(5, 2), V(6f, 2.6f, 2.5f), C(6, 0), 5.5f, true),
            new("dining room lights", Fixture.Chandelier, C(10, 2), V(10.5f, 2.6f, 2.5f), C(8, 0), 5f, true),
            new("study lamp", Fixture.DeskLamp, C(1, 8), V(2.1f, .79f, 9.6f), C(4, 5), 4.6f, false),
            new("utility bulb", Fixture.Bulb, C(6, 7), V(6.5f, 2.6f, 7.6f), C(5, 6), 4.5f, false),
            new("kitchen light", Fixture.Pendant, C(10, 7), V(10.4f, 2.6f, 7.2f), C(8, 7), 5.5f, true),
            new("porch light", Fixture.Wall, new Cell(X0 + 7, Z0 - 1), new Vector3(X0 + 7.4f, 2.25f, Z0 - .12f), C(5, 0), 5f, true, true),
            new("back door light", Fixture.Wall, new Cell(X0 + 7, Z0 + 10), new Vector3(X0 + 7.5f, 2.25f, Z0 + 10.12f), C(6, 9), 5f, false, true),
            new("landing light", Fixture.Pendant, C(6, 6, 1), V(6f, 2.5f, 6.5f, 1), C(6, 6, 1), 5f, true),
            new("bedside lamp", Fixture.TableLamp, C(0, 3, 1), V(.4f, .62f, 3.85f, 1), C(4, 2, 1), 4.6f, false),
            new("night light", Fixture.Night, C(3, 9, 1), V(3.75f, .7f, 9.65f, 1), C(4, 6, 1), 3.4f, true),
            new("bathroom light", Fixture.Bulb, C(6, 8, 1), V(6.5f, 2.5f, 9f, 1), C(6, 8, 1), 4f, false),
            new("guest room lamp", Fixture.TableLamp, C(12, 1, 1), V(12.55f, .7f, 1.1f, 1), C(8, 0, 1), 4.8f, false),
            new("boy's desk lamp", Fixture.DeskLamp, C(8, 9, 1), V(8.8f, .88f, 9.6f, 1), C(8, 6, 1), 4.4f, false),
            new("workshop light", Fixture.Industrial, new Cell(37, 23), new Vector3(37.5f, 3.1f, 23f), new Cell(34, 24), 6f, false),
            new("barn light", Fixture.Industrial, new Cell(33, 33), new Vector3(33.4f, 3.1f, 33.4f), new Cell(31, 30), 6f, false),
            new("furnace room bulb", Fixture.Bulb, new Cell(20, 17, 2), new Vector3(20.3f, -.1f, 17.4f), new Cell(21, 15, 2), 4.8f, true), new("root cellar bulb", Fixture.Bulb, new Cell(18, 22, 2), new Vector3(18.6f, -.1f, 23f), new Cell(19, 21, 2), 4.4f, false),
        },
                KeepsakeSlots = new Slot[]
                {
            new(C(2, 2), V(2.3f, .52f, 2.35f), 200, "on the coffee table"), new(C(9, 4), V(8.75f, 1.18f, 4.62f), 180, "on the painted cabinet"), new(C(1, 9), V(1.75f, .79f, 9.3f), 170, "on the desk"),
            new(C(10, 6), V(10.2f, .96f, 6.9f), 180, "on the kitchen table"), new(C(6, 9), V(5.55f, .93f, 9.5f), 120, "on the utility counter"), new(C(3, 0, 1), V(2.0f, 1.09f, .6f, 1), 10, "on the dresser"),
            new(C(0, 9, 1), V(.35f, 1.13f, 9.55f, 1), 150, "on the toy shelf"), new(C(9, 9, 1), V(9.25f, .88f, 9.5f, 1), 180, "on the school desk"), new(C(8, 4, 1), V(8.5f, .7f, 4.6f, 1), 160, "on the nightstand"),
            new(new Cell(39, 25), new Vector3(39.6f, .85f, 25.9f), 200, "on the workbench"), new(new Cell(14, 29), new Vector3(14.4f, .75f, 29.2f), 90, "on the picnic table"), new(new Cell(29, 32), new Vector3(29.2f, 1f, 32.8f), 40, "on a hay bale in the barn"),
        },
                SigilSpots = new WallMark[]
                {
            new(C(5, 4), V(5.08f, 1.5f, 4.3f), Vector3.right), new(C(7, 9), V(7.1f, 1.5f, 9.92f), Vector3.back), new(C(3, 5), V(3.4f, 1.5f, 5.08f), Vector3.forward), new(C(8, 6), V(8.08f, 1.5f, 6.4f), Vector3.right),
            new(C(5, 7, 1), V(5.08f, 1.5f, 7.45f, 1), Vector3.right), new(C(3, 4, 1), V(3.6f, 1.5f, 4.92f, 1), Vector3.back), new(C(8, 2, 1), V(8.08f, 1.5f, 2.9f, 1), Vector3.right), new(C(9, 5, 1), V(9.6f, 1.5f, 5.08f, 1), Vector3.forward),
            new(new Cell(40, 20), new Vector3(40.92f, 1.5f, 20.4f), Vector3.left), new(new Cell(18, 25), new Vector3(18.3f, 1.6f, 25.1f), Vector3.forward), new(new Cell(23, 18, 2), new Vector3(23.08f, -1.2f, 18.4f), Vector3.right), new(new Cell(19, 24, 2), new Vector3(19.0f, -1.2f, 24.92f), Vector3.back),
        },
                Notes = new NoteSpec[]
                {
            new("note_fridge", C(8, 8), V(8.78f, 1.35f, 8.5f), Vector3.right, 0, "Note on the refrigerator", "\"You can't throw a guest out. You sit it down with what it brought, and you refuse it. Three times, then once more.\""),
            new("note_diary", C(1, 3, 1), V(.62f, .635f, 3.55f, 1), Vector3.up, 70, "Page from a diary", "\"She set five again. Nobody laughed. It does not move when we all look at it. So we take turns.\""),
            new("note_radio", C(1, 8), V(1.25f, .80f, 8.95f), Vector3.up, 190, "Radio log", "\"Carrier every 23 minutes, eleven pulses. The kitchen bell rang back. Same count.\" It comes when it is called."),
            new("child_drawing", C(1, 6, 1), V(.08f, 1.35f, 6.2f, 1), Vector3.right, 0, "Child's drawing", "Four people in crayon and a fifth, much too tall, with no face. The four are holding hands. Nobody is holding the fifth's."),
        },
                Hides = new HideSpec[] { new(C(4, 0, 1), "wardrobe"), new(C(12, 9, 1), "under the bed"), new(C(5, 8), "utility cupboard"), new(new Cell(35, 25), "behind the covered car"), new(new Cell(4, 29), "behind the bean rows"), new(new Cell(32, 36), "in a stall"), new(new Cell(16, 20, 2), "behind the coal") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) },
                Doorstep = new(X0 + 6, Z0 - 1), Hallway = C(6, 2), GraveSide = new(22, 34),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(36, 24), new Cell(37, 24) }, new Vector3(37.0f, .05f, 24.55f), 90, 'W', "behind the car in the workshop", "workshop"),
                    new(new[] { C(10, 0, 1), C(10, 1, 1) }, V(10.55f, 0, 1.3f, 1), 0, 'G', "under a sheet in the guest room", "stairs"),
                    new(new[] { new Cell(25, 18, 2), new Cell(25, 19, 2) }, new Vector3(25.5f, -2.7f, 19f), 0, 'j', "behind the shelves in the still room", "cellar"),
                },
                Caches = new CacheSpec[]
                {
            new("Locked trunk", "treasure_chest", C(2, 7), V(2.55f, 0, 7.05f), 180, "in the study"),
            new("Blanket chest", "treasure_chest", C(3, 1, 1), V(3.35f, 0, 1.55f, 1), 270, "in the main bedroom"),
            new("Army crate", "wooden_military_crate", new Cell(39, 20), new Vector3(39.4f, .05f, 20.15f), 180, "in the workshop"),
            new("Old suitcase", "vintage_suitcase", C(12, 6, 1), V(12.45f, 0, 6.4f, 1), 270, "in the boy's room"),
        },
                Remains = new Cell[] { new(6, 22), new(24, 37), new(41, 29), new(12, 24) },
                HauntRooms = new Cell[] { C(2, 7, 1), C(10, 7, 1), C(2, 2, 1), C(10, 2, 1) },
                Haunts = new Cell[] { C(10, 6), C(2, 2), C(10, 2), C(6, 3), C(9, 7), C(6, 6, 1) },
                Lairs = new[] { ('W', 0, "in the workshop"), ('X', 0, "in the barn"), ('c', 2, "in the root cellar") }, Nests = new[] { ('M', 1), ('B', 1), ('G', 1) }, Wet = new[] { 'U', 'K' }, Stained = new[] { 'D', 'K' }, HostLair = 'M', MayBeShut = new[] { "back door", "kitchen door", "workshop door" }, Fuse = new(C(7, 8), V(7.9f, 1.4f, 8.5f), Vector3.left),
                Approaches = new (string, Cell[])[] { ("down the back lane, behind the barn", new Cell[] { new(22, 39), new(24, 39), new(23, 38), new(25, 38) }), ("along the edge of the corn", new Cell[] { new(12, 13), new(13, 12), new(11, 11), new(13, 14) }) }, TrailFrom = C(6, 8), TrailTo = new[] { 'K', 'U', 'D', 'H' }, TrailDoor = "back door",
                Gravel = new[] { new Site.Patch(35.2f, 3, 39.8f, 19, 1, .6f), new Site.Patch(18, 2.6f, 41, 7.6f, 1, .8f), new Site.Patch(20.3f, 6, 22.7f, 13.2f, .3f, .25f), new Site.Patch(20.7f, 25, 22.3f, 27.5f, 1, .5f), new Site.Patch(28.4f, 22, 34, 24.2f, 1, .6f), new Site.Patch(30.6f, 24, 35, 30, 1, .6f) }, Mud = new[] { new Site.Patch(3, 27, 12, 36, .3f, .3f), new Site.Patch(1.6f, 18, 13, 26, .5f, .4f), new Site.Patch(30, 28.5f, 36, 30.5f, 1, .5f) },
                Trod = new[] { Rect.MinMaxRect(19.5f, -99, 23.5f, 14), Rect.MinMaxRect(34, -99, 41, 19), Rect.MinMaxRect(17, -99, 199, 8), new Rect(3, 27, 9, 9), new Rect(1.5f, 18, 11.5f, 8) }, Firs = .13f,
                Clear = new[] { Rect.MinMaxRect(14, 0, 42, 9), Rect.MinMaxRect(X0 - 5, 8, 43, Z0 + 18), Rect.MinMaxRect(1.5f, 10, 15, 38), Rect.MinMaxRect(19, 32, 39, 41) },
                Story = new SiteStory
                {
                    Title = "The {0} farmhouse", Man = ("Edgar {0}", "Edgar {0}, 46, works the farm. His wife took the children to her sister's in the summer."), Woman = ("Irene {0}", "Irene {0}, 41, keeps the house. Her husband has been away more than he has been home."),
                    Widow = "Irene {0}, 41, widowed in March. She has asked the county for help.", Guest = ("Silas Marlowe", "Mr. Silas Marlowe bought the {0} place last year. Pleasant, they say. Keeps to himself."),
                    Nobody = "Nobody has answered the telephone at the house since Tuesday. The lights are still on.", Unlatched = "The porch light is on and the front door is unlatched. The car is in the workshop and the kettle is cold.", Mind = "Wipe your feet. Mind the workshop, there's tools everywhere.",
                    Small = new[] { "Mind the third stair, it gives.", "Coffee's on the stove, if anyone wants it.", "My father built this house. Every board of it.", "You'll tell me what you find? Whatever it is?", "It's always worse after dark.", "I haven't slept properly since the summer." },
                    WolfTells = new[] { "Don't go poking in the workshop. Tools everywhere.", "Full moon on Friday. The dogs go mad.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "A neighbour heard something large moving in the corn, then a man's voice calling a dog the family does not own.", "Three ewes lost from the Pryor flock this month, the fence pushed outward.", "The occupant has been seen walking the county road at night, barefoot, in October.", "Scratches on the back door at shoulder height, as if from something standing.", "The family dog ran off in August and will not come back to the house." },
                        [EntityKind.Vampire] = new[] { "Nobody in town has seen the occupant before sunset since the spring.", "Two heifers found weak and pale in the lower field, as if they had been bled.", "The occupant never eats when visitors stay for supper.", "A long crate was delivered in September. Nobody saw it opened.", "The family dog ran off in August and will not come back to the house." },
                        [EntityKind.Possession] = new[] { "The occupant has been talking in their sleep, in a language nobody recognises.", "Furniture is found rearranged every morning.", "The family doctor was called out twice last month and left both times without a word.", "The radio in the study tunes itself between stations.", "Scratches on the walls of a bedroom, from the inside." },
                        [EntityKind.Revenant] = new[] { "A family member was buried in March. Neighbours swear they have seen him at the fence since.", "Fresh earth on the porch boards every morning, swept away every evening.", "Something heavy walks the yard at night and does not answer when called.", "Scratches on the back door at shoulder height, as if from something standing.", "The radio in the study tunes itself between stations." },
                        [EntityKind.Ghost] = new[] { "Footsteps upstairs when everyone is downstairs.", "A girl in an old-fashioned dress seen at the window of an empty room.", "Doors close by themselves, always the same ones.", "Writing appeared on the wallpaper overnight and would not wash off.", "The radio in the study tunes itself between stations." },
                        [EntityKind.Shapeshifter] = new[] { "The occupant asked the postman his own name back, twice, on the same morning.", "A neighbour waved to the occupant in the lane, and then met the occupant coming the other way.", "The occupant's sister rang the county. She says it is a very good likeness.", "The family dog ran off in August and will not come back to the house." },
                        [EntityKind.Banshee] = new[] { "Somebody cries in an upstairs room every night at eleven. The whole family is downstairs, listening to it.", "Every pane on the north side has been replaced since the summer.", "Seven starlings dead under the eaves in one morning.", "The radio in the study tunes itself between stations." },
                        [EntityKind.Shadow] = new[] { "They have bought sixty light bulbs since August. The house is dark all the same.", "A child counted the shadows at supper and got one too many.", "The lamps go out from the back of the house forwards, always in that order.", "Swallows found frozen on the porch, in a mild week." },
                    },
                },
            };
        }
    }
}

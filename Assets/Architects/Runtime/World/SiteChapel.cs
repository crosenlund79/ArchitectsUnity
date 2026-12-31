using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>A country chapel: a single high nave behind a two-storey front with the priest's room and the bell ropes in it, a graveyard along its east side and a sexton's shed.</summary>
        static Site BuildChapel()
        {
            const int X0 = 17, Z0 = 13; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + l * Storey + .3f, Z0 + z);
            const string Open = "           ", Nave = "LLLLLLLLLLL";
            return new Site
            {
                Key = "Chapel", Place = "chapel", Noun = "chapel", HX = X0, HZ = Z0,
                // North at the top. U sacristy, D chancel, B baptistery, L nave, S parish office, H vestibule, K vestry
                Ground = new[] { "UUUDDDDDBBB", "UUUDDDDDBBB", "UUUDDDDDBBB", Nave, Nave, Nave, Nave, Nave, Nave, Nave, Nave, "SSSSHHKKKKK", "SSSSHHsKKKK", "SSSSHHsKKKK", "SSSSHHsKKKK", "SSSSHHsKKKK", "SSSSHHsKKKK", "SSSSHHHKKKK" },
                // M priest's room, N landing, G ringing room; the nave has no upper storey
                Upper = new[] { Open, Open, Open, Open, Open, Open, Open, Open, Open, Open, Open, "MMMMNNNGGGG", "MMMMNNvGGGG", "MMMMNNvGGGG", "MMMMNNvGGGG", "MMMMNNvGGGG", "MMMMNNvGGGG", "MMMMNNNGGGG" },
                Sheds = new[] { new ShedSpec('W', new(4, 19, 7, 7)) }, Porch = new(X0 + 3, Z0 - 2, 5, 2), StepsFrom = X0 + 4, StepsTo = X0 + 6, Plot = new(31, 14, 12, 22), PlotName = "graveyard", Extraction = new(19, 2, 11, 6), Stairs = new[] { new StairSpec("stairs", C(6, 0), 0, 1, C(6, 6, 1)), new StairSpec("crypt stairs", C(6, 0, 2), 0, 1, C(6, 6)), new StairSpec("vault steps", new Cell(43, 24, 2), -1, 0, new Cell(37, 24), "none") },
                // u undercroft, c crypt, o ossuary, q the passage under the graves, t the Ashby tomb; the far end comes up inside the vault
                BX = X0, BZ = Z0, Cellar = Site.Plan(27, 18, ('u', 0, 0, 11, 7), ('c', 0, 7, 11, 7), ('o', 0, 14, 6, 4), ('t', 15, 4, 5, 5), ('q', 11, 9, 16, 1), ('q', 26, 9, 1, 3), ('s', 6, 1, 1, 5), ('s', 21, 11, 5, 1)),
                Names = new() { ['L'] = "nave", ['H'] = "vestibule", ['s'] = "stairs", ['D'] = "chancel", ['S'] = "parish office", ['U'] = "sacristy", ['K'] = "vestry", ['B'] = "baptistery", ['N'] = "landing", ['M'] = "priest's room", ['G'] = "ringing room", ['W'] = "sexton's shed", ['u'] = "undercroft", ['c'] = "crypt", ['o'] = "ossuary", ['q'] = "passage under the graves", ['t'] = "Ashby tomb", ['P'] = "porch", ['R'] = "road" },
                Outside = c => c.Z >= Z0 + 18 ? "yews behind the chapel" : c.X < X0 - 3 ? "west yard" : c.Z > 8 ? "chapel yard" : "lane",
                Arches = new[] { (X0 + 3, Z0 + 14, 0, 1), (X0 + 4, Z0 + 14, 0, 1), (X0 + 5, Z0 + 14, 0, 1), (X0 + 6, Z0 + 14, 0, 1), (X0 + 7, Z0 + 14, 0, 1) },
                Fence = (x, z, dir) =>
                {
                    if (dir == 0 && z >= 14 && z < 36 && (x == 30 || x == 42)) return !(x == 30 && z is (20 or 21));
                    if (dir == 1 && x >= 31 && x < 43 && (z == 13 || z == 35)) return !(z == 13 && x is (36 or 37));
                    if (dir == 1 && z == 8) return !(x >= 20 && x <= 24) && x != 7 && x != 8 && x != 36 && x != 37 && x > 3 && x < 43;
                    return false;
                },
                Doors = new DoorSpec[]
                {
                    new("chapel door", C(5, 0), 0, -1), new("sacristy door", C(1, 17), 0, 1), new("side door", C(10, 9), 1, 0, true), new("nave door", C(5, 6), 0, 1, true), new("office door", C(3, 3), 1, 0), new("vestry door", C(6, 0), 1, 0, true),
                    new("sacristy passage", C(2, 16), 1, 0, true), new("baptistery gate", C(7, 16), 1, 0, true), new("vestry passage", C(9, 6), 0, 1), new("office passage", C(1, 6), 0, 1),
                    new("priest's door", C(3, 5, 1), 1, 0), new("ringing room door", C(6, 6, 1), 1, 0),
                    new("shed door", new Cell(10, 22), 1, 0), new("shed gate", new Cell(6, 19), 0, -1, true, true), new("shed gate", new Cell(7, 19), 0, -1, false, true),
                    new("crypt door", C(5, 6, 2), 0, 1), new("ossuary gate", C(2, 13, 2), 0, 1, true), new("passage door", C(10, 9, 2), 1, 0), new("tomb door", C(17, 8, 2), 0, 1),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(8, 0), 0, -1), new(C(0, 3), -1, 0, true), new(C(10, 3), 1, 0), new(C(0, 8), -1, 0), new(C(0, 10), -1, 0), new(C(0, 12), -1, 0), new(C(10, 7), 1, 0), new(C(10, 11), 1, 0), new(C(10, 13), 1, 0),
                    new(C(4, 17), 0, 1), new(C(5, 17), 0, 1), new(C(6, 17), 0, 1), new(C(0, 16), -1, 0), new(C(10, 16), 1, 0), new(C(1, 0, 1), 0, -1), new(C(5, 0, 1), 0, -1), new(C(9, 0, 1), 0, -1), new(C(0, 3, 1), -1, 0), new(C(10, 3, 1), 1, 0), new(new Cell(4, 22), -1, 0),
                },
                Lamps = new LampSpec[]
                {
                    new("chapel door lantern", Fixture.Wall, new Cell(X0 + 6, Z0 - 1), new Vector3(X0 + 6.4f, 2.25f, Z0 - .12f), C(4, 0), 5f, true, true), new("vestibule light", Fixture.Pendant, C(5, 3), V(5f, 2.6f, 3f), C(5, 0), 5f, true),
                    new("office lamp", Fixture.DeskLamp, C(1, 5), V(1.95f, .79f, 5.55f), C(3, 3), 4.6f, false), new("vestry light", Fixture.Bulb, C(8, 3), V(8.8f, 2.6f, 3.2f), C(7, 0), 4.8f, true),
                    new("nave lights", Fixture.Chandelier, C(5, 9), V(5.5f, 2.7f, 9f), C(5, 7), 5.6f, true), new("chancel lights", Fixture.Chandelier, C(5, 13), V(5.5f, 2.7f, 13f), C(4, 7), 5.4f, false),
                    new("sanctuary lamp", Fixture.Night, C(3, 16), V(3.3f, 1.25f, 16.9f), C(3, 15), 3.6f, true), new("sacristy bulb", Fixture.Bulb, C(1, 16), V(1.6f, 2.6f, 16.4f), C(2, 16), 4f, false), new("baptistery bulb", Fixture.Bulb, C(9, 16), V(9.5f, 2.6f, 16.3f), C(8, 16), 4f, false),
                    new("sacristy door light", Fixture.Wall, new Cell(X0 + 2, Z0 + 18), new Vector3(X0 + 2.4f, 2.25f, Z0 + 18.12f), C(1, 17), 5f, false, true),
                    new("landing light", Fixture.Pendant, C(5, 4, 1), V(5f, 2.5f, 4f, 1), C(5, 6, 1), 5f, true), new("priest's bedside lamp", Fixture.TableLamp, C(0, 3, 1), V(.4f, .62f, 3.3f, 1), C(3, 5, 1), 4.6f, false), new("ringing room bulb", Fixture.Bulb, C(8, 3, 1), V(8.9f, 2.5f, 3f, 1), C(7, 6, 1), 4.8f, false),
                    new("shed lamp", Fixture.Industrial, new Cell(7, 22), new Vector3(7.5f, 3.1f, 22.5f), new Cell(10, 22), 5.6f, false),
                    new("undercroft bulb", Fixture.Bulb, C(4, 3, 2), V(4.4f, -.4f, 3.4f), C(6, 0, 2), 4.8f, true), new("crypt bulb", Fixture.Bulb, C(5, 10, 2), V(5.5f, -.4f, 10.5f), C(5, 7, 2), 5f, false),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(1, 5), V(1.2f, .79f, 5.55f), 170, "on the office desk"), new(C(9, 2), V(9.0f, .8f, 2.2f), 200, "on the vestry table"), new(C(5, 17), V(5.0f, 1.0f, 17.35f), 180, "on the altar"), new(C(6, 17), V(6.3f, 1.0f, 17.35f), 180, "at the end of the altar"),
                    new(C(2, 15), V(2.5f, .93f, 15.4f), 0, "on the sacristy counter"), new(C(10, 17), V(10.4f, .85f, 17.4f), 215, "by the font"), new(C(2, 12), V(2.4f, .48f, 12.5f), 0, "on a pew"), new(C(0, 3, 1), V(.38f, .62f, 3.62f, 1), 90, "on the priest's nightstand"),
                    new(C(3, 0, 1), V(3.4f, 1.0f, .5f, 1), 330, "on the priest's dresser"), new(C(10, 1, 1), V(10.4f, .55f, 1.2f, 1), 270, "on a crate in the ringing room"), new(new Cell(5, 25), new Vector3(5.9f, .88f, 25.5f), 180, "on the sexton's bench"), new(C(8, 12, 2), V(8.6f, -1.86f, 12.0f), 20, "on a tomb in the crypt"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(4, 5), V(4.08f, 1.5f, 5.4f), Vector3.right), new(C(0, 9), V(.08f, 1.5f, 9.5f), Vector3.right), new(C(2, 14), V(2.4f, 1.5f, 14.92f), Vector3.back), new(C(9, 14), V(9.4f, 1.5f, 14.92f), Vector3.back), new(C(8, 7), V(8.4f, 1.5f, 7.08f), Vector3.forward),
                    new(C(4, 3, 1), V(4.08f, 1.5f, 3.4f, 1), Vector3.right), new(C(2, 6, 1), V(2.4f, 1.5f, 6.92f, 1), Vector3.back), new(C(7, 4, 1), V(7.08f, 1.5f, 4.4f, 1), Vector3.right), new(C(8, 6, 1), V(8.6f, 1.5f, 6.92f, 1), Vector3.back), new(new Cell(10, 24), new Vector3(10.92f, 1.5f, 24.4f), Vector3.left), new(C(0, 9, 2), V(.08f, -1.5f, 9.5f), Vector3.right), new(C(9, 6, 2), V(9.4f, -1.5f, 6.92f), Vector3.back),
                },
                Hides = new HideSpec[] { new(C(0, 13), "behind the confessional"), new(C(0, 6, 1), "wardrobe"), new(C(10, 15), "behind the font"), new(new Cell(4, 21), "behind the hand cart"), new(new Cell(41, 24), "behind the Ashby vault"), new(C(5, 17, 2), "among the bones") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = new(X0 + 5, Z0 - 1), Hallway = C(5, 3), GraveSide = new(36, 28),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(8, 24), new Cell(9, 24) }, new Vector3(9.0f, .05f, 24.5f), 90, 'W', "under sacking in the sexton's shed", "shed"),
                    new(new[] { C(8, 1, 1), C(8, 2, 1) }, V(8.5f, 0, 2f, 1), 0, 'G', "under the bell ropes in the ringing room", "stairs"),
                    new(new[] { C(18, 5, 2), C(18, 6, 2) }, V(18.5f, -3f, 6f), 0, 't', "beside the founder in the Ashby tomb", "vault"),
                },
                Caches = new CacheSpec[]
                {
                    new("Parish chest", "treasure_chest", C(0, 1), V(.55f, 0, 1.4f), 90, "in the parish office"), new("Blanket chest", "treasure_chest", C(2, 6, 1), V(2.5f, 0, 6.5f, 1), 180, "in the priest's room"),
                    new("Army crate", "wooden_military_crate", new Cell(4, 24), new Vector3(4.6f, .05f, 24.4f), 90, "in the sexton's shed"), new("Old suitcase", "vintage_suitcase", C(10, 6, 1), V(10.45f, 0, 6.4f, 1), 270, "in the ringing room"),
                },
                Remains = new Cell[] { new(8, 30), new(34, 33), new(14, 34), new(39, 17) }, HauntRooms = new[] { C(2, 4, 1), C(9, 4, 1), C(5, 11), C(5, 15) }, Haunts = new[] { C(5, 10), C(8, 3), C(5, 4), C(4, 15), C(5, 5, 1), C(2, 3), C(3, 9, 2) },
                Lairs = new[] { ('W', 0, "in the sexton's shed"), ('o', 2, "in the ossuary") }, MayBeShut = new[] { "sacristy door", "side door", "office passage" }, Fuse = new(C(7, 1), V(7.08f, 1.4f, 1.6f), Vector3.right),
                Approaches = new (string, Cell[])[] { ("through the graveyard gate", new Cell[] { new(36, 10), new(37, 11), new(35, 11), new(37, 9) }), ("from the yews at the back", new Cell[] { new(20, 36), new(22, 37), new(24, 36), new(21, 38) }) }, Nests = new[] { ('M', 1), ('G', 1), ('U', 0) }, Wet = new[] { 'U', 'K' }, Stained = new[] { 'B', 'K' }, HostLair = 'M', TrailFrom = C(1, 16), TrailTo = new[] { 'L', 'K', 'S', 'H' }, TrailDoor = "sacristy door", HardFloors = "KUBHWLDS",
                Gravel = new[] { new Site.Patch(18, 2.6f, 41, 7.6f, 1, .8f), new Site.Patch(20.4f, 6, 24, 11.2f, .3f, .25f), new Site.Patch(28, 21, 37, 23, .6f, .5f), new Site.Patch(35.8f, 6, 38, 34, .6f, .5f), new Site.Patch(5.6f, 9, 8.4f, 19, 1, .6f), new Site.Patch(11, 21.4f, 17, 23.4f, .8f, .5f) }, Mud = new[] { new Site.Patch(34.5f, 26, 38, 30, .6f, .5f) },
                Trod = new[] { Rect.MinMaxRect(20, -99, 24.4f, 12), Rect.MinMaxRect(17, -99, 199, 8), Rect.MinMaxRect(35.4f, 6, 38.4f, 34) }, Firs = .1f,
                Clear = new[] { Rect.MinMaxRect(14, 0, 42, 9), Rect.MinMaxRect(12, 8, 31, 34), Rect.MinMaxRect(30, 12, 44, 37), Rect.MinMaxRect(2.5f, 9, 13, 28) },
                Story = new SiteStory
                {
                    Title = "St. Brendan's Chapel", Man = ("Amos {0}", "Amos {0}, 58, sexton. Digs the graves, rings the bell, and has the only other key."), Woman = ("Nora {0}", "Nora {0}, 44, plays the harmonium and cleans on Thursdays. She found the doors open."),
                    Widow = "Nora {0}, 44, buried her husband here in March. It was she who wrote to the county.", Guest = ("Lucian Vane", "Mr. Lucian Vane, an antiquary, has been cataloguing the vault since the spring. The {0} family lent him the key."),
                    Nobody = "Father Doyle has not been seen since Sunday's service. The bell has rung twice since.", Unlatched = "The lantern is lit and the chapel door stands open on its latch. There are hymn books on the pews, all open at the same page.", Mind = "Keep your voices down. And stay out of my shed.",
                    Small = new[] { "The bell rope moves in the wind. That's all it is.", "There's tea in the vestry, if you can stomach it.", "Four generations of us under that grass.", "You'll tell me what you find? Whatever it is?", "It's always worse after evensong.", "I used to like the quiet in here." },
                    WolfTells = new[] { "Nothing in the shed but spades. Leave it be.", "Full moon on Friday. Nobody comes to vespers on a full moon.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "Something has been at the new graves. The sexton says badgers.", "Three ewes from the glebe field, torn open under the yews.", "The verger heard an animal inside the chapel, breathing.", "Long scratches on the inside of the sacristy door." },
                        [EntityKind.Vampire] = new[] { "Two of the choir have been too weak to stand since the harvest supper.", "Nobody can say what the gentleman at the chapel eats, or when.", "A long box was carried up the bell stairs in September.", "The mirrors in the vestry have been turned to the wall." },
                        [EntityKind.Possession] = new[] { "The responses came back in Latin. The congregation does not know any Latin.", "Every candle in the nave was lit at four in the morning, and nobody lit them.", "The doctor was called to the chapel twice and will not discuss it.", "Scratches in the plaster of the priest's room, from the inside." },
                        [EntityKind.Revenant] = new[] { "One of the March graves has settled. Then it had risen. Then it had settled.", "Wet earth down the aisle every morning, swept out before service.", "A parishioner saw her late husband standing at the railing.", "Something heavy walks the yard at night and does not answer when called." },
                        [EntityKind.Ghost] = new[] { "The harmonium plays one hymn, badly, in an empty chapel.", "A girl in an old-fashioned dress, in a pew at the back. The door had been locked.", "The bell counts eleven at whatever hour it likes.", "Writing on the limewash that comes back through three coats." },
                        [EntityKind.Shapeshifter] = new[] { "The verger was seen locking up at nine, and again at a quarter past, and he only did it once.", "The new sexton signs the register in the old sexton's hand.", "The congregation says the visiting gentleman has kind eyes. They do not agree on the colour.", "Something like a glove was found in the font. It was not a glove." },
                        [EntityKind.Banshee] = new[] { "Someone is mourning in the chapel at night. There has been a funeral within the week, every time.", "The east window has gone out of its lead twice, outwards.", "The harmonium hums one note when nobody is near it.", "Starlings all over the graves on Sunday, not a mark on them." },
                        [EntityKind.Shadow] = new[] { "Candles in the chancel burn brown and go out, starting from the back.", "There is a shadow kneeling in the third pew. The pew is empty.", "The verger will not go into the crypt with fewer than two lanterns.", "Every bulb in the vestry failed in one evening." },
                    },
                },
            };
        }
    }
}

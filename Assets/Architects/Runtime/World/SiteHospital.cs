using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>The closed east wing of the county hospital: two long corridors with wards on either side, an operating theatre, and a mortuary across the yard.</summary>
        static Site BuildHospital()
        {
            const int X0 = 12, Z0 = 15; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + l * Storey + .3f, Z0 + z);
            const string North = "LLLLLLLUUUDDDDDDDDD", Hall = "HHHHHHHHHHHHHHHHHHH", South = "SSSSSHHHHsKKKKEEEEE", Wards = "MMMMMMMBBBOOOOOOOOO", Upstairs = "NNNNNNNNNNNNNNNNNNN", Long = "GGGGGNNNNvTTTTTTTTT";
            return new Site
            {
                Key = "Hospital", Place = "hospital", Noun = "ward", HX = X0, HZ = Z0,
                // North at the top. L day ward, U sluice room, D operating theatre, H corridor, S admissions, K dispensary, E records
                Ground = new[] { North, North, North, North, Hall, Hall, South, South, South, South, South, "SSSSSHHHHHKKKKEEEEE" },
                // M isolation ward, B washroom, O night ward, N upper corridor, G nurses' sitting room, T long ward
                Upper = new[] { Wards, Wards, Wards, Wards, Upstairs, Upstairs, Long, Long, Long, Long, Long, "GGGGGNNNNNTTTTTTTTT" },
                Annex = new(36, 18, 7, 8), Porch = new(X0 + 5, Z0 - 2, 5, 2), StepsFrom = X0 + 6, StepsTo = X0 + 8, PorchRail = false, Plot = new(3, 29, 14, 8), PlotName = "ward garden", Extraction = new(19, 2, 11, 6), StairFoot = C(9, 0),
                Names = new() { ['L'] = "day ward", ['H'] = "corridor", ['s'] = "stairs", ['D'] = "operating theatre", ['S'] = "admissions office", ['U'] = "sluice room", ['K'] = "dispensary", ['E'] = "records room", ['B'] = "washroom", ['O'] = "night ward", ['N'] = "upper corridor", ['M'] = "isolation ward", ['G'] = "nurses' sitting room", ['T'] = "long ward", ['W'] = "mortuary", ['P'] = "entrance steps", ['R'] = "road" },
                Outside = c => c.Z >= Z0 + 12 ? "hospital grounds" : c.X < X0 - 2 ? "west lawn" : c.X > 31 ? "ambulance yard" : "forecourt",
                Arches = new (int, int, int, int)[0],
                Fence = (x, z, dir) => dir == 1 && z == 8 && !(x >= 17 && x <= 23) && !(x >= 34 && x <= 41) && x is not (6 or 7) && x > 3 && x < 43,
                Doors = new DoorSpec[]
                {
                    new("entrance", C(7, 0), 0, -1), new("yard door", C(18, 6), 1, 0, true), new("laundry door", C(8, 11), 0, 1), new("ward doors", C(3, 7), 0, 1, true), new("sluice door", C(8, 7), 0, 1), new("theatre doors", C(14, 7), 0, 1),
                    new("office door", C(4, 3), 1, 0, true), new("dispensary door", C(11, 5), 0, 1), new("records door", C(16, 5), 0, 1, true), new("ward sluice door", C(6, 9), 1, 0), new("scrub door", C(9, 9), 1, 0, true),
                    new("isolation door", C(3, 7, 1), 0, 1), new("washroom door", C(8, 7, 1), 0, 1, true), new("night ward doors", C(14, 7, 1), 0, 1), new("sitting room door", C(4, 3, 1), 1, 0), new("long ward doors", C(13, 5, 1), 0, 1, true), new("night ward passage", C(9, 9, 1), 1, 0),
                    new("mortuary door", new Cell(36, 22), -1, 0), new("ambulance gate", new Cell(38, 18), 0, -1, true, true), new("ambulance gate", new Cell(39, 18), 0, -1, true, true),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(3, 0), 0, -1), new(C(0, 3), -1, 0), new(C(11, 0), 0, -1), new(C(12, 0), 0, -1), new(C(15, 0), 0, -1), new(C(17, 0), 0, -1), new(C(18, 3), 1, 0), new(C(0, 6), -1, 0), new(C(0, 9), -1, 0, true), new(C(1, 11), 0, 1), new(C(4, 11), 0, 1), new(C(11, 11), 0, 1), new(C(14, 11), 0, 1), new(C(17, 11), 0, 1), new(C(18, 9), 1, 0),
                    new(C(1, 0, 1), 0, -1), new(C(3, 0, 1), 0, -1), new(C(7, 0, 1), 0, -1), new(C(11, 0, 1), 0, -1), new(C(13, 0, 1), 0, -1), new(C(16, 0, 1), 0, -1), new(C(18, 3, 1), 1, 0), new(C(0, 6, 1), -1, 0), new(C(18, 6, 1), 1, 0), new(C(0, 9, 1), -1, 0), new(C(1, 11, 1), 0, 1), new(C(4, 11, 1), 0, 1), new(C(8, 11, 1), 0, 1), new(C(12, 11, 1), 0, 1), new(C(16, 11, 1), 0, 1), new(new Cell(42, 21), 1, 0),
                },
                Lamps = new LampSpec[]
                {
                    new("entrance lamp", Fixture.Wall, new Cell(X0 + 8, Z0 - 1), new Vector3(X0 + 8.5f, 2.25f, Z0 - .12f), C(6, 0), 5.2f, true, true), new("lobby light", Fixture.Pendant, C(6, 2), V(6.9f, 2.6f, 2.4f), C(6, 0), 5f, true),
                    new("west corridor light", Fixture.Pendant, C(4, 6), V(4.4f, 2.6f, 7f), C(5, 6), 5.4f, true), new("east corridor light", Fixture.Pendant, C(14, 6), V(14.4f, 2.6f, 7f), C(13, 6), 5.4f, false), new("office lamp", Fixture.DeskLamp, C(2, 2), V(1.7f, .79f, 2.75f), C(4, 3), 4.6f, true),
                    new("day ward light", Fixture.Pendant, C(3, 9), V(3.5f, 2.6f, 10f), C(3, 8), 5.4f, false), new("theatre lamp", Fixture.Industrial, C(14, 9), V(14.5f, 2.95f, 10f), C(14, 8), 5.8f, true), new("dispensary bulb", Fixture.Bulb, C(11, 3), V(11.9f, 2.6f, 2.9f), C(11, 5), 4.6f, false), new("records bulb", Fixture.Bulb, C(16, 3), V(16.4f, 2.6f, 3f), C(16, 5), 4.6f, true),
                    new("upper west light", Fixture.Pendant, C(5, 6, 1), V(5.4f, 2.5f, 7f, 1), C(7, 6, 1), 5.4f, true), new("upper east light", Fixture.Pendant, C(14, 6, 1), V(14.4f, 2.5f, 7f, 1), C(12, 6, 1), 5.2f, false), new("isolation night light", Fixture.Night, C(6, 11, 1), V(6.4f, .7f, 11.6f, 1), C(3, 8, 1), 3.6f, true),
                    new("night ward light", Fixture.Pendant, C(14, 9, 1), V(14.5f, 2.5f, 10f, 1), C(14, 8, 1), 5.4f, false), new("sitting room lamp", Fixture.TableLamp, C(0, 4, 1), V(.45f, .62f, 5.3f, 1), C(4, 3, 1), 4.8f, true), new("long ward light", Fixture.Pendant, C(14, 2, 1), V(14.5f, 2.5f, 2.6f, 1), C(13, 5, 1), 5.2f, false), new("washroom light", Fixture.Bulb, C(8, 9, 1), V(8.5f, 2.5f, 10f, 1), C(8, 8, 1), 4.2f, false),
                    new("mortuary lamp", Fixture.Industrial, new Cell(39, 21), new Vector3(39.5f, 3.1f, 21.6f), new Cell(36, 22), 6f, false),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(2, 2), V(2.4f, .79f, 2.5f), 200, "on the admissions desk"), new(C(5, 11), V(5.45f, .72f, 11.55f), 180, "on a bedside locker in the day ward"), new(C(8, 10), V(9.4f, .93f, 10.6f), 270, "on the sluice counter"), new(C(17, 11), V(17.2f, .91f, 11.6f), 180, "on the instrument counter"), new(C(13, 1), V(13.55f, .91f, 1.4f), 270, "on the dispensary counter"),
                    new(C(16, 2), V(16.4f, .8f, 1.9f), 30, "on the records table"), new(C(2, 11, 1), V(2.5f, .72f, 11.55f, 1), 180, "on a locker in the isolation ward"), new(C(13, 11, 1), V(13.5f, .72f, 11.55f, 1), 180, "on a locker in the night ward"), new(C(1, 1, 1), V(2.3f, .52f, 2.4f, 1), 20, "on the nurses' tea table"), new(C(15, 0, 1), V(14.5f, .72f, .45f, 1), 0, "on a locker in the long ward"),
                    new(new Cell(41, 25), new Vector3(41.3f, .98f, 25.5f), 200, "on the mortuary counter"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(5, 5), V(5.08f, 1.5f, 5.4f), Vector3.right), new(C(1, 6), V(1.5f, 1.5f, 6.08f), Vector3.forward), new(C(12, 7), V(12.4f, 1.5f, 7.92f), Vector3.back), new(C(10, 8), V(10.6f, 1.5f, 8.08f), Vector3.forward), new(C(14, 4), V(14.08f, 1.5f, 4.4f), Vector3.right),
                    new(C(1, 7, 1), V(1.4f, 1.5f, 7.92f, 1), Vector3.back), new(C(16, 6, 1), V(16.4f, 1.5f, 6.08f, 1), Vector3.forward), new(C(1, 8, 1), V(1.5f, 1.5f, 8.08f, 1), Vector3.forward), new(C(10, 4, 1), V(10.08f, 1.5f, 4.4f, 1), Vector3.right), new(new Cell(36, 24), new Vector3(36.08f, 1.5f, 24.4f), Vector3.right),
                },
                Hides = new HideSpec[] { new(C(0, 1), "behind the filing cabinets"), new(C(0, 11, 1), "behind the ward screen"), new(C(7, 11), "linen cupboard"), new(new Cell(42, 19), "behind the ambulance"), new(new Cell(5, 33), "in the garden shelter") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = new(X0 + 7, Z0 - 1), Hallway = C(6, 3), GraveSide = new(24, 33),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(37, 24), new Cell(38, 24) }, new Vector3(38.0f, .05f, 24.5f), 90, 'W', "between the slabs in the mortuary", "mortuary"),
                    new(new[] { C(18, 1, 1), C(18, 2, 1) }, V(18.4f, 0, 2f, 1), 0, 'T', "behind the last screen in the long ward", "stairs"),
                },
                Caches = new CacheSpec[]
                {
                    new("Dispensary strongbox", "treasure_chest", C(10, 1), V(10.55f, 0, 1.4f), 90, "in the dispensary"), new("Linen chest", "treasure_chest", C(0, 1, 1), V(.55f, 0, 1.4f, 1), 90, "in the nurses' sitting room"),
                    new("Army crate", "wooden_military_crate", new Cell(41, 18), new Vector3(41.5f, .05f, 18.6f), 180, "in the mortuary"), new("Patient's suitcase", "vintage_suitcase", C(18, 11, 1), V(18.4f, 0, 11.4f, 1), 225, "in the night ward"),
                },
                Remains = new Cell[] { new(6, 24), new(28, 33), new(40, 31), new(8, 12) }, HauntRooms = new[] { C(3, 9, 1), C(13, 9, 1), C(14, 3, 1), C(3, 3, 1) }, Haunts = new[] { C(6, 6), C(3, 9), C(12, 6), C(6, 3), C(14, 6), C(7, 6, 1) },
                LairHint = "in the mortuary", Nests = new[] { ('M', 1), ('O', 1), ('G', 1) }, Wet = new[] { 'U', 'K' }, Stained = new[] { 'D', 'K' }, HostLair = 'M', TrailFrom = C(8, 10), TrailTo = new[] { 'L', 'U', 'D', 'H' }, TrailDoor = "laundry door", HardFloors = "KUBHWLDSENMOGT",
                Gravel = new[] { new Site.Patch(16, 2.6f, 42, 13, .8f, .8f), new Site.Patch(32, 8, 42, 27, .8f, .7f), new Site.Patch(19.6f, 27, 21.4f, 32, 1, .5f) }, Mud = new[] { new Site.Patch(4, 30, 16, 36, .4f, .4f) },
                Trod = new[] { Rect.MinMaxRect(16, -99, 42, 13), Rect.MinMaxRect(17, -99, 199, 8), Rect.MinMaxRect(32, 8, 42, 27) }, Firs = .06f,
                Clear = new[] { Rect.MinMaxRect(8, 0, 43, 14), Rect.MinMaxRect(8, 8, 44, 32), Rect.MinMaxRect(1.5f, 27, 32, 38) },
                Story = new SiteStory
                {
                    Title = "County Hospital, the east wing", Man = ("Leonard {0}", "Leonard {0}, 55, night porter. The only one who still has the keys to the closed wing."), Woman = ("Agnes {0}", "Sister Agnes {0}, 43, was the last to run the ward. She comes back to check the windows."),
                    Widow = "Sister Agnes {0}, 43. Her husband died on this ward in March. She has asked the county for help.", Guest = ("Julian Crewe", "Dr. Julian Crewe, a locum. Matron {0} signed him on for nights. Nobody has met his referees."),
                    Nobody = "The east wing was closed in the spring. Its call bells ring at the main desk every night.", Unlatched = "The entrance lamp is on and the doors are off the chain. In the lobby the visitors' book lies open at today's date.", Mind = "Sign the book. And keep out of the mortuary, it's locked for a reason.",
                    Small = new[] { "Mind the floor, it was polished for forty years.", "There's tea in the sitting room upstairs.", "Eleven beds in the long ward. I still count them.", "You'll tell me what you find? Whatever it is?", "It's always worse on the night shift.", "They'll pull it down in the spring, and good riddance." },
                    WolfTells = new[] { "Nothing in the mortuary for you. Nothing at all.", "Full moon on Friday. We always had extra staff on for that.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "The kitchen lost a side of beef through a barred window. The bars were bent.", "A stray dog was found by the ambulance yard. Half of one.", "The ambulance crew will not use the yard after dark. They heard it breathing.", "A trolley was found on its side with four grooves through the steel." },
                        [EntityKind.Vampire] = new[] { "The blood bank count has been short every week since September.", "The new doctor has never been seen at breakfast, or at any other meal.", "Four patients on the floor below, anaemic, and none of them admitted for it.", "The new doctor had the mirrors taken out of the washroom." },
                        [EntityKind.Possession] = new[] { "Night staff hear a sermon through the wall of a locked ward.", "All eleven beds were found turned to face the door.", "The chaplain went up once. He has asked for a transfer.", "Somebody has been scratching the plaster behind the isolation beds." },
                        [EntityKind.Revenant] = new[] { "A drawer in the mortuary was found open from the inside.", "Earth on the clean corridor, in the shape of bare feet.", "A widow saw her husband at the end of the garden. He was signed out in March.", "Something heavy walks the grounds at night and does not answer when called." },
                        [EntityKind.Ghost] = new[] { "Bed nine rings. The wiring was taken out of bed nine.", "A girl in an old-fashioned nightdress at an upper window. That ward is empty.", "The lift that was removed in 1950 is heard arriving.", "The chart on an empty bed fills itself in: 14 March 1931." },
                    },
                },
            };
        }
    }
}

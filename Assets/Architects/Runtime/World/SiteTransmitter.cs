using System.Collections.Generic;
using Architects.Tactics;
using UnityEngine;
using static Architects.World.Layout;

namespace Architects.World
{
    public static partial class Sites
    {
        /// <summary>The Pine Ridge mast: a low concrete transmitter station in the woods, a keeper's cabin, a fuel store, the tuning hut inside the mast compound, and the cable tunnel that joins them.</summary>
        static Site BuildTransmitter()
        {
            const int X0 = 16, Z0 = 14; Cell C(int x, int z, int l = 0) => new(X0 + x, Z0 + z, l); Vector3 V(float x, float y, float z, int l = 0) => new(X0 + x, y + Height(l) * Storey + .3f, Z0 + z);
            return new Site
            {
                Key = "Transmitter", Place = "transmitter station", Noun = "station", HX = X0, HZ = Z0,
                // T transmitter hall, C control room, G generator room, H corridor and lobby, S office, K mess
                Ground = Site.Plan(17, 10, ('S', 0, 0, 6, 4), ('H', 6, 0, 4, 4), ('K', 10, 0, 7, 4), ('H', 0, 4, 17, 1), ('T', 0, 5, 9, 5), ('C', 9, 5, 4, 5), ('G', 13, 5, 4, 5)),
                // c cable vault, b battery room, q the cable tunnel, j junction room under the tuning hut
                BX = 14, BZ = 19, Cellar = Site.Plan(20, 15, ('b', 6, 0, 5, 5), ('c', 11, 0, 5, 5), ('q', 13, 5, 1, 9), ('q', 7, 9, 6, 1), ('q', 13, 13, 3, 1), ('s', 2, 9, 5, 1), ('j', 16, 11, 4, 4)),
                Stairs = new[] { new StairSpec("culvert steps", new Cell(21, 28, 2), -1, 0, new Cell(15, 28)) }, Ladders = new[] { ("floor hatch", C(11, 8), C(11, 8, 2)), ("tuning hut shaft", new Cell(32, 32), new Cell(32, 32, 2)) },
                Sheds = new[] { new ShedSpec('W', new(30, 30, 5, 4), 1.2f, true, true), new ShedSpec('Q', new(4, 25, 7, 6), 2.4f), new ShedSpec('F', new(37, 15, 5, 6), 1.4f, false) }, Porch = new(X0 + 6, Z0 - 2, 4, 2), StepsFrom = X0 + 7, StepsTo = X0 + 8, PorchRail = false, Plot = new(20, 27, 17, 12), PlotName = "mast compound", Extraction = new(19, 2, 11, 6),
                Names = new() { ['T'] = "transmitter hall", ['C'] = "control room", ['G'] = "generator room", ['H'] = "corridor", ['S'] = "engineer's office", ['K'] = "mess room", ['W'] = "tuning hut", ['Q'] = "keeper's cabin", ['F'] = "fuel store", ['P'] = "station steps", ['R'] = "forest road", ['c'] = "cable vault", ['b'] = "battery room", ['q'] = "cable tunnel", ['j'] = "junction room", ['s'] = "steps" },
                Outside = c => c.Z >= 40 ? "north woods" : c.X < 14 ? c.Z > 23 ? "cabin clearing" : "west woods" : c.X > 34 ? "fuel yard" : c.Z > 24 ? "service path" : "station yard",
                Arches = new (int, int, int, int)[0],
                Fence = (x, z, dir) =>
                {
                    if (dir == 0 && z >= 27 && z < 39 && (x == 19 || x == 36)) return !(x == 19 && z is 33 or 34) && !(x == 36 && z == 29);
                    if (dir == 1 && x >= 20 && x < 37 && (z == 26 || z == 38)) return !(z == 26 && x is 24 or 25) && !(z == 38 && x == 31);
                    return false;
                },
                Doors = new DoorSpec[]
                {
                    new("station door", C(7, 0), 0, -1), new("office door", C(5, 2), 1, 0, true), new("mess door", C(9, 2), 1, 0), new("hall doors", C(4, 4), 0, 1), new("control room door", C(10, 4), 0, 1, true), new("generator room door", C(15, 4), 0, 1), new("patch door", C(8, 8), 1, 0), new("plant door", C(12, 7), 1, 0),
                    new("west door", C(0, 4), -1, 0), new("loading door", C(16, 7), 1, 0), new("equipment door", C(3, 9), 0, 1), new("mess passage", C(13, 3), 0, 1, true), new("office passage", C(1, 3), 0, 1),
                    new("hut door", new Cell(30, 31), -1, 0, true), new("cabin door", new Cell(10, 27), 1, 0), new("cabin back door", new Cell(7, 30), 0, 1), new("fuel store gate", new Cell(38, 15), 0, -1, false, true), new("fuel store gate", new Cell(39, 15), 0, -1, false, true), new("fuel store door", new Cell(37, 19), -1, 0),
                    new("battery room door", new Cell(24, 21, 2), 1, 0), new("tunnel door", new Cell(27, 23, 2), 0, 1), new("junction door", new Cell(29, 32, 2), 1, 0, true),
                },
                Windows = new WindowSpec[]
                {
                    new(C(1, 0), 0, -1), new(C(3, 0), 0, -1), new(C(12, 0), 0, -1), new(C(14, 0), 0, -1), new(C(16, 2), 1, 0), new(C(0, 2), -1, 0), new(C(1, 9), 0, 1), new(C(6, 9), 0, 1), new(C(10, 9), 0, 1), new(C(0, 7), -1, 0, true), new(C(15, 9), 0, 1),
                    new(new Cell(4, 28), -1, 0), new(new Cell(6, 25), 0, -1), new(new Cell(34, 31), 1, 0),
                },
                Lamps = new LampSpec[]
                {
                    new("door lamp", Fixture.Wall, C(8, -1), V(8.6f, 1.95f, -.12f), C(6, 0), 5f, true, true), new("lobby light", Fixture.Pendant, C(8, 2), V(8f, 2.6f, 2.2f), C(8, 0), 4.6f, true), new("corridor light", Fixture.Bulb, C(3, 4), V(3.5f, 2.6f, 4.5f), C(6, 4), 5f, false), new("far corridor light", Fixture.Bulb, C(13, 4), V(13.5f, 2.6f, 4.5f), C(11, 4), 5f, true),
                    new("hall lights", Fixture.Industrial, C(4, 7), V(4.5f, 2.85f, 7.5f), C(5, 5), 5.6f, false), new("control room light", Fixture.Pendant, C(11, 7), V(11f, 2.6f, 7.2f), C(10, 5), 4.8f, true), new("generator room lamp", Fixture.Industrial, C(14, 7), V(14.8f, 2.85f, 7.4f), C(15, 5), 5.2f, false), new("office lamp", Fixture.DeskLamp, C(2, 1), V(1.7f, .79f, 1.6f), C(5, 2), 4.4f, false), new("mess light", Fixture.Pendant, C(13, 1), V(13.4f, 2.6f, 1.9f), C(10, 2), 5.2f, true),
                    new("cabin lamp", Fixture.TableLamp, new Cell(5, 28), new Vector3(4.6f, .72f, 28.6f), new Cell(10, 28), 4.6f, true), new("hut lamp", Fixture.Bulb, new Cell(32, 31), new Vector3(32.4f, 2.6f, 31.6f), new Cell(30, 31), 4.4f, false), new("compound floodlight", Fixture.Wall, new Cell(32, 29), new Vector3(32.5f, 2.5f, 29.88f), new Cell(30, 30), 6.5f, false, true), new("fuel store lamp", Fixture.Industrial, new Cell(39, 18), new Vector3(39.5f, 3f, 18f), new Cell(37, 19), 5f, false),
                    new("vault bulb", Fixture.Bulb, new Cell(27, 21, 2), new Vector3(27.5f, -.1f, 21.4f), new Cell(27, 22, 2), 4.6f, false), new("tunnel bulb", Fixture.Bulb, new Cell(27, 28, 2), new Vector3(27.5f, -.1f, 28.5f), new Cell(27, 24, 2), 4.4f, true),
                },
                KeepsakeSlots = new Slot[]
                {
                    new(C(2, 1), V(1.3f, .79f, 1.2f), 200, "on the engineer's desk"), new(C(13, 1), V(13.4f, .8f, 1.7f), 180, "on the mess table"), new(C(16, 3), V(16.4f, .91f, 3.2f), 260, "on the mess counter"), new(C(11, 9), V(11.7f, .8f, 9.4f), 180, "on the log table in the control room"), new(C(8, 6), V(8.4f, .62f, 6.4f), 200, "on a crate in the transmitter hall"), new(C(13, 9), V(13.6f, .9f, 9.5f), 160, "on the generator bench"),
                    new(new Cell(5, 26), new Vector3(5.4f, .8f, 26.4f), 90, "on the keeper's table"), new(new Cell(4, 28), new Vector3(4.5f, .72f, 28.2f), 90, "by the keeper's bed"), new(new Cell(34, 33), new Vector3(34.4f, .9f, 33.4f), 210, "on the tuning hut bench"), new(new Cell(41, 20), new Vector3(41.3f, .75f, 20.4f), 220, "on a crate in the fuel store"), new(new Cell(22, 19, 2), new Vector3(22.3f, -1.75f, 19.5f), 10, "on the battery rack"),
                },
                SigilSpots = new WallMark[]
                {
                    new(C(6, 3), V(6.08f, 1.5f, 3.4f), Vector3.right), new(C(8, 4), V(8.5f, 1.5f, 4.92f), Vector3.back), new(C(0, 5), V(.6f, 1.5f, 5.08f), Vector3.forward), new(C(9, 6), V(9.08f, 1.5f, 6.4f), Vector3.right), new(C(10, 3), V(10.08f, 1.5f, 3.4f), Vector3.right), new(C(13, 6), V(13.08f, 1.5f, 6.4f), Vector3.right), new(C(5, 0), V(5.4f, 1.5f, .08f), Vector3.forward), new(C(12, 9), V(12.92f, 1.5f, 9.2f), Vector3.left),
                    new(new Cell(4, 29), new Vector3(4.08f, 1.5f, 29.8f), Vector3.right), new(new Cell(27, 26, 2), new Vector3(27.08f, -1.2f, 26.4f), Vector3.right), new(new Cell(25, 20, 2), new Vector3(25.08f, -1.2f, 20.4f), Vector3.right),
                },
                Hides = new HideSpec[] { new(C(0, 9), "behind the transmitter bays"), new(C(16, 9), "behind the generator"), new(new Cell(9, 30), "in the cabin wardrobe"), new(new Cell(41, 16), "among the drums"), new(new Cell(33, 30), "behind the coils"), new(new Cell(20, 22, 2), "behind the batteries") },
                Starts = new Cell[] { new(21, 6), new(23, 6), new(22, 7), new(24, 7) }, Doorstep = C(7, -1), Hallway = C(7, 2), GraveSide = new(12, 35),
                CoffinSites = new CoffinSpec[]
                {
                    new(new[] { new Cell(20, 20, 2), new Cell(20, 21, 2) }, new Vector3(20.5f, -2.7f, 21f), 0, 'b', "behind the batteries under the station", "tunnel"), new(new[] { new Cell(40, 18), new Cell(41, 18) }, new Vector3(41.0f, .05f, 18.5f), 90, 'F', "behind the drums in the fuel store", "fuel store"),
                },
                Caches = new CacheSpec[]
                {
                    new("Engineer's strongbox", "treasure_chest", C(0, 3), V(.5f, 0, 3.4f), 135, "in the engineer's office"), new("Army crate", "wooden_military_crate", new Cell(37, 16), new Vector3(37.6f, .05f, 16.4f), 90, "in the fuel store"), new("Keeper's trunk", "treasure_chest", new Cell(9, 25), new Vector3(9.4f, .05f, 25.6f), 0, "in the keeper's cabin"), new("Old suitcase", "vintage_suitcase", C(16, 0), V(16.4f, 0, .6f), 315, "in the mess room"),
                },
                Remains = new Cell[] { new(8, 18), new(12, 38), new(40, 26), new(28, 40) }, HauntRooms = new[] { C(4, 7), C(11, 7), C(13, 2), C(3, 2) }, Haunts = new[] { C(7, 2), C(13, 2), C(10, 7), C(3, 4), C(4, 5), C(3, 1) },
                Lairs = new[] { ('W', 0, "in the tuning hut"), ('F', 0, "in the fuel store"), ('Q', 0, "in the keeper's cabin") }, Nests = new[] { ('b', 2), ('G', 0), ('S', 0) }, Wet = new[] { 'K', 'G' }, Stained = new[] { 'K', 'T' }, HostLair = 'C', TrailFrom = C(3, 8), TrailTo = new[] { 'H', 'C', 'K', 'S' }, TrailDoor = "equipment door", HardFloors = "TCGHKSWFcbqj",
                MayBeShut = new[] { "west door", "loading door", "equipment door", "patch door" }, Fuse = new(C(16, 5), V(16.92f, 1.4f, 5.6f), Vector3.left),
                Approaches = new (string, Cell[])[] { ("up the service path from the west", new Cell[] { new(4, 19), new(5, 20), new(3, 20), new(6, 19) }), ("over the ridge, behind the mast", new Cell[] { new(30, 40), new(32, 40), new(31, 39), new(33, 39) }) },
                Gravel = new[] { new Site.Patch(17, 2.6f, 42, 11.6f, .8f, .8f), new Site.Patch(35, 9, 42, 15, 1, .6f), new Site.Patch(23.4f, 24, 26.4f, 33, .8f, .5f), new Site.Patch(27, 28, 30, 33, .8f, .5f) }, Mud = new[] { new Site.Patch(10, 26, 24, 28.4f, 1.2f, .7f), new Site.Patch(2, 18.4f, 16, 20.2f, 1.2f, .7f), new Site.Patch(33.4f, 21, 35.4f, 30, 1, .6f), new Site.Patch(28, 38, 35, 40.4f, 1, .6f) },
                Trod = new[] { Rect.MinMaxRect(17, -99, 43, 11.6f), Rect.MinMaxRect(23.4f, 24, 26.4f, 33), Rect.MinMaxRect(35, 8, 42, 15) }, Firs = .3f,
                Clear = new[] { Rect.MinMaxRect(15, 0, 43, 12), Rect.MinMaxRect(14, 11, 35, 27), Rect.MinMaxRect(19, 26, 38, 40), Rect.MinMaxRect(34, 11, 44, 23), Rect.MinMaxRect(1.5f, 23, 14, 33), Rect.MinMaxRect(1.5f, 18, 15, 21), Rect.MinMaxRect(9, 33, 15, 38), Rect.MinMaxRect(33, 22, 36, 28), Rect.MinMaxRect(27, 38, 36, 41), Rect.MinMaxRect(8, 20, 12, 25) },
                Story = new SiteStory
                {
                    Title = "The Pine Ridge Transmitter", Man = ("Harlan {0}", "Harlan {0}, 48, keeps the Pine Ridge station on his own. He has not come down to the village in a month."), Woman = ("Vera {0}", "Vera {0}, 37, engineer in charge at Pine Ridge. Her relief never arrived, and she never asked for another."),
                    Widow = "Vera {0}, 37. Her husband fell from the mast in March. She still runs the night shift.", Guest = ("Anton Greve", "Mr. Anton Greve, sent by the owners to inspect the station. The owners do not remember sending him."),
                    Nobody = "The station stopped answering on Tuesday. The carrier is still on the air, and nobody is sending it.", Unlatched = "The door is unlocked and the valves are warm. A cup of coffee on the control desk has a skin on it.", Mind = "Mind the cables. And stay out of the tuning hut while she's live.",
                    Small = new[] { "You get used to the hum. Then you miss it.", "Nobody comes up here after the first snow.", "Coffee's in the mess, if you can call it that.", "The needle jumps at twenty past two. Every night.", "Can you hear the wires? They sing when it's about to turn.", "It's four miles to the next light." },
                    WolfTells = new[] { "Keep out of the hut. There's twenty kilovolts in there. And other things.", "Full moon on Friday. The mast throws a shadow right across the woods.", "I run hot. Always have." },
                    Witness = new()
                    {
                        [EntityKind.Werewolf] = new[] { "A lineman found the compound fence torn open from the outside, with grey hair on the wire.", "Two deer under the mast, or most of them.", "Something ran beside the service truck for half a mile, on two legs and then on four.", "The guard dog slipped its chain in August and has not been seen since." },
                        [EntityKind.Vampire] = new[] { "The inspector does his rounds at night and is never seen to eat.", "Two of the relief crew were sent home, pale and unable to say why.", "A long crate went up on the September supply truck. It is not on any manifest.", "The blinds in the station have not been opened since the spring." },
                        [EntityKind.Possession] = new[] { "The night log is written in a hand nobody knows, in a language nobody reads.", "The operator read out the same name for six hours on an open channel.", "The company doctor drove up twice and came back without a word.", "All the dials in the hall were found turned to the same figure." },
                        [EntityKind.Revenant] = new[] { "They buried the rigger in March. Drivers have seen him on the service path since.", "Wet clay on the station steps every morning, swept off every evening.", "Something heavy walks round the compound at night and does not answer the horn.", "The west door is scratched at shoulder height, as if by someone standing." },
                        [EntityKind.Ghost] = new[] { "A child's voice counts under the carrier, eleven, always eleven.", "A girl in an old-fashioned dress in the control room window, when the station was locked.", "The doors along the corridor close one after another, always in the same order.", "The date 14 March 1931 is written over and over on the back of the weather charts." },
                        [EntityKind.Shapeshifter] = new[] { "The operator signed the log for a shift he spent in the county jail.", "Two linemen gave the inspector a lift. He was already here when they arrived.", "The occupant reads out his own name from a card.", "Something like a face was found behind the lockers, folded." },
                        [EntityKind.Banshee] = new[] { "A woman's voice under the carrier, on every frequency at once, and once with the carrier off.", "Four valves and eleven panes in one night, all of them burst outward.", "The relief crew asked to be moved after the third funeral.", "Dead birds in a ring round the mast. The rigger swears it was not the voltage." },
                        [EntityKind.Shadow] = new[] { "The hall lamps draw their full current and give no light.", "The mast light was out for an hour. The driver says something was standing in front of it.", "The night man keeps a torch in each hand and will not say why.", "One shadow too many on the west wall of the station, at noon." },
                    },
                },
            };
        }
    }
}

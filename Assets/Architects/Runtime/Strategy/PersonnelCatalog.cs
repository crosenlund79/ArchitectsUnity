using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>
    /// Who the investigators are apart from their profession, and everything that is said about how they get on. The numbers that make bonds grow are here too, all provisional.
    /// In every line {a} and {b} are first names; {a.he}, {a.him} and {a.his} follow the person.
    /// </summary>
    public static class PersonnelCatalog
    {
        // ---- numbers -----------------------------------------------------------------------------------------

        /// <summary>Nobody at the station is younger than this, and nobody is courted across more years than <see cref="MaxYears"/>.</summary>
        public const int Adult = 21, MaxYears = 15;
        public const int FriendWarmth = 16, FriendDays = 9, CloseWarmth = 38, CloseDays = 14, CourtWarmth = 42, CourtDays = 7, CoupleWarmth = 52, CoupleDays = 18, HomeDays = 30, MourningDays = 90;
        /// <summary>Working side by side makes colleagues, never friends by itself.</summary>
        public const int ShiftCap = 14, EveningCap = 60; public const int NightWarmth = 4, HardNightWarmth = 3, RescueWarmth = 12, ReviveWarmth = 8;
        public const int PractisedDays = 12, TaughtNights = 5, TalkEvery = 3, TalkSpread = 3, LongBed = 6, ApartDays = 7;
        /// <summary>Days somebody carries a loss, by how close the dead were.</summary>
        public static int Grief(BondStage s) => s switch { BondStage.Couple => 30, BondStage.Courting => 24, BondStage.Close => 16, BondStage.Friend => 10, _ => 1 };
        public const int Shaken = 3, BurdenUnrest = 2, EaseOnLeave = 3;

        // ---- the written cast --------------------------------------------------------------------------------

        public sealed record Particulars(int Id, int Born, string From, string Background, string Manner, string Away, string Keeps, Trait Traits, Strength Strength, Leaning Leaning);
        public static readonly Particulars[] Cast =
        {
            new(0, 1924, "Millhaven", "Eldest of five. Paid for medical school with night shifts at the cannery and was the first woman the county let near an operating table. She resigned in 1958 over a death certificate she had been asked to correct.", "Says a thing once. Expects it to have been heard.", "Plays patience, badly, and will not be helped.", "Her father's stopwatch", Trait.Plain | Trait.Orderly | Trait.Sceptic, Strength.SteadyHands, Leaning.Men),
            new(1, 1906, "The hill estates, by way of Pécs", "Came over in 1929 with one suitcase and a dog. Kept the game on the Harrow estate for thirty years, until something began keeping it for him.", "Slow to answer. The answer is usually the right one.", "Out on the ridge before light, whatever the weather.", "A boxwood whistle", Trait.Private | Trait.Outdoors | Trait.Tender, Strength.Hardy, Leaning.Women),
            new(2, 1930, "Lagos and Liverpool", "A ship's wireless officer at nineteen and a studio engineer at twenty-five. He left the broadcasting service the week he recorded somebody answering a programme that had not gone out yet.", "Talks to valves. Apologises to them, too.", "Up until three with a soldering iron and the dance bands from Havana.", "A brass Morse key", Trait.Restless | Trait.Wry | Trait.Bookish, Strength.NightOwl, Leaning.Women),
            new(3, 1897, "Uppsala, then the county archive", "Forty years among other people's papers. A widower since 1951. He began reading the sealed boxes to pass the evenings, and then to answer them.", "Exact and courteous, and never in a hurry.", "Writes a letter to his wife every Sunday. Nobody asks where he posts it.", "Ingrid's reading glass", Trait.Private | Trait.Orderly | Trait.Bookish, Strength.PatientReader, Leaning.Nobody),
            new(4, 1918, "Ashford Mills", "Twenty years with the county police, eleven of them as the only woman on the detective floor. Closed the Lindqvist case, and has never believed the answer.", "Lets a silence run until somebody else fills it.", "Bakes when she cannot sleep. The station eats well after a bad week.", "Her old warrant card", Trait.Plain | Trait.Wry | Trait.Tender, Strength.GoodEar, Leaning.Men),
            new(5, 1930, "Santa Fe, and most places since", "Spent her twenties on buses with a tape recorder, collecting stories from people who lowered their voices to tell them. Eighty reels, and the last six she plays to no one.", "Asks one question more than is comfortable.", "Walks for hours. Comes back with a story, or somebody's cat.", "A reel marked \"do not play\"", Trait.Restless | Trait.Outdoors | Trait.Bookish, Strength.GoodCompany, Leaning.Men),
            new(6, 1929, "Port Clement", "Pathologist to three counties before she was thirty. She keeps a list of the causes of death she was not allowed to write down.", "Calm to the point of rudeness. It is not rudeness.", "Swims at the reservoir until the ice comes.", "A list in a locked tin", Trait.Private | Trait.Sceptic | Trait.Orderly, Strength.Unshaken, Leaning.Women),
            new(7, 1926, "Kumasi, London, the Courier", "Fourteen years on the night desk, where the strange calls come in. She printed one of them once. The paper pulped the edition.", "Friendly, fast, and already writing it down.", "The late picture house, then an argument about the ending.", "A press card, expired", Trait.Plain | Trait.Restless | Trait.Wry, Strength.GoodEar, Leaning.Men),
            new(8, 1925, "Hart's Farm, Pine Ridge", "Third generation of vets. Has been kicked by everything with hooves, and once by something without.", "Gentle hands, dreadful language.", "Has a way of coming home with animals nobody else would take.", "A hoof pick worn smooth", Trait.Plain | Trait.Outdoors | Trait.Tender, Strength.Hardy, Leaning.Women),
            new(9, 1929, "St. Brendan's", "Ordained at twenty-five. At thirty-one he went down into a cellar to comfort a dying man, and came up having heard the man's confession from something else.", "Listens as if it were still his work.", "Mends the clocks in the station, one by one. They agree with each other now.", "A stole, folded very small", Trait.Devout | Trait.Tender | Trait.Bookish, Strength.GoodCompany, Leaning.Men),
            new(10, 1928, "Nowhere in particular", "Finds people for money. In 1960 he found one who had been dead a month and was still running. He gave the money back.", "Jokes first. Counts the exits while you laugh.", "Pool halls, all-night diners, the front seat of his car.", "A motel key from another state", Trait.Restless | Trait.Sceptic | Trait.Wry, Strength.Unshaken, Leaning.Either),
            new(11, 1902, "Jena, then the observatory", "Ground lenses for thirty years. Asked to destroy a set of plates in 1957, he resigned instead, and will not say what was on them.", "Precise, stubborn, kind to apprentices.", "Chess by post with a man in Reykjavik. They are on their fourth game since the war.", "A lens with a flaw in it", Trait.Orderly | Trait.Sceptic | Trait.Private, Strength.CleverHands, Leaning.Women),
        };
        /// <summary>Pieces that a later recruit's file is put together from.</summary>
        public static readonly string[] Towns = { "Ashford Mills", "Millhaven", "Pine Ridge", "Port Clement", "Harrow Cross", "Lower Tarn", "the coast", "two counties over" };
        public static readonly string[] Pasts = { "Answered the county's advertisement in person, on foot, in the rain.", "Saw something on the Pine Ridge road in 1959 and has been looking for somebody to tell since.", "Lost a brother to a house that everybody agrees is empty.", "Was the only one of a night shift to come to work the next morning.", "Has read every line the Courier printed about us, and corrected some of it.", "Was asked to forget something, and found it could not be done." };
        public static readonly string[] Manners = { "Quiet at first. It wears off.", "Asks permission of doors before opening them.", "Laughs at the wrong moment, and means well.", "Writes everything down twice.", "Never sits with a back to a window.", "Will carry the heavy end without being asked." };
        public static readonly string[] Pastimes = { "Mends other people's shoes.", "Sings, when the building seems empty.", "Reads railway timetables for pleasure.", "Plays the piano in the hall. It wants tuning.", "Grows tomatoes on the hose tower.", "Goes to every football match and watches the crowd." };
        public static readonly string[] Keepsakes = { "A cigarette case, dented", "A brother's wristwatch", "Half a photograph", "A pocket hymnal", "A lucky dollar", "A child's marble" };
        public static readonly Strength[] LaterStrengths = { Strength.SteadyHands, Strength.Hardy, Strength.NightOwl, Strength.PatientReader, Strength.Unshaken, Strength.GoodCompany, Strength.CleverHands };

        public static (string name, string help) Of(Strength s) => s switch
        {
            Strength.SteadyHands => ("Steady hands", "Everybody else in an infirmary bed heals faster."), Strength.Hardy => ("Hardy", "Wounds close sooner."), Strength.NightOwl => ("Night owl", "Gets more out of a day at the receivers."),
            Strength.PatientReader => ("Patient reader", "Reads recordings faster."), Strength.GoodEar => ("A good ear", "One more preliminary research request for every case."), Strength.Unshaken => ("Unshaken", "Carries a loss, or a bad night, half as long."),
            Strength.GoodCompany => ("Good company", "The others get over things sooner."), Strength.CleverHands => ("Clever hands", "Gets more done in the workshop."), _ => ("", ""),
        };
        static readonly (Trait t, string word)[] Words = { (Trait.Plain, "plain-spoken"), (Trait.Private, "private"), (Trait.Orderly, "orderly"), (Trait.Restless, "restless"), (Trait.Devout, "devout"), (Trait.Sceptic, "sceptical"), (Trait.Wry, "wry"), (Trait.Tender, "tender-hearted"), (Trait.Bookish, "bookish"), (Trait.Outdoors, "an outdoor sort") };
        public static string Temper(Trait t) { var l = Words.Where(w => (t & w.t) != 0).Select(w => w.word).ToList(); if (l.Count == 0) return ""; string s = l.Count == 1 ? l[0] : string.Join(", ", l.Take(l.Count - 1)) + " and " + l[^1]; return char.ToUpperInvariant(s[0]) + s[1..] + "."; }

        // ---- how two people get on ---------------------------------------------------------------------------

        static readonly (Trait a, Trait b, string quarrel)[] Clashes =
        {
            (Trait.Plain, Trait.Private, "{a} said it in front of everybody. {b} would rather it had not been said at all."), (Trait.Orderly, Trait.Restless, "{b} left the bench as {b.he} found it, which is not how {a} left it."), (Trait.Devout, Trait.Sceptic, "{b} made a remark about prayers. {a} has not forgotten it."),
        };
        /// <summary>The quarrel two temperaments are made for, told with the right one first, or null.</summary>
        public static string Quarrel(Agent x, Agent y)
        {
            foreach (var (p, q, text) in Clashes) if ((x.Traits & p) != 0 && (y.Traits & q) != 0) return Say(text, x, y); else if ((y.Traits & p) != 0 && (x.Traits & q) != 0) return Say(text, y, x); return null;
        }
        /// <summary>How easily they take to each other: what they share, less what grates. -2 to 3.</summary>
        public static int Affinity(Agent x, Agent y)
        {
            int n = 0; foreach (var (t, _) in Words) if ((x.Traits & y.Traits & t) != 0) n++; foreach (var (p, q, _) in Clashes) if ((x.Traits & p) != 0 && (y.Traits & q) != 0 || (y.Traits & p) != 0 && (x.Traits & q) != 0) n--; return n < -2 ? -2 : n > 3 ? 3 : n;
        }
        static bool Drawn(Agent x, Agent y) => x.Leaning == Leaning.Either || x.Leaning == (y.Female ? Leaning.Women : Leaning.Men);
        /// <summary>Two adults, of an age, each of whom could care for somebody like the other.</summary>
        public static bool Suited(Agent x, Agent y, int year) => year - x.Born >= Adult && year - y.Born >= Adult && System.Math.Abs(x.Born - y.Born) <= MaxYears && Drawn(x, y) && Drawn(y, x);

        // ---- what is noticed ---------------------------------------------------------------------------------

        public static string Say(string t, Agent a, Agent b = null)
        {
            t = Fill(t, "a", a); return b == null ? t : Fill(t, "b", b);
        }
        static string Fill(string t, string k, Agent a) => t.Replace($"{{{k}}}", a.First).Replace($"{{{k}.he}}", a.Female ? "she" : "he").Replace($"{{{k}.him}}", a.Female ? "her" : "him").Replace($"{{{k}.his}}", a.Female ? "her" : "his");

        public static readonly string[] AsColleagues =
        {
            "{a} and {b} argued about the kettle, politely, for a quarter of an hour.", "{a} asked {b} how {b.he} takes {b.his} coffee, and wrote it on the wall by the stove.", "{b} held the ladder while {a} looked for the leak over the engine bay. They did not find it.",
            "{a} lent {b} a pencil. It has not come back.", "{b} asked {a} what brought {a.him} here. {a} gave the short answer.", "{a} and {b} did the washing up without a word, and seemed content with that.",
        };
        public static readonly string[] AsFriends =
        {
            "{a} saved {b} the last of the pie and denied it.", "{a} and {b} have a running game of cribbage. Nobody else is allowed to touch the board.", "{b} was heard laughing in the garage. {a} looked innocent.", "{a} and {b} walked down to the diner and came back an hour late.",
            "{a} has started a sentence and {b} has finished it. Both looked surprised.", "{b} fell asleep over a file. {a} turned the lamp down.", "{a} taught {b} to drive the van backwards. The gatepost will be replaced.",
        };
        public static readonly string[] AsClose =
        {
            "{a} told {b} something on the back step last night. They came in quieter than they went out.", "{b} has a bad dream now and then. {a} has got into the way of being awake.", "{a} and {b} sat in the van with the engine off and listened to the rain until it stopped.",
            "{b} asked for {a} first when the telephone rang at two.", "{a} keeps {b}'s spare key. It is on the same ring as {a.his} own.", "They have stopped thanking each other, {a} and {b}. It seems to have become unnecessary.",
        };
        public static readonly string[] AsCourting =
        {
            "{a} has bought a new shirt collar. {b} noticed before anybody else.", "{a} and {b} are seen together rather more than the work explains.", "{b} left a note in {a}'s coat pocket. {a} read it twice, by the window.", "{a} asked for the same evening off as {b}, and could give no reason.",
            "Somebody has been playing records upstairs. There were two cups on the piano, and {a} and {b} both went red.",
        };
        public static readonly string[] AsCouple =
        {
            "{a} waits up when {b} is out. The lamp in the watch room gives it away.", "{b} cut {a}'s hair in the kitchen. It is not quite straight, and {a} will not hear a word about it.", "{a} and {b} had the wireless on low and danced, a little, between the desks.",
            "{a} buttoned {b}'s coat to the top before letting {b.him} out into the cold.", "{b} reads aloud in the evenings. {a} says it is for the company, and never misses one.", "{a} and {b} quarrelled about a window and made it up before the kettle boiled.",
        };
        public static readonly string[] AsStrained = { "{a} came in by the yard door. {b} was at the front.", "{a} and {b} spoke through Mrs. Dale at the switchboard, from adjoining rooms.", "{b} has moved {b.his} chair. {a} has not remarked on it.", "{a} said good morning. {b} agreed that it was morning." };
        public static readonly string[] InMourning = { "{a} has not moved {b}'s cup from the shelf. Nobody has asked {a.him} to.", "{a} set out one place too many at supper.", "{a} still leaves room on the bench for {b}.", "The lamp in the chapel of rest was on again last night. It was {a}." };
        public static IReadOnlyList<string> Lines(BondStage s) => s switch { BondStage.Couple => AsCouple, BondStage.Courting => AsCourting, BondStage.Close => AsClose, BondStage.Friend => AsFriends, _ => AsColleagues };
        public static readonly string[] BondNames = { "Colleagues", "Friends", "Close friends", "Walking out together", "A couple" };

        /// <summary>Said over the radio, or under the breath, when something happens to somebody who matters. Words only.</summary>
        public static string InTheField(BondStage s, string what, Agent a, Agent b) => (what, s) switch
        {
            ("taken", BondStage.Courting or BondStage.Couple) => Say("{a} shouts {b}'s name. Not the surname.", a, b), ("taken", _) => Say("{a}: \"It's got {b}. We are not leaving without {b.him}.\"", a, b),
            ("down", BondStage.Courting or BondStage.Couple) => Say("{a}: \"{b}. Look at me. Keep looking at me.\"", a, b), ("down", _) => Say("{a}: \"Hold on, {b}. I'm coming.\"", a, b),
            ("lost", BondStage.Courting or BondStage.Couple) => Say("{a} does not say anything at all.", a, b), ("lost", _) => Say("{a}: \"No. No, not {b}.\"", a, b),
            ("freed", BondStage.Courting or BondStage.Couple) => Say("{a} has hold of {b}'s sleeve and has not let go of it.", a, b), _ => Say("{a}: \"There you are. Stay close.\"", a, b),
        };
    }
}

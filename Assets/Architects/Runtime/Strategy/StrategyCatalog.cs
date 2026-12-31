using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>
    /// Everything fixed about the campaign: what can be studied and built, who can be hired, how incidents go wrong when nobody comes, and every number worth tuning.
    /// All of it is provisional.
    /// </summary>
    public static class StrategyCatalog
    {
        // ---- numbers -----------------------------------------------------------------------------------------

        public const int SeasonedXp = 4, VeteranXp = 10, MinTeam = 2, MaxTeam = 4;
        public const int MendPerWound = 4, MendInBed = 2, MendOnFeet = 1, WoundsToGround = 2, Beds = 2;
        public const int WorkPerDay = 2, WorkSkilled = 3, LabPlaces = 2, SitePlaces = 3, WorkshopPlaces = 2, ReceiverPlaces = 1;
        public const int PrimeWork = 4, MaxPrimed = 2, RecordingWork = 5, ReadingWork = 4;
        public const int StartFunds = 450, Wage = 12, StipendBase = 90, StipendPerStanding = 22, TripCost = 10, HireCost = 60;
        public const int MaxOpen = 4, StageUnrest = 7; /// <summary>What the tactical game awards for a closed case before the county takes its view.</summary>
        public const int CountyFee = 400; public const float FeeShare = .55f, StageFee = .25f;
        public const int PaceLo = 3, PaceHi = 5, ReportLo = 2, ReportHi = 4;

        // ---- studies -----------------------------------------------------------------------------------------

        /// <summary>One line of research. Exhibits of an established case are the raw material; people and days do the rest.</summary>
        public sealed record Study(string Id, string Name, int Work, Expertise Skill, string Question, string Finding, string Gives) { public EntityKind? Kind { get; init; } public int Exhibits { get; init; } public int Recordings { get; init; } public int Observations { get; init; } public string Needs { get; init; } public string Blueprint { get; init; } /// <summary>About one of the Architects, after so many messages. Nobody at the station knows of these before then.</summary>
            public Patron Patron { get; init; } public int Messages { get; init; } }
        public static string Notes(EntityKind k) => k + "-1"; public static string Method(EntityKind k) => k + "-2";
        public static readonly Study[] Studies = Make().ToArray();
        static IEnumerable<Study> Make()
        {
            (EntityKind k, string name, Expertise e, string q1, string f1, string q2, string f2)[] five =
            {
                (EntityKind.Werewolf, "lycanthropy", Expertise.Naturalist, "The hair is human at the root and wolf at the tip. What sets it off?", "Crowding does. It bears one stranger far better than four, and it bears a slow one better than a quick one. The teams now move accordingly.", "Silver burns the tissue. How much of it is needed, and how fast?", "A thinner jacket on a harder core opens on contact. It has less time to be somewhere else."),
                (EntityKind.Vampire, "the sanguine habit", Expertise.Physician | Expertise.Detective, "The blood in the bottles is weeks old and has not clotted. What is it waiting for?", "It keeps house. Disturb nothing it has arranged and it will go on pretending far longer.", "Ash wood does what steel does not. Is it the wood, or the grain?", "The grain, laid true, and a heavier spring behind it. There is less for it to brush aside."),
                (EntityKind.Possession, "the riding presence", Expertise.Occultist, "The same name on every wall. Whose is it, and why must it keep writing it?", "It writes to remember. Speak to the host, never to the rider, and it is slower to take offence.", "Some verses bite and some do not. What do the good ones share?", "Cadence. The book has been reset with the breath marked, and anyone who reads it reads it better."),
                (EntityKind.Revenant, "the anchored dead", Expertise.Occultist | Expertise.Technician, "The clay on the floor is from a sealed grave. What is it walking toward?", "Not toward us. It walks its old rounds, and a team that keeps off them is noticed later.", "Every anchor hums at the edge of the needle. Can the hum be narrowed?", "With a second coil, yes. The scanner marks a room now and not a wing."),
                (EntityKind.Ghost, "manifestation", Expertise.Technician | Expertise.Occultist, "The needle breathes. Four, nothing, four. What is it breathing in?", "Us. Lamps, talk, footsteps. A quiet team starves it, and it comes out later and weaker.", "Half the plates are blank. What does the silver not see?", "The first tenth of a second. A treated plate and a faster lens catch it whole."),
                (EntityKind.Shapeshifter, "the borrowed likeness", Expertise.Physician | Expertise.Detective, "The skin was taken off from the inside, without a tear. What does it need the whole of it for?", "It copies what looks at it, and it is easily flattered. Nobody stares now, and it goes on being the person it was.", "A coil warms when it is brought near the skin. Is it the skin that hums, or what used to be in it?", "The shape itself. Tuned a little lower, the hoop holds a joint in the middle of changing its mind."),
                (EntityKind.Banshee, "the mourning voice", Expertise.Technician | Expertise.Occultist, "The note in the tumbler does not die away. Who is it sung for?", "For whoever is there. A team that keeps its voices down gives her less to grieve over.", "Two of the same note, half a wave apart, make silence. How near is near enough?", "A second head on the machine, eleven milliseconds behind the first. It no longer has to be a steady hand."),
                (EntityKind.Shadow, "the loose shadow", Expertise.Technician | Expertise.Occultist, "The bulbs are whole and dead. Where did the light in them go?", "Into it. It is drawn to a lamp the way we are to a fire, and a team that lights fewer of them on the way in wakes it later.", "Under an ordinary lamp it moves. Under the arc it does not. What is in the arc that is not in the lamp?", "Nothing; it is what is missing. A second mirror leaves no edge to the light, and it is by the edge that it gets away."),
            };
            foreach (var (k, name, e, q1, f1, q2, f2) in five)
            {
                string n = Catalog.Def(k).Name.ToLowerInvariant(), tool = Catalog.Spec(Catalog.Def(k).Tool).Name.ToLowerInvariant();
                yield return new(Notes(k), $"Field notes: {name}", 10, e, q1, f1, $"This entity is provoked less by the same behaviour. The store can supply an uncommon {tool}.") { Kind = k, Exhibits = 3 };
                yield return new(Method(k), $"Countermeasure: {n}", 18, e, q2, f2, $"The store can supply a rare {tool}, and the workshop can refit one.") { Kind = k, Exhibits = 7, Needs = Notes(k) };
            }
            yield return new("instruments", "Calibrated instruments", 9, Expertise.Technician, "Two meters on one bench never agree. Which of them is lying?", "Both, by a little, and always the same way. They can be corrected.", "The store can supply uncommon and rare EMF meters and ultraviolet lamps. Draws up the machine shop.") { Blueprint = "shop" };
            yield return new("medicine", "Wounds of unknown cause", 10, Expertise.Physician, "Clean wounds that will not close, and dirty ones that will. Why?", "Cold, not infection. Keep the patient warm and the wound behaves like any other.", "Everybody heals faster. The store can supply uncommon and rare medical bags. Draws up the second ward.") { Blueprint = "ward" };
            yield return new("carrier", "The twenty-three minute carrier", 10, Expertise.Technician, "A keyed carrier, every twenty-three minutes, for longer than the station has had a receiver. From where?", "Bearing 047, toward Pine Ridge. But the mast there is not sending it, and the bearing stops short of the mast.", "Marks a bearing on the regional map. Draws up the directional aerial.") { Recordings = 2, Blueprint = "aerial" };
            yield return new("pulses", "Eleven pulses", 16, Expertise.Occultist | Expertise.Technician, "Eleven pulses, then the gap. The bell at St. Brendan's counts eleven. So do the beds in the long ward.", "It is a list. It names places, and it names them before anything has happened there.", "Recordings that carry a warning are recognised at once: every lead rules out two suspects instead of one. Draws up synchronized receivers.") { Recordings = 5, Needs = "carrier", Blueprint = "array" };
            yield return new("filters", "Separating the voices", 8, Expertise.Technician, "There are never fewer than two signals on the tape. What is under the loud one?", "The same thing, a room farther away. With a notch filter cut for the carrier, the quiet one can be read by itself.", "Recordings are read faster, and one that concerns a case also tells the team which room to begin with.") { Recordings = 1 };
            yield return new("answering", "Listening back", 12, Expertise.Technician | Expertise.Occultist, "The gaps are as long as an answer would be. Is something meant to go into them?", "Nothing we send goes out on any wavelength we can measure. The gap is a little shorter afterwards.", "Draws up the observation desk, for looking at a signal or a place on purpose.") { Recordings = 3, Needs = "carrier", Blueprint = "apparatus" };
            yield return new("resonance", "Holding it still", 16, Expertise.Technician | Expertise.Occultist, "It moves as soon as it is observed. Can it be given a reason to stay?", "If it hears its own shape it stops to listen. It is the only thing it has ever stopped for.", "Draws up the resonance apparatus, for the deepest observations.") { Needs = "answering", Observations = 2, Blueprint = "resonator" };
            yield return new("hand", "The hand on the slips", 10, Expertise.Detective | Expertise.Occultist, "Iron gall ink, a steel nib, and a clear county hand. It is on the slips, in the hospital's admissions book of 1911 and in the margin of the 1788 register. Whose is it?", "One hand, and it has not aged. It has been correcting this county's papers for as long as there have been any. We are calling it the Cataloguer.", "We have a name for it. The numbered dead belong to it, and cases of theirs are marked on the map. The compendium has new pages.") { Patron = Patron.Cataloguer, Messages = 2 };
            yield return new("grafts", "Two kinds of bark", 10, Expertise.Physician | Expertise.Naturalist, "The thread is silver, the knot is a surgeon's, and the seam has healed from both sides. What sort of person does this, and to what?", "Somebody who cannot leave a broken thing alone, and does not ask it first. The same knot is in a mended fiddle of 1702 and in the leg of a fox. We are calling him the Grafter.", "We have a name for him. The stitched wolves are his, and cases of theirs are marked on the map. The compendium has new pages.") { Patron = Patron.Grafter, Messages = 2 };
            yield return new("readers", "Where it reads", 14, Expertise.Detective | Expertise.Technician, "It has been in the archive, at the exchange and in the hospital, and nobody ever let it in. Can we find out where it will be next?", "It asks for a chair, a lamp and a shut door, and somebody always gives it one. We have asked the county archive, in writing, for the same three things. It will read that.", "It will know that we are looking for it. After that it is a matter of waiting for the post.") { Patron = Patron.Cataloguer, Messages = 3, Needs = "hand" };
        }
        public static Study Research(string id) => Studies.FirstOrDefault(s => s.Id == id);

        // ---- building ----------------------------------------------------------------------------------------

        public sealed record Facility(string Id, string Name, string Room, int Cost, int Work, string Plan, string Gives) { public string From { get; init; } }
        public static readonly Facility[] Facilities =
        {
            new("index", "Card index", "Evidence archive", 90, 8, "Oak drawers from the old police records office, and somebody to fill them.", "One more preliminary research request for every case."),
            new("exchange", "Exchange line", "Operations room", 140, 10, "A private pair to the county exchange. The operator already listens; now she can tell us.", "Reports come in sooner: every incident takes two days longer to get worse."),
            new("ward", "Second ward", "Infirmary", 160, 12, "Knock through to the old interview room. Two more beds and a proper lamp.", "Two more beds in the infirmary.") { From = "medicine" },
            new("bench", "Spectrograph bench", "Research laboratory", 200, 14, "A prism, a slit, a plate holder and a bench that does not shake when a lorry passes.", "A third place in the laboratory, and all research goes faster.") { From = "notes" },
            new("shop", "Machine shop", "Workshop and armory", 220, 14, "The fire brigade's lathe is still under its tarpaulin. It wants a motor and a floor.", "Workshop jobs go twice as fast. The store can supply epic pieces of anything fully studied.") { From = "instruments" },
            new("aerial", "Directional aerial", "Listening Room", 180, 12, "A loop on the hose tower, turned by hand from the room below.", "Recordings come in twice as fast.") { From = "carrier" },
            new("apparatus", "Observation desk", "Listening Room", 120, 8, "A receiver, a tape machine and an oscilloscope, wired so that whoever sits there can answer. There is a switch for that. It is under glass.", "Lets one person observe a signal or an open case on purpose, for one night or two.") { From = "answering" },
            new("array", "Synchronized receivers", "Listening Room", 200, 12, "Three sets on one clock: ours, one in the chapel loft, one at the exchange. What they hear apart they can place together.", "A second chair at the receivers, a longer warning of observation windows, and observations that are noticed less often.") { From = "pulses" },
            new("resonator", "Resonance apparatus", "Listening Room", 260, 14, "Eleven tuned coils in a ring, and a chair in the middle. The drawing does not explain the chair.", "Lets somebody observe for three nights in resonance. Observations tire people less.") { From = "resonance" },
        };
        public static Facility Building(string id) => Facilities.FirstOrDefault(f => f.Id == id);

        // ---- people ------------------------------------------------------------------------------------------

        public static readonly string[] Ranks = { "Investigator", "Seasoned", "Veteran" };
        public static readonly string[] RankHelp = { "Seasoned after a few cases: carries one piece more.", "Carries one piece more. Veterans also cover more ground.", "Carries one piece more, and walks a metre further for every action point." };
        /// <summary>People the county can find when the written roster has run out.</summary>
        public static readonly (string name, bool female)[] Later = { ("Joan Pettifer", true), ("Walter Strand", false), ("Iris Lomax", true), ("Peter Quayle", false), ("Dorothy Marsh", true), ("Emil Novak", false), ("Hazel Boone", true), ("Conrad Teague", false), ("Lena Fischer", true), ("Arthur Penhale", false) };
        public static readonly (Expertise e, string title, string bio)[] LaterTrades =
        {
            (Expertise.Physician, "Ambulance nurse", "Drove nights for the county hospital until the nights got strange."), (Expertise.Naturalist, "Forester", "Knows every track in the hills, and which ones not to follow."), (Expertise.Technician, "Exchange engineer", "Repairs telephone lines. Has heard things on them."),
            (Expertise.Occultist, "Lay reader", "Read the wrong book at the right time."), (Expertise.Detective, "Insurance assessor", "Has been lied to by experts."),
        };

        // ---- incidents ---------------------------------------------------------------------------------------

        public static readonly string[] Stages = { "Reported", "Getting worse", "Critical" };
        public static readonly string[] StageHelp = { "Strange, but nobody is hurt.", "People are frightened. Whatever is there is more easily provoked.", "Somebody will be hurt if nobody goes. Whatever is there is already restless." };
        public static readonly string[] Sources = { "County sheriff's office", "Letter, unsigned", "Telephone call, 2.20 in the morning", "The parish", "The district nurse", "Clipping, the Courier" };
        /// <summary>{0} is the place, {1} the family. First when it gets worse, then when it becomes critical.</summary>
        public static string Worse(EntityKind k, int stage, string site) => (k, stage) switch
        {
            (EntityKind.Werewolf, 1) => "More animals found, nearer the road this time. Farmers are sitting up with shotguns.", (EntityKind.Werewolf, _) => "A boy on a bicycle was chased as far as the bridge. He will not say by what.",
            (EntityKind.Vampire, 1) => "Two more people on the same road, pale and vague and tired all day.", (EntityKind.Vampire, _) => "The district nurse has asked for blood, and has asked us why she needs it.",
            (EntityKind.Possession, 1) => "Shouting heard at night, in one voice and then in another.", (EntityKind.Possession, _) => "Somebody was found standing on the roof at dawn, reciting. They remember nothing.",
            (EntityKind.Revenant, 1) => "Clay on three doorsteps along the lane, one after the other.", (EntityKind.Revenant, _) => "A widow has bolted her door from the inside and will not say whom she is keeping out.",
            (EntityKind.Ghost, 1) => "The lights are seen from the road now, going from room to room.", (EntityKind.Ghost, _) => "A lorry driver swerved for a girl in the road. There was no girl. He is in hospital.",
            (EntityKind.Shapeshifter, 1) => "A woman in the village greeted her brother-in-law twice within the hour. The second time he did not know her name.", (EntityKind.Shapeshifter, _) => "Somebody has been found in a ditch, alive, who by all accounts has been at work every day this week.",
            (EntityKind.Banshee, 1) => "Windows have gone in two more houses on that side of the road, all on the same night.", (EntityKind.Banshee, _) => "She has been heard three nights running. The doctor is sitting up with a patient who was quite well on Sunday.",
            (EntityKind.Shadow, 1) => "The street lamp at the turning has failed, and the new one after it.", (EntityKind.Shadow, _) => "A child was found under a kitchen table at dawn with a lit candle in each hand. Everybody else in the house was cold to the touch, and slow to wake.",
        };
        public static string Tragedy(EntityKind k) => k switch
        {
            EntityKind.Werewolf => "A man was killed on the road. The county has called it a dog, and has shot four.", EntityKind.Vampire => "Three funerals in a fortnight, and a tenant gone without notice. The house stands empty.",
            EntityKind.Possession => "The patient was taken to the state asylum and died there in the night. The walls had been written on.", EntityKind.Revenant => "The widow was found in the churchyard at first light, cold, holding somebody's coat.",
            EntityKind.Shapeshifter => "The family has moved away, all of them, very suddenly. The neighbours say they waved. The neighbours cannot agree on how many there were.", EntityKind.Banshee => "Four burials in one week, and none of them ill for longer than a night. The last house on the road has no glass in it at all.",
            EntityKind.Shadow => "The power failed along the whole road for one hour. When it came back there was a house where nobody woke up.",
            _ => "There was a fire. Nobody can say who was carrying the lamp.",
        };
        public const string Fades = "The reports have stopped. Whatever it was has gone quiet, and nobody here can say why.";

        // ---- the listening room ------------------------------------------------------------------------------

        public static readonly (SignalKind kind, Heed sort, string text)[] Heard =
        {
            (SignalKind.Carrier, Heed.Pattern, "Carrier at 02.20. Eleven pulses, a gap of four seconds, then nothing for twenty-three minutes."), (SignalKind.Carrier, Heed.Pattern, "The carrier again, stronger in rain. Somebody is keying it by hand, and never tires."),
            (SignalKind.Voices, Heed.Unexplained, "A voice under the static, reading. Not to us. It pauses where a listener would answer."), (SignalKind.Voices, Heed.Unexplained, "Two voices. One asks, the other has not decided."),
            (SignalKind.Numbers, Heed.Pattern, "Groups of five figures. The last group is today's date, and the one before it is tomorrow's."), (SignalKind.Numbers, Heed.Unexplained, "A child's voice counts to eleven, and starts again at four."),
            (SignalKind.Tones, Heed.Unexplained, "Three rising tones, repeated. The needle on the bench meter moves with them, though it is not connected."), (SignalKind.Tones, Heed.Unexplained, "A hum just under hearing. The operator noticed only when it stopped."),
            (SignalKind.Voices, Heed.Report, "A farmer on the emergency band, asking for somebody to come. The emergency band was closed in 1957."), (SignalKind.Voices, Heed.Report, "Somebody breathing on the parish line, and behind it a house that is not quiet."),
            (SignalKind.Numbers, Heed.Place, "Two groups, over and over. Read as map squares they are in our county. Read as anything else they are nothing."), (SignalKind.Carrier, Heed.Place, "The carrier wavered as if something had walked in front of it. The loop says it was between us and the hills."),
            (SignalKind.Tones, Heed.Warning, "One tone, falling, for as long as a breath can be held. We have heard it twice before, and both times something happened."), (SignalKind.Voices, Heed.Warning, "A voice giving a day and an hour, in the tone of somebody reading out a timetable."),
        };
    }
}

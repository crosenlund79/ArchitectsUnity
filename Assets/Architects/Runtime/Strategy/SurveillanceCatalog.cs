using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>
    /// The Listening Room beyond the headphones (M008): observing back, what that risks, the nights worth sitting up for, and the first investigation that begins there. Data only.
    /// Nothing in here says what is on the other end; what answers has a catalogue of its own (ContactCatalog), and even that does not say where it comes from.
    /// </summary>
    public static class SurveillanceCatalog
    {
        public const string Carrier = "carrier", Listener = "listener";
        public const int MaxAttention = 10, FadeDays = 3, SilentDays = 5, RepairWork = 5, WindowLead = 3, WindowLength = 2, StoryAfter = 3, StoryPatience = 24;

        // ---- observing back: one row per depth ---------------------------------------------------------------------------

        public sealed record Sitting(Depth Depth, string Name, string Text, int Nights, int Clear, int Notice, int Strain, int Attention);
        public static readonly Sitting[] Sittings =
        {
            new(Depth.Brief, "One night", "Tune in, take down what is there, and close the set before morning. Little is learned and little is risked.", 1, 40, 6, 0, 1),
            new(Depth.Long, "Two nights", "Stay on it through the gaps, with the transmitter side of the desk warm. The operator will be tired for days.", 2, 65, 18, 3, 2),
            new(Depth.Deep, "Three nights, in resonance", "The apparatus answers the signal with its own shape, so that it holds still. It holds the operator still as well.", 3, 85, 34, 6, 3),
        };
        public static Sitting For(Depth d) => Sittings[(int)d];
        public static string Attention(int n) => n switch { 0 => "Nobody knows we listen", <= 2 => "Hardly noticed", <= 5 => "Something pauses when we tune in", <= 8 => "Expected", _ => "Waited for" };

        /// <summary>What being noticed can cost. All of it is told before anybody sits down.</summary>
        public static readonly (string icon, string name, string text)[] Costs =
        {
            ("listening", "Silence", "The signal goes away for five days. Nothing can be recorded or observed until it is back."),
            ("urgency", "A case worsens", "Whatever is at the place we listened to, or at another open case, grows restless sooner."),
            ("workshop", "Damaged receivers", "Valves blow. Somebody has to put the set right before it can be used."),
            ("burden", "An answer", "Something is sent back. The operator needs four days more to get over it."),
        };

        /// <summary>What listening to the carrier itself brings, in this order, each once. Image is one of the plates in Art/Station.</summary>
        public sealed record Discovery(string Id, string Title, string Text, string Image);
        public static readonly Discovery[] Discoveries =
        {
            new("dates", "It keeps a calendar", "The gaps between the pulses are not even. Laid side by side they are a calendar, and the strong nights are marked in it. We know about the next ones earlier now.", "glimpse_trace"),
            new("shape", "A shape on the tube", "For four seconds the trace on the oscilloscope stopped being a line. The operator photographed it. It is upright, and it is the same on every plate, a little nearer each time.", "glimpse_figure"),
            new("early", "A place, before the fact", "Between two pulses, the sound of a building: a door, a stair, a clock. We know the clock. Nobody has reported anything there yet.", "glimpse_room"),
            new("hidden", "Something put away", "It describes an object by weight and size, and then where it lies. It sounds like an entry in an inventory. One of our open cases has such a place in it.", "glimpse_inventory"),
            new("county", "The county, from above", "Eleven points of light, in the pattern of our own map. The station is one of them. It is not marked as a place where something happened. It is marked with a date, and the date is smudged.", "glimpse_map"),
        };
        public static readonly string[] Fragments =
        {
            "Breath, or tape hiss. Then a chair being moved, very close to the microphone, wherever the microphone is.", "Four seconds of a room with somebody in it who is keeping quiet.", "The operator's log has a line in it that the operator does not remember writing. It is a time: 02.20.",
            "Our own carrier, coming back a little late. Whatever it bounced off was nearer on the second night.", "One word, said the way one checks a name against a list.",
        };
        public static readonly string[] Answers =
        {
            "At 02.20 the needle fell to nothing. Then eleven pulses, slowly, as one speaks to a child, and after them the number of the frequency we were on.", "It played back the last thing the operator had said aloud. The operator had been alone, with the transmitter off.",
            "It stopped in the middle of a group and waited. When the operator breathed out, it went on.",
        };

        // ---- nights worth sitting up for ---------------------------------------------------------------------------------

        public sealed record Night(string Id, string Name, SignalKind Kind, string Told, string Heard, string Missed);
        public static readonly Night[] Nights =
        {
            new("long", "The long carrier", SignalKind.Carrier, "Every so often the carrier stays up for an hour instead of a second. The operator's notes say when it did so last, and the interval is regular.", "The carrier held for sixty-one minutes. Under it, for the last eleven, somebody was reading.", "The long carrier came and went, and nobody was at the set."),
            new("frost", "First hard frost", SignalKind.Tones, "Clear and very cold from the north. On nights like that the tones come from farther off, and there are more of them.", "Seven tones instead of three. The four new ones match the resonance of rooms, not of instruments.", "The frost has passed. The log for both nights is empty."),
            new("roll", "Roll call", SignalKind.Voices, "Two voices have been overheard agreeing on a date. It is this week.", "Names, and after each a pause as if for an answer. Twice there was one.", "Whatever was agreed on has taken place without us."),
            new("figures", "The end of the figures", SignalKind.Numbers, "The groups of figures have been counting down since we first logged them. They reach nothing on that night.", "Zero, and then the figures began again from a higher number. The first group is a date twelve years from now.", "The figures have started over. What was said at zero, nobody took down."),
            new("quiet", "Everything off the air", SignalKind.Carrier, "The county exchange will be down for repairs and Pine Ridge goes off for its yearly inspection. For once there will be nothing in the way.", "With every transmitter in the county dark the carrier was still there, and louder. It had been hiding behind us.", "The mast is back on the air. The quiet nights were only quiet."),
        };
        public static Night NightOf(string id) => Nights.FirstOrDefault(n => n.Id == id);
        /// <summary>The night the first investigation turns on; told by the transmission itself.</summary>
        public static readonly Night MillNight = new("mill", "The hour at the mill", SignalKind.Voices, "The transmission gives an hour as well as a place. If somebody is at the receivers then, we may hear the mill before we go there.", "A stair, a belt slipping, a girl counting under her breath. The microphone, if there is one, is in one of the rooms upstairs. Now we know which.", "The hour has passed. Whatever could have been heard at the mill, nobody heard it.");

        // ---- the first investigation -------------------------------------------------------------------------------------

        public const string Intercept = "A woman's voice under the carrier, very clear, reading a list. It is not numbers this time. Water, a wheel, a belt slipping, a girl who counts. After every line she waits exactly as long as it takes to write it down.";
        public const string Located = "Played at half speed it is a building, described from the inside by somebody walking through it: the Old Mill. The voice gives next week's date for it, and describes four people coming in at the door. One of them drops a torch. Nobody has reported anything at the mill.";
        /// <summary>It is a story of its own: it starts at the receivers, never by itself, and can run beside another.</summary>
        public static readonly InquiryCatalog.Story Story = new(Listener, "The Counted List", EntityKind.Ghost, "The Listening Room", new InquiryCatalog.Part[]
        {
            new("Mill", Aim.Recon, "A transmission described the Old Mill room by room, for a date that has not come yet. Somebody can go in quietly and look for what ties the place to the voice, or a full team can go and end what is there. Either will tell us. Waiting for the hour the voice gave, with somebody at the receivers, will tell us more before we go.",
                "Dictation book, 1931", "A mill girl's shorthand, dated thirty-one years ago: water, a wheel, a belt slipping, a girl who counts. It is our transmission, taken down word for word, with the pauses marked. On the last page there are four people coming in at the door. The hand gets smaller towards the end, as if somebody were dictating faster.", EvidenceKind.Writing,
                "Inside the cover is a wiring diagram for a desk that listens and answers. The workshop thinks it would work."),
            new("Chapel", Aim.Recover, "When we answered the voice, it read us a place and a weight: something the size of a hymn book, behind stone, at St. Brendan's. It said it the way one reminds somebody of an appointment.",
                "Receiver without a dial", "A crystal set in a hymn-book box, walled in before the chapel was wired for electricity. It has no dial, because it only ever received one thing. The earphone is worn on the left side. It is still warm.", EvidenceKind.Emf, "It is being kept in the lead cupboard, away from the desk.", new Brief { Relic = "Receiver without a dial", RelicText = "In a hymn-book box, heavier than a book. It ticks, eleven times, when it is turned over." }),
        }, "Somebody was meant to be listening, long before there was a station here to listen from. The list is still being read. We are no longer sure that it was ever a warning.");
        public static readonly string[] Reply =
        {
            "The operator sent back the first line of the list and nothing else. The voice stopped. Then it read the line again with one word corrected, and went on to a place none of us had mentioned: St. Brendan's.",
            "On the second night the operator read the list aloud into the desk. The voice read along. At the end, where the girl at the mill had stopped writing, it went on alone: St. Brendan's, a weight, a depth of stone. Then the operator's first name, as a question.",
            "In resonance the voice had no static on it at all. It might have been in the room. It read the list to the end, St. Brendan's last, and then the names of everybody on duty in the station that night, in the order in which they had signed on. After that it said \"present\", eleven times, and waited.",
        };
        /// <summary>The last word on it, by what was done along the way.</summary>
        public static string Ending(bool heard, bool answered) => $"{(answered ? heard ? "We heard it before, during and after, and it knew each time that we were there." : "It answered us. Nobody has found out how it knew the question." : "We never answered it. It went on as if we had.")} {Story.End}";
    }
}

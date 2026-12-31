using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>
    /// What the two of them send, in their own words (M010), and what they are like. Written as data: the campaign decides when, from things that have happened. Every message says how its
    /// sender could know what it knows; if that cannot be said, it does not get written. {0} is the first name of whoever it is addressed to, {1} a place, {2} something of the moment.
    /// </summary>
    public static class ContactCatalog
    {
        public enum Way { Transmission, Slip, Found, Letter }
        public sealed record Answer(string Say, string Then, Tie Tie);
        public sealed record Letter(string Id, Patron Who, Way Way, string Title, string Text, string Knows, string Picture, Answer[] Answers);

        /// <summary>First contact comes once the station has been listening and has closed a few cases, never at the beginning.</summary>
        public const int FirstDay = 18, FirstReadings = 4, FirstClosed = 4, Late = 45, Between = 6, Spread = 4, CaseEvery = 20;

        public static readonly Letter[] All =
        {
            // the Cataloguer: courteous, exact, writes everything down, believes that being kept is the same as being safe
            new("inventory", Patron.Cataloguer, Way.Transmission, "An inventory",
                "The twenty-three minute carrier stops. A voice, old and quite pleasant, reads for four minutes. \"Two receivers, one of them kinder to the ear. A recorder, six reels, one mislabelled. A lamp that wants a new flex. One cup, handle missing, kept. One chair, set for {0}. Good evening.\" It is an exact list of the room it was received in.",
                "An open receiver gives off a little of what is in front of it. Somebody patient, with a much better set than ours, could hear the room by it.", "contact_inventory", new[]
                {
                    new Answer("Ask who is reading", "The gap is as long as an answer would be. \"Somebody who writes things down,\" the voice says. \"You have a good hand yourself, {0}. Smaller than you think.\"", Tie.Answered),
                    new Answer("Correct the list: there are seven reels", "A silence, and then the scratch of a nib. \"Seven,\" it says. \"Thank you. That very seldom happens.\"", Tie.Spoke),
                    new Answer("Switch off the set", "The room is quiet. When it is switched on again there is only the carrier, and it is eleven seconds late.", Tie.Refused),
                }),
            new("correction", Patron.Cataloguer, Way.Slip, "A correction",
                "A slip of paper, two inches by five, in the post with the county's own letters. A clear hand, iron gall ink. \"In your report on {1} you give the first house on the site as built in 1790. It was 1788, and it burned. I should be obliged if it were put right. Not for my sake.\" It is correct.",
                "Our reports are filed with the county clerk. So, it turns out, is somebody else's reader.", "contact_slip", new[]
                {
                    new Answer("Put it right, and say so", "The corrected page goes back to the county. Two days later there is a second slip, with nothing on it but a tick.", Tie.Answered),
                    new Answer("Leave our report as it is", "Nothing comes back. The clerk mentions that somebody has put the page right already.", Tie.Refused),
                }),
            new("warning", Patron.Cataloguer, Way.Transmission, "A courtesy",
                "The voice again, between two pulses. \"For {0}. You have {1} on your board. It is not what the neighbours think. You may strike out {2}; I have the entry in front of me. I should go before the end of the week. It would be a pity about the names.\"",
                "It keeps lists of places where something has happened before. This is one of them; the county has it as well, in a box nobody has opened since the war.", "contact_warning", new[]
                {
                    new Answer("Thank it", "\"Not at all,\" the voice says, and it sounds as if it meant that.", Tie.Answered),
                    new Answer("Ask what it wants for it", "\"For it?\" There is a pause for which there does not seem to be a reason. \"I had thought that we were on the same side of the page.\"", Tie.Spoke),
                    new Answer("Say nothing", "It waits exactly as long as is polite.", Tie.Silent),
                }),
            new("person", Patron.Cataloguer, Way.Slip, "A question about somebody",
                "\"Concerning {0}. I have the date and the place, and I have what was done at {1}, which was well observed by one of mine. I do not have what {0} was called at home, as a child. It is a small thing, and I dislike a gap. The bearer will wait.\" There was no bearer, only wet footprints on the step.",
                "Its man was there that night and saw who did what. The rest is from the parish registers, which anybody may read.", "contact_slip", new[]
                {
                    new Answer("Write the name on the slip", "{0} does it, in the end, and is rather quiet afterwards. In the morning the slip is gone, and the front step has been swept.", Tie.Answered),
                    new Answer("Write down a name that is not true", "The slip comes back by the second post. The false name has been struck out, once, with a ruler. \"I had hoped,\" it says underneath.", Tie.Refused),
                    new Answer("Burn it", "It burns like any other paper.", Tie.Refused),
                }),
            new("invitation", Patron.Cataloguer, Way.Slip, "An invitation",
                "A printed card, of a kind that has not been printed for a long time: a reading room, a shelf mark, an hour. Below it, in ink: \"You have been asking the right questions in the right order. I shall be in the county for a little while. If you should care to know what the list is for, begin where the slips are written. Bring a light. Do not bring anybody who cannot sit still.\"",
                "It has been watching us look for it. Our requests to the county archive are entered in a book, and it reads that book.", "contact_card", new[]
                {
                    new Answer("Take it up", "The card gives a frequency and an hour. The frequency is Pine Ridge.", Tie.Answered),
                    new Answer("Not yet", "The card stays on the mantelpiece. Nobody likes to throw it out.", Tie.Silent),
                }),
            new("overdue", Patron.Cataloguer, Way.Slip, "Overdue",
                "\"One volume, county, current. Borrowed by {0}, without a ticket. I am not angry; I find that I cannot remember some people whom I ought to remember, and I had not known what that was like. I should be grateful if it came back. You may keep a copy. You will find that a copy is not the same.\"",
                "It saw who took it.", "contact_slip", new[]
                {
                    new Answer("Send the volume back", "It is wrapped in brown paper and left on the lych-gate at St. Brendan's. It is gone within the hour. On the step at the station there is a receipt.", Tie.Answered),
                    new Answer("Keep it", "The volume stays in the archive. On Monday the entries for the coming week are blank, for the first time.", Tie.Refused),
                }),
            new("renewal", Patron.Cataloguer, Way.Slip, "A ticket",
                "A reader's ticket, made out to {0}, valid until further notice. \"You were very civil. People generally begin by breaking something. There are other rooms; I shall send word when I have one open. In the meantime, do be careful of the other one. He means well, and that is what is wrong with him.\"",
                "It met {0}.", "contact_card", new Answer[0]),

            // the Grafter: warm, impatient, clever with his hands, cannot see a broken thing and leave it, and does not ask it
            new("graft", Patron.Grafter, Way.Found, "Something on the pear tree",
                "There is a dead pear tree in the yard behind the station. This morning one branch of it is in blossom, in the wrong month. A twig has been let into the stump, bound with silver thread and sealed with wax, by somebody who knew exactly what they were doing. {0} found it. The blossom smells faintly of iodine.",
                "There are the prints of something heavy along the wall, and grey hair on the wire. It was sent over the wall, and it stood in the yard for a good while.", "contact_graft", new[]
                {
                    new Answer("Leave it, and water it", "It takes. The rest of the tree does not know what to do with it.", Tie.Answered),
                    new Answer("Cut it off for the laboratory", "Two trees, a finger's width apart, sharing one bark. The cut bleeds, a little, for longer than wood should. The laboratory has something to go on.", Tie.Spoke),
                    new Answer("Burn the branch", "It takes a surprising amount of paraffin.", Tie.Refused),
                }),
            new("dictated", Patron.Grafter, Way.Letter, "A letter not meant for us",
                "The county hospital has passed on a letter that nobody there can place. It is dictated, in a hurry, to somebody who cannot spell. \"Tell them at the old station that is no way to leave a shoulder. The one they call {0}. I had it described to me. Whoever closed that was thinking of the shoulder, not of the arm. An arm wants to be asked where it was going. Tell them I could do it in an evening.\"",
                "What it describes happened at {1}. One of its own was there, and got a good look.", "contact_letter", new[]
                {
                    new Answer("Write back, care of the hospital: no, thank you", "The reply is one line. \"As you like. It will ache before rain.\" It does.", Tie.Answered),
                    new Answer("Write back and ask who it is", "\"Somebody who cannot look at a broken thing and walk past it. You are the same or you would not be out at night.\"", Tie.Spoke),
                    new Answer("File it", "It is filed. Somebody has corrected the drawing of a shoulder in our medical handbook. It must have been the letter; it had a diagram.", Tie.Silent),
                }),
            new("salve", Patron.Grafter, Way.Found, "A jar",
                "A jam jar on the sill of the infirmary, still warm, with a cloth tied over it. A label in block capitals: FOR {0}. TWICE A DAY. NOT NEAR THE EYES. DO NOT LET THE OTHER ONE WRITE THIS DOWN. The laboratory finds lanolin, silver, willow, and something that goes on dividing.",
                "The infirmary window looks onto the yard. Whatever stood there last night could see who was lying in it.", "contact_jar", new[]
                {
                    new Answer("Use it", "By the evening the wound has closed. {0} says that it tickles, and that it seems to know what it is doing. Nobody much likes that.", Tie.Answered),
                    new Answer("Pour it away", "The sink drains better than it has for years.", Tie.Refused),
                }),
            new("complaint", Patron.Grafter, Way.Letter, "A complaint",
                "\"You have put a great deal of silver into something I spent eleven weeks on. It could not walk when I found it. It had been lying in a trap for two days and nobody came. I gave it an arm. I dare say that it frightened people. You might have written. {0} least of all, I should have thought; those are careful hands.\"",
                "It has found what was left at {1}, and it can read its own stitches.", "contact_letter", new[]
                {
                    new Answer("Say that we are sorry for the animal", "\"Yes,\" comes the answer. \"So am I. Every time.\"", Tie.Answered),
                    new Answer("Tell it to keep its patients at home", "\"They were not patients of mine until you people had finished with them,\" it writes, so hard that the pen has gone through.", Tie.Refused),
                    new Answer("Do not reply", "Nothing follows. The blossom has gone from the pear tree.", Tie.Silent),
                }),
            new("offer", Patron.Grafter, Way.Letter, "An offer",
                "\"Here is a plain thing. I will keep mine in, for a month, all of them, and you will not be called out to one. In return nobody pulls down the old kennels behind the quarry road, and nobody asks what is in them. They are only getting better. I have not lied to you yet, {0}. Ask the other one whether he can say so.\"",
                "It knows that the county means to clear the kennels: the notice is nailed to the gate.", "contact_letter", new[]
                {
                    new Answer("Agree to a month", "The county is told that the kennels are infected, which may even be true. The quarry road is quiet.", Tie.Answered),
                    new Answer("Refuse, politely", "\"Then we go on as we were,\" it writes. \"Tell {0} to wear a scarf.\"", Tie.Spoke),
                    new Answer("Have the kennels opened", "They are empty, and very clean. There are eleven bowls, each with a name on it.", Tie.Refused),
                }),
        };
        public static Letter Get(string id) => All.FirstOrDefault(l => l.Id == id) ?? Aside(id);

        // ---- a word in passing about somebody ---------------------------------------------------------------------------

        /// <summary>"aside-Cataloguer-Respect": what it says when it has something to say about somebody and nothing to ask.</summary>
        static Letter Aside(string id)
        {
            var p = (id ?? "").Split('-'); if (p.Length != 3 || !System.Enum.TryParse(p[1], out Patron who) || !System.Enum.TryParse(p[2], out Attitude a)) return null;
            return new(id, who, who == Patron.Cataloguer ? Way.Slip : Way.Letter, who == Patron.Cataloguer ? "A note in the margin" : "Two lines on the back of a bill", Line(who, a), "One of its own was at {1}, and it has thought about what it was told.", who == Patron.Cataloguer ? "contact_slip" : "contact_letter", new Answer[0]);
        }
        static string Line(Patron who, Attitude a) => who == Patron.Cataloguer ? a switch
        {
            Attitude.Respect => "\"{0} may be entered in full. I do not often write that. One does not like to use up the good ink.\"", Attitude.Hostility => "\"I have {0} on a page of its own now. I should prefer that we did not meet. I should prefer it for both of us.\"",
            Attitude.Irritation => "\"{0} again. Kindly ask {0} to stop taking things out of order. It takes me an evening every time.\"", Attitude.Distrust => "\"I have left a space after {0}. I find that I do not know what to put there.\"",
            Attitude.Concern => "\"{0} was very nearly entered under the wrong heading. I should not like that. Do see to the lamps.\"", _ => "\"{0}: noted. More to follow, I expect.\"",
        } : a switch
        {
            Attitude.Respect => "\"I heard what {0} did for the other one at {1}. Good. That is the whole of it, really. The rest is only sewing.\"", Attitude.Hostility => "\"{0} breaks things. I have known people like that. I have mended a number of them, and they were no better for it.\"",
            Attitude.Irritation => "\"Tell {0} that not everything with teeth needs an ending.\"", Attitude.Distrust => "\"I do not know about {0}. Quick hands and no curiosity. It is a bad combination.\"",
            Attitude.Concern => "\"{0} is still favouring that side. Sleep on the other one. Eat something. Nobody over there tells {0} these things, I suppose.\"", _ => "\"{0} stood still and looked, I am told. Most of you do not look.\"",
        };

        // ---- what they are like --------------------------------------------------------------------------------------------

        /// <summary>What it makes of a thing done. The two of them do not weigh the same deed alike.</summary>
        public static int Weigh(Patron who, Tie t) => who == Patron.Cataloguer
            ? t switch { Tie.Broke => -1, Tie.Took => -3, Tie.Shielded => 1, Tie.Spared => 2, Tie.Spoke => 2, Tie.Answered => 1, Tie.Refused => -1, _ => 0 }
            : t switch { Tie.Broke => -2, Tie.Took => -1, Tie.Shielded => 2, Tie.Spared => 2, Tie.Spoke => 1, Tie.Answered => 1, Tie.Refused => -1, _ => 0 };
        public static string Did(Tie t) => t switch { Tie.Broke => "ended what it had sent", Tie.Took => "took its volume out from under its hands", Tie.Shielded => "got somebody away from what it had sent", Tie.Spared => "spoke to it and left it its book", Tie.Spoke => "talked with it", Tie.Answered => "answered it civilly", Tie.Refused => "turned it down", Tie.Silent => "let it go unanswered", _ => "was hurt by what it had sent" };
        /// <summary>We say "it" of the one and "he" of the other, because that is how each of them was first described to us.</summary>
        public static string Of(Patron p, string s) => p != Patron.Grafter ? s : s.Replace("it had", "he had").Replace("Its ", "His ").Replace("answered it", "answered him").Replace("to it", "to him").Replace("with it", "with him").Replace("turned it", "turned him").Replace("let it go", "let him go").Replace("of it", "of him").Replace("for it", "for him").Replace("seen it", "seen him");
        public static string About(Attitude a) => a switch { Attitude.Curiosity => "is curious about", Attitude.Respect => "has come to respect", Attitude.Concern => "worries about", Attitude.Distrust => "does not trust", Attitude.Irritation => "is annoyed with", Attitude.Hostility => "wants nothing more to do with", _ => "has never noticed" };
        public static string Icon(Way w) => w switch { Way.Transmission => "listening", Way.Found => "search", Way.Slip => "archive", _ => "journal" };
        public static string Name(Way w) => w switch { Way.Transmission => "Received", Way.Found => "Found at the station", Way.Slip => "By the morning post", _ => "Passed on to us" };
    }
}

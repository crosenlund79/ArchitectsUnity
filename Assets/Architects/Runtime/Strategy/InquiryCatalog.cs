using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>
    /// Investigations that run over several places and several nights (M007). Written here as data: where each part takes place, what the team goes there to do, and what it brings
    /// back that points to the next. The entity is the same one throughout. Any part can be missed, and the whole can be ended early by ending the entity.
    /// </summary>
    public static class InquiryCatalog
    {
        /// <summary>Why: what makes this place the next one. Find: what succeeding there turns up, and what it says. Lab: what the laboratory can do with it before the next part. Back: the same place, family and case as the first part.</summary>
        public sealed record Part(string Site, Aim Aim, string Why, string Find, string Says, EvidenceKind Photo, string Lab = null, Brief Brief = null, bool Back = false);
        public sealed record Story(string Id, string Name, EntityKind Kind, string Source, Part[] Parts, string End);

        public static readonly Story[] All =
        {
            new("nightward", "The Night Ward", EntityKind.Vampire, "A night nurse who will not give her name", new Part[]
            {
                new("Hospital", Aim.Recon, "Patients moved through the closed east wing have come out weaker than they went in, and the night staff have been told not to ask. If anybody there learns that we are looking, the trail ends. Two people at most, in and out.",
                    "Transfusion ledger", "Every bottle signed out after midnight was signed out by the same hand, and charged to St. Brendan's chapel. St. Brendan's has never had a patient.", EvidenceKind.BloodVials, "The laboratory is comparing the hand in the ledger with the parish papers."),
                new("Chapel", Aim.Recover, "The bottles in the hospital's ledger were charged to St. Brendan's. The chapel's burial book is missing from the county copy, and the original is kept out of sight. It will say who has been buried there, and how often.",
                    "Parish burial book", "One grave has been opened and closed eleven times since 1871. The name on it is on the hospital's staff list for this year.", EvidenceKind.Writing, "The laboratory is matching the grave earth pressed between the pages with the samples from the hospital.", new Brief { Relic = "Parish burial book", RelicText = "Bound in calf, and heavier than a book should be. Somebody has marked one page with a pressed lily." }),
                new("Hospital", Aim.Neutralize, "The dead man in the burial book works nights at the county hospital. He sleeps where he feeds. We have walked those corridors once; this time we go to finish it.", null, null, EvidenceKind.Coffin, null, null, true),
            }, "The east wing is only an empty ward again."),
            new("harmon", "The Thirty-First Man", EntityKind.Revenant, "The Dunmore parish priest", new Part[]
            {
                new("Farmhouse", Aim.Protect, "A quarryman's widow is staying at the farm, and somebody comes to the fence every night and stands there until it gets light. She says she knows the coat. Whatever he wants, he wants it from her.",
                    "Brass pay check, number 31", "Harmon Quarry gave every man a numbered check when he went down and took it back when he came up. This one was never handed in. Clara Harmon found it on her doorstep, wet.", EvidenceKind.Keepsake, "The laboratory is working on the clay in the stamp marks: which level of the pit it came from.", new Brief { Guest = "Clara Harmon", GuestRole = "a quarryman's widow", GuestFemale = true }),
                new("Mill", Aim.Rescue, "Check 31 was Josef Harmon's. The foreman who signed the shift out that day, Peter Lund, has kept the company's papers at the old mill ever since. He went there two days ago with a can of petrol, and has not come home.",
                    "Shift book, 9 June 1931", "Thirty-one men went down and thirty came up. Lund signed for all of them, and the company closed the lower level the same week with nobody asking why.", EvidenceKind.Writing, "The laboratory is setting the shift book against the plans of the lower level, to find where he was left.", new Brief { Guest = "Peter Lund", GuestRole = "once foreman at Harmon Quarry" }),
                new("Quarry", Aim.Anchor, "Josef Harmon was left on the lower level of the quarry, and something of his is still there. That is what he is tied to, and why he walks. Find it and break it.", null, null, EvidenceKind.Keepsake),
            }, "There is a stone for Josef Harmon in the churchyard now, with the right date on it."),
            new("deadair", "Dead Air", EntityKind.Possession, "The county telephone exchange", new Part[]
            {
                new("Transmitter", Aim.Recon, "Somebody at Pine Ridge reads out names on the night carrier, between three and four, in a voice the operator's own family do not recognise. Look and listen, and do not let the operator see you.",
                    "Carrier tape, 03.10", "The names are read in the order in which they were christened at the farm below the ridge, back to 1840. The last one is the operator's. After it the voice says a word that nobody at the station can spell.", EvidenceKind.Emf, "The laboratory is slowing the tape down, a word at a time."),
                new("Farmhouse", Aim.Recover, "The names on the tape were all christened from one house. A family bible with every one of them in it was put away there in 1840, together with whatever was driven out of the first of them.",
                    "Family bible", "On the last page somebody has written how it was done, and that it would come back to the blood when it was called by name.", EvidenceKind.Writing, "The laboratory is copying out the last page. It ought to be read by somebody who knows what they are reading.", new Brief { Relic = "Family bible", RelicText = "Tied shut with wire. The wire is new." }),
                new("Transmitter", Aim.Neutralize, "It went into the operator the night the operator read the first name aloud. We know how it was driven out before. Go back to Pine Ridge and do it again.", null, null, EvidenceKind.Writing, null, null, true),
            }, "Between three and four there is nothing on the carrier at Pine Ridge but weather."),
        };
        public static Story Get(string id) => id == SurveillanceCatalog.Listener ? SurveillanceCatalog.Story : All.FirstOrDefault(s => s.Id == id);
    }
}

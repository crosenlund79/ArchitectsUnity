namespace Architects.Tactics
{
    /// <summary>The two Architects the station has come across (M010). None: a creature that serves nobody, which is what most of them are.</summary>
    public enum Patron { None, Cataloguer, Grafter }

    /// <summary>What an Architect can have seen somebody do. It only knows what one of its own creatures was there for, what was said to it, and what happened in front of it.</summary>
    public enum Tie { Broke, Took, Shielded, Spared, Spoke, Answered, Refused, Silent, Bled }

    /// <summary>A known creature with somebody behind it: the same nature and the same end as any other of its kind, and one habit that was put there.</summary>
    public sealed record Variant(Patron Patron, EntityKind Kind, string Name, string Token, EvidenceKind Mark, string Lore, string Habit, string Second, string Counter);

    public static class Patrons
    {
        public static readonly Patron[] All = { Patron.Cataloguer, Patron.Grafter };
        public static readonly Variant[] Variants =
        {
            new(Patron.Cataloguer, EntityKind.Revenant, "Clerk", "Clerk", EvidenceKind.WireTag,
                "A dead man in a county clerk's coat, with copper wire round his wrists and a brass number on the wire. He was somebody once. Now he is a place in a file.",
                "It does not go for whoever is nearest to it. It goes for whoever is nearest to its anchor, so whom it picks tells you where to look.",
                "When somebody stands within {0} m of the anchor and it is far off, the wire begins to hum. A turn later it is standing there.",
                "Hold it, stagger it or disrupt it while the wire hums and the call finds nobody. Otherwise clear the room for a turn."),
            new(Patron.Grafter, EntityKind.Werewolf, "Grafted wolf", "GraftedWolf", EvidenceKind.Suture,
                "A werewolf that has been worked on. One arm is not its own, there is horn where there should not be, and everything is sewn with silver thread by somebody who took his time.",
                "Whatever has just worked on it does not work again for two turns, instead of one. A team needs more than one way to shake it.",
                "It goes for whoever last laid a hand on it. That person can be ready for it.",
                "It cannot heal round the stitches: a silver wound stays open for the rest of the night."),
        };
        public static Variant Of(Patron p, EntityKind k) { foreach (var v in Variants) if (v.Patron == p && v.Kind == k) return v; return null; }
        public static Variant For(EntityKind k) { foreach (var v in Variants) if (v.Kind == k) return v; return null; }
        public static bool IsMark(EvidenceKind k) => k is EvidenceKind.WireTag or EvidenceKind.Suture;
        /// <summary>What the investigators call them, once they call them anything.</summary>
        public static string Name(Patron p) => p switch { Patron.Cataloguer => "the Cataloguer", Patron.Grafter => "the Grafter", _ => "nobody" };
        public static string Token(Patron p) => p.ToString();
    }
}

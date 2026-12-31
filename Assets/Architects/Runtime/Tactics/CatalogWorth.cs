using System.Linq;

namespace Architects.Tactics
{
    /// <summary>What a piece of equipment is worth against what the team may be facing.</summary>
    public enum Worth { Unknown, Effective, Supportive, Ineffective }

    /// <summary>
    /// Equipment effectiveness, worked out from the same rules the equipment follows and from nothing the team does not know: the answer depends only on
    /// which entities are still possible. While they disagree, the answer is Unknown, and says what it would be for each.
    /// </summary>
    public static partial class Catalog
    {
        /// <summary>Medical bags and instruments are not used on the entity, so they are not rated.</summary>
        public static bool Rated(ItemKind k) => k is not (ItemKind.MedicalBag or ItemKind.EmfMeter or ItemKind.UvLamp);
        public static (Worth worth, string why) WorthAgainst(ItemKind k, EntityKind e)
        {
            string name = Def(e).Name.ToLowerInvariant();
            if (IsField(k)) return Against(k, e) is { } does ? (Worth.Supportive, does) : (Worth.Ineffective, k == ItemKind.Flashbang ? "There is nobody there to blind or deafen." : e == EntityKind.Ghost ? "Lead goes straight through it." : e == EntityKind.Shadow ? "There is nothing there to hit." : "Never to be pointed at a host.");
            if (Def(e).Tool == k) return (Worth.Effective, k == ItemKind.AnchorScanner ? "Finds the anchor. Destroying that is what ends it." : Def(e).Counter);
            bool fires = k is ItemKind.SilverRevolver or ItemKind.StakeThrower;
            if (e is EntityKind.Revenant or EntityKind.Shapeshifter or EntityKind.Banshee && fires || e == EntityKind.Vampire && k == ItemKind.SilverRevolver) return (Worth.Supportive, $"A hit staggers it for a moment. {WhyNot(e)}");
            return (Worth.Ineffective, k switch { ItemKind.RiteBook => "No verse answers: nothing is riding anybody.", ItemKind.AnchorScanner => "It has no anchor to find.", ItemKind.CaptureCamera => "A plate only holds a ghost.", ItemKind.FormStabiliser => "Its shape is not the kind that slips.", ItemKind.PhaseRecorder => "It has no voice to turn against it.", ItemKind.ArcLantern => "A bright light, and no more than that.", _ => $"Does nothing to a {name}." });
        }
        /// <summary>The rating the interface may show, given what is still possible.</summary>
        public static (Worth worth, string why) WorthOf(ItemKind k, int candidates)
        {
            var all = In(candidates).Select(e => (e, w: WorthAgainst(k, e))).ToList(); if (all.Count == 0) return (Worth.Unknown, "Nothing is known yet."); if (all.Count == 1) return all[0].w;
            string each = string.Join("  ", all.Select(x => $"{Def(x.e).Name}: {x.w.worth.ToString().ToLowerInvariant()}.")); var first = all[0].w.worth;
            return all.All(x => x.w.worth == first) ? (first, first switch { Worth.Supportive => $"Helps against everything still possible, and ends none of it. {(IsField(k) ? StatusHelp(Gives(k)) : "")}", Worth.Ineffective => "No use against anything still possible.", _ => each }) : (Worth.Unknown, $"Not enough evidence. {each}");
        }
    }
}

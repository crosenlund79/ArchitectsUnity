using System.Collections.Generic;
using System.Linq;

namespace Architects.Tactics
{
    /// <summary>
    /// The field tools (M004): standard issue that works on everything, carried on the belt beside the specialised equipment. They make openings and
    /// buy time, and never end anything. What each does to each entity, and why it cannot finish it, is written out here for the interface.
    /// </summary>
    public static partial class Catalog
    {
        public static readonly ItemKind[] FieldTools = { ItemKind.ServiceRevolver, ItemKind.Resonator, ItemKind.FlashGun, ItemKind.BindingLine, ItemKind.DisruptionCharge, ItemKind.Flashbang };
        public static bool IsField(ItemKind k) => k is >= ItemKind.ServiceRevolver and <= ItemKind.Flashbang;
        /// <summary>Two different tools are issued to everyone; there is room for one more picked up on the way.</summary>
        public const int BeltIssue = 2, BeltRoom = 3;

        public static Status Gives(ItemKind k) => k switch { ItemKind.ServiceRevolver => Status.Staggered, ItemKind.FlashGun or ItemKind.Flashbang => Status.Disoriented, ItemKind.BindingLine => Status.Restrained, _ => Status.Disrupted };

        /// <summary>What each person carries unless told otherwise. The two are always different, and the revolver and the flashbang, which have targets they cannot touch, are never issued together, so everyone can act against anything.</summary>
        static readonly (ItemKind a, ItemKind b)[] Belts =
        {
            (ItemKind.FlashGun, ItemKind.DisruptionCharge), (ItemKind.ServiceRevolver, ItemKind.BindingLine), (ItemKind.Resonator, ItemKind.Flashbang),
            (ItemKind.Resonator, ItemKind.DisruptionCharge), (ItemKind.ServiceRevolver, ItemKind.FlashGun), (ItemKind.BindingLine, ItemKind.Flashbang),
            (ItemKind.FlashGun, ItemKind.BindingLine), (ItemKind.ServiceRevolver, ItemKind.FlashGun), (ItemKind.BindingLine, ItemKind.ServiceRevolver),
            (ItemKind.Resonator, ItemKind.BindingLine), (ItemKind.ServiceRevolver, ItemKind.DisruptionCharge), (ItemKind.Resonator, ItemKind.Flashbang),
        };
        public static ItemKind[] Belt(Person p) => new[] { Belts[p.Id % Belts.Length].a, Belts[p.Id % Belts.Length].b };
        /// <summary>Standard issue: not owned, not bought, the same for everyone. Negative ids keep it apart from the organisation's own equipment.</summary>
        public static IEnumerable<Item> Issue(Person p, IEnumerable<ItemKind> kinds) => kinds.Select((k, i) => new Item { Id = -(1 + p.Id * 10 + i), Kind = k, Rarity = Rarity.Common });

        /// <summary>What a field tool does to this entity, in one sentence, or null when it does nothing.</summary>
        public static string Against(ItemKind tool, EntityKind k) => tool switch
        {
            ItemKind.ServiceRevolver => k switch
            {
                EntityKind.Werewolf or EntityKind.Vampire => "A hit staggers it: its next attack cannot overpower anyone and costs one wound at most.",
                EntityKind.Revenant => "A hit puts it on the ground: it loses its next turn.",
                EntityKind.Shapeshifter => "A hit staggers it, and the face slides: its next attack costs one wound at most.",
                EntityKind.Banshee => "She flinches: if she cries on her next turn, it stuns but does not wound.",
                _ => null,
            },
            ItemKind.FlashGun => k switch
            {
                EntityKind.Vampire => "Blinds it: half speed on its next turn, a shorter flit, and no stare.",
                EntityKind.Possession => "Blinds the host: whatever it throws next goes wide.",
                EntityKind.Ghost => "Scatters it for a moment: whatever it throws next goes wide.",
                EntityKind.Shapeshifter => "It has borrowed eyes, and they fail it: half speed on its next turn.",
                EntityKind.Banshee => "She loses sight of you: half as far on her next turn, and her cry carries half as far.",
                EntityKind.Shadow => "Burns a hole in it: half speed on its next turn.",
                _ => "Blinds it: half speed on its next turn.",
            },
            ItemKind.Flashbang => k switch
            {
                EntityKind.Werewolf => "Its ears and eyes are its undoing: half speed on its next turn, and an attack it was about to make breaks off if it has anywhere to go.",
                EntityKind.Vampire => "Blinds it: half speed on its next turn, a shorter flit, and no stare. It still knows whom it wants.",
                EntityKind.Possession => "Stuns the host: whatever it throws next goes wide.",
                EntityKind.Revenant => "Dead eyes, dead ears. It sways, and comes on at half speed.",
                EntityKind.Shapeshifter => "Blinds it: half speed on its next turn.",
                EntityKind.Banshee => "Blinds her: half as far on her next turn, and her cry carries half as far. It does not break a breath.",
                EntityKind.Shadow => "White light from every side: half speed on its next turn.",
                _ => null,
            },
            ItemKind.BindingLine => k switch
            {
                EntityKind.Vampire => "Holds it where it stands through its next turn: no flitting, no mist, nobody overpowered. It can still bite someone beside it.",
                EntityKind.Possession => "Holds the host, unhurt, where they stand through its next turn. It can still throw things.",
                EntityKind.Ghost => "The iron in the line keeps it manifested where it is for another turn.",
                EntityKind.Shapeshifter => "Holds it where it stands through its next turn: it cannot slip away for a new face.",
                EntityKind.Banshee => "Holds her where she stands through her next turn. It does nothing about her voice, and afterwards she is on her guard against having her breath broken.",
                EntityKind.Shadow => "It will not cross the salted iron: held where it is through its next turn.",
                _ => "Holds it where it stands through its next turn: it cannot chase, flee or overpower anyone. It can still claw at someone beside it.",
            },
            _ => k switch
            {
                EntityKind.Werewolf => "Breaks off its next attack.",
                EntityKind.Vampire => "Breaks off its next attack: no flit, no stare, no snuffed lamps.",
                EntityKind.Possession => "Breaks the thing's reach: nothing thrown on its next turn, and its grip does not recover.",
                EntityKind.Revenant => "Slackens its tether: it loses its next turn.",
                EntityKind.Shapeshifter => "Its skin crawls: no attack and no new face on its next turn.",
                EntityKind.Banshee => "Breaks a breath she is drawing: the cry never comes, and she is out of breath at once. That is two openings in one.",
                EntityKind.Shadow => "Thins it: no attack and no lamp put out on its next turn.",
                _ => "Breaks its reach: nothing thrown and nothing moved on its next turn.",
            },
        };
        /// <summary>Why no field tool, and no other specialist's weapon, can end this one.</summary>
        public static string WhyNot(EntityKind k) => k switch
        {
            EntityKind.Werewolf => "It heals from everything but silver.",
            EntityKind.Vampire => "It closes every wound but a stake's.",
            EntityKind.Possession => "The host is not the enemy; only the rite drives out what is riding them.",
            EntityKind.Revenant => "It gets up again for as long as its anchor is whole.",
            EntityKind.Shapeshifter => "Whatever is hurt it grows again; only a body that is fixed in its own shape stays down.",
            EntityKind.Banshee => "She is a voice before she is anything else; only her own voice cancels it.",
            EntityKind.Shadow => "Any other light only moves it along; the arc leaves it no dark side to go to.",
            _ => "It only scatters and gathers again; only a treated plate holds it.",
        };
        /// <summary>What being exposed, enough openings at once, is worth against this entity.</summary>
        public static string ExposedGives(EntityKind k) => k switch
        {
            EntityKind.Werewolf => "A silver hit finishes it.",
            EntityKind.Vampire => "A stake finishes it.",
            EntityKind.Possession => "It cannot resist a verse, and each one bites deeper.",
            EntityKind.Revenant => "Its tether shows: the search area for the anchor closes in.",
            EntityKind.Shapeshifter => "In its own shape, the stabiliser fixes it for good. In a borrowed one, the face comes off.",
            EntityKind.Banshee => "The phase recorder silences her for good.",
            EntityKind.Shadow => "The arc lantern burns it out.",
            _ => "The capture camera is at its best.",
        };
        public static string StatusHelp(Status s) => s switch
        {
            Status.Distracted => "Comes for whoever drew it, and nobody else. An opening for everyone but them.",
            Status.Staggered => "Cannot overpower anyone on its next turn.",
            Status.Disoriented => "Half speed on its next turn; thrown things go wide.",
            Status.Restrained => "Cannot leave the spot on its next turn.",
            _ => "Cannot attack or use its powers on its next turn.",
        };
    }
}

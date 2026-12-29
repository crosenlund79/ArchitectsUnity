namespace Architects.Tactics
{
    /// <summary>Why each kind of evidence fits the entities it fits. The sentences explain the masks in <see cref="Evidence"/> and decide nothing.</summary>
    public static partial class Catalog
    {
        public static string Why(EvidenceKind k, int fits) => k switch
        {
            EvidenceKind.Fur => "Only a werewolf sheds. None of the others leaves hair behind.",
            EvidenceKind.ClawMarks => "It takes a body that tears at walls: a werewolf's claws or a revenant's broken fingers. The others do not leave marks like these.",
            EvidenceKind.Carcass => "Something fed here. Werewolves and vampires feed on stock; the others do not feed.",
            EvidenceKind.BloodVials => "Only a vampire keeps blood for later.",
            EvidenceKind.BloodTrace => "Blood that somebody cleaned up means a feeder with something to hide: a vampire or a werewolf.",
            EvidenceKind.Coffin => "Only a vampire sleeps in its own earth.",
            EvidenceKind.GraveSoil => "Earth from a grave clings to those who rest in one: a revenant or a vampire.",
            EvidenceKind.Writing => "Script like this is left by a mind without a body of its own: a possessing entity or a ghost.",
            EvidenceKind.Emf => "Ghosts, possessing entities and revenants disturb the field. Werewolves and vampires do not move the needle.",
            EvidenceKind.Photograph => "Only a ghost shows on a treated plate where nobody was standing.",
            EvidenceKind.Keepsake => "The dead hold on to objects: a revenant to its anchor, a ghost to what was once its own. The living and the undead in disguise do not.",
            EvidenceKind.Innocent => "The occupant is neither the entity nor its host. That leaves the ones that do not hide in a person: a revenant or a ghost.",
            _ when fits == Mask(EntityKind.Werewolf) => "Fever heat and wounds that heal too fast belong to a werewolf.",
            _ when fits == Mask(EntityKind.Vampire) => "Cold, without a pulse, and still walking: only a vampire.",
            _ when fits == Mask(EntityKind.Possession) => "A dead language spoken without knowing it comes from whatever is riding the host.",
            _ when fits == Mask(EntityKind.Possession, EntityKind.Vampire) => "Eyes like that belong to a vampire or to a host who is no longer looking out of them.",
            _ when fits == Mask(EntityKind.Werewolf, EntityKind.Vampire) => "The caution of something that is hunted and knows what it is: a werewolf or a vampire in disguise.",
            _ => $"This fits {Finding.AnyOf(fits)} and none of the others.",
        };
    }
}

namespace Architects.Tactics
{
    /// <summary>Why each kind of evidence fits the entities it fits. The sentences explain the masks in <see cref="Evidence"/> and decide nothing.</summary>
    public static partial class Catalog
    {
        public static string Why(EvidenceKind k, int fits) => k switch
        {
            EvidenceKind.Fur => "Only a werewolf sheds. None of the others leaves hair behind.",
            EvidenceKind.ClawMarks => "It takes a body that tears at walls: a werewolf's claws or a revenant's broken fingers. None of the others leaves marks like these.",
            EvidenceKind.Carcass => "Something fed here. Werewolves and vampires feed on stock; the others do not feed.",
            EvidenceKind.BloodVials => "Only a vampire keeps blood for later.",
            EvidenceKind.BloodTrace => "Blood that somebody cleaned up means a feeder with something to hide: a vampire or a werewolf.",
            EvidenceKind.Coffin => "Only a vampire sleeps in its own earth.",
            EvidenceKind.GraveSoil => "Earth from a grave clings to those who rest in one: a revenant or a vampire.",
            EvidenceKind.Writing => "Script like this is left by a mind without a body of its own: a possessing entity or a ghost.",
            EvidenceKind.Emf => "Ghosts, possessing entities and revenants disturb the field. Nothing else we know moves the needle.",
            EvidenceKind.Photograph => "Only a ghost shows on a treated plate where nobody was standing.",
            EvidenceKind.Keepsake => "The dead hold on to objects: a revenant to its anchor, a ghost to what was once its own. The living and the undead in disguise do not.",
            EvidenceKind.Innocent => "The occupant is neither the entity nor its host. That leaves the ones that never hide in a person: a revenant, a ghost, a banshee or a shadow.",
            EvidenceKind.ShedSkin => "Only a shapeshifter takes a person off again. What it leaves is whole, with the nails still in it.",
            EvidenceKind.Likeness => "Somebody here lives under a name and a face that are not theirs: a shapeshifter that copied them, or a vampire that has used the name too long.",
            EvidenceKind.OddTracks => "The same feet changed on the way. Two things walk in one shape and arrive in another: a shapeshifter and a werewolf.",
            EvidenceKind.Tremor => "A note that goes on in glass and water after the voice has stopped. Only a banshee leaves one, and only where she stands.",
            EvidenceKind.ShiveredGlass => "Glass broken from the middle outwards, by a voice. A banshee's cry does that, and so does what screams through a possessed host.",
            EvidenceKind.FallenBirds => "Killed in the air, without a wound. A banshee's cry stops a small heart; so does the cold inside a shadow.",
            EvidenceKind.LooseShadow => "A shadow that stayed when whatever cast it had gone, or never was. Only one thing is made of that.",
            EvidenceKind.DrainedLamp => "Filament whole, current on, and no light. Ghosts empty a lamp in passing, and a shadow feeds on them.",
            EvidenceKind.WireTag => "It says nothing about what is here, only that somebody has numbered it. No creature we know of numbers itself.",
            EvidenceKind.Suture => "It says nothing about what is here, only that somebody has worked on it, and that it held still.",
            _ when fits == Mask(EntityKind.Werewolf) => "Fever heat and wounds that heal too fast belong to a werewolf.",
            _ when fits == Mask(EntityKind.Vampire) => "Cold, without a pulse, and still walking: only a vampire.",
            _ when fits == Mask(EntityKind.Possession) => "A dead language spoken without knowing it comes from whatever is riding the host.",
            _ when fits == Mask(EntityKind.Possession, EntityKind.Vampire) => "Eyes like that belong to a vampire or to a host who is no longer looking out of them.",
            _ when fits == Bit(EntityKind.Shapeshifter) => "A body put together from the outside in. Only a shapeshifter gets the inside wrong.",
            _ when fits == Mask(EntityKind.Shapeshifter, EntityKind.Possession) => "Somebody else is answering for this person: a shapeshifter that learned the answers, or something riding them that never did.",
            _ when fits == Mask(EntityKind.Werewolf, EntityKind.Vampire) => "The caution of something that is hunted and knows what it is: a werewolf or a vampire in disguise.",
            _ => $"This fits {Finding.AnyOf(fits)} and none of the others.",
        };
    }
}

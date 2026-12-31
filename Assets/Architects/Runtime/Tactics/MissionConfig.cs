using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>Every mission number worth tuning. Edit Assets/Architects/Settings/MissionConfig.asset; no code change needed. Equipment and rarity numbers are in <see cref="Catalog"/>.</summary>
    [CreateAssetMenu(menuName = "Architects/Mission Config")]
    public sealed class MissionConfig : ScriptableObject
    {
        [Header("Investigators")]
        public int ActionPoints = 3;
        public int Health = 3;
        public float StridePerAp = 6, StrideHurt = 5, StrideCarrying = 4;
        [Tooltip("Metres a veteran walks further for each action point.")] public float VeteranStride = 1;
        public float ViewHalfAngle = 65, TorchHalfAngle = 27, TorchRange = 10, SightLit = 26, SightDim = 8, SightDark = 2.3f;
        public int FadeTurns = 5;
        [Header("Action costs")]
        public int TreatAp = 1, SteadyAp = 1, CarryAp = 1, HideAp = 1, HandOverAp = 1, CacheAp = 1, ConfrontAp = 1, SealAp = 1, DestroyAp = 2;
        [Header("Automatic investigation")]
        public float Perception = 4.5f, PerceptionLit = 7, BehaviourRange = 2.6f, TechnicianBonus = 2;

        [Header("Aggression (0-100; 100 is hostile)")]
        public float AggressionStart = 4, PerTurn = 1, PerExtraInvestigator = 1.1f, Arrival = 2, Lair = 6, CacheOpen = 5, Provoke = 15, Display = 2.5f, WrongAnchor = 22, Seal = 12, Instrument = 1, FailedConfront = 6;
        [Tooltip("A detective on the property takes the edge off intrusions.")] public float DetectiveCalm = .75f;
        [Tooltip("A studied entity is provoked less by the same behaviour.")] public float InsightCalm = .85f;
        public float Uneasy = 35, Agitated = 65, Edge = 90;

        [Header("Entities")]
        public float WolfSpeed = 11, VampireBlink = 9, VampireWalk = 6, RevenantSpeed = 9, HostSpeed = 4, OccupantSpeed = 5;
        public float ThrowHit = .45f, ChantResist = .25f, ChorusBonus = 5, ChorusResist = .1f, OccultistVerse = 5;
        public int GhostCalmAfter = 4, PhysicianHeal = 1;
        public float ManifestChance = .2f;

        [Header("Openings")]
        [Tooltip("Openings that must hold at once for a hit to finish it.")] public int WolfOpenings = 3, WolfOpeningsPair = 2, VampireOpenings = 3;
        [Tooltip("Openings at which the possession, the revenant and the ghost are exposed.")] public int OtherOpenings = 2;
        [Tooltip("Each opening multiplies its chance to evade by this.")] public float OpeningEvade = .6f;
        public int BlindAp = 1, DrawAp = 1, BraceAp = 1;
        public float BlindRange = 7, BlindSlow = .5f, DrawRange = 16, StalkSpeed = 14, DoorSmash = 4;
        [Tooltip("Turns a wounded werewolf must circle undisturbed before the silver works its way out.")] public int WoundCloses = 2;
        [Tooltip("A shot with every opening it needs, from this close, cannot miss.")] public float SureRange = 5;

        [Header("Field tools")]
        [Tooltip("Chance to take hold of something that has nothing else on it. With anything already on it, both are certain.")] public float ResonatorHold = .8f, LineHold = .7f;
        [Tooltip("Chance to step out of a lead bullet's way, unless something is already on it.")] public float WolfDodge = .2f, VampireDodge = .3f;
        [Tooltip("Metres around the spot where a flashbang lands that it reaches.")] public float BangRadius = 2.5f;
        [Tooltip("Action points it costs an investigator caught in one, on their next turn.")] public int DazedAp = 1;
        [Tooltip("Each opening improves a capture plate by this.")] public float PlateOpening = .12f;
        [Tooltip("Each opening takes this off the chance that a verse is resisted; exposed, it cannot resist.")] public float VerseOpening = .06f;
        [Tooltip("Added to every verse while it is exposed.")] public int VerseExposed = 6;
        [Tooltip("Smallest search area a visible tether leaves, in metres.")] public float TetherMin = 2;

        [Header("Capture and rescue")]
        [Tooltip("Extra turns when only one investigator is left to come for the captive.")] public int LoneRespite = 1; [Tooltip("Extra turns for everyone.")] public int Respite = 0;
        [Tooltip("Metres it drags a captive in one turn.")] public float WolfDrag = 8, VampireDrag = 6;
        [Tooltip("What a shut door costs it with its hands full.")] public float DragDoor = 3;
        [Tooltip("Added to its speed for everyone it has killed or turned.")] public float FedSpeed = 2;
        [Tooltip("Extra turns a vampire needs when its coffin is sealed.")] public int SealedRespite = 1;
        public int PullAp = 1;

        [Header("Bracing yourself")]
        [Tooltip("What it costs to brace for the entity's next turn.")] public int GuardAp = 2;
        [Tooltip("Chance to hold against claws, teeth and hands. Someone alone holds a little less often.")] public float GuardHold = .75f, GuardAlone = .1f;
        [Tooltip("What bracing leaves of the chance that something thrown hits.")] public float GuardThrow = .4f;

        [Header("Reconnaissance")]
        [Tooltip("Share of the usual restlessness each turn, and for what is found, while nobody knows the team is there.")] public float CovertPerTurn = .5f;
        [Tooltip("New traces that make a night worth having.")] public int IntelNeeded = 2;
        public float SneakStride = .6f, Heard = 4, Spotted = 6, Close = 3, OccupantSaw = 5;

        [Header("Assignments and circumstances")]
        public float StrideLeading = 4.5f, RelicTaken = 12, Witness = 25, WitnessAlone = 2, WaryPerVisit = 6, WaryRoused = 6, Prepared = 8;
        [Tooltip("Metres within which a hostile entity is a danger to a civilian, and within which an investigator keeps them safe.")] public float GuestDanger = 4, GuestCover = 3;
        public int LeadAp = 1, RelicAp = 1, FuseAp = 1, PryAp = 2;
        public float MainsOut = .2f, Boarded = .4f, OtherWayIn = .6f;

        [Header("Things in the dark")]
        [Tooltip("Openings that finish a shapeshifter in its own shape, a banshee or a shadow; and for a team of two.")] public int ThingOpenings = 3, ThingOpeningsPair = 2;
        public float ShifterSpeed = 8, BansheeGlide = 6, ShadowSpeed = 10;
        [Tooltip("Chance each calm turn that a banshee is heard, or that a shadow empties a lamp.")] public float KeenChance = .35f, DimChance = .3f;
        [Tooltip("Metres a cry reaches with a clear line, and within which it wounds.")] public float CryRange = 12, CryWounds = 6; [Tooltip("Metres every cry carries farther than the one before it, both ways.")] public float CryGrows = 2; [Tooltip("How many times it grows.")] public int CryGrowth = 4;
        [Header("Creatures that belong to somebody")] [Tooltip("How near its anchor somebody has to be for the clerk to be called back, how far off it has to be, and turns between two calls.")] public float CallNear = 4, CallFar = 7; public int CallRest = 4;
        [Tooltip("Turns an Architect stays once it has been found, and metres within which it can be spoken to.")] public int AudienceTurns = 12; public float AudienceNear = 3;
        [Tooltip("Metres within which a phase recorder takes her voice down.")] public float VoiceRange = 22;
        [Tooltip("What every opening adds to the recorder's chance to match her voice.")] public float RecorderOpening = .12f;

        public static MissionConfig Default() => CreateInstance<MissionConfig>();
    }
}

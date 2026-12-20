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
        public float ViewHalfAngle = 65, TorchHalfAngle = 27, TorchRange = 10, SightLit = 26, SightDim = 8, SightDark = 2.3f;
        public int FadeTurns = 5;
        [Header("Action costs")]
        public int TreatAp = 1, SteadyAp = 1, CarryAp = 1, HideAp = 1, HandOverAp = 1, CacheAp = 1, ConfrontAp = 1, SealAp = 1, DestroyAp = 2;
        [Header("Automatic investigation")]
        public float Perception = 4.5f, PerceptionLit = 7, BehaviourRange = 2.6f, TechnicianBonus = 2;

        [Header("Aggression (0-100; 100 is hostile)")]
        public float AggressionStart = 4, PerTurn = 1, PerExtraInvestigator = 1.1f, Arrival = 2, Lair = 6, CacheOpen = 5, Provoke = 15, Display = 2.5f, WrongAnchor = 22, Seal = 12, Instrument = 1, FailedConfront = 6;
        [Tooltip("A detective on the property takes the edge off intrusions.")] public float DetectiveCalm = .75f;
        public float Uneasy = 35, Agitated = 65, Edge = 90;

        [Header("Entities")]
        public float WolfSpeed = 11, VampireBlink = 9, VampireWalk = 6, RevenantSpeed = 6, HostSpeed = 4, OccupantSpeed = 5;
        public float ThrowHit = .45f, ChantResist = .25f, ChorusBonus = 5, ChorusResist = .1f, OccultistVerse = 5;
        public int GhostCalmAfter = 4, PhysicianHeal = 1;
        public float ManifestChance = .2f;

        [Header("The hunt: werewolf and vampire")]
        [Tooltip("Openings that must hold at once for a hit to finish it. Two of the vampire's four last, so it needs one more.")] public int WolfOpenings = 2, VampireOpenings = 3;
        [Tooltip("Each opening multiplies its chance to evade by this.")] public float OpeningEvade = .6f;
        public int BlindAp = 1, DrawAp = 1, BraceAp = 1;
        public float BlindRange = 7, BlindSlow = .5f, DrawRange = 16, StalkSpeed = 14, DoorSmash = 4;
        [Tooltip("Turns a wounded werewolf must circle undisturbed before the silver works its way out.")] public int WoundCloses = 2;
        [Tooltip("A shot with every opening it needs, from this close, cannot miss.")] public float SureRange = 5;

        [Header("Capture and rescue")]
        [Tooltip("Metres it drags a captive in one turn.")] public float WolfDrag = 8, VampireDrag = 6;
        [Tooltip("What a shut door costs it with its hands full.")] public float DragDoor = 3;
        [Tooltip("Added to its speed for everyone it has killed or turned.")] public float FedSpeed = 2;
        [Tooltip("Extra turns a vampire needs when its coffin is sealed.")] public int SealedRespite = 1;
        public int PullAp = 2;

        public static MissionConfig Default() => CreateInstance<MissionConfig>();
    }
}

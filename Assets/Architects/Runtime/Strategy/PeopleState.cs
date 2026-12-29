using System;

namespace Architects.Strategy
{
    /// <summary>Temperament. The first six come in pairs that rub each other the wrong way; the rest only bring people together.</summary>
    [Flags] public enum Trait { None = 0, Plain = 1, Private = 2, Orderly = 4, Restless = 8, Devout = 16, Sceptic = 32, Wry = 64, Tender = 128, Bookish = 256, Outdoors = 512 }
    /// <summary>What somebody is good at besides their profession. None of it touches the fighting.</summary>
    public enum Strength { None, SteadyHands, Hardy, NightOwl, PatientReader, GoodEar, Unshaken, GoodCompany, CleverHands }
    /// <summary>Whom somebody could fall for. Their own business: used by the rules, never shown.</summary>
    public enum Leaning { Nobody, Women, Men, Either }
    public enum BondStage { Acquaintance, Friend, Close, Courting, Couple }
    public enum MemoryKind { Joined, Night, Rescue, Saved, Wound, Loss, Promotion, Learned, Friendship, Love, Quarrel, Peace, Apart, Home }

    /// <summary>Something somebody will not forget, in the words of their file.</summary>
    [Serializable] public sealed class Memory { public int Day; public MemoryKind Kind; public string Text; public int With = -1, Incident = -1; }

    /// <summary>What there is between two people. One record a pair, the lower number first. It grows from what they go through, not from anything the player presses.</summary>
    [Serializable]
    public sealed class Bond
    {
        public int A, B, Met, Since, Warmth, Nights, Shifts, Evenings, Rescues, Apart; public BondStage Stage; public bool Home;
        /// <summary>Whether there could ever be more in it than friendship: fixed when they meet, unknown to anybody.</summary>
        public int Spark;
        public string Strain = ""; public int StrainedOn = -1, StrainEnds = -1; public bool Strained => StrainedOn >= 0; public bool Partners => Stage >= BondStage.Courting;
        public bool Has(int id) => A == id || B == id; public int Other(int id) => A == id ? B : A;
    }

    /// <summary>Something noticed about the station in passing.</summary>
    [Serializable] public sealed class Moment { public int Day, A, B; public string Text; }
}

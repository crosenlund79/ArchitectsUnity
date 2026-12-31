using System;
using System.Collections.Generic;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>What somebody is doing until told otherwise. Only people on standby can be sent out.</summary>
    public enum Duty { Standby, Research, Construction, Workshop, Monitoring, Interpretation, Recovery, Leave, Observation }
    /// <summary>Followed: this part of a connected investigation is done, and it has led on to another place.</summary>
    public enum IncidentState { Open, Closed, Faded, Tragedy, Followed }
    public enum SignalKind { Carrier, Voices, Numbers, Tones }

    /// <summary>Somebody on the station's books, alive or not. Carries their own particulars so that later recruits need no fixed roster.</summary>
    [Serializable]
    public sealed class Agent
    {
        public int Id; public string Name, Avatar, Title, Bio; public bool Female; public Expertise Skill; public int Capacity = 2, Xp, Missions, Closed, Joined;
        /// <summary>Wounds not yet healed, and how far the healing of the next one has come.</summary>
        public int Wounds, Mending;
        public Duty Duty; public string Job = ""; public int Since; public int FreeOn; public int Died = -1; public string Fate;
        public bool Alive => Died < 0; public string First => Name.Split(' ')[0];
        // who they are (PersonnelCatalog), and what has become of them here
        public int Born; public string Origin, Background, Manner, Away, Keeps; public Trait Traits; public Strength Strength; public Leaning Leaning; public List<Memory> Memories = new(); public List<string> Mementos = new();
        /// <summary>Days spent on each duty, by its number; long practice makes up for training.</summary>
        public List<int> Practice = new(); public Expertise Taught; public int Neutralized, Rescues, Taken, Injuries, BedDays, InBed;
        /// <summary>How many days a loss or a bad night still weighs on them, and what it was.</summary>
        public int Burden; public string Weighs = ""; public bool Burdened => Burden > 0;
        public int Age(int day) => Campaign.DateOf(day).Year - Born;
        public int Rank => Xp >= StrategyCatalog.VeteranXp ? 2 : Xp >= StrategyCatalog.SeasonedXp ? 1 : 0;
        public int Carries => Capacity + (Rank >= 1 ? 1 : 0);
        public Catalog.Person Person => new(Id, Name, Avatar, Female, Skill, Carries, Title, Bio) { Rank = Rank, Hurt = Math.Min(Wounds, 2) };
        public static Agent From(Catalog.Person p, int day) => new() { Id = p.Id, Name = p.Name, Avatar = p.Avatar, Title = p.Title, Bio = p.Bio, Female = p.Female, Skill = p.Skill, Capacity = p.Capacity, Joined = day, FreeOn = day };
    }

    /// <summary>Something happening in the region. The seed, place and entity fix the case; the rest is what has become of it.</summary>
    [Serializable]
    public sealed class Incident
    {
        public int Id, Seed, Opened, Stage, NextOn, Cleared, Visits, Ended = -1; public EntityKind Truth; public string Site, Family, Source; public IncidentState State; public List<int> Leads = new(); public bool Established, Read; public List<string> News = new();
        public bool Live => State == IncidentState.Open;
        /// <summary>Somebody or something else wanted there, and whether that has been settled. Roused: how often it has turned on a team. Paid: the county has paid for intelligence once.</summary>
        public Aim Special; public bool SpecialDone, Paid; public int Roused; public List<int> Emptied = new();
        /// <summary>The connected investigation this belongs to, which part of it, and the earlier case at the same place that it goes back to.</summary>
        public string Thread = ""; public int Step, Of = -1; /// <summary>The Listening Room has placed something in one of its rooms.</summary>
        public bool Heard; /// <summary>A ghost was seen in its own room: the next team starts from there.</summary>
        public bool SeenAtHome; /// <summary>The rooms our people have stood in, by their letter on the plan, and the room a ghost keeps to, as far as they could tell.</summary>
        public string Rooms = "", Room = ""; public bool RoomSure; /// <summary>What was known of when the file was opened: 0 for cases from before M009, which keep to the first five entities.</summary>
        public int Edition; /// <summary>The written case (CaseCatalog) this is, if it is one.</summary>
        public string Written = ""; /// <summary>Whose creature it is, if it is anybody's, and whether we know.</summary>
        public Patron Patron; public bool PatronKnown;
        public int Pool => Edition == 0 ? Catalog.Classic : Catalog.AllEntities;
    }

    /// <summary>A connected investigation (InquiryCatalog): which part it has reached and when the next opens. ReadyOn: the day the laboratory is done with what was found last.</summary>
    [Serializable] public sealed class Inquiry { public string Id; public int Step, Began, NextOn, ReadyOn; public bool Waiting, Late, Done, Failed; public List<string> Links = new(); /// <summary>For the investigation that begins at the receivers: 0 intercepted, 1 located, 2 there is something to ask, 3 what followed.</summary>
        public int Phase; public bool Heard, Answered; }

    /// <summary>One catalogued piece of evidence. It teaches something once the case it came from has been established.</summary>
    [Serializable] public sealed class Exhibit { public int Id, Incident, Day, Piece; public EvidenceKind Kind; public string Title, Text, Where; }

    /// <summary>Progress on a study or a building job. Absent means not begun.</summary>
    [Serializable] public sealed class Work { public string Id; public int Done; public bool Finished; public int FinishedOn; }

    [Serializable] public sealed class Recording
    {
        public int Id, Day, Progress; public SignalKind Kind; public string Text, Meaning; public bool Read; /// <summary>What the operator took it for, the case it concerns (0 for none), and whether that is established or only a guess in the margin.</summary>
        public Heed Sort; public int About; public bool Sure, Story; public string Window = "";
    }

    /// <summary>One line of the station's day book.</summary>
    [Serializable] public sealed class DayEntry { public int Day; public string Head, Text; public bool Key; public int Incident = -1; }

    /// <summary>What one night in the field came to, kept with the case.</summary>
    [Serializable]
    public sealed class Debrief
    {
        public int Incident, Day, Turns, Found, Total, Fee, Cash, Cost; public Outcome Outcome; public bool Knew; public EntityKind Truth; public string Title; /// <summary>What they were sent for, whether they got it, and where it points.</summary>
        public Aim Aim; public string Link, LinkText, Next, Brought, Witnessed; public bool Unseen;
        public List<string> Equipment = new(), LostEquipment = new(), Verses = new(), Exhibits = new(), Rescued = new(); public int Reissued; public List<Return> People = new();
        [Serializable] public sealed class Return { public int Agent; public string Name, State; public bool Lost, Rescued, Promoted; public int Wounds, Xp; public string Note; }
    }
}

using System;
using System.Collections.Generic;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>What an Architect makes of one person. It need not be what it makes of the station.</summary>
    public enum Attitude { Unaware, Curiosity, Respect, Concern, Distrust, Irritation, Hostility }

    /// <summary>How far it has got between the station and one of them.</summary>
    [Serializable]
    public sealed class Presence
    {
        public Patron Who; public int Contacts, NextOn, NextCase, Since = -1, MetOn = -1, Cases; /// <summary>We have its volume; it has asked for it; it has it back.</summary>
        public bool Volume, Returned, Truce; public List<string> Said = new(); public bool Met => MetOn >= 0;
    }

    /// <summary>One message, with the reply that was given to it. Reply -1: none yet, or none asked for.</summary>
    [Serializable] public sealed class Contact { public int Id, Day, Agent = -1, Incident = -1, Reply = -1, RepliedOn = -1; public string Letter, Text; public Patron Who; public bool Read; }

    /// <summary>Something one of them has seen one of our people do, and how it came to know. There is nothing else that it goes by.</summary>
    [Serializable] public sealed class Dealing { public int Day, Agent, Incident = -1; public Patron Who; public Tie What; public string How; }
}

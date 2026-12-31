using System;

namespace Architects.Strategy
{
    /// <summary>What sort of thing somebody at the receivers thinks they have heard, before anybody has worked on it.</summary>
    public enum Heed { Unexplained, Pattern, Report, Place, Warning }
    /// <summary>How long and how closely somebody listens back.</summary>
    public enum Depth { Brief, Long, Deep }
    /// <summary>What whoever reads the recordings is asked to look for first.</summary>
    public enum Focus { Anything, Cases, Laboratory, Places }

    /// <summary>An observation being held at the desk right now. Target is "carrier", "listener" or the number of a case.</summary>
    [Serializable] public sealed class Watch { public string Target = ""; public Depth Depth; public int Agent = -1, Left; public bool On => Agent >= 0 && Left > 0; }

    /// <summary>An observation that has been held, and what came of it. About is the case it concerns, 0 for none.</summary>
    [Serializable] public sealed class Observation { public int Id, Day, Agent, About; public Depth Depth; public string Target, Title, Text, Cost, Image; public bool Clear, Noticed; }

    /// <summary>A night or two when something comes through better than usual, known in advance.</summary>
    [Serializable] public sealed class Window { public string Id; public int Told, Opens, Closes; public bool Heard, Over; }
}

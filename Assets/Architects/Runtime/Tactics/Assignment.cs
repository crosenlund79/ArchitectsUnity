using System;
using System.Collections.Generic;
using System.Linq;

namespace Architects.Tactics
{
    /// <summary>What a team is sent out to do. Ending the haunting closes the case whatever the assignment was.</summary>
    public enum Aim { Neutralize, Recon, Rescue, Recover, Protect, Anchor, Survive }

    /// <summary>One objective as it stands. Met: what had to be done there is done, and it counts once somebody gets away with it.</summary>
    public sealed record Goal(string Text, string How, string Icon, bool Primary, bool Met = false, bool Done = false, bool Failed = false);

    /// <summary>The words a connected investigation gives an assignment: what is being looked for, and who. Anything left out is drawn from the seed.</summary>
    public sealed class Brief { public string Purpose, Relic, RelicText, Guest, GuestRole; public bool GuestFemale; }

    public static class Aims
    {
        public static readonly Aim[] All = (Aim[])Enum.GetValues(typeof(Aim));
        public static string Name(Aim a) => a switch { Aim.Recon => "Reconnaissance", Aim.Rescue => "Missing person", Aim.Recover => "Recovery", Aim.Protect => "Protect a witness", Aim.Anchor => "Break the anchor", Aim.Survive => "Get out alive", _ => "Investigate and end it" };
        public static string Icon(Aim a) => a switch { Aim.Recon => "recon", Aim.Rescue => "rescue", Aim.Recover => "artifact", Aim.Protect => "witness", Aim.Anchor => "anchor_stone", Aim.Survive => "survive", _ => "suspicion" };
        public static string About(Aim a) => a switch
        {
            Aim.Recon => "One or two people go in unannounced, learn what they can and leave. Two traces, or knowing what it is, make the night a success, though it stays where it is. Being found out is not a failure: fight, or get out.",
            Aim.Rescue => "Somebody is missing on the property. Find them, take them with you and bring them to the van. What haunts the place can wait for another night.",
            Aim.Recover => "Something is hidden there that we need. Find it, take it, and get it to the van. Taking it will not go unnoticed.",
            Aim.Protect => "Somebody who has seen it is still inside, and it knows. Reach them, keep somebody beside them, and get them out, or end it with them alive.",
            Aim.Anchor => "It is a revenant. Find what it is tied to and destroy it.",
            Aim.Survive => "It has shown itself with the team deep inside. Nobody has to win this one: reach the van.",
            _ => "Find out what it is, then put an end to it with the right countermeasure.",
        };
        /// <summary>Not everything fits every entity: only a revenant has an anchor.</summary>
        public static bool Fits(Aim a, EntityKind k) => a != Aim.Anchor || k == EntityKind.Revenant;
        public static int MinTeam(Aim a) => a == Aim.Recon ? 1 : 2;
        public static int MaxTeam(Aim a) => a == Aim.Recon ? 2 : 4;
        /// <summary>What the county pays when this is done and the haunting is not, as a share of a closed case.</summary>
        public static float Share(Aim a) => a switch { Aim.Recon => .3f, Aim.Rescue => .6f, Aim.Recover => .45f, Aim.Protect => .6f, Aim.Survive => .15f, _ => 1 };
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Architects.Tactics
{
    public enum OccupantRole { Innocent, Entity, Host }
    public sealed record OccupantDef(string Name, string Avatar, bool Female, OccupantRole Role, string Line);

    /// <summary>A preliminary research lead. It tests one suspect: it can rule that one out, never confirm it.</summary>
    public sealed class Research
    {
        public EntityKind Tests; public string Title, Source, Yes, No; public bool Done;
    }

    /// <summary>
    /// The case file: what is known before the team drives out. Seeded, so the same case number always describes the same haunting.
    /// The report is honest but ambiguous; research narrows the suspects without guaranteeing an identification.
    /// </summary>
    public sealed class Case
    {
        public int Seed; public EntityKind Truth; public string Family, Title, Date, Summary; public OccupantDef Occupant; public readonly List<string> Report = new();
        public readonly List<EntityKind> Suspects = new(); public readonly List<Research> Leads = new(); public int Cleared; public int ResearchBudget = 2;
        public int ResearchLeft => ResearchBudget - Leads.Count(l => l.Done);
        /// <summary>Suspects still standing after research, as a mask.</summary>
        public int Candidates { get { int m = 0; foreach (var s in Suspects) m |= Catalog.Bit(s); return m & ~Cleared; } }

        static readonly string[] Families = { "Brandt", "Hollis", "Whitlock", "Pryor", "Kessler", "Dunmore" };
        static readonly string[] Months = { "September", "October", "November" };

        static readonly Dictionary<EntityKind, string[]> Witness = new()
        {
            [EntityKind.Werewolf] = new[] { "A neighbour heard something large moving in the corn, then a man's voice calling a dog the family does not own.", "Three ewes lost from the Pryor flock this month, the fence pushed outward.", "The occupant has been seen walking the county road at night, barefoot, in October.", "Scratches on the back door at shoulder height, as if from something standing.", "The family dog ran off in August and will not come back to the house." },
            [EntityKind.Vampire] = new[] { "Nobody in town has seen the occupant before sunset since the spring.", "Two heifers found weak and pale in the lower field, as if they had been bled.", "The occupant never eats when visitors stay for supper.", "A long crate was delivered in September. Nobody saw it opened.", "The family dog ran off in August and will not come back to the house." },
            [EntityKind.Possession] = new[] { "The occupant has been talking in their sleep, in a language nobody recognises.", "Furniture is found rearranged every morning.", "The family doctor was called out twice last month and left both times without a word.", "The radio in the study tunes itself between stations.", "Scratches on the walls of a bedroom, from the inside." },
            [EntityKind.Revenant] = new[] { "A family member was buried in March. Neighbours swear they have seen him at the fence since.", "Fresh earth on the porch boards every morning, swept away every evening.", "Something heavy walks the yard at night and does not answer when called.", "Scratches on the back door at shoulder height, as if from something standing.", "The radio in the study tunes itself between stations." },
            [EntityKind.Ghost] = new[] { "Footsteps upstairs when everyone is downstairs.", "A girl in an old-fashioned dress seen at the window of an empty room.", "Doors close by themselves, always the same ones.", "Writing appeared on the wallpaper overnight and would not wash off.", "The radio in the study tunes itself between stations." },
        };

        static readonly Dictionary<EntityKind, (string title, string source, string yes, string no)> Lead = new()
        {
            [EntityKind.Werewolf] = ("Lunar almanac and the sheriff's log", "County sheriff", "The incidents fall on the nights around the full moon. A werewolf remains possible.", "No pattern with the moon at all. Not a werewolf."),
            [EntityKind.Vampire] = ("Newspaper archive and land registry", "The Courier, county clerk", "Someone came to the property last year whom nobody can describe in daylight. A vampire remains possible.", "Nobody new has come near the property in years. Not a vampire."),
            [EntityKind.Possession] = ("The family doctor's case notes", "Dr. Ambrose", "A sudden change of character three weeks ago that no medicine touched. A possession remains possible.", "Everyone in the house is as they always were. Not a possession."),
            [EntityKind.Revenant] = ("County burial register", "County clerk", "A death in the family this spring, buried close by. A revenant remains possible.", "No recent burial connected to the property. Not a revenant."),
            [EntityKind.Ghost] = ("Deed history and old inquests", "County archive", "A death in the house decades ago, never properly explained. A ghost remains possible.", "Nobody has ever died in the house. Not a ghost."),
        };

        public static Case Make(int seed, EntityKind? force = null)
        {
            var r = new Random(seed * 7919 + 13); var c = new Case { Seed = seed, Truth = force ?? (EntityKind)r.Next(5) };
            c.Family = Families[r.Next(Families.Length)]; c.Date = $"{Months[r.Next(3)]} {1962 + r.Next(4)}"; c.Title = $"The {c.Family} farmhouse"; c.Occupant = Choose(c, r);
            var pool = Witness[c.Truth].OrderBy(_ => r.Next()).Take(3).ToList(); c.Report.AddRange(pool);
            c.Report.Add(c.Occupant == null ? "Nobody has answered the telephone at the house since Tuesday. The lights are still on." : c.Occupant.Line);
            c.Suspects.Add(c.Truth); foreach (var k in Enum.GetValues(typeof(EntityKind)).Cast<EntityKind>().Where(k => k != c.Truth).OrderBy(_ => r.Next()).Take(3)) c.Suspects.Add(k);
            c.Suspects.Sort();
            foreach (var s in c.Suspects) { var l = Lead[s]; c.Leads.Add(new Research { Tests = s, Title = l.title, Source = l.source, Yes = l.yes, No = l.no }); }
            c.Summary = c.Occupant == null ? "The county has authorised an investigation of the property. Nobody is expected to meet you." : $"The county has authorised an investigation. {c.Occupant.Name} has agreed to let you in.";
            return c;
        }

        static OccupantDef Choose(Case c, Random r)
        {
            string f = c.Family; double roll = r.NextDouble();
            OccupantDef Farmer(OccupantRole role) => new($"Edgar {f}", "Farmer", false, role, $"Edgar {f}, 46, works the farm. His wife took the children to her sister's in the summer.");
            OccupantDef Wife(OccupantRole role) => new($"Irene {f}", "Housewife", true, role, $"Irene {f}, 41, keeps the house. Her husband has been away more than he has been home.");
            OccupantDef Lodger(OccupantRole role) => new("Silas Marlowe", "Guest", false, role, $"Mr. Silas Marlowe bought the {f} place last year. Pleasant, they say. Keeps to himself.");
            return c.Truth switch
            {
                EntityKind.Werewolf => roll < .6 ? Farmer(OccupantRole.Entity) : Wife(OccupantRole.Entity),
                EntityKind.Vampire => Lodger(OccupantRole.Entity),
                EntityKind.Possession => roll < .6 ? Wife(OccupantRole.Host) : Farmer(OccupantRole.Host),
                EntityKind.Revenant => roll < .5 ? Wife(OccupantRole.Innocent) with { Line = $"Irene {f}, 41, widowed in March. She has asked the county for help." } : roll < .75 ? Lodger(OccupantRole.Innocent) : null,
                _ => roll < .45 ? Farmer(OccupantRole.Innocent) : roll < .75 ? Lodger(OccupantRole.Innocent) : null,
            };
        }

        /// <summary>Spends one research. Returns the finding; rules the tested suspect out when it is not the truth.</summary>
        public string Investigate(Research l)
        {
            if (l.Done || ResearchLeft <= 0) return null; l.Done = true;
            if (l.Tests == Truth) return l.Yes; Cleared |= Catalog.Bit(l.Tests); return l.No;
        }
    }
}

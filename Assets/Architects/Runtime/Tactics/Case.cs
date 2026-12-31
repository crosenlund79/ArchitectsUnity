using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;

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
        public int Seed; public EntityKind Truth; public Site Site; public string Family, Title, Date, Summary; public OccupantDef Occupant; public readonly List<string> Report = new();
        public readonly List<EntityKind> Suspects = new(); public readonly List<Research> Leads = new(); public int Cleared; public int ResearchBudget = 2; /// <summary>Which entities the county reckoned with when the file was opened.</summary>
        public int Pool = Catalog.AllEntities;
        public int ResearchLeft => ResearchBudget - Leads.Count(l => l.Done);
        /// <summary>Suspects still standing after research, as a mask.</summary>
        public int Candidates { get { int m = 0; foreach (var s in Suspects) m |= Catalog.Bit(s); return m & ~Cleared; } }

        public static readonly string[] Families = { "Brandt", "Hollis", "Whitlock", "Pryor", "Kessler", "Dunmore" };
        static readonly string[] Months = { "September", "October", "November" };

        static readonly Dictionary<EntityKind, (string title, string source, string yes, string no)> Lead = new()
        {
            [EntityKind.Werewolf] = ("Lunar almanac and the sheriff's log", "County sheriff", "The incidents fall on the nights around the full moon. A werewolf remains possible.", "No pattern with the moon at all. Not a werewolf."),
            [EntityKind.Vampire] = ("Newspaper archive and land registry", "The Courier, county clerk", "Someone came to the property last year whom nobody can describe in daylight. A vampire remains possible.", "Nobody new has come near the property in years. Not a vampire."),
            [EntityKind.Possession] = ("The family doctor's case notes", "Dr. Ambrose", "A sudden change of character three weeks ago that no medicine touched. A possession remains possible.", "Everyone in the house is as they always were. Not a possession."),
            [EntityKind.Revenant] = ("County burial register", "County clerk", "A death in the family this spring, buried close by. A revenant remains possible.", "No recent burial connected to the property. Not a revenant."),
            [EntityKind.Ghost] = ("Deed history and old inquests", "County archive", "A death in the house decades ago, never properly explained. A ghost remains possible.", "Nobody has ever died in the house. Not a ghost."),
            [EntityKind.Shapeshifter] = ("Parish photographs and the district nurse", "The Courier, district nurse", "A scar the nurse stitched two years ago is not there any more, and nobody in the family will talk about it. A shapeshifter remains possible.", "Same faces, same scars, same teeth in every photograph since the war. Not a shapeshifter."),
            [EntityKind.Banshee] = ("Glazier's invoices and the parish register", "Hollis & Son, glaziers", "Eleven panes replaced since the summer, and a burial within a week of nearly every one. A banshee remains possible.", "No glass broken in years, and nobody within earshot has heard anything at night. Not a banshee."),
            [EntityKind.Shadow] = ("Electricity board meter cards", "County electricity board", "The meter runs as it always did, but they have bought sixty light bulbs since August. A shadow remains possible.", "Steady readings, and the same bulbs since spring. Not a shadow."),
        };

        /// <summary>Family and date are given by the campaign, which keeps places and the calendar consistent; a single case draws its own.</summary>
        public static Case Make(int seed, EntityKind? force = null, Site site = null, string family = null, string date = null, int known = Catalog.AllEntities)
        {
            var r = new Random(seed * 7919 + 13); var kinds = Catalog.In(known).ToArray(); var c = new Case { Seed = seed, Pool = known, Truth = force ?? kinds[r.Next(kinds.Length)], Site = site ?? Sites.Farmhouse }; var story = c.Site.Story;
            c.Family = Families[r.Next(Families.Length)]; c.Date = $"{Months[r.Next(3)]} {1962 + r.Next(4)}"; c.Family = family ?? c.Family; c.Date = date ?? c.Date; c.Title = string.Format(story.Title, c.Family); c.Occupant = Choose(c, r);
            var pool = story.Witness[c.Truth].OrderBy(_ => r.Next()).Take(3).ToList(); c.Report.AddRange(pool);
            c.Report.Add(c.Occupant == null ? story.Nobody : c.Occupant.Line);
            c.Suspects.Add(c.Truth); foreach (var k in kinds.Where(k => k != c.Truth).OrderBy(_ => r.Next()).Take(3)) c.Suspects.Add(k);
            c.Suspects.Sort();
            foreach (var s in c.Suspects) { var l = Lead[s]; c.Leads.Add(new Research { Tests = s, Title = l.title, Source = l.source, Yes = l.yes, No = l.no }); }
            c.Summary = c.Occupant == null ? "The county has authorised an investigation of the property. Nobody is expected to meet you." : $"The county has authorised an investigation. {c.Occupant.Name} has agreed to let you in.";
            return c;
        }

        static OccupantDef Choose(Case c, Random r)
        {
            string f = c.Family; var st = c.Site.Story; double roll = r.NextDouble(); string F(string s) => string.Format(s, f);
            OccupantDef Farmer(OccupantRole role) => new(F(st.Man.name), "Farmer", false, role, F(st.Man.line));
            OccupantDef Wife(OccupantRole role) => new(F(st.Woman.name), "Housewife", true, role, F(st.Woman.line));
            OccupantDef Lodger(OccupantRole role) => new(F(st.Guest.name), "Guest", false, role, F(st.Guest.line));
            return c.Truth switch
            {
                EntityKind.Werewolf => roll < .6 ? Farmer(OccupantRole.Entity) : Wife(OccupantRole.Entity),
                EntityKind.Vampire => Lodger(OccupantRole.Entity),
                EntityKind.Possession => roll < .6 ? Wife(OccupantRole.Host) : Farmer(OccupantRole.Host),
                EntityKind.Revenant => roll < .5 ? Wife(OccupantRole.Innocent) with { Line = F(st.Widow) } : roll < .75 ? Lodger(OccupantRole.Innocent) : null,
                EntityKind.Shapeshifter => roll < .4 ? Wife(OccupantRole.Entity) : roll < .75 ? Farmer(OccupantRole.Entity) : Lodger(OccupantRole.Entity),
                EntityKind.Banshee => roll < .5 ? Wife(OccupantRole.Innocent) with { Line = F(st.Widow) } : roll < .8 ? Farmer(OccupantRole.Innocent) : null,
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

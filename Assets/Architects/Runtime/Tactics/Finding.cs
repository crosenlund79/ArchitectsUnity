using System.Collections.Generic;
using System.Linq;

namespace Architects.Tactics
{
    /// <summary>
    /// What one discovery did to the assessment: which entities it speaks for, which it rules out, and why. Worked out from the same masks the rules
    /// narrow by, and kept with the journal. Masks are over <see cref="EntityKind"/>.
    /// </summary>
    public sealed class Finding
    {
        public int Turn, Fits, Before, After; public string Title, How = "Discovered", By, Where, Why;
        /// <summary>False for a test that only excludes, such as verses nobody answers: it speaks for none of the others.</summary>
        public bool Supports = true;
        /// <summary>Teaching: the entity was known all along, so the finding says what it would have done in an ordinary case.</summary>
        public bool Taught;

        public int Supported => Supports ? After & Fits : 0;
        public int RuledOut => Before & ~After;
        public bool Changed => Before != After;
        public EntityKind? Confirmed => Changed && Catalog.Count(After) == 1 ? Catalog.In(After).First() : null;

        /// <summary>The conclusion in a few words: "Werewolf supported. Ghost ruled out."</summary>
        public string Summary
        {
            get
            {
                if (Taught) return $"{Names(After)} supported. In an ordinary case: {(Catalog.Count(Fits) > 1 ? $"also fits {Names(Fits & ~After).ToLowerInvariant()}; " : "")}rules out {Names(Catalog.AllEntities & ~Fits).ToLowerInvariant()}.";
                var l = new List<string>(); if (Confirmed is { } k) l.Add($"{Catalog.Def(k).Name} confirmed."); else if (Supported != 0) l.Add($"{Names(Supported)} supported.");
                l.Add(RuledOut != 0 ? $"{Names(RuledOut)} ruled out." : "Nothing new ruled out."); return string.Join(" ", l);
            }
        }
        /// <summary>Why, including what follows from everything found before.</summary>
        public string Reason
        {
            get
            {
                string s = Why; if (Taught) return s; int gone = Supports ? Fits & ~Before : 0;
                if (gone != 0) s += $" It would also fit {AnyOf(gone)}, already excluded.";
                if (Confirmed != null && Catalog.Count(Fits) > 1) s += " Only one possibility is left that fits everything known."; return s;
            }
        }
        /// <summary>"a werewolf", "a werewolf or a ghost".</summary>
        public static string AnyOf(int mask) => string.Join(" or ", Catalog.In(mask).Select(k => "a " + Catalog.Def(k).Name.ToLowerInvariant()));
        /// <summary>"Werewolf", "Werewolf and ghost", "Werewolf, vampire and ghost".</summary>
        public static string Names(int mask)
        {
            var l = Catalog.In(mask).Select((k, i) => i == 0 ? Catalog.Def(k).Name : Catalog.Def(k).Name.ToLowerInvariant()).ToList(); if (l.Count < 2) return l.FirstOrDefault() ?? "";
            return $"{string.Join(", ", l.Take(l.Count - 1))} and {l[^1]}";
        }
    }
}

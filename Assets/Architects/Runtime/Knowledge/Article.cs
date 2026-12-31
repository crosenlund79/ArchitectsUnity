using System.Collections.Generic;

namespace Architects.Knowledge
{
    /// <summary>The drawers of the compendium.</summary>
    public enum Shelf { Entities, Equipment, Evidence, Phenomena, Relics, Conditions, Procedures, Locations }
    /// <summary>How well something is known. Folklore is never a rule of the game, and says so.</summary>
    public enum Standing { Established, Observed, Researched, Theory, Folklore }

    /// <summary>One section of an article. Locked holds what it would take to fill it in, and then there are no lines.</summary>
    public sealed class Passage
    {
        public Standing Standing; public string Head, Locked; public readonly List<string> Lines = new(); /// <summary>Numbered, in order.</summary>
        public bool Steps; /// <summary>Rows of a table: what is on the left is set apart from what it does.</summary>
        public readonly List<(string left, string right)> Rows = new();
    }

    /// <summary>One page of the Field Compendium. Terms are the words that lead to it from any text in the game; Short is the plain mechanical explanation shown on hovering one.</summary>
    public sealed class Article
    {
        public string Id, Title, Sub, Short, Icon, Picture, Face, Caption, Diagram; public Shelf Shelf; public readonly List<string> Terms = new(), See = new(); public readonly List<Passage> Body = new();
        public Article(string id, Shelf shelf, string title, string brief, string icon, params string[] terms) { Id = id; Shelf = shelf; Title = title; Short = brief; Icon = icon; Terms.AddRange(terms); }
        public Article Say(string head, params string[] lines) => Say(Standing.Established, head, lines);
        public Article Say(Standing s, string head, params string[] lines) { var p = new Passage { Standing = s, Head = head }; p.Lines.AddRange(lines); if (lines.Length > 0) Body.Add(p); return this; }
        public Article Order(string head, IEnumerable<string> steps) { var p = new Passage { Head = head, Steps = true }; p.Lines.AddRange(steps); Body.Add(p); return this; }
        public Article Table(string head, IEnumerable<(string, string)> rows) { var p = new Passage { Head = head }; p.Rows.AddRange(rows); if (p.Rows.Count > 0) Body.Add(p); return this; }
        public Article Missing(Standing s, string head, string how) { Body.Add(new Passage { Standing = s, Head = head, Locked = how }); return this; }
        public Article Shown(string picture = null, string caption = null, string face = null, string diagram = null) { Picture = picture; Caption = caption; Face = face; Diagram = diagram; return this; }
        public Article With(params string[] see) { See.AddRange(see); return this; }
        public Article Under(string sub) { Sub = sub; return this; }
    }
}

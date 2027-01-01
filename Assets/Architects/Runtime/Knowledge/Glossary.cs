using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Architects.Knowledge
{
    /// <summary>
    /// Finds the compendium's words in any text of the game and turns them into links. Plain terms before patterns, longest first, whole words only, and each article once per text, so a page is not striped.
    /// A term starting with ~ is a pattern of its own, for words that only mean something in company ("finish it", never "finished research").
    /// </summary>
    public sealed class Glossary
    {
        readonly Regex find; readonly Dictionary<string, string> direct = new(StringComparer.OrdinalIgnoreCase); readonly List<(Regex pattern, string id, string source)> special = new(); readonly Dictionary<string, Article> all; readonly Dictionary<(string, string, bool), string> done = new();
        public Glossary(IEnumerable<Article> articles)
        {
            all = articles.ToDictionary(a => a.Id); var parts = new List<(string text, string pattern)>();
            foreach (var a in all.Values) foreach (var t in a.Terms) if (t[0] == '~') { parts.Add((t[1..], t[1..])); special.Add((new Regex($@"\G(?:{t[1..]})(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), a.Id, t[1..])); } else if (direct.TryAdd(t, a.Id)) parts.Add((t, Regex.Escape(t)));
            find = new Regex($@"(?<![\w<=""])(?:{string.Join("|", parts.OrderBy(p => p.pattern == p.text && special.Any(x => x.source == p.text)).ThenByDescending(p => p.text.Length).Select(p => p.pattern))})(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        public Article Get(string id) => id != null && all.TryGetValue(id, out var a) ? a : null;
        public string IdOf(string word) { if (direct.TryGetValue(word, out var id)) return id; return IdAt(word, 0, word.Length); }
        /// <summary>The same for a word in its place: a pattern may ask what stands before or after it.</summary>
        string IdAt(string text, int at, int length) { if (direct.TryGetValue(text.Substring(at, length), out var id)) return id; foreach (var (p, to, _) in special) if (p.Match(text, at) is { Success: true } m && m.Length == length) return to; return null; }

        // red, gold, blue, teal, copper, violet, green, sand: the first for dark panels, the second for paper
        static readonly (string dark, string light)[] Inks = { ("#E8907C", "#98281A"), ("#DDB75E", "#7D5700"), ("#8CBAE0", "#235681"), ("#83CBC0", "#1B655E"), ("#E0A272", "#87451A"), ("#C0A4E0", "#643D8E"), ("#98C88C", "#37652D"), ("#C6C2A0", "#5A552F") };
        public static string Ink(Shelf s, bool dark) => dark ? Inks[(int)s].dark : Inks[(int)s].light;

        /// <summary>The text with its terms coloured, underlined and linked. Skip is the article being read, which does not link to itself.</summary>
        public string Link(string text, bool dark, string skip = null)
        {
            if (string.IsNullOrEmpty(text)) return text; var key = (text, skip, dark); if (done.TryGetValue(key, out var old)) return old; var seen = new HashSet<string>(); if (skip != null) seen.Add(skip); var b = new StringBuilder(); int at = 0;
            foreach (Match m in find.Matches(text)) { var id = IdAt(text, m.Index, m.Length); if (id == null || !all.TryGetValue(id, out var a) || !seen.Add(id)) continue; b.Append(text, at, m.Index - at).Append($"<link=\"{id}\"><color={Ink(a.Shelf, dark)}><u>{m.Value}</u></color></link>"); at = m.Index + m.Length; }
            var s = at == 0 ? text : b.Append(text, at, text.Length - at).ToString(); if (done.Count > 3000) done.Clear(); done[key] = s; return s;
        }
        /// <summary>The articles a text speaks of, in order.</summary>
        public IEnumerable<string> Mentioned(string text) { var seen = new HashSet<string>(); foreach (Match m in find.Matches(text ?? "")) if (IdAt(text, m.Index, m.Length) is { } id && seen.Add(id)) yield return id; }
    }
}

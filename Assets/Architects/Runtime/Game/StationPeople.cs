using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>The people as people: the personnel dossier, the board of who knows whom, and the memorial. Everything shown is something that happened in the campaign.</summary>
    public sealed partial class Station
    {
        Agent file; string page = "record";
        void OpenFile(Agent a) { file = a; page = "record"; app.Sound.Ui("ui/open", .5f); Draw(); }
        /// <summary>Opens somebody's dossier from outside the station: for checks and photographs.</summary>
        public void ShowFile(Agent a, string at) { Open("personnel"); file = a; page = at; Draw(); }

        static string Times(int n) => n switch { 0 => "none", 1 => "once", 2 => "twice", _ => $"{n} times" };
        static string Nights(int n) => n == 1 ? "1 night" : $"{n} nights";

        void CloseFile() { file = null; app.Sound.Ui("ui/close", .5f); Draw(); }
        void Dossier()
        {
            var a = file; var f = stage.Box("dossier", PickingMode.Position); f.style.backgroundImage = A.Texture("folder_manila"); f.Text($"PERSONNEL  No. {a.Id + 1:000}", "dossier-tab"); f.Text("COUNTY OF ASHBY  ·  THE OLD STATION  ·  CONFIDENTIAL", "dossier-stamp");
            var l = f.Box("paper dossier-card"); l.style.backgroundImage = A.Texture("paper_sheet"); var ph = l.Box(a.Alive ? "dossier-photo" : "dossier-photo gone"); ph.style.backgroundImage = A.Face(a.Avatar); l.Box("clip"); if (!a.Alive) ph.Box("ribbon");
            l.Text(a.Name, "dossier-name"); l.Say($"{a.Title}, {StrategyCatalog.Ranks[a.Rank].ToLowerInvariant()}", "pskill"); void Row(string k, string v, string cls = "type fine") { if (string.IsNullOrEmpty(v)) return; var r = l.Box("form-row"); r.Text(k, "form-key"); r.Say(v, cls + " form-value"); }
            Row("BORN", $"{a.Born}, {a.Origin}"); Row("SIGNED ON", Campaign.Long(a.Joined)); Row("CARRIES", Has(a)); Row("TEMPER", PersonnelCatalog.Temper(a.Traits)); Row("MANNER", a.Manner); Row("OFF DUTY", a.Away); if (PersonnelCatalog.Of(a.Strength) is { name: { Length: > 0 } } s) Row("STRENGTH", $"{s.name}. {s.help}"); Row("TRADES", Trades(a));
            if (a.Alive) { Row("NOW", C.Doing(a)); if (a.Burdened) Row(a.Female ? "ON HER MIND" : "ON HIS MIND", $"{a.Weighs}. About {Days(a.Burden)} yet.", "type fine bad"); } else Row("DIED", a.Fate, "type fine bad");
            var p = f.Box("paper dossier-page"); p.style.backgroundImage = A.Texture("paper_sheet"); var t = p.Box("paper-tabs"); foreach (var (k, n, icon) in new[] { ("record", "Service record", "journal"), ("people", a.Alive ? "The others" : "Survived by", "bonds"), ("memory", "Not forgotten", "memorial") }) { var kk = k; Divider(t, n, icon, 0, page == k, () => { page = kk; app.Sound.Ui("ui/page", .5f); Draw(); }); } t.Box("grow");
            var all = C.Agents.Where(x => x.Alive == a.Alive).ToList(); int at = all.IndexOf(a); t.Press("‹", "ink-button tight", () => Turn(all[(at + all.Count - 1) % all.Count])); t.Press("›", "ink-button tight turn-next", () => Turn(all[(at + 1) % all.Count]));
            var v = p.Scroll("grow"); switch (page) { case "people": Others(v, a); break; case "memory": Remembered(v, a); break; default: Record(v, a); break; }
            var foot = p.Box("row dossier-foot"); foot.Box("grow"); foot.Press("Close the file", "big", CloseFile);
        }
        void Turn(Agent a) { file = a; app.Sound.Ui("ui/page", .5f); Draw(); }
        static string Has(Agent a) => string.Join("; ", new[] { a.Keeps }.Concat(a.Mementos).Where(x => !string.IsNullOrEmpty(x)));
        string Trades(Agent a) { var l = C.Trades(a).Select(t => "practised at " + t).ToList(); if (a.Taught != 0) l.Insert(0, "has learned " + (a.Taught switch { Expertise.Physician => "medicine", Expertise.Naturalist => "field craft", Expertise.Technician => "instruments", Expertise.Occultist => "the old rites", _ => "detective work" })); if (l.Count == 0) return null; string s = string.Join("; ", l); return char.ToUpperInvariant(s[0]) + s[1..] + "."; }

        void Record(VisualElement v, Agent a)
        {
            v.Say(a.Background, "type dossier-lead"); var g = v.Box("tally"); void N(string n, string what) { var b = g.Box("tally-box"); b.Text(n, "tally-n"); b.Text(what, "tally-t"); }
            N(a.Missions.ToString(), a.Missions == 1 ? "night in the field" : "nights in the field"); N(a.Closed.ToString(), a.Closed == 1 ? "case closed" : "cases closed"); N(a.Neutralized.ToString(), "ended by own hand"); N(a.Rescues.ToString(), a.Rescues == 1 ? "colleague brought out" : "colleagues brought out"); N(a.Injuries.ToString(), "times wounded"); N(a.BedDays.ToString(), "days in the infirmary");
            int next = a.Rank == 0 ? StrategyCatalog.SeasonedXp : StrategyCatalog.VeteranXp; v.Say($"Experience {a.Xp}{(a.Rank < 2 && a.Alive ? $"; {StrategyCatalog.Ranks[a.Rank + 1].ToLowerInvariant()} at {next}" : "")}.{(a.Taken > 0 ? $" Taken {Times(a.Taken)}, and got back." : "")}", "type fine"); foreach (var m in a.Memories.Where(m => m.Kind is MemoryKind.Promotion or MemoryKind.Learned)) v.Say($"{Campaign.Short(m.Day)}  {m.Text}", "type fine");
            v.Text("NIGHTS IN THE FIELD", "type head"); var l = C.Debriefs.Where(d => d.People.Any(p => p.Agent == a.Id)).Reverse().ToList(); if (l.Count == 0) v.Say(a.Missions > 0 ? "The earlier sheets are missing." : "None yet.", "type");
            foreach (var d in l)
            {
                var me = d.People.First(p => p.Agent == a.Id); var r = v.Box("ledger-row"); r.Text(Campaign.Short(d.Day), "ledger-date"); r.Box("ledger-photo").style.backgroundImage = A.Texture("case_" + C.Find(d.Incident)?.Site); var t = r.Box("ptext"); t.Text(d.Title, "ledger-title"); var with = d.People.Where(p => p.Agent != a.Id).Select(p => p.Name.Split(' ')[0]).ToList(); t.Say($"{(d.Knew ? char.ToUpperInvariant(Campaign.Article(d.Truth)[0]) + Campaign.Article(d.Truth)[1..] : "Never established")}. {(with.Count > 0 ? "With " + string.Join(", ", with) + "." : "")} {me.Note}", "type fine");
                var e = r.Box("ledger-end"); e.Say(d.Outcome switch { Outcome.Neutralized => "Closed", Outcome.Fulfilled => Aims.Name(d.Aim), Outcome.Withdrawn => "Withdrawn", Outcome.Abandoned => "Called back", _ => "Lost" }, d.Outcome is Outcome.Neutralized or Outcome.Fulfilled ? "ledger-out good" : "ledger-out"); e.Say(me.State + (me.Rescued ? ", rescued" : ""), me.Lost || me.Wounds > 1 ? "type fine bad" : "type fine");
            }
        }

        void Others(VisualElement v, Agent a)
        {
            var l = C.Ties(a).Where(b => C.Person(b.Other(a.Id)) is { } o && (o.Alive || b.Stage >= BondStage.Friend || b.Nights > 0)).OrderByDescending(b => b.Stage).ThenByDescending(b => b.Strained).ThenByDescending(b => b.Warmth).ToList(); if (l.Count == 0) v.Say("Nobody here knew them well.", "type"); bool rest = false;
            foreach (var b in l)
            {
                var o = C.Person(b.Other(a.Id)); bool near = b.Stage >= BondStage.Friend || b.Strained; if (!near && !rest) { rest = true; v.Text("AND THE REST OF THE STATION", "type head"); }
                var r = v.Press(null, near ? "tie" : "tie slim", () => Turn(o)); var face = r.Box(o.Alive ? "tie-face" : "tie-face gone"); face.style.backgroundImage = A.Face(o.Avatar); if (!o.Alive) face.Box("ribbon small-ribbon"); var t = r.Box("ptext"); t.Text(o.Name, near ? "pname" : "tie-name"); t.Say(C.Seen(a, b), "type fine"); r.Text(b.Strained ? "Not speaking" : PersonnelCatalog.BondNames[(int)b.Stage], b.Strained ? "tie-stage bad" : b.Partners ? "tie-stage warm" : "tie-stage");
            }
        }

        void Remembered(VisualElement v, Agent a)
        {
            KnownTo(v, a);
            foreach (var m in a.Memories.AsEnumerable().Reverse()) { var r = v.Box("memory"); r.Text(Campaign.Short(m.Day), "ledger-date"); r.Text(m.Text, m.Kind is MemoryKind.Loss or MemoryKind.Quarrel ? "memory-text dark" : m.Kind is MemoryKind.Love or MemoryKind.Home ? "memory-text warm" : "memory-text"); if (m.With >= 0 && C.Person(m.With) is { } o) { var f = r.Press(null, o.Alive ? "memory-face" : "memory-face gone", () => Turn(o)); f.style.backgroundImage = A.Face(o.Avatar); } }
        }

        // ---- who knows whom -----------------------------------------------------------------------------------------

        static readonly Color Friendly = new(.30f, .44f, .36f), Dear = new(.20f, .36f, .52f), Love = new(.74f, .10f, .08f), Cross = new(.12f, .11f, .10f, .9f);
        void Circle(VisualElement p)
        {
            var board = p.Box("circle"); board.style.backgroundImage = A.Texture("cork"); var who = C.Living.ToList(); foreach (var d in C.Fallen.Reverse()) if (who.Count < 14 && C.Mourners(d).Any(m => m.who.Alive)) who.Add(d); const float W = 1150, H = 690, Fw = 96, Fh = 118;
            // people who mean something to each other are put side by side
            var order = new List<Agent>(); var left = who.ToList(); while (left.Count > 0) { var last = order.LastOrDefault(); var n = last == null ? left[0] : left.OrderByDescending(x => C.Between(last, x) is { } b ? (int)b.Stage * 100 + b.Warmth : 0).First(); order.Add(n); left.Remove(n); }
            var at = new Dictionary<int, Vector2>(); for (int i = 0; i < order.Count; i++) { float k = (i + .5f) / order.Count * Mathf.PI * 2 - Mathf.PI / 2; at[order[i].Id] = new Vector2(W / 2 + Mathf.Cos(k) * (W / 2 - 96), H / 2 + Mathf.Sin(k) * (H / 2 - 88)); }
            var ties = C.Bonds.Where(b => at.ContainsKey(b.A) && at.ContainsKey(b.B) && (b.Stage >= BondStage.Friend || b.Strained)).OrderBy(b => b.Stage).ToList(); var threads = board.Box("fill");
            threads.generateVisualContent += g =>
            {
                var q = g.painter2D; q.lineCap = LineCap.Round; foreach (var b in ties)
                {
                    Vector2 u = at[b.A] + Vector2.down * 50, w = at[b.B] + Vector2.down * 50, mid = Vector2.Lerp((u + w) / 2, new Vector2(W / 2, H / 2), .18f) + Vector2.up * 12; bool gone = !C.Person(b.A).Alive || !C.Person(b.B).Alive;
                    foreach (bool shade in new[] { true, false }) { var o = shade ? new Vector2(3, 5) : Vector2.zero; var ink = b.Strained ? Cross : b.Partners ? Love : b.Stage == BondStage.Close ? Dear : Friendly; if (gone) ink.a = .45f; q.strokeColor = shade ? new Color(0, 0, 0, .25f) : ink; q.lineWidth = b.Partners ? 4.5f : b.Stage == BondStage.Close ? 3.6f : 2.2f; if (b.Strained) { for (int s = 0; s < 14; s += 2) { q.BeginPath(); q.MoveTo(Curve(u, mid, w, s / 14f) + o); q.LineTo(Curve(u, mid, w, (s + 1) / 14f) + o); q.Stroke(); } continue; } q.BeginPath(); q.MoveTo(u + o); q.QuadraticCurveTo(mid + o, w + o); q.Stroke(); }
                }
            };
            for (int i = 0; i < order.Count; i++) { var a = order[i]; var e = board.Press(null, a.Alive ? "print" : "print gone", () => OpenFile(a)); e.style.left = at[a.Id].x - Fw / 2; e.style.top = at[a.Id].y - Fh / 2; e.style.width = Fw; e.style.height = Fh; e.style.rotate = new Rotate((a.Id * 7 % 5 - 2) * 1.4f); e.Box("print-image").style.backgroundImage = A.Face(a.Avatar); if (!a.Alive) e.Box("ribbon small-ribbon"); e.Text(a.First, "print-cap"); e.Box("tack"); }
            var k2 = p.Box("row legend"); void Key(string cls, string t) { var r = k2.Box("row legend-item"); r.Box("legend-line " + cls); r.Say(t, "type fine"); } Key("friend", "friends"); Key("close", "close friends"); Key("love", "more than that"); Key("cross", "not speaking"); k2.Box("grow"); k2.Say("Nobody arranges this.", "type fine");
        }
        static Vector2 Curve(Vector2 a, Vector2 m, Vector2 b, float t) => Vector2.Lerp(Vector2.Lerp(a, m, t), Vector2.Lerp(m, b, t), t);

        // ---- in memoriam --------------------------------------------------------------------------------------------

        void Memorial(VisualElement v)
        {
            if (!C.Fallen.Any()) { v.Say("The wall behind the stairs is bare. Everybody would like it to stay that way.", "type"); return; } v.Say("The photographs hang behind the stairs, where everybody passes them on the way out.", "type fine");
            foreach (var a in C.Fallen.OrderByDescending(a => a.Died))
            {
                var aa = a; var c = v.Press(null, "memorial", () => OpenFile(aa)); var ph = c.Box("memorial-photo"); ph.style.backgroundImage = A.Face(a.Avatar); ph.Box("ribbon"); var t = c.Box("ptext"); t.Text(a.Name, "memorial-name"); t.Text($"{a.Born}  –  {Campaign.DateOf(a.Died).Year}", "memorial-years"); t.Say($"{a.Title}. {a.Fate}", "type"); t.Say(Epitaph(a), "type fine");
                var l = C.Mourners(a).ToList(); if (l.Count > 0) { t.Text("Survived by", "form-key memorial-by"); var r = t.Box("row wrap"); foreach (var (who, bond) in l.Take(5)) { var m = r.Box("row mourner"); m.Box(who.Alive ? "memory-face" : "memory-face gone").style.backgroundImage = A.Face(who.Avatar); m.Say($"{who.First}\n{bond.Stage switch { BondStage.Couple => a.Female ? "her partner" : "his partner", BondStage.Courting => "who loved " + (a.Female ? "her" : "him"), BondStage.Close => "a close friend", _ => "a friend" }}", "type fine"); } }
                if (C.Living.FirstOrDefault(x => x.Mementos.Any(m => m.EndsWith($"({a.Name})"))) is { } keeper) t.Say($"{a.Keeps}: {keeper.First} has it now.", "type fine");
            }
        }
        static string Epitaph(Agent a)
        {
            var l = new List<string> { $"{Nights(a.Missions)} in the field, {a.Closed} {(a.Closed == 1 ? "case" : "cases")} closed" }; if (a.Neutralized > 0) l.Add($"{a.Neutralized} ended by {(a.Female ? "her" : "his")} own hand"); if (a.Rescues > 0) l.Add($"{a.Rescues} {(a.Rescues == 1 ? "colleague" : "colleagues")} brought out alive"); return string.Join(". ", l.Select(s => char.ToUpperInvariant(s[0]) + s[1..])) + ".";
        }

        /// <summary>What somebody should know about a person before giving them something to do.</summary>
        string Mood(Agent a) => a.Burdened ? $"{a.Weighs} still weighs on {(a.Female ? "her" : "him")}: {Days(a.Burden)}" : null;
    }
}

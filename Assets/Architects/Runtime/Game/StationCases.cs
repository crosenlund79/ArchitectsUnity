using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>The operations room with its map, and the evidence archive with its board.</summary>
    public sealed partial class Station
    {
        /// <summary>Places on the county sheet, as fractions of it. The same numbers draw the map in Tools/station_art.py.</summary>
        static readonly Dictionary<string, Vector2> Where = new() { ["Farmhouse"] = new(.225f, .655f), ["Chapel"] = new(.40f, .235f), ["Mill"] = new(.335f, .445f), ["Hospital"] = new(.665f, .70f), ["Quarry"] = new(.80f, .455f), ["Transmitter"] = new(.885f, .15f) };
        static readonly Vector2 Home = new(.515f, .60f); static readonly Color Pencil = new(.70f, .13f, .09f, .85f);

        void Operations()
        {
            var map = stage.Box("county"); map.style.backgroundImage = A.Texture("county_map"); if (picked is not { Live: true }) picked = C.Live.OrderByDescending(i => i.Stage).ThenBy(i => i.NextOn).FirstOrDefault();
            if (C.Studied("carrier"))
            {   // the bearing stops short of the mast
                var line = map.Box("fill"); line.generateVisualContent += g => { var r = line.contentRect; var p = g.painter2D; Vector2 a = Vector2.Scale(Home, r.size), b = Vector2.Scale(Vector2.Lerp(Home, Where["Transmitter"], .80f), r.size); p.strokeColor = Pencil; p.lineWidth = 3; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); p.BeginPath(); p.Arc(b, 26, 0, 360); p.Stroke(); }; var note = map.Text("Bearing 047. Nothing is there.", "map-note"); note.style.left = Length.Percent(66); note.style.top = Length.Percent(27);
            }
            var home = map.Text("The Old Station", "map-home"); home.style.left = Length.Percent(Home.x * 100); home.style.top = Length.Percent(Home.y * 100);
            foreach (var i in C.Live) { var ii = i; var at = Where[i.Site]; var pin = map.Press(null, $"pin s{i.Stage}{(picked == i ? " on" : "")}", () => { picked = ii; app.Click(); Draw(); }); pin.style.left = Length.Percent(at.x * 100); pin.style.top = Length.Percent(at.y * 100); pin.Box("pin-ring"); var t = pin.Box("pin-tag"); t.Text(C.File(i).Title, "pin-name"); t.Text(StrategyCatalog.Stages[i.Stage], "pin-stage"); }
            foreach (var g in C.Incidents.Where(i => !i.Live).GroupBy(i => i.Site)) { if (C.Live.Any(i => i.Site == g.Key)) continue; var e = g.Last(); var at = Where[g.Key]; var t = map.Text(e.State switch { IncidentState.Closed => "closed ", IncidentState.Followed => "led on, ", IncidentState.Faded => "quiet since ", _ => "too late, " } + Campaign.Short(e.Ended), "map-old"); t.style.left = Length.Percent(at.x * 100); t.style.top = Length.Percent(at.y * 100 - 5); }

            var list = Paper("case-list"); list.Text("OPEN CASES", "type head"); if (!C.Live.Any()) list.Text("Nothing is open. It will not last.", "type");
            var v = list.Scroll("grow");
            foreach (var i in C.Live.OrderByDescending(i => i.Stage).ThenBy(i => i.NextOn))
            {
                var ii = i; var f = C.File(i); var r = v.Press(null, picked == i ? "case on" : "case", () => { picked = ii; app.Click(); Draw(); }); var top = r.Box("row case-top"); top.Box("case-photo").style.backgroundImage = A.Texture("case_" + i.Site); var t = top.Box("ptext"); t.Text(f.Title, "case-name"); if (C.InquiryOf(i) is { } q) t.Text($"{InquiryCatalog.Get(q.Id).Name}, {i.Step + 1} of {InquiryCatalog.Get(q.Id).Parts.Length}", "case-stage s1"); t.Text($"{StrategyCatalog.Stages[i.Stage]}  ·  reported {Campaign.Short(i.Opened)}", "case-stage s" + i.Stage); t.Text($"{i.Source}. {(i.Visits > 0 ? "We have been there." : "")}", "type fine");
                if (picked != i) continue; if (Campaign.PartOf(i) is { } part) r.Text(part.Why, "type"); if (C.AimsFor(i) is var open && open.Count > 0) { var ar = r.Box("row"); foreach (var a in open) ar.Icon(A, Aims.Icon(a), "lead-icon").Hover(Aims.Name(a), Aims.About(a)); } if (i.News.Count > 0 || Campaign.PartOf(i) == null) r.Text(i.News.Count > 0 ? i.News[^1] : f.Report[0], "type"); r.Text("Could be: " + string.Join(", ", Catalog.In(f.Candidates).Select(k => Catalog.Def(k).Name.ToLowerInvariant())) + ".", "type fine"); r.Text($"{C.Prospect(i)} The county pays about ${C.FeeFor(i, StrategyCatalog.CountyFee)} for a closed case.", i.Stage == 2 ? "type fine bad" : "type fine"); r.Press("Open the file", "ink-button strong", () => { app.Click(); app.OpenCase(ii); });
            }
        }

        // ---- the board ----------------------------------------------------------------------------------------------

        void Archive()
        {
            var board = stage.Box("board"); board.style.backgroundImage = A.Texture("cork"); const float W = 1250, H = 868; var threads = new List<(Vector2 a, Vector2 b, bool strong)>(); var cases = C.Incidents.Where(i => i.Established || C.Exhibits.Any(e => e.Incident == i.Id)).Reverse().Take(6).ToList();
            var kinds = cases.Where(i => i.Established).Select(i => i.Truth).Distinct().ToList(); bool open = cases.Any(i => !i.Established); int n = kinds.Count + (open ? 1 : 0); var card = new Dictionary<int, Vector2>();
            VisualElement Pin(string cls, Vector2 at, Vector2 size, float turn) { var e = board.Press(null, cls, () => { }); e.style.left = at.x; e.style.top = at.y; e.style.width = size.x; e.style.height = size.y; e.style.rotate = new Rotate(turn); return e; }
            for (int k = 0; k < n; k++) { var at = new Vector2(W * (k + .5f) / n - 95, H / 2 - 34 + (k % 2) * 14); bool known = k < kinds.Count; card[known ? (int)kinds[k] : -1] = at + new Vector2(95, 8); var e = Pin("board-card", at, new(190, 62), k % 2 * 3 - 1.5f); e.Text(known ? Catalog.Def(kinds[k]).Name : "What is it?", "board-kind"); e.Text(known ? $"{C.Samples(kinds[k])} exhibits understood" : "not established", "board-small"); }
            var hubs = new Dictionary<int, Vector2>(); for (int c = 0; c < cases.Count; c++)
            {
                var i = cases[c]; float x = 22 + c % 3 * 412, y = c < 3 ? 34 : H - 356; var ph = Pin(picked == i ? "print on" : "print", new(x, y + (c < 3 ? 60 : 120)), new(158, 142), (c * 7 % 5 - 2) * 1.6f); ph.Box("print-image").style.backgroundImage = A.Texture("case_" + i.Site); ph.Text(C.File(i).Title.Replace(", the east wing", "").Replace("The ", ""), "print-cap"); ph.RegisterCallback<ClickEvent>(_ => { picked = i; shown = null; app.Click(); Draw(); });
                var hub = new Vector2(x + 79, y + (c < 3 ? 66 : 126)); threads.Add((hub, card[i.Established ? (int)i.Truth : -1], true)); hubs[i.Id] = hub; if (!string.IsNullOrEmpty(i.Thread)) foreach (var o in cases.Where(o => o != i && o.Thread == i.Thread && Math.Abs(o.Step - i.Step) == 1 && hubs.ContainsKey(o.Id))) threads.Add((hubs[o.Id], hub, true)); int m = 0;
                foreach (var ex in C.Exhibits.Where(e => e.Incident == i.Id).Take(6)) { float ex0 = x + 172 + m % 2 * 112, ey = y + m / 2 * 104 + (m % 2) * 12; var e2 = Pin(shown == ex ? "print small-print on" : "print small-print", new(ex0, ey), new(104, 88), (m * 5 % 7 - 3) * 1.3f); e2.Box("print-image").style.backgroundImage = A.Texture("photo_" + ex.Kind); threads.Add((new Vector2(ex0 + 52, ey + 5), hub, false)); e2.RegisterCallback<ClickEvent>(_ => { shown = ex; picked = i; app.Click(); Draw(); }); m++; }
            }
            var t = board.Box("fill"); t.generateVisualContent += g =>
            {
                var p = g.painter2D; p.lineCap = LineCap.Round; foreach (bool shade in new[] { true, false }) foreach (var (a, b, strong) in threads) { var o = shade ? new Vector2(3, 5) : Vector2.zero; float sag = 10 + (b - a).magnitude * .05f; p.strokeColor = shade ? new Color(0, 0, 0, .28f) : strong ? new Color(.74f, .10f, .08f) : new Color(.62f, .10f, .08f, .75f); p.lineWidth = strong ? 3 : 1.8f; p.BeginPath(); p.MoveTo(a + o); p.BezierCurveTo(Vector2.Lerp(a, b, .3f) + Vector2.up * sag + o, Vector2.Lerp(a, b, .7f) + Vector2.up * sag + o, b + o); p.Stroke(); }
                foreach (var q in threads.SelectMany(x => new[] { x.a, x.b }).Distinct()) { p.fillColor = new Color(0, 0, 0, .35f); p.BeginPath(); p.Arc(q + new Vector2(2, 3), 6, 0, 360); p.Fill(); p.fillColor = new Color(.80f, .74f, .62f); p.BeginPath(); p.Arc(q, 5.5f, 0, 360); p.Fill(); p.fillColor = new Color(1, .96f, .86f); p.BeginPath(); p.Arc(q - new Vector2(1.5f, 1.5f), 2, 0, 360); p.Fill(); }
            };
            if (cases.Count == 0) { var e = Pin("board-card", new(W / 2 - 210, H / 2 - 60), new(420, 110), -2); e.Text("Nothing pinned yet", "board-kind"); e.Text("Whatever a team brings back is photographed and pinned here, tied to the case it came from and, once we know, to what it was.", "board-small"); }

            var side = Paper("case-list"); if (picked == null) picked = cases.FirstOrDefault(); if (shown != null) { side.Text("EXHIBIT", "type head"); side.Box("exhibit-photo").style.backgroundImage = A.Texture("photo_" + shown.Kind); side.Text(shown.Title, "case-name"); side.Text($"Found {Campaign.Short(shown.Day)}, {shown.Where}.", "type fine"); side.Text(shown.Text, "type"); }
            var v = side.Scroll("grow");
            if (picked != null && shown == null)
            {
                var i = picked; v.Text(C.File(i).Title, "case-name"); v.Text($"Opened {Campaign.Long(i.Opened)}. {i.State switch { IncidentState.Open => StrategyCatalog.Stages[i.Stage] + ".", IncidentState.Closed => $"Closed {Campaign.Short(i.Ended)}.", IncidentState.Followed => $"Led on to another place {Campaign.Short(i.Ended)}.", IncidentState.Faded => $"Went quiet {Campaign.Short(i.Ended)}.", _ => $"Ended badly {Campaign.Short(i.Ended)}." }}", "type fine"); if (C.InquiryOf(i) is { } inq) { var story = InquiryCatalog.Get(inq.Id); v.Text($"{story.Name.ToUpperInvariant()}, {i.Step + 1} OF {story.Parts.Length}", "type head"); v.Text(story.Parts[i.Step].Why, "type fine"); if (i.State == IncidentState.Followed && inq.Links.Contains(story.Parts[i.Step].Find)) v.Text($"What it gave us: {story.Parts[i.Step].Find.ToLowerInvariant()}. {story.Parts[i.Step].Says}", "type fine"); if (inq.Done && i.Step == inq.Step) v.Text(story.End, "type fine"); } v.Text(i.Established ? $"It {(i.Live ? "is" : "was")} {Campaign.Article(i.Truth)}." : i.State == IncidentState.Tragedy ? "We never found out what it was." : "Not established.", "type"); foreach (var s in i.News) v.Text("— " + s, "type fine");
                foreach (var d in C.Debriefs.Where(d => d.Incident == i.Id)) v.Text($"{Campaign.Short(d.Day)}: {d.Found} of {d.Total} pieces of evidence. {string.Join(", ", d.People.Select(p => $"{p.Name.Split(' ')[0]} {p.State.ToLowerInvariant()}"))}.", "type fine"); if (i.Live) v.Press("Open the file", "ink-button strong", () => { app.Click(); app.OpenCase(i); });
            }
            v.Text("ALL CASES", "type head"); foreach (var i in C.Incidents.AsEnumerable().Reverse()) { var ii = i; var r = v.Press(null, picked == i ? "file-line on" : "file-line", () => { picked = ii; shown = null; app.Click(); Draw(); }); r.Text(C.File(i).Title, "file-name"); r.Text(i.State switch { IncidentState.Open => "open", IncidentState.Closed => "closed", IncidentState.Followed => "led on", IncidentState.Faded => "went quiet", _ => "too late" }, i.State == IncidentState.Tragedy ? "file-state bad" : "file-state"); }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// The Listening Room: hearing what comes in, working out what it says, and, once somebody has built the desk for it, listening back.
    /// Everything a night at the desk can cost is on the page before anybody sits down.
    /// </summary>
    public sealed partial class Station
    {
        string target = SurveillanceCatalog.Carrier; Depth depth; int operatorId = -1;

        void Listening()
        {
            string note = C.Repairs > 0 ? $"Every valve in the set has blown. {C.Repairs} {(C.Repairs == 1 ? "part" : "parts")} of the repair left, by whoever sits at the receivers." : C.Silent ? $"There is nothing on the air. Not even static. It should be back by {Campaign.Short(C.SilentUntil)}." : C.Tonight is { Heard: false } w ? $"{Campaign.NightOf(w).Name}: tonight." : "Something is keying a carrier in the hills. It is regular, it is patient, and now and then it mentions somewhere we know.";
            var l = Side(note, Duty.Monitoring, Duty.Interpretation, Duty.Observation); var set = stage.Box("scope"); Scope.Build(set, A, C); if (l.childCount > 6) set.AddToClassList("low");
            var p = Paper("work-paper"); int unread = C.Unread.Count(); Tabs(p, ("air", "At the receivers"), ("read", unread > 0 ? $"Signal analysis ({unread})" : "Signal analysis"), ("desk", "Observation desk"), ("log", "Tape log"), ("gear", "Equipment")); if (C.AnyNoticed) { int due = C.Unanswered.Count(); var post = p.Q(className: "paper-tabs").Press(due > 0 ? $"Correspondence ({due})" : "Correspondence", tab == "post" ? "jtab on" : "jtab", () => Tab("post")); } var v = p.Scroll("grow");
            switch (tab) { case "read": Analysis(v); break; case "desk": Desk(v); break; case "log": Log(v); break; case "gear": Sets(v); break; case "post" when C.AnyNoticed: Correspondence(v); break; default: Receivers(v); break; }
        }

        // ---- passive: what comes in ------------------------------------------------------------------------------------------

        void Receivers(VisualElement v)
        {
            var a = v.Box("job"); a.Text("Somebody at the receivers", "job-name"); a.Say("They sit up with the headphones on and write down what comes. It is safe: nothing that is only listened to has ever listened back. A technician hears more.", "type fine"); Track(a, C.Repairs > 0 ? SurveillanceCatalog.RepairWork - C.Repairs : C.Listened, C.Repairs > 0 ? SurveillanceCatalog.RepairWork : StrategyCatalog.RecordingWork, C.Repairs > 0 ? "repairing the set" : C.Silent ? "nothing on the air" : "next recording"); Crew(a, Duty.Monitoring, "", Expertise.Technician);
            v.Text("NIGHTS WORTH SITTING UP FOR", "type head"); Calendar(v, false); if (!C.Windows.Any()) v.Text(C.Recordings.Count == 0 ? "None that we know of. The first recordings will tell." : "None that we know of at the moment. They are announced a few days ahead.", "type fine");
            v.Text("LAST TAKEN DOWN", "type head"); if (C.Recordings.Count == 0) v.Text("Nothing yet.", "type"); foreach (var r in C.Recordings.AsEnumerable().Reverse().Take(4)) Tape(v, r);
        }
        /// <summary>The known observation windows. Also on the operations map, since they compete for the same people.</summary>
        void Calendar(VisualElement v, bool brief)
        {
            bool manned = C.On(Duty.Monitoring).Any(); foreach (var w in C.Ahead.Concat(brief ? Enumerable.Empty<Window>() : C.Windows.Where(w => w.Over).Reverse().Take(2)))
            {
                var n = Campaign.NightOf(w); int days = w.Opens - C.Day; var c = v.Box(w.Over ? "job slim off" : days <= 0 && !w.Heard ? "job slim night" : "job slim"); var h = c.Box("row"); h.Icon(A, "day", "night-icon"); h.Text(n.Name, "job-name grow"); h.Text(w.Over ? w.Heard ? "taken down" : "missed" : w.Heard ? "taken down" : days <= 0 ? "TONIGHT" : days == 1 ? "tomorrow" : $"in {days} days", "job-side"); h.Text($"{Campaign.Short(w.Opens)} to {Campaign.Short(w.Closes)}", "job-side");
                c.Text(w.Over ? w.Heard ? n.Heard : n.Missed : n.Told, "type fine"); if (w.Over || w.Heard) continue; c.Text(C.Repairs > 0 ? "The set is damaged. Unless it is put right, nobody will hear this." : manned ? "Somebody is at the receivers and will take it down. Twice as much comes in, and the desk hears more clearly." : "Nobody is at the receivers. If it stays that way it will pass unheard. Nothing else is lost by it.", manned && C.Repairs == 0 ? "type fine" : "type fine bad");
            }
        }
        static string Sort(Heed h) => h switch { Heed.Pattern => "a pattern", Heed.Report => "a report", Heed.Place => "a place", Heed.Warning => "a warning", _ => "unexplained" };
        static string SortIcon(Heed h) => h switch { Heed.Pattern => "observe", Heed.Report => "witness", Heed.Place => "operations_map", Heed.Warning => "suspicion", _ => "question" };
        /// <summary>One recording: what was heard, what it was taken for, what it turned out to say, and how sure anybody is.</summary>
        void Tape(VisualElement v, Recording r)
        {
            var c = v.Box(r.Story ? "job slim story" : "job slim"); var h = c.Box("row"); h.Icon(A, SortIcon(r.Sort), "night-icon"); h.Text($"{Campaign.Short(r.Day)}  {r.Kind.ToString().ToLowerInvariant()}, {Sort(r.Sort)}", "sname grow"); if (r.About > 0 && C.Find(r.About) is { } i) { var f = h.Press($"{(r.Sure ? "About" : "Perhaps about")} {C.File(i).Title}", r.Sure ? "tape-link" : "tape-link loose", () => { app.Click(); if (i.Live) app.OpenCase(i); else { picked = i; at = "archive"; tab = ""; Draw(); } }); f.Hover(r.Sure ? "Established" : "A guess", r.Sure ? "Somebody has worked through the tape. It concerns this case." : "The operator wrote it in the margin. Analysis will tell whether it is true."); }
            h.Press("Play", "ink-button tight", () => app.Sound.Ui(Signal(r.Kind), .5f)); c.Say(r.Text, "type"); if (r.Read) c.Say(r.Meaning, "meaning"); else c.Text(r == C.NextToRead ? "Next to be read." : "Not interpreted.", "type fine");
        }
        void Log(VisualElement v) { v.Text("Everything taken down since the first night. What is in red has been worked out; the rest is only what somebody heard.", "type fine"); if (C.Recordings.Count == 0) v.Text("Nothing yet.", "type"); foreach (var r in C.Recordings.AsEnumerable().Reverse()) Tape(v, r); }

        // ---- analysis: what it says ------------------------------------------------------------------------------------------

        void Analysis(VisualElement v)
        {
            var next = C.NextToRead; var b = v.Box("job"); b.Text("Somebody at the tapes", "job-name"); b.Say("Works through one recording at a time: what it says, which case it belongs to, and what the laboratory can do with it. Occultists and detectives are quicker at it.", "type fine"); if (next == null) b.Text("Every tape has been read.", "type fine bad"); else { Track(b, next.Progress, C.ReadingWork, $"{C.Unread.Count()} waiting"); Crew(b, Duty.Interpretation, "", Expertise.Occultist | Expertise.Detective); }
            var f = v.Box("job"); f.Text("What to listen for first", "job-name"); var r = f.Box("row wrap"); foreach (var (k, name, help) in new[] { (Focus.Anything, "Whatever is there", "The tape decides."), (Focus.Cases, "Our open cases", "Anything that fits an open case is followed up. It can rule out what is there, and with a filter it says which room to begin with."), (Focus.Laboratory, "The laboratory", "Patterns and shapes for the lines of research that are open."), (Focus.Places, "Places we do not know", "Names nobody has reported yet: a case found early is a case with time left.") }) { var kk = k; r.Press(name, C.Focus == k ? "ink-button choice on" : "ink-button choice", () => { C.Focus = kk; app.Click(); app.Autosave(); Draw(); }).Hover(name, help); }
            f.Text("A recording that concerns something else says so all the same.", "type fine"); if (next != null) { v.Text("ON THE MACHINE", "type head"); Tape(v, next); } var read = C.Recordings.Where(x => x.Read).Reverse().Take(4).ToList(); if (read.Count > 0) v.Text("WORKED OUT", "type head"); foreach (var x in read) Tape(v, x);
        }

        // ---- the desk: listening back ----------------------------------------------------------------------------------------

        string Aimed(string t) => t == SurveillanceCatalog.Carrier ? "The carrier itself" : t == SurveillanceCatalog.Listener ? "The voice that reads the list" : int.TryParse(t, out int id) && C.Find(id) is { } i ? C.File(i).Title : t;
        void Desk(VisualElement v)
        {
            if (!C.Built("apparatus")) { v.Text("There is no desk yet", "paper-title"); v.Say("Everything so far has come to us. To look at a signal or a place on purpose takes an instrument that can hold on to it, and somebody willing to sit in front of it.", "type"); Road(v, "carrier", "answering", "apparatus"); return; }
            if (C.Watch.On) Held(v); else Prepare(v);
            v.Text("HOW MUCH IT EXPECTS US", "type head"); var g = v.Box("row attention"); for (int i = 0; i < SurveillanceCatalog.MaxAttention; i++) g.Box(i < C.Attention ? i >= 6 ? "notch on hot" : "notch on" : "notch"); g.Say($"{SurveillanceCatalog.Attention(C.Attention)}. Every step makes it 4% likelier that an observation is noticed. It fades by one every {SurveillanceCatalog.FadeDays} days that nobody is at the desk.", "type fine attention-text");
            if (C.Observations.Count > 0) v.Text("OBSERVATIONS", "type head"); foreach (var o in C.Observations.AsEnumerable().Reverse()) Seen(v, o);
        }
        void Held(VisualElement v)
        {
            var w = C.Watch; var a = C.Person(w.Agent); var c = v.Box("job night"); var h = c.Box("row"); h.Box("worker-face").style.backgroundImage = A.Face(a.Avatar); var t = h.Box("ptext"); t.Text($"{a.First} is at the desk", "job-name"); t.Text($"{Aimed(w.Target)}. {SurveillanceCatalog.For(w.Depth).Name}, {(w.Left == 1 ? "the last of them tonight" : $"{w.Left} to go")}.", "type"); Forecast(c, C.Weigh(w.Target, w.Depth, a), a); int nights = SurveillanceCatalog.For(w.Depth).Nights; Track(c, nights - w.Left, nights, $"{nights - w.Left} of {nights} nights");
            c.Text("Calling them away ends it: nothing is learned, and nothing more is risked.", "type fine"); c.Press($"Call {a.First} away", "ink-button", () => { app.Click(); C.Assign(a, Duty.Standby); app.Autosave(); Draw(); });
        }
        void Prepare(VisualElement v)
        {
            var open = C.Targets(); if (!open.Contains(target)) target = open[0]; if (depth == Depth.Deep && !C.Built("resonator")) depth = Depth.Brief; string shut = C.CanObserve(null, target, depth); if (shut != null) { v.Text(shut + ".", "type bad"); if (C.Repairs > 0 || C.Silent) return; }
            v.Text("1.  WHAT TO LISTEN TO", "type head"); var tr = v.Box("row wrap"); foreach (var t in open) { var tt = t; var b = tr.Press(null, target == t ? "aim-card on" : "aim-card", () => { target = tt; app.Click(); Draw(); }); var i = int.TryParse(t, out int id) ? C.Find(id) : null; b.Box("aim-photo").style.backgroundImage = A.Texture(i != null ? "case_" + i.Site : t == SurveillanceCatalog.Listener ? "glimpse_noise" : "glimpse_trace"); b.Text(Aimed(t), "aim-name"); b.Text(i != null ? i.Heard ? "heard already" : i.Established ? "we know what it is" : "what is there, and where" : t == SurveillanceCatalog.Listener ? "ask it what comes next" : "what it is, and what it is for", "type fine"); }
            v.Text("2.  HOW LONG", "type head"); var dr = v.Box("row two-jobs"); var who = C.Person(operatorId) is { } chosen && C.CanObserve(chosen, target, depth) == null ? chosen : null;
            foreach (var s in SurveillanceCatalog.Sittings) { var ss = s; bool can = s.Depth != Depth.Deep || C.Built("resonator"); var c = dr.Press(null, !can ? "job sitting off" : depth == s.Depth ? "job sitting on" : "job sitting", () => { if (!can) return; depth = ss.Depth; app.Click(); Draw(); }); c.Text(s.Name, "job-name"); c.Text(can ? s.Text : "Needs the resonance apparatus.", can ? "type fine" : "type fine bad"); if (can) Forecast(c, C.Weigh(target, s.Depth, who), who); }
            v.Text("3.  WHAT IT CAN COST", "type head"); v.Say(target == SurveillanceCatalog.Listener ? "It will notice: that is the point of asking. Afterwards the signal goes quiet for a while, and whoever asked will need some days." : "If it notices, one of these happens. Nobody is hurt at the desk, and nobody has died of it. They come away tired, and the chance of being noticed is the one shown above.", "type fine");
            var cr = v.Box("row wrap"); foreach (var (icon, name, text) in SurveillanceCatalog.Costs) { var c = cr.Box("cost-card"); c.Icon(A, icon switch { "urgency" => "suspicion", "burden" => "entranced", _ => icon }, "night-icon"); var t = c.Box("ptext"); t.Text(name, "sname"); t.Say(text, "type fine"); }
            v.Text("4.  WHO SITS THERE", "type head"); var pr = v.Box("row wrap crew"); foreach (var a in C.Living.OrderBy(a => C.CanObserve(a, target, depth) != null).ThenByDescending(a => (a.Skill & (Expertise.Technician | Expertise.Occultist)) != 0))
            {
                var aa = a; string no = C.CanObserve(a, target, depth); bool fit = (a.Skill & (Expertise.Technician | Expertise.Occultist)) != 0 || C.Practised(a, Duty.Observation); var b = pr.Press(null, no != null ? "crew-face off" : who == a ? "crew-face on" : "crew-face", () => { if (no != null) return; operatorId = aa.Id; app.Click(); Draw(); }); b.style.backgroundImage = A.Face(a.Avatar); b.Text(a.First, "crew-name");
                b.Hover(t => { t.Text($"{aa.Name}, {aa.Title.ToLowerInvariant()}", "tip-title"); if (no != null) t.Text(no, "tip-no"); else t.Text(fit ? "Suited to the desk: 10% more likely to hear clearly." : "Can sit there, but technicians and occultists hear more.", "tip-text"); if (aa.Strength == Strength.Unshaken) t.Text("Unshaken: gets over it in half the time.", "tip-fine"); });
            }
            bool go = who != null && shut == null; v.Press(who == null ? "Choose somebody" : $"Sit {who.First} down for {SurveillanceCatalog.For(depth).Name.ToLowerInvariant()}", go ? "ink-button strong" : "ink-button strong off", () => { if (!go || !C.Observe(who, target, depth)) return; app.Sound.Ui("hq/relay", .6f); app.Sound.Later("radio/tune", .35f, .5f); app.Autosave(); Draw(); }); if (go) v.Say($"{who.First} cannot go out while this lasts.", "type fine");
        }
        /// <summary>The odds exactly as they will be rolled.</summary>
        void Forecast(VisualElement p, Campaign.Forecast f, Agent a)
        {
            var g = p.Box("odds-lines"); void Row(string what, int pc, string cls, string say = null) { var r = g.Box("row odds-line"); r.Text(what, "odds-what"); var t = r.Box("odds-track"); var b = t.Box("odds-bar " + cls); b.style.width = Length.Percent(pc); r.Text(say ?? $"{pc}%", "odds-pc"); }
            Row("Heard clearly", f.Clear, "good"); Row("Noticed", f.Notice, "bad"); Row("Strain", f.Strain * 10, "tired", f.Strain == 0 ? "none" : Days(f.Strain)); if (a?.Strength == Strength.Unshaken) g.Text("Unshaken: strain is halved.", "type fine");
        }
        /// <summary>One observation with the plate that was exposed at the time.</summary>
        void Seen(VisualElement v, Observation o)
        {
            var c = v.Box(o.Noticed ? "job row seen noticed" : "job row seen"); var ph = c.Box("print seen-print"); ph.Box("print-image").style.backgroundImage = A.Texture(string.IsNullOrEmpty(o.Image) ? "glimpse_noise" : o.Image); var t = c.Box("ptext"); var h = t.Box("row"); h.Text(o.Title, "job-name grow"); h.Text($"{Campaign.Short(o.Day)}, {C.Person(o.Agent)?.First}, {SurveillanceCatalog.For(o.Depth).Name.ToLowerInvariant()}", "job-side"); t.Say(o.Text, "type"); if (!string.IsNullOrEmpty(o.Cost)) t.Say("It noticed. " + o.Cost, "meaning"); else if (!o.Noticed) t.Text("It did not notice.", "type fine");
            var b = t.Box("row"); if (o.About > 0 && C.Find(o.About) is { Live: true } i) b.Press("Open the file", "ink-button tight", () => { app.Click(); app.OpenCase(i); }); var d = SurveillanceCatalog.Discoveries.FirstOrDefault(x => x.Title == o.Title); if (d != null) b.Press("In the compendium", "ink-button tight", () => app.Read("seen-" + d.Id));
        }

        // ---- what the room is built from -------------------------------------------------------------------------------------

        /// <summary>The way to better instruments: which question, which drawing, and what each is good for.</summary>
        void Sets(VisualElement v) { v.Say("What the laboratory finds out about the signal, the workshop can build. Research is done in the laboratory and construction in the workshop, by the same people who go out.", "type fine"); Road(v, "filters", "carrier", "aerial", "answering", "apparatus", "pulses", "array", "resonance", "resonator"); }
        void Road(VisualElement v, params string[] ids)
        {
            foreach (var id in ids)
            {
                var s = StrategyCatalog.Studies.FirstOrDefault(x => x.Id == id); var f = s == null ? StrategyCatalog.Building(id) : null; bool done = s != null ? C.Studied(id) : C.Built(id); string no = s != null ? s.Needs != null && !C.Studied(s.Needs) ? $"Needs \"{StrategyCatalog.Research(s.Needs).Name}\" first" : C.CanStudy(id) : !C.Drawn(f) ? "No drawing yet" : C.Buildings.Any(x => x.Id == id) ? null : C.CanBuild(id); int made = C.Progress(id), all = s?.Work ?? f.Work;
                var c = v.Box(done ? "job slim done" : no == null ? "job slim" : "job slim off"); var h = c.Box("row"); h.Icon(A, s != null ? "research" : "construction", "night-icon"); h.Text(s?.Name ?? f.Name, "job-name grow"); h.Text(done ? s != null ? "found out" : "built" : s != null ? "laboratory" : $"workshop, ${f.Cost}", "job-side"); c.Say(done && s != null ? s.Finding : s?.Question ?? f.Plan, "type fine"); c.Say(s?.Gives ?? f.Gives, "type"); if (done) continue; if (no != null) { c.Text(no + ".", "type fine bad"); continue; }
                if (made > 0) Track(c, made, all); c.Press(s != null ? "To the laboratory" : "To the workshop", "ink-button tight", () => { Go(s != null ? "laboratory" : "workshop"); if (s == null) Tab("build"); });
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Strategy
{
    /// <summary>
    /// Listening back (M008): observation windows, observations and what they draw, and the investigation that begins at the receivers. It has dice of its own, so that a
    /// campaign saved before there was any of this continues as it would have.
    /// </summary>
    public sealed partial class Campaign
    {
        public List<Observation> Observations = new(); public List<Window> Windows = new(); public List<string> Learned = new(); public Watch Watch = new(); public Dice Waves = new(); public Focus Focus;
        /// <summary>How much whatever is out there has come to expect us, 0 to 10; the day the signal is back; and the work left on a damaged set.</summary>
        public int Attention, SilentUntil, Repairs, NextNight, StoryDay;
        Dice Ether { get { if (Waves.State == 0) Waves = new Dice(Seed * 13 + 5); return Waves; } }
        public bool Silent => Day < SilentUntil; public bool Has(string discovery) => Learned.Contains(discovery);

        // ---- windows -----------------------------------------------------------------------------------------------------

        public static SurveillanceCatalog.Night NightOf(Window w) => w.Id == SurveillanceCatalog.MillNight.Id ? SurveillanceCatalog.MillNight : SurveillanceCatalog.NightOf(w.Id);
        public Window Tonight => Windows.Where(w => !w.Over && Day >= w.Opens && Day <= w.Closes).OrderBy(w => w.Heard).FirstOrDefault();
        public IEnumerable<Window> Ahead => Windows.Where(w => !w.Over).OrderBy(w => w.Opens);
        void Announce(SurveillanceCatalog.Night n, int lead)
        {
            var w = new Window { Id = n.Id, Told = Day, Opens = Day + lead, Closes = Day + lead + SurveillanceCatalog.WindowLength - 1 }; Windows.Add(w); Write($"Observation window: {n.Name.ToLowerInvariant()}, {Short(w.Opens)} to {Short(w.Closes)}", $"{n.Told} Somebody should be at the receivers by then.", true);
        }
        /// <summary>Once anybody has listened at all, there are nights worth sitting up for. Missing one costs what would have been heard, and nothing else.</summary>
        void Nights()
        {
            foreach (var w in Windows.Where(w => !w.Over && Day > w.Closes).ToList()) { w.Over = true; if (!w.Heard) Write($"Missed: {NightOf(w).Name.ToLowerInvariant()}", NightOf(w).Missed); }
            if (Recordings.Count == 0) return; if (NextNight == 0) NextNight = Day + 5 + Ether.Next(4); if (Day < NextNight || Windows.Any(w => !w.Over)) return;
            var last = Windows.LastOrDefault()?.Id; var fewest = SurveillanceCatalog.Nights.Where(n => n.Id != last).GroupBy(n => Windows.Count(w => w.Id == n.Id)).OrderBy(g => g.Key).First().ToList(); int lead = SurveillanceCatalog.WindowLead + (Has("dates") ? 2 : 0) + (Built("array") ? 1 : 0); Announce(Ether.Pick(fewest), lead); NextNight = Day + lead + 7 + Ether.Next(5);
        }

        // ---- at the receivers --------------------------------------------------------------------------------------------

        /// <summary>A day at the receivers for everybody who sits there. A damaged set is put right first; an open window doubles what comes in and is taken down as it happens.</summary>
        void Receive()
        {
            foreach (var a in On(Duty.Monitoring).ToList())
            {
                int effort = Effort(a, Expertise.Technician); if (Repairs > 0) { Repairs = Math.Max(0, Repairs - effort); if (Repairs == 0) Write("The receivers are working again", $"{a.First} has changed eleven valves. All of them had failed at the same moment.", true); continue; } if (Silent) continue;
                if (Tonight is { Heard: false } w) { w.Heard = true; var n = NightOf(w); Recordings.Add(new Recording { Id = NextId++, Day = Day, Kind = n.Kind, Text = n.Heard, Window = w.Id, Sort = Heed.Warning }); Write($"Taken down: {n.Name.ToLowerInvariant()}", n.Heard, true); if (w.Id == SurveillanceCatalog.MillNight.Id) MillHeard(); }
                Listened += effort * (Built("aerial") ? 2 : 1) * (Tonight != null ? 2 : 1); if (Listened < StrategyCatalog.RecordingWork) continue; Listened -= StrategyCatalog.RecordingWork; if (Intercept()) continue;
                int count = Recordings.Count; var (kind, sort, text) = count == 0 ? StrategyCatalog.Heard[0] : Dice.Pick(StrategyCatalog.Heard); var r = new Recording { Id = NextId++, Day = Day, Kind = kind, Text = text, Sort = sort };
                // a name half heard: the operator writes down which case it might be, and can be wrong about it
                if (sort is Heed.Report or Heed.Warning) { var near = Live.Where(i => InquiryOf(i)?.Id != SurveillanceCatalog.Listener).ToList(); if (near.Count > 0) { var i = Ether.Pick(near); r.About = i.Id; r.Text += $" The operator has written beside it: {Place(File(i))}?"; if (sort == Heed.Warning) r.Text += $" And a day: {Short(i.NextOn)}."; } }
                Recordings.Add(r); Write("A recording from the Listening Room", r.Text, count == 0);
            }
        }
        /// <summary>What is most worth reading: the first investigation, then a window, then the oldest.</summary>
        public Recording NextToRead => Unread.OrderByDescending(r => r.Story).ThenByDescending(r => !string.IsNullOrEmpty(r.Window)).FirstOrDefault();
        public int ReadingWork => StrategyCatalog.ReadingWork - (Studied("filters") ? 1 : 0);
        /// <summary>The Listening Room has placed something on the property. The team is told which room before it goes in.</summary>
        void Placed(Incident i) => i.Heard = true;

        // ---- observing back ----------------------------------------------------------------------------------------------

        public readonly struct Forecast { public readonly int Nights, Clear, Notice, Strain; public Forecast(int nights, int clear, int notice, int strain) { Nights = nights; Clear = clear; Notice = notice; Strain = strain; } }
        /// <summary>What an observation would take and risk, exactly as it will be rolled.</summary>
        public Forecast Weigh(string target, Depth d, Agent a = null)
        {
            var s = SurveillanceCatalog.For(d); bool fit = a != null && ((a.Skill & (Expertise.Technician | Expertise.Occultist)) != 0 || Practised(a, Duty.Observation)); int strain = s.Strain; if (Built("resonator")) strain -= strain / 3; if (a?.Strength == Strength.Unshaken) strain = (strain + 1) / 2;
            if (target == SurveillanceCatalog.Listener) return new(s.Nights, 100, 100, Math.Max(2, strain));
            int clear = s.Clear + (Tonight != null ? 20 : 0) + (Studied("filters") ? 10 : 0) + (fit ? 10 : 0), notice = s.Notice + Attention * 4 - (Built("array") ? 8 : 0) - (Built("resonator") ? 4 : 0); return new(s.Nights, Math.Clamp(clear, 5, 95), Math.Clamp(notice, 2, 80), strain);
        }
        /// <summary>What can be listened to: the carrier itself, any open case, and the voice, once it has something to be asked.</summary>
        public List<string> Targets() { var l = new List<string>(); if (Asking) l.Add(SurveillanceCatalog.Listener); l.Add(SurveillanceCatalog.Carrier); l.AddRange(Live.Select(i => i.Id.ToString())); return l; }
        public string CanObserve(Agent a, string target, Depth d)
        {
            if (!Built("apparatus")) return "Needs the observation desk"; if (Repairs > 0) return "The receivers are damaged"; if (Silent) return $"Nothing on the air until {Short(SilentUntil)}"; if (d == Depth.Deep && !Built("resonator")) return "Needs the resonance apparatus"; if (Watch.On) return "The desk is in use"; if (!Targets().Contains(target)) return "Nothing to listen to";
            return a == null ? null : a.Burdened ? $"{a.Weighs}: not fit for the desk yet" : Refuse(a, Duty.Observation, target);
        }
        /// <summary>Sits somebody down at the desk. They can be called away on any morning; then nothing is learned, and nothing more is risked.</summary>
        public bool Observe(Agent a, string target, Depth d)
        {
            if (CanObserve(a, target, d) != null || !Assign(a, Duty.Observation, target)) return false; Watch = new Watch { Target = target, Depth = d, Agent = a.Id, Left = SurveillanceCatalog.For(d).Nights }; return true;
        }
        void Attend()
        {
            if (Attention > 0 && Day % SurveillanceCatalog.FadeDays == 0 && !Watch.On) Attention--; if (!Watch.On) return;
            var a = Person(Watch.Agent); if (a is not { Alive: true, Duty: Duty.Observation }) { Watch = new Watch(); return; } if (--Watch.Left > 0) return;
            var w = Watch; Watch = new Watch(); var f = Weigh(w.Target, w.Depth, a); a.Practice[(int)Duty.Observation]++; Stand(a); var o = new Observation { Id = NextId++, Day = Day, Agent = a.Id, Depth = w.Depth, Target = w.Target }; Observations.Add(o); var s = SurveillanceCatalog.For(w.Depth);
            if (w.Target == SurveillanceCatalog.Listener) { Answered(o, a); Strain(a, f.Strain, "What answered"); Attention = Math.Min(SurveillanceCatalog.MaxAttention, Attention + 3); Quiet(o); Write(o.Title, $"{o.Text} {o.Cost}", true); return; }
            o.Clear = Ether.Next(100) < f.Clear; if (o.Clear) Learn(o, w.Depth); else { o.Title = "Only fragments"; o.Text = Ether.Pick(SurveillanceCatalog.Fragments); o.Image = "glimpse_noise"; Support(2, o); }
            if (f.Strain > 0) Strain(a, f.Strain, s.Nights == 2 ? "Two nights at the desk" : "Three nights at the desk"); o.Noticed = Ether.Next(100) < f.Notice; Attention = Math.Min(SurveillanceCatalog.MaxAttention, Attention + s.Attention + (o.Noticed ? 2 : 0)); if (o.Noticed) Consequence(o, a); Write($"Observation: {o.Title.ToLowerInvariant()}", string.IsNullOrEmpty(o.Cost) ? o.Text : $"{o.Text} It noticed. {o.Cost}", true, o.About > 0 ? o.About : -1);
        }
        void Strain(Agent a, int days, string why) { int was = a.Burden; if (days <= was) return; a.Burden = days; a.Weighs = why; }
        void Learn(Observation o, Depth d)
        {
            if (int.TryParse(o.Target, out int id) && Find(id) is { } i)
            {
                o.About = i.Id; o.Title = $"Heard at {Place(File(i))}"; if (!i.Live) { o.Text = "Nobody is there any more. The room it was in is still listening."; return; } Placed(i);
                if (d == Depth.Deep && !i.Established) { i.Established = true; i.Cleared = Catalog.AllEntities & ~Catalog.Bit(i.Truth); o.Text = $"Three nights in one room with it, at a distance. There is no doubt left: {Article(i.Truth)}. The room it keeps to is marked for the team."; }
                else if (i.Established) o.Text = "It moves when it thinks it is alone. The room it keeps to is marked for the team."; else o.Text = $"It moves when it thinks it is alone, and it is not {string.Join(" or ", RuleOut(i, d == Depth.Brief ? 1 : 2))}. The room it keeps to is marked for the team."; o.Image = "glimpse_room"; return;
            }
            var next = SurveillanceCatalog.Discoveries.FirstOrDefault(x => !Has(x.Id)); if (next == null) { o.Title = "The same list"; o.Text = "The same places in the same order, and at the end one that was not there before. It was read too quietly to make out."; o.Image = "glimpse_trace"; Support(6, o); return; }
            Learned.Add(next.Id); o.Title = next.Title; o.Text = next.Text; o.Image = next.Image;
            switch (next.Id)
            {
                case "shape": Support(6, o); break;
                case "early": if (Live.Count() < StrategyCatalog.MaxOpen && Open(null, "The observation desk") is { } early) { early.NextOn += 4; Placed(early); o.About = early.Id; o.Text += $" It is {Place(File(early))}."; } else Support(6, o); break;
                case "hidden": if (Live.FirstOrDefault(x => x.Special == Aim.Neutralize && PartOf(x) == null) is { } at) { at.Special = Aim.Recover; at.SpecialDone = false; at.News.Add("The observation desk heard an object described that is hidden on the property. It can be recovered."); o.About = at.Id; o.Text += $" It is {Place(File(at))}."; } else Support(6, o); break;
            }
        }
        /// <summary>Whatever else it was, the laboratory can use it.</summary>
        void Support(int work, Observation o) { var open = StrategyCatalog.Studies.Where(s => CanStudy(s.Id) == null).ToList(); if (open.Count == 0) return; var pick = open.FirstOrDefault(s => s.Recordings > 0 || s.Observations > 0) ?? Ether.Pick(open); Push(pick, work); o.Text += $" It helps with \"{pick.Name}\"."; }
        void Push(StrategyCatalog.Study s, int work) { var w = Get(Studies, s.Id); if (w == null) Studies.Add(w = new Work { Id = s.Id }); w.Done = Math.Min(s.Work - 1, w.Done + work); }
        void Quiet(Observation o) { SilentUntil = Day + SurveillanceCatalog.SilentDays; o.Noticed = true; o.Cost = $"Then the signal went away. Nothing will come in before {Short(SilentUntil)}."; }
        void Consequence(Observation o, Agent a)
        {
            var hit = o.About > 0 && Find(o.About) is { Live: true } own ? own : Live.OrderBy(i => i.NextOn).FirstOrDefault(); int n = Ether.Next(4); if (n == 1 && hit == null) n = 0;
            switch (n)
            {
                case 0: Quiet(o); break;
                case 1: hit.NextOn = Math.Max(Day + 1, hit.NextOn - 2); hit.News.Add("It has been restless since the station listened in."); o.Cost = $"{File(hit).Title} has been restless since. It will get worse sooner: {Short(hit.NextOn)}."; if (o.About == 0) o.About = hit.Id; break;
                case 2: Repairs = SurveillanceCatalog.RepairWork; o.Cost = "Eleven valves blew at once. The receivers have to be put right by whoever sits there next."; break;
                default: Strain(a, a.Burden + 4, "What answered"); Learned.Add("answer"); o.Cost = $"{Ether.Pick(SurveillanceCatalog.Answers)} {a.First} needs four days more to get over it."; break;
            }
        }

        // ---- the counted list --------------------------------------------------------------------------------------------

        public Inquiry List => Inquiries.Find(q => q.Id == SurveillanceCatalog.Listener);
        /// <summary>There is somebody to ask, and something to ask it with.</summary>
        public bool Asking => List is { Phase: 2, Done: false, Failed: false };
        /// <summary>The next recording is the one it begins with, once the operators have learned what is usual.</summary>
        bool Intercept()
        {
            if (List != null || Recordings.Count < SurveillanceCatalog.StoryAfter) return false; Inquiries.Add(new Inquiry { Id = SurveillanceCatalog.Listener, Began = Day, NextOn = int.MaxValue, ReadyOn = int.MaxValue }); StoryDay = Day;
            Recordings.Add(new Recording { Id = NextId++, Day = Day, Kind = SignalKind.Voices, Text = SurveillanceCatalog.Intercept, Sort = Heed.Place, Story = true }); Write("The Listening Room: a list, read aloud", $"{SurveillanceCatalog.Intercept} It ought to be read by somebody as soon as there is somebody.", true); return true;
        }
        string Locate(Recording r)
        {
            var q = List; q.Phase = 1; q.Waiting = true; q.NextOn = Day; q.Links.Add("The recording of " + Short(r.Day)); r.Sure = true; Announce(SurveillanceCatalog.MillNight, 4); return SurveillanceCatalog.Located;
        }
        void MillHeard() { if (List is not { Phase: 1 } q) return; q.ReadyOn = Day; q.Heard = true; if (Live.FirstOrDefault(i => i.Thread == q.Id) is { } i) { Placed(i); i.News.Add("Heard from the station at the hour the voice gave. The team knows which room to begin with."); } }
        /// <summary>The mill is over, one way or another. What was found there is a drawing for a desk that answers.</summary>
        void AfterMill(Incident i, bool found, Debrief d)
        {
            var q = List; var p = SurveillanceCatalog.Story.Parts[0]; q.Phase = 2; q.Step = 1; q.Waiting = false; q.Late = !found; q.ReadyOn = int.MaxValue; StoryDay = Day;
            if (!found) { Write("The Counted List: too late for the mill", "The date came, and what the voice described took place without us. Among the papers left behind at the mill was a drawing for a desk that listens and answers. The workshop thinks it would work.", true, i.Id); return; }
            Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -2, Kind = p.Photo, Title = p.Find, Text = p.Says, Where = Place(File(i)) }); q.Links.Add(p.Find); if (d != null) { d.Exhibits.Add(p.Find); d.Link = p.Find; d.LinkText = p.Says; d.Next = $"{p.Lab} With an observation desk in the Listening Room, somebody could ask the voice what comes after the last page."; }
            Write($"The Counted List: {p.Find.ToLowerInvariant()}", $"{p.Says} {p.Lab}", true, i.Id);
        }
        void Answered(Observation o, Agent a)
        {
            var q = List; q.Phase = 3; q.Answered = true; q.Waiting = true; q.NextOn = Day + 1; q.ReadyOn = o.Depth == Depth.Brief ? int.MaxValue : Day; Learned.Add("answer"); o.Clear = true; o.Title = "The Counted List: it answered"; o.Text = SurveillanceCatalog.Reply[(int)o.Depth]; o.Image = "glimpse_answer"; q.Links.Add("What it answered, " + Short(Day));
            Recordings.Add(new Recording { Id = NextId++, Day = Day, Kind = SignalKind.Voices, Text = o.Text, Read = true, Sure = true, Story = true, Meaning = "It was not sent to nobody. Whoever reads the list expected to be asked." });
        }
        void Finale(Incident i, bool found, Debrief d)
        {
            var q = List; var p = SurveillanceCatalog.Story.Parts[1]; q.Done = found; q.Failed = !found; q.Waiting = false; if (!found) { Write("The Counted List: an appointment missed", "Behind the stone at St. Brendan's there is a hollow the size of a hymn book, freshly emptied. The voice has not been heard since. The carrier has.", true, i.Id); return; }
            string end = SurveillanceCatalog.Ending(q.Heard, q.Answered); Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -2, Kind = p.Photo, Title = p.Find, Text = p.Says, Where = Place(File(i)) }); q.Links.Add(p.Find); if (StrategyCatalog.Research("resonance") is { } r && !Studied(r.Id)) Push(r, 6);
            if (d != null) { d.Exhibits.Add(p.Find); d.Link = p.Find; d.LinkText = p.Says; d.Next = end; } Write("The Counted List: closed, for now", $"{p.Says} {end}", true, i.Id);
        }
        /// <summary>If nobody ever asks, the thread does not break; it only goes on without us, and with less to go on.</summary>
        void Wait() { if (Asking && Day - StoryDay > SurveillanceCatalog.StoryPatience && Watch.Target != SurveillanceCatalog.Listener) { var q = List; q.Phase = 3; q.Late = true; q.Waiting = true; q.NextOn = Day; Write("The Counted List: read without us", "The voice has gone on to the next line by itself. This time it is St. Brendan's. Whatever it would have told us, had anybody asked, it has kept.", true); } }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Strategy
{
    /// <summary>
    /// The campaign: The Old Station, its people and stores, and what is going on in the region. Plain data and rules with no scene, saved as it is.
    /// Time stands still until <see cref="Advance"/> is called or a night is spent in the field. Split over Campaign*.cs: the calendar and people here;
    /// incidents; research, building and the Listening Room; missions and their debriefing.
    /// </summary>
    [Serializable]
    public sealed partial class Campaign
    {
        public const int Version = 4;
        public int Format = Version, Seed, Day, NextId = 100, Standing = 5, NextReport, Primed; public string Name; /// <summary>Can be changed between missions. Absent in older saves, which makes them Normal.</summary>
        public Difficulty Difficulty; public Dice Dice = new(); public Profile Stores = new();
        public List<Agent> Agents = new(), Candidates = new(); public List<Incident> Incidents = new(); public List<Exhibit> Exhibits = new(); public List<Work> Studies = new(), Buildings = new(), Refits = new(); public List<Recording> Recordings = new(); public List<DayEntry> Book = new(); public List<Debrief> Debriefs = new();
        public List<int> Bag = new(); public List<string> Resting = new(); public int Listened, Priming;
        /// <summary>What there is between people. It has dice of its own, so that who falls out with whom never changes what the region does.</summary>
        public List<Bond> Bonds = new(); public Dice Hearts = new(); public List<Moment> Moments = new(); public List<Inquiry> Inquiries = new(); public Dice Threads = new(); public int NextInquiry; public int NextTalk; public List<string> Buried = new();

        public static Campaign Begin(int seed, string name = "The Old Station")
        {
            var c = new Campaign { Seed = seed, Name = name, Dice = new Dice(seed), Stores = Profile.Fresh() }; c.Stores.Funds = StrategyCatalog.StartFunds; foreach (var p in Catalog.Roster.Take(6)) c.Agents.Add(Agent.From(p, 0)); c.Introduce();
            c.Write("The station opens", "The county has given us the old fire and police station, the van, and a small allowance. Nobody has said for how long.", true);
            c.Open(Sites.Farmhouse); c.Open(); c.NextInquiry = 2; c.NextReport = 3 + c.Dice.Next(2); c.Applicants(); return c;
        }

        // ---- calendar ----------------------------------------------------------------------------------------

        /// <summary>The first day is Monday, 1 October 1962.</summary>
        public static DateTime DateOf(int day) => new DateTime(1962, 10, 1).AddDays(day);
        public static string Long(int day) => DateOf(day).ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);
        public static string Short(int day) => DateOf(day).ToString("d MMM", CultureInfo.InvariantCulture);
        public static string Month(int day) => DateOf(day).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        public bool Monday => Day % 7 == 0;
        void Write(string head, string text, bool key = false, int incident = -1) => Book.Add(new DayEntry { Day = Day, Head = head, Text = text, Key = key, Incident = incident });

        /// <summary>One day passes. Everybody does what they were assigned to, then the region moves. Returns what was written in the day book.</summary>
        public List<DayEntry> Advance()
        {
            int from = Book.Count; Day++;
            Mend(); Labour(); Nights(); Listen(); Attend(); Region(); Correspond(); Wait(); if (Monday) Week(); People();
            foreach (var a in Living) if (a.Duty == Duty.Recovery && a.Wounds == 0 || a.Duty == Duty.Leave && !a.Burdened) Stand(a);
            return Book.Skip(from).ToList();
        }
        /// <summary>Days pass until something needs a decision, a week at most.</summary>
        public List<DayEntry> AdvanceUntilNews() { var all = new List<DayEntry>(); for (int i = 0; i < 7; i++) { var d = Advance(); all.AddRange(d); if (d.Any(e => e.Key)) break; } return all; }

        void Week()
        {
            int stipend = StrategyCatalog.StipendBase + StrategyCatalog.StipendPerStanding * Standing, wages = StrategyCatalog.Wage * Living.Count(); Stores.Funds = Math.Max(0, Stores.Funds + stipend - wages);
            Write("The county's allowance", $"${stipend} from the county, ${wages} in wages. The county's confidence is {Confidence.ToLowerInvariant()}."); Applicants();
        }
        public string Confidence => Standing switch { <= 1 => "Nearly gone", <= 3 => "Shaken", <= 6 => "Steady", <= 8 => "Good", _ => "Complete" };
        void Trust(int by) => Standing = Math.Clamp(Standing + by, 0, 10);

        // ---- people ------------------------------------------------------------------------------------------

        public IEnumerable<Agent> Living => Agents.Where(a => a.Alive);
        public IEnumerable<Agent> Fallen => Agents.Where(a => !a.Alive);
        public IEnumerable<Agent> On(Duty d, string job = null) => Living.Where(a => a.Duty == d && (string.IsNullOrEmpty(job) || a.Job == job));
        public bool Knows(EntityKind k) => Studied(StrategyCatalog.Notes(k));

        /// <summary>Why somebody cannot be sent out tonight, or null when they can.</summary>
        public string Unfit(Agent a)
        {
            if (!a.Alive) return "Dead"; if (a.Wounds >= StrategyCatalog.WoundsToGround) return "Too badly hurt"; if (a.Duty != Duty.Standby) return Doing(a); return a.FreeOn > Day ? "Handing over, free tomorrow" : null;
        }
        public IEnumerable<Agent> Ready => Living.Where(a => Unfit(a) == null);

        public string Doing(Agent a) => a.Duty switch
        {
            Duty.Research => $"Research: {StrategyCatalog.Research(a.Job)?.Name}", Duty.Construction => $"Building: {StrategyCatalog.Building(a.Job)?.Name}",
            Duty.Workshop => a.Job == Prime ? "Workshop: priming field tools" : $"Workshop: {Stores.Items.Find(i => i.Id.ToString() == a.Job)?.Name.ToLowerInvariant()}",
            Duty.Monitoring => "Listening Room: at the receivers", Duty.Interpretation => "Listening Room: reading recordings", Duty.Observation => $"Listening Room: at the observation desk, {(Watch.Left == 1 ? "last night" : $"{Watch.Left} nights left")}", Duty.Recovery => "In the infirmary", Duty.Leave => "On leave", _ => a.Wounds > 0 ? "On standby, not fully healed" : a.FreeOn > Day ? "Handing over, free tomorrow" : "On standby",
        };

        public int Places(Duty d) => d switch
        {
            Duty.Research => StrategyCatalog.LabPlaces + (Built("bench") ? 1 : 0), Duty.Construction => StrategyCatalog.SitePlaces, Duty.Workshop => StrategyCatalog.WorkshopPlaces, Duty.Monitoring => StrategyCatalog.ReceiverPlaces + (Built("array") ? 1 : 0), Duty.Interpretation => StrategyCatalog.ReceiverPlaces, Duty.Observation => Built("apparatus") ? 1 : 0,
            Duty.Recovery => StrategyCatalog.Beds + (Built("ward") ? 2 : 0), _ => 99,
        };

        /// <summary>Why this person cannot be given this duty, or null.</summary>
        public string Refuse(Agent a, Duty d, string job = "")
        {
            job ??= "";             if (!a.Alive) return "Dead"; if (d == Duty.Standby || a.Duty == d && a.Job == job) return null;
            if (d == Duty.Recovery ? a.Wounds == 0 : a.Wounds >= StrategyCatalog.WoundsToGround) return d == Duty.Recovery ? "Not hurt" : "Too badly hurt to work"; if (d == Duty.Leave) return a.Burdened ? null : "Nothing to get over";
            if (On(d).Count(x => x != a) >= Places(d)) return d switch { Duty.Recovery => "No bed free", Duty.Monitoring when Built("array") => "Both chairs are taken", Duty.Monitoring or Duty.Interpretation or Duty.Observation => "There is one chair", _ => "No place free" };
            return d switch
            {
                Duty.Research => CanStudy(job), Duty.Construction => Buildings.Any(b => b.Id == job && !b.Finished) ? null : "Not begun", Duty.Workshop => job == Prime ? Primed >= StrategyCatalog.MaxPrimed ? "Nothing left to prime" : null : CanRefit(Item(job)),
                Duty.Interpretation => Unread.Any() ? null : "No recordings waiting", _ => null,
            };
        }
        /// <summary>Gives somebody a duty. Work begun on an earlier day has to be handed over: they are free for the field only the day after.</summary>
        public bool Assign(Agent a, Duty d, string job = "")
        {
            job ??= "";             if (Refuse(a, d, job) != null) return false; if (a.Duty == d && a.Job == job) return true;
            if (a.Duty is not (Duty.Standby or Duty.Recovery or Duty.Leave) && a.Since < Day) a.FreeOn = Day + 1;
            a.Duty = d; a.Job = job; a.Since = Day; return true;
        }
        /// <summary>The work is finished: back on standby at once.</summary>
        void Stand(Agent a) { a.Duty = Duty.Standby; a.Job = ""; a.Since = Day; a.FreeOn = Day; }

        void Mend()
        {
            foreach (var a in Living.Where(a => a.Wounds > 0))
            {
                a.Mending += Healing(a, a.Duty == Duty.Recovery);
                while (a.Wounds > 0 && a.Mending >= PerWound(a)) { a.Mending -= PerWound(a); a.Wounds--; if (a.Wounds == 0) { a.Mending = 0; Write($"{a.First} is back on {(a.Female ? "her" : "his")} feet", $"{a.Name} has been passed fit.", true); } else if (a.Wounds == StrategyCatalog.WoundsToGround - 1) Write($"{a.First} is up and about", $"{a.Name} could go out if it came to that, but is not whole yet."); }
            }
        }
        /// <summary>Days until fully healed as things stand.</summary>
        public int DaysToHeal(Agent a, bool? bed = null) { if (a.Wounds == 0) return 0; int rate = Healing(a, bed ?? a.Duty == Duty.Recovery); return (a.Wounds * PerWound(a) - a.Mending + rate - 1) / rate; }

        int Healing(Agent a, bool bed) => (bed ? StrategyCatalog.MendInBed : StrategyCatalog.MendOnFeet) + (Studied("medicine") ? 1 : 0) + (bed && Somebody(Strength.SteadyHands, a) ? 1 : 0);
        static int PerWound(Agent a) => StrategyCatalog.MendPerWound - (a.Strength == Strength.Hardy ? 1 : 0);

        // ---- recruitment -------------------------------------------------------------------------------------

        /// <summary>The county helps when the station cannot field a team: then the first signature costs nothing.</summary>
        public int HirePrice => Living.Count() <= StrategyCatalog.MinTeam ? 0 : StrategyCatalog.HireCost;
        void Applicants()
        {
            Candidates.Clear(); var left = Catalog.Roster.Where(p => Agents.All(a => a.Id != p.Id)).ToList(); while (Candidates.Count < 2 && left.Count > 0) { var p = Dice.Pick(left); left.Remove(p); Candidates.Add(Agent.From(p, Day)); } while (Candidates.Count < 2) Candidates.Add(Stranger()); Acquaint();
        }
        Agent Stranger()
        {
            var used = Agents.Concat(Candidates).Select(a => a.Name).ToHashSet(); var names = StrategyCatalog.Later.Where(n => !used.Contains(n.name)).ToList(); var n = names.Count > 0 ? Dice.Pick(names) : (Dice.Pick(StrategyCatalog.Later).name.Split(' ')[0] + " " + Dice.Pick(Case.Families), Dice.Chance(.5f)); if (names.Count == 0) n.Item2 = StrategyCatalog.Later.First(x => x.name.StartsWith(n.Item1.Split(' ')[0])).female;
            var faces = Catalog.Roster.Where(p => p.Female == n.Item2).OrderBy(p => Living.Concat(Candidates).Count(a => a.Avatar == p.Avatar)).ThenBy(p => Agents.Count(a => a.Avatar == p.Avatar)).ToList(); var (e, title, bio) = Dice.Pick(StrategyCatalog.LaterTrades);
            return new Agent { Id = NextId++, Name = n.Item1, Female = n.Item2, Avatar = faces[0].Avatar, Skill = e, Title = title, Bio = bio, Capacity = Dice.Range(2, 3), Joined = Day, FreeOn = Day };
        }
        public bool Hire(Agent c)
        {
            if (!Candidates.Contains(c) || HirePrice > Stores.Funds) return false; Stores.Funds -= HirePrice; Candidates.Remove(c); c.Joined = c.FreeOn = c.Since = Day; Agents.Add(c); Introduce(); Write($"{c.Name} has signed on", $"{c.Title}. {c.Bio}");
            if (Living.Count() < StrategyCatalog.MinTeam && Candidates.Count == 0) { Candidates.Add(Stranger()); Acquaint(); } return true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    /// <summary>What becomes of people: who they are, what they remember, what weighs on them, and what they have learned to do.</summary>
    public sealed partial class Campaign
    {
        public Agent Person(int id) => Agents.Find(a => a.Id == id);
        /// <summary>Is somebody with this gift about, other than the one asked for, and in a state to use it?</summary>
        bool Somebody(Strength s, Agent but = null) { foreach (var a in Agents) if (a.Alive && a != but && a.Strength == s && a.Duty is not (Duty.Recovery or Duty.Leave)) return true; return false; }
        public bool Practised(Agent a, Duty d) => d is not (Duty.Standby or Duty.Recovery or Duty.Leave) && a.Practice.Count > (int)d && a.Practice[(int)d] >= PersonnelCatalog.PractisedDays;
        static readonly string[] Crafts = { "", "the laboratory", "building work", "the workshop", "the receivers", "reading recordings", "", "", "the observation desk" };
        public IEnumerable<string> Trades(Agent a) { for (int d = 1; d < Crafts.Length; d++) if (Crafts[d] != "" && Practised(a, (Duty)d)) yield return Crafts[d]; }

        /// <summary>Gives newcomers their particulars, and everybody a record of everybody else.</summary>
        void Introduce()
        {
            if (Hearts.State == 0) { Hearts = new Dice(Seed ^ 0x5EED); NextTalk = Day + 2; }
            foreach (var a in Agents) if (a.Memories.Count == 0) { if (a.Born == 0) Describe(a); Remember(a, MemoryKind.Joined, a.Joined == 0 ? "Among the first six. The heating did not work." : "Signed on at the station.", day: a.Joined); }
            for (int i = 0; i < Agents.Count; i++) for (int j = i + 1; j < Agents.Count; j++) { var (x, y) = (Agents[i], Agents[j]); if (x.Alive && y.Alive && Between(x, y) == null) Bonds.Add(Meet(x, y)); }
        }
        /// <summary>Applicants have a file from the day they apply.</summary>
        void Acquaint() { foreach (var a in Candidates) if (a.Born == 0) Describe(a); }
        Bond Meet(Agent x, Agent y)
        {
            var b = new Bond { A = Math.Min(x.Id, y.Id), B = Math.Max(x.Id, y.Id), Met = Day, Since = Day, Spark = Hearts.Next(100) };
            // two pairs knew each other before there was a station
            if (Day == 0 && (b.A, b.B) is (0, 4) or (3, 5)) { b.Stage = BondStage.Friend; b.Warmth = PersonnelCatalog.FriendWarmth + 4; b.Met = -700; b.Since = -400; }
            return b;
        }
        void Describe(Agent a)
        {
            if (PersonnelCatalog.Cast.FirstOrDefault(p => p.Id == a.Id) is { } w) { (a.Born, a.Origin, a.Background, a.Manner, a.Away, a.Keeps, a.Traits, a.Strength, a.Leaning) = (w.Born, w.From, w.Background, w.Manner, w.Away, w.Keeps, w.Traits, w.Strength, w.Leaning); return; }
            string Fresh(string[] l, Func<Agent, string> used) { var free = l.Where(t => Agents.Concat(Candidates).All(x => used(x) != t)).ToList(); return Hearts.Pick(free.Count > 0 ? free : l.ToList()); }
            a.Born = 1922 + Hearts.Next(14); a.Origin = Hearts.Pick(PersonnelCatalog.Towns); a.Background = Fresh(PersonnelCatalog.Pasts, x => x.Background); a.Manner = Fresh(PersonnelCatalog.Manners, x => x.Manner); a.Away = Fresh(PersonnelCatalog.Pastimes, x => x.Away); a.Keeps = Fresh(PersonnelCatalog.Keepsakes, x => x.Keeps);
            a.Strength = Hearts.Pick(PersonnelCatalog.LaterStrengths); int l = Hearts.Next(10); a.Leaning = l == 0 ? Leaning.Nobody : l <= 2 ? Leaning.Either : l == 3 == a.Female ? Leaning.Women : Leaning.Men;
            for (int pair = 0; pair < 3; pair++) { int t = Hearts.Next(3); if (t < 2) a.Traits |= (Trait)(1 << (pair * 2 + t)); } a.Traits |= (Trait)(64 << Hearts.Next(4));
        }

        Memory Remember(Agent a, MemoryKind k, string text, int with = -1, int incident = -1, int? day = null) { var m = new Memory { Day = day ?? Day, Kind = k, Text = text, With = with, Incident = incident }; a.Memories.Add(m); return m; }
        /// <summary>Something settles on somebody. The heavier thing stays; it never adds up without end.</summary>
        void Lay(Agent a, int days, string why) { if (a.Strength == Strength.Unshaken) days = (days + 1) / 2; if (days <= a.Burden) return; a.Burden = days; a.Weighs = why; }
        /// <summary>How much more restless a house is for people whose minds are elsewhere. Shown before anybody is chosen.</summary>
        public int Weight(IEnumerable<Agent> team) => team.Count(a => a.Burdened) * PersonnelCatalog.BurdenUnrest;

        /// <summary>One day for everybody: practice, rest, and whatever passes between them.</summary>
        void People()
        {
            bool company = Living.Any(a => a.Strength == Strength.GoodCompany && !a.Burdened);
            foreach (var a in Living.ToList())
            {
                while (a.Practice.Count < Crafts.Length) a.Practice.Add(0); bool knew = Practised(a, a.Duty); a.Practice[(int)a.Duty]++; if (!knew && Practised(a, a.Duty)) { string craft = Crafts[(int)a.Duty]; Remember(a, MemoryKind.Learned, $"Has done enough of {craft} to be counted on for it."); Write($"{a.First} has got the hang of it", $"After {PersonnelCatalog.PractisedDays} days {a.Name} is as good at {craft} as somebody trained for it."); }
                if (a.Duty == Duty.Recovery) { a.InBed++; a.BedDays++; if (a.Wounds == 0) Discharged(a); } else if (a.InBed > 0) Discharged(a);
                if (a.Burden > 0) { a.Burden -= (a.Duty == Duty.Leave ? PersonnelCatalog.EaseOnLeave : 1) + (company && a.Strength != Strength.GoodCompany && Day % 2 == 0 ? 1 : 0); if (a.Burden <= 0) { a.Burden = 0; a.Weighs = ""; } }
            }
            Funerals(); Work(); Evening(); foreach (var b in Bonds) Grow(b);
        }
        /// <summary>Up again after a long time in bed; whoever is closest was there.</summary>
        void Discharged(Agent a)
        {
            int days = a.InBed; a.InBed = 0; if (days < PersonnelCatalog.LongBed) return; var by = Closest(a, BondStage.Friend);
            Remember(a, MemoryKind.Wound, by == null ? $"{days} days in the infirmary, looking at the ceiling." : $"{days} days in the infirmary. {by.First} came every evening.", by?.Id ?? -1); if (by != null) { Between(a, by).Warmth += 3; Remember(by, MemoryKind.Wound, $"Sat with {a.First} through {days} days in the infirmary.", a.Id); }
        }
        /// <summary>The living person closest to somebody, if anybody is as close as that.</summary>
        public Agent Closest(Agent a, BondStage atLeast) => Bonds.Where(b => b.Has(a.Id) && b.Stage >= atLeast && !b.Strained && Person(b.Other(a.Id)).Alive).OrderByDescending(b => b.Stage).ThenByDescending(b => b.Warmth).Select(b => Person(b.Other(a.Id))).FirstOrDefault();
        /// <summary>The one they are walking out with or living with, dead or alive.</summary>
        public Agent Partner(Agent a) { Agent gone = null; foreach (var b in Bonds) if (b.Partners && b.Has(a.Id)) { var o = Person(b.Other(a.Id)); if (o.Alive) return o; if (gone == null || o.Died > gone.Died) gone = o; } return gone; }

        void Funerals()
        {
            foreach (var a in Fallen) if (a.Died == Day - 3) { var l = Mourners(a).Select(m => m.who.First).ToList(); Write($"A service for {a.Name}", l.Count == 0 ? "Held at St. Brendan's, in the rain. The station closed for an hour." : $"Held at St. Brendan's, in the rain. {string.Join(" and ", l.Take(2))} spoke. The station closed for an hour."); }
        }
        /// <summary>The people who had more than work in common with somebody who died, closest first.</summary>
        public IEnumerable<(Agent who, Bond bond)> Mourners(Agent a) => Bonds.Where(b => b.Has(a.Id) && b.Stage >= BondStage.Friend).OrderByDescending(b => b.Stage).ThenByDescending(b => b.Warmth).Select(b => (Person(b.Other(a.Id)), b)).Where(x => x.Item1.Alive || x.Item1.Died > a.Died);

        // ---- what a night leaves behind ----------------------------------------------------------------------

        void Aftermath(Mission m, Incident i, Debrief d, bool hard)
        {
            string at = Place(m.Case); Agent Of(Hunter h) => h == null ? null : Agents.Find(a => a.Id == h.Who.Id); var home = m.Hunters.Where(h => h.State != Condition.Lost).Select(Of).Where(a => a != null).ToList(); void Note(Agent a, string text) { if (d.People.Find(p => p.Agent == a.Id) is { } r) r.Note = r.Note == null ? text : r.Note + " " + text; }
            foreach (var g in m.Deeds.GroupBy(x => (x.By, x.Whom, x.Kind)))
            {
                var (by, whom) = (Of(g.Key.By), Of(g.Key.Whom)); if (by == null) continue;
                if (g.Key.Kind == DeedKind.Neutralized) { by.Neutralized++; Remember(by, MemoryKind.Night, $"Ended it at {at}. It was {Article(i.Truth)}.", incident: i.Id); continue; }
                if (whom == null || whom == by) continue; by.Rescues++; if (!whom.Alive || !by.Alive) continue; var b = Between(by, whom); b.Rescues++; b.Warmth += g.Key.Kind == DeedKind.Freed ? PersonnelCatalog.RescueWarmth : PersonnelCatalog.ReviveWarmth; string thing = Catalog.Def(i.Truth).Name.ToLowerInvariant();
                Remember(by, MemoryKind.Rescue, g.Key.Kind switch { DeedKind.Freed => $"Got {whom.First} away from the {thing} at {at}.", DeedKind.Revived => $"Got {whom.First} back up off the floor at {at}.", _ => $"Carried {whom.First} out of {at}." }, whom.Id, i.Id);
                Remember(whom, MemoryKind.Saved, g.Key.Kind switch { DeedKind.Freed => $"Was in its hands at {at}. {by.First} came.", DeedKind.Revived => $"Went down at {at}. Woke to {by.First}'s voice.", _ => $"{by.First} carried {(whom.Female ? "her" : "him")} out of {at}." }, by.Id, i.Id); Note(whom, $"{by.First} got {(whom.Female ? "her" : "him")} out.");
                if (b.Strained) Reconcile(b, $"after {at}");
            }
            foreach (var h in m.Hunters)
            {
                var a = Of(h); if (a is not { Alive: true }) continue; if (m.Rescued.Contains(h)) { Lay(a, PersonnelCatalog.Shaken + 1, $"What had hold of {(a.Female ? "her" : "him")} at {at}"); if (m.Deeds.All(x => x.Kind != DeedKind.Freed || x.Whom != h)) Remember(a, MemoryKind.Saved, $"Was in its hands at {at}, and got away.", incident: i.Id); }
                else if (a.Wounds >= m.Cfg.Health) { Lay(a, PersonnelCatalog.Shaken, $"The night at {at}"); if (m.Deeds.All(x => x.Whom != h)) Remember(a, MemoryKind.Wound, $"Went down at {at}. Does not remember the drive home.", incident: i.Id); }
                if (a.Missions == 1) Remember(a, MemoryKind.Night, $"First night in the field, at {at}.", incident: i.Id);
            }
            if (d.Outcome != Outcome.Abandoned) for (int x = 0; x < home.Count; x++) for (int y = x + 1; y < home.Count; y++)
            {
                var b = Between(home[x], home[y]); b.Nights++; b.Warmth += Math.Max(1, PersonnelCatalog.NightWarmth + 2 * PersonnelCatalog.Affinity(home[x], home[y]) + (hard ? PersonnelCatalog.HardNightWarmth : 0)); if (b.Strained && b.StrainedOn < Day - 2 && Hearts.Chance(.6f)) Reconcile(b, $"in the van, on the way back from {at}"); Teach(home[x], home[y], b); Teach(home[y], home[x], b);
            }
            foreach (var h in m.Hunters.Where(h => h.State == Condition.Lost)) if (Of(h) is { } dead) Mourn(dead, at, i, home, Note);
        }
        void Mourn(Agent dead, string at, Incident i, List<Agent> there, Action<Agent, string> note)
        {
            string him = dead.Female ? "her" : "him"; Agent keeper = null; foreach (var b in Bonds.Where(b => b.Has(dead.Id)).OrderByDescending(b => b.Stage).ThenByDescending(b => b.Warmth))
            {
                var a = Person(b.Other(dead.Id)); if (!a.Alive) continue; bool saw = there.Contains(a); int days = Math.Max(PersonnelCatalog.Grief(b.Stage), saw ? 4 : 0); Lay(a, days, $"{dead.First}'s death");
                if (b.Stage >= BondStage.Friend) { if (keeper == null) { keeper = a; if (!string.IsNullOrEmpty(dead.Keeps)) a.Mementos.Add($"{dead.Keeps} ({dead.Name})"); } Remember(a, MemoryKind.Loss, b.Stage switch { >= BondStage.Courting => $"{dead.First} did not come back from {at}.{(saw ? "" : $" Nobody had to say it: the van was one short.")}", BondStage.Close => $"Lost {dead.First} at {at}. Packed {(dead.Female ? "her" : "his")} things, and would not let anybody help.", _ => $"{dead.First} died at {at}. They had been friends." }, dead.Id, i.Id); }
                else if (saw) Remember(a, MemoryKind.Loss, $"Was there when {dead.First} was lost at {at}.", dead.Id, i.Id);
                if (saw) note(a, b.Stage >= BondStage.Courting ? $"Has lost {him}." : b.Stage >= BondStage.Friend ? $"Has lost a friend." : "Saw it happen.");
            }
            // blame looks for the nearest temper
            var pairs = there.Where(a => a.Alive).ToList(); for (int x = 0; x < pairs.Count; x++) for (int y = x + 1; y < pairs.Count; y++) if (Between(pairs[x], pairs[y]) is { Strained: false } b && PersonnelCatalog.Quarrel(pairs[x], pairs[y]) != null && Hearts.Chance(.4f)) FallOut(b, $"Each thinks the other could have reached {dead.First}.");
        }
        /// <summary>A veteran who has spent enough nights beside somebody picks up their trade. Once in a career.</summary>
        void Teach(Agent a, Agent from, Bond b)
        {
            if (a.Rank < 2 || a.Taught != 0 || b.Nights < PersonnelCatalog.TaughtNights) return; var own = from.Skill & ~from.Taught & ~a.Skill; if (own == 0) return; var e = (Expertise)((int)own & -(int)own); a.Skill |= e; a.Taught = e;
            string trade = e switch { Expertise.Physician => "medicine", Expertise.Naturalist => "tracking and field craft", Expertise.Technician => "instruments", Expertise.Occultist => "the old rites", _ => "detective work" }; Remember(a, MemoryKind.Learned, $"Picked up {trade} from {from.First}, a night at a time.", from.Id); Write($"{a.First} has learned from {from.First}", $"After {b.Nights} nights together {a.Name} knows {trade} well enough to work alone.", true);
        }

        // ---- campaigns from before there were files on people ------------------------------------------------

        /// <summary>M009: the county sends the pieces nobody had needed before.</summary>
        void Rearm() { foreach (var k in new[] { ItemKind.FormStabiliser, ItemKind.PhaseRecorder, ItemKind.ArcLantern }) if (Stores.Items.All(i => i.Kind != k)) Stores.Items.Add(new Item { Id = Stores.NextId++, Kind = k }); Write("Three crates from the county", "A form stabiliser, a phase recorder and an arc lantern, with a note: \"You will be needing these. We cannot say why we think so.\" The compendium has three new pages.", true); }
        /// <summary>Brings a campaign saved by an earlier version up to date from what its books say.</summary>
        public void Upgrade()
        {
            if (Format < 3) Rearm(); if (Format >= 2) { Format = Version; return; } Introduce(); Acquaint(); foreach (var a in Agents) if (a.Memories.Count > 1) a.Memories.RemoveRange(1, a.Memories.Count - 1);
            foreach (var a in Fallen) foreach (var o in Agents) if (o != a && Between(a, o) == null) Bonds.Add(Meet(a, o));
            foreach (var d in Debriefs)
            {
                var team = d.People.Select(p => (p, who: Person(p.Agent))).Where(x => x.who != null).ToList(); string at = d.Title.StartsWith("The ") ? "the " + d.Title[4..] : d.Title;
                foreach (var (p, a) in team) { if (p.Rescued) { a.Taken++; Remember(a, MemoryKind.Saved, $"Was in its hands at {at}, and got away.", incident: d.Incident, day: d.Day); } if (p.Wounds > 0) a.Injuries++; if (p.Promoted) Remember(a, MemoryKind.Promotion, "Promoted, after the night at " + at + ".", day: d.Day); }
                for (int x = 0; x < team.Count; x++) for (int y = x + 1; y < team.Count; y++) { if (Between(team[x].who, team[y].who) is not { } b) continue; if (team[x].p.Lost || team[y].p.Lost) { var (dead, left) = team[x].p.Lost ? (team[x], team[y]) : (team[y], team[x]); if (!left.p.Lost) Remember(left.who, MemoryKind.Loss, $"Was there when {dead.who.First} was lost at {at}.", dead.who.Id, d.Incident, d.Day); } else { b.Nights++; b.Warmth += PersonnelCatalog.NightWarmth; } }
            }
            Format = Version;
        }
    }
}

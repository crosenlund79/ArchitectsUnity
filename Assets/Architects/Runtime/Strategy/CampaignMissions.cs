using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    public sealed partial class Campaign
    {
        /// <summary>Everything the tactical game needs to know about the station. Nothing is spent until the team comes back.</summary>
        public Setup Prepare(Incident i, IEnumerable<(Agent who, List<Item> kit, ItemKind[] belt)> team)
        {
            var s = new Setup { Case = File(i), Difficulty = Difficulty, Unrest = i.Stage * StrategyCatalog.StageUnrest + Weight(team.Select(t => t.who)), BeltCharges = Primed > 0 ? 1 : 0 }; s.Verses.AddRange(Stores.Verses); foreach (EntityKind k in Enum.GetValues(typeof(EntityKind))) if (Knows(k)) s.Insight |= Catalog.Bit(k);
            foreach (var (who, kit, belt) in team) { var p = who.Person; s.Team.Add((p, kit.Concat(Catalog.Issue(p, belt ?? Catalog.Belt(p))).ToList())); } return s;
        }

        /// <summary>
        /// The morning after: writes the outcome into the station's books. The caller then lets the day pass. What was learned stays learned even when the case is not closed;
        /// anything found is kept only if somebody walked away with it.
        /// </summary>
        public Debrief Settle(Mission m, Incident i)
        {
            var o = m.Outcome; bool closed = o == Outcome.Neutralized, brought = o is Outcome.Neutralized or Outcome.Withdrawn; bool knew = closed || m.Identified == i.Truth; int wasOpen = Live.Count();
            var d = new Debrief { Incident = i.Id, Day = Day, Turns = m.Turn, Outcome = o, Knew = knew, Truth = i.Truth, Title = m.Case.Title }; (d.Found, d.Total) = m.EvidenceCount; i.Visits++; i.Read = true;

            // money: the county pays for a closed case, more for one that had been left to grow
            d.Fee = closed ? FeeFor(i, m.Fee) : 0; d.Cash = brought ? m.Cash : 0; d.Cost = Math.Min(Stores.Funds + d.Fee + d.Cash, StrategyCatalog.TripCost * m.Hunters.Count); Stores.Funds += d.Fee + d.Cash - d.Cost; if (Primed > 0) Primed--;

            // equipment: standard pieces are re-issued, so losing a team never means losing the means to answer
            var gone = m.Abandoned.ToList(); foreach (var it in gone.Where(x => x.Id >= 0 && Stores.Items.Contains(x))) if (it.Rarity == Rarity.Common) d.Reissued++; else { Stores.Items.Remove(it); Refits.RemoveAll(w => w.Id == it.Id.ToString()); d.LostEquipment.Add(it.Name); }
            if (brought) foreach (var it in m.Haul.Where(x => !gone.Contains(x) && !Stores.Items.Contains(x))) { it.Id = Stores.NextId++; Stores.Items.Add(it); d.Equipment.Add(it.Name); }
            if (brought) foreach (var v in m.NewVerses.Where(v => !Stores.Verses.Contains(v))) { Stores.Verses.Add(v); d.Verses.Add(Catalog.Verses[v].Name); }

            // evidence and what it proved
            if (brought) foreach (var e in m.Evidence.Where(e => e.Found && !Exhibits.Any(x => x.Incident == i.Id && x.Piece == e.Id))) { Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = e.Id, Kind = e.Kind, Title = e.Title, Text = e.Text, Where = World.Layout.NameOf(e.Cell) }); d.Exhibits.Add(e.Title); }
            if (closed) { Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -1, Kind = Residue(i.Truth), Title = ResidueName(i.Truth), Text = "Recovered when it ended. Sealed, dated and signed for.", Where = "the scene" }); d.Exhibits.Add(ResidueName(i.Truth)); }
            if (brought) { i.Established |= knew; foreach (var k in m.Case.Suspects) if ((m.Candidates & Catalog.Bit(k)) == 0 && k != i.Truth) i.Cleared |= Catalog.Bit(k); }

            // people
            bool hard = false;
            foreach (var h in m.Hunters)
            {
                var a = Agents.Find(x => x.Id == h.Who.Id); if (a == null) continue; a.Missions++; var r = new Debrief.Return { Agent = a.Id, Name = a.Name, Lost = h.State == Condition.Lost, Rescued = m.Rescued.Contains(h) }; d.People.Add(r); if (r.Rescued) d.Rescued.Add(a.Name);
                if (h.State == Condition.Lost || h.Hp <= 0 || r.Rescued) hard = true; if (r.Rescued) a.Taken++; if (r.Lost) { a.Died = Day; a.Duty = Duty.Standby; a.Job = ""; a.Fate = $"Lost at {Place(m.Case)}, {Long(Day)}."; r.State = "Lost"; Write($"{a.Name} did not come back", $"Lost at {Place(m.Case)}. {a.Missions} {(a.Missions == 1 ? "night" : "nights")} in the field.", true, i.Id); continue; }
                int was = a.Rank; if (closed) a.Closed++; r.Xp = o == Outcome.Abandoned ? 0 : 1 + (closed ? 2 : 0) + (d.Found >= 3 ? 1 : 0); a.Xp += r.Xp; r.Promoted = a.Rank > was; int now = Math.Clamp(m.Cfg.Health - Math.Max(0, h.Hp), 0, 3); if (now != a.Wounds) a.Mending = 0; if (now > a.Wounds) a.Injuries++; a.Wounds = now; r.Wounds = now;
                r.State = now == 0 ? "Unhurt" : h.Hp <= 0 ? "Carried out" : now >= StrategyCatalog.WoundsToGround ? "Badly hurt" : "Wounded"; if (r.Promoted) Write($"{a.Name}: {StrategyCatalog.Ranks[a.Rank].ToLowerInvariant()}", StrategyCatalog.RankHelp[a.Rank], false); if (r.Promoted) Remember(a, MemoryKind.Promotion, $"Made {StrategyCatalog.Ranks[a.Rank].ToLowerInvariant()}, after {a.Missions} {(a.Missions == 1 ? "night" : "nights")} in the field.");
                if (now >= StrategyCatalog.WoundsToGround && Refuse(a, Duty.Recovery) == null) Assign(a, Duty.Recovery);
            }

            Aftermath(m, i, d, hard);

            // the case itself
            if (closed) { i.News.Add("Closed by the station."); End(i, IncidentState.Closed); Trust(1); Write($"{d.Title}: closed", $"It was {Article(i.Truth)}. The county pays ${d.Fee}.", true, i.Id); }
            else { i.News.Add(o switch { Outcome.Withdrawn => "The team withdrew. Whatever is there knows us now.", Outcome.Abandoned => "The team was called back.", _ => "Nobody came back." }); if (o == Outcome.Lost) { Trust(-1); i.NextOn = Math.Min(i.NextOn, Day + 3); } Write($"{d.Title}: {(o == Outcome.Lost ? "nobody came back" : "withdrawn")}", i.News[^1], true, i.Id); }
            Debriefs.Add(d); return d;
        }
        static string Place(Case c) => c.Title.StartsWith("The ") ? "the " + c.Title[4..] : c.Title;
        public static string Article(EntityKind k) { string n = Catalog.Def(k).Name.ToLowerInvariant(); return (n[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an " : "a ") + n; }
        static EvidenceKind Residue(EntityKind k) => k switch { EntityKind.Werewolf => EvidenceKind.Fur, EntityKind.Vampire => EvidenceKind.Coffin, EntityKind.Possession => EvidenceKind.Writing, EntityKind.Revenant => EvidenceKind.Keepsake, _ => EvidenceKind.Photograph };
        static string ResidueName(EntityKind k) => k switch { EntityKind.Werewolf => "Spent silver", EntityKind.Vampire => "Ash and an old coat", EntityKind.Possession => "The last page of the rite", EntityKind.Revenant => "Broken anchor", _ => "The captured plate" };
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    public sealed partial class Campaign
    {
        /// <summary>Everything the tactical game needs to know about the station. Nothing is spent until the team comes back.</summary>
        public Setup Prepare(Incident i, IEnumerable<(Agent who, List<Item> kit, ItemKind[] belt)> team, Aim? aim = null)
        {
            var s = new Setup { Case = File(i), Difficulty = Difficulty, Unrest = i.Stage * StrategyCatalog.StageUnrest + Weight(team.Select(t => t.who)), BeltCharges = Primed > 0 ? 1 : 0 }; s.Verses.AddRange(Stores.Verses); foreach (EntityKind k in Enum.GetValues(typeof(EntityKind))) if (Knows(k)) s.Insight |= Catalog.Bit(k);
            foreach (var (who, kit, belt) in team) { var p = who.Person; s.Team.Add((p, kit.Concat(Catalog.Issue(p, belt ?? Catalog.Belt(p))).ToList())); } Commission(s, i, aim); s.Bound = i.Patron; s.BoundKnown = i.PatronKnown; if (i.Thread == InquiryCatalog.Reading && i.Step == 2) InquiryCatalog.Seat(s); return s;
        }

        /// <summary>
        /// The morning after: writes the outcome into the station's books. The caller then lets the day pass. What was learned stays learned even when the case is not closed;
        /// anything found is kept only if somebody walked away with it.
        /// </summary>
        public Debrief Settle(Mission m, Incident i)
        {
            var o = m.Outcome; bool closed = o == Outcome.Neutralized, got = o == Outcome.Fulfilled, brought = closed || got || o == Outcome.Withdrawn; bool knew = closed || m.Identified == i.Truth; int wasOpen = Live.Count();
            var d = new Debrief { Incident = i.Id, Day = Day, Turns = m.Turn, Outcome = o, Knew = knew, Truth = i.Truth, Title = m.Case.Title, Aim = m.Primary, Unseen = brought && m.Primary == Aim.Recon && !m.Roused }; (d.Found, d.Total) = m.EvidenceCount; i.Visits++; i.Read = true; if (m.SeenAtHome) i.SeenAtHome = true; if (brought) { i.Rooms = new string((i.Rooms ?? "").Union(m.Walked).ToArray()); if (m.Haunt is { } room) { i.Room = room.Room; i.RoomSure |= room.State == Haunting.Confirmed; } } if (m.Roused && !closed) i.Roused++; foreach (var x in m.Caches) if (x.Opened && !i.Emptied.Contains(x.Id)) i.Emptied.Add(x.Id);

            // money: the county pays for a closed case, more for one that had been left to grow
            var done = Aims.All.Where(a => a is not (Aim.Neutralize or Aim.Anchor or Aim.Survive) && m.Accomplished(a)).ToList(); d.Fee = closed ? FeeFor(i, m.Fee) : got ? (int)Math.Round(FeeFor(i, StrategyCatalog.CountyFee) * (m.Primary == Aim.Recon ? i.Paid ? 0 : Aims.Share(Aim.Recon) : done.Count > 0 ? done.Max(Aims.Share) : Aims.Share(m.Primary)) / 10f) * 10 : 0; if (got && m.Primary == Aim.Recon) i.Paid = true; d.Cash = brought ? m.Cash : 0; d.Cost = Math.Min(Stores.Funds + d.Fee + d.Cash, StrategyCatalog.TripCost * m.Hunters.Count); Stores.Funds += d.Fee + d.Cash - d.Cost; if (Primed > 0) Primed--;

            // equipment: standard pieces are re-issued, so losing a team never means losing the means to answer
            var gone = m.Abandoned.ToList(); foreach (var it in gone.Where(x => x.Id >= 0 && Stores.Items.Contains(x))) if (it.Rarity == Rarity.Common) d.Reissued++; else { Stores.Items.Remove(it); Refits.RemoveAll(w => w.Id == it.Id.ToString()); d.LostEquipment.Add(it.Name); }
            if (brought) foreach (var it in m.Haul.Where(x => !gone.Contains(x) && !Stores.Items.Contains(x))) { it.Id = Stores.NextId++; Stores.Items.Add(it); d.Equipment.Add(it.Name); }
            if (brought) foreach (var v in m.NewVerses.Where(v => !Stores.Verses.Contains(v))) { Stores.Verses.Add(v); d.Verses.Add(Catalog.Verses[v].Name); }

            // evidence and what it proved
            if (brought) foreach (var e in m.Evidence.Where(e => e.Found && !Exhibits.Any(x => (x.Incident == i.Id || x.Incident == i.Of) && x.Piece == e.Id))) { Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = e.Id, Kind = e.Kind, Title = e.Title, Text = e.Text, Where = World.Layout.NameOf(e.Cell) }); d.Exhibits.Add(e.Title); }
            if (closed) { Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -1, Kind = Residue(i.Truth), Title = ResidueName(i.Truth), Text = "Recovered when it ended. Sealed, dated and signed for.", Where = "the scene" }); d.Exhibits.Add(ResidueName(i.Truth)); }
            if (brought) { i.Established |= knew; foreach (var k in m.Case.Suspects) if ((m.Candidates & Catalog.Bit(k)) == 0 && k != i.Truth) i.Cleared |= Catalog.Bit(k); }
            if (m.Relic is { Safe: true } relic && PartOf(i)?.Find != relic.Name && m.Principal == null) { Exhibits.Add(new Exhibit { Id = NextId++, Incident = i.Id, Day = Day, Piece = -3, Kind = EvidenceKind.Keepsake, Title = relic.Name, Text = relic.Text, Where = World.Layout.NameOf(relic.Cell) }); d.Exhibits.Add(relic.Name); }

            // people
            bool hard = false;
            foreach (var h in m.Hunters)
            {
                var a = Agents.Find(x => x.Id == h.Who.Id); if (a == null) continue; a.Missions++; var r = new Debrief.Return { Agent = a.Id, Name = a.Name, Lost = h.State == Condition.Lost, Rescued = m.Rescued.Contains(h) }; d.People.Add(r); if (r.Rescued) d.Rescued.Add(a.Name);
                if (h.State == Condition.Lost || h.Hp <= 0 || r.Rescued) hard = true; if (r.Rescued) a.Taken++; if (r.Lost) { a.Died = Day; a.Duty = Duty.Standby; a.Job = ""; a.Fate = $"Lost at {Place(m.Case)}, {Long(Day)}."; r.State = "Lost"; Write($"{a.Name} did not come back", $"Lost at {Place(m.Case)}. {a.Missions} {(a.Missions == 1 ? "night" : "nights")} in the field.", true, i.Id); continue; }
                int was = a.Rank; if (closed) a.Closed++; r.Xp = o == Outcome.Abandoned ? 0 : 1 + (closed ? 2 : got ? 1 : 0) + (d.Found >= 3 ? 1 : 0); a.Xp += r.Xp; r.Promoted = a.Rank > was; int now = Math.Clamp(m.Cfg.Health - Math.Max(0, h.Hp), 0, 3); if (now != a.Wounds) a.Mending = 0; if (now > a.Wounds) a.Injuries++; a.Wounds = now; r.Wounds = now;
                r.State = now == 0 ? "Unhurt" : h.Hp <= 0 ? "Carried out" : now >= StrategyCatalog.WoundsToGround ? "Badly hurt" : "Wounded"; if (r.Promoted) Write($"{a.Name}: {StrategyCatalog.Ranks[a.Rank].ToLowerInvariant()}", StrategyCatalog.RankHelp[a.Rank], false); if (r.Promoted) Remember(a, MemoryKind.Promotion, $"Made {StrategyCatalog.Ranks[a.Rank].ToLowerInvariant()}, after {a.Missions} {(a.Missions == 1 ? "night" : "nights")} in the field.");
                if (now >= StrategyCatalog.WoundsToGround && Refuse(a, Duty.Recovery) == null) Assign(a, Duty.Recovery);
            }

            Aftermath(m, i, d, hard); Observed(m, i, d);

            // the case itself
            if (m.Principal is { Met: true }) { if (closed) Trust(1); Meeting(m, i, d); }
            else if (closed) { i.News.Add("Closed by the station."); if (InquiryOf(i) != null) Conclude(i, d); End(i, IncidentState.Closed); Trust(1); Write($"{d.Title}: closed", $"It was {Article(i.Truth)}. The county pays ${d.Fee}.", true, i.Id); }
            else if (got) Achieve(i, m, d, done);
            else { i.News.Add(o switch { Outcome.Withdrawn when m.Primary == Aim.Recon => "Two went to look, and came back with too little to go on.", Outcome.Withdrawn => "The team withdrew. Whatever is there knows us now.", Outcome.Abandoned => "The team was called back.", _ => "Nobody came back." }); if (o == Outcome.Lost) { Trust(-1); i.NextOn = Math.Min(i.NextOn, Day + 3); } Write($"{d.Title}: {(o == Outcome.Lost ? "nobody came back" : "withdrawn")}", i.News[^1], true, i.Id); }
            if (m.Guest is { Lost: true } lost && !i.SpecialDone) { i.SpecialDone = i.Special is Aim.Rescue or Aim.Protect; i.News.Add($"{lost.Name} did not get out."); Trust(-1); if (PartOf(i) is { Aim: Aim.Rescue or Aim.Protect } && i.Live) { Follow(i, false); End(i, IncidentState.Followed); } }
            Debriefs.Add(d); return d;
        }
        /// <summary>They got what they were sent for, and it is still there. A case of its own stays open; a part of something larger leads on.</summary>
        void Achieve(Incident i, Mission m, Debrief d, List<Aim> done)
        {
            var what = done.Count > 0 ? done[0] : m.Primary; d.Brought = what switch { Aim.Recon => m.Thorough ? "They know what it is, and most of what it does." : "Enough to go on with.", Aim.Rescue or Aim.Protect => $"{m.Guest.Name} is safe, and has told us what there was to tell.", Aim.Recover => $"The {m.Relic.Name.ToLowerInvariant()} is in the archive.", _ => "They were caught in there with it, and got out." };
            i.News.Add($"{d.Brought} It is still there{(m.Roused ? ", and it knows us" : d.Unseen ? ", and does not know that we came" : "")}."); Write($"{d.Title}: {(what == Aim.Recon ? "intelligence" : what == Aim.Survive ? "a narrow escape" : "done")}", i.News[^1], true, i.Id); if (what is Aim.Rescue or Aim.Protect) Trust(1);
            if (i.Special != Aim.Neutralize && done.Contains(i.Special)) i.SpecialDone = true; if (PartOf(i) is { } p && p.Aim is not (Aim.Neutralize or Aim.Anchor) && done.Contains(p.Aim)) { Follow(i, true, d); End(i, IncidentState.Followed); }
        }
        static string Place(Case c) => c.Title.StartsWith("The ") ? "the " + c.Title[4..] : c.Title;
        public static string Article(EntityKind k) { string n = Catalog.Def(k).Name.ToLowerInvariant(); return (n[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an " : "a ") + n; }
        static EvidenceKind Residue(EntityKind k) => k switch { EntityKind.Werewolf => EvidenceKind.Fur, EntityKind.Vampire => EvidenceKind.Coffin, EntityKind.Possession => EvidenceKind.Writing, EntityKind.Revenant => EvidenceKind.Keepsake, EntityKind.Shapeshifter => EvidenceKind.ShedSkin, EntityKind.Banshee => EvidenceKind.Tremor, EntityKind.Shadow => EvidenceKind.LooseShadow, _ => EvidenceKind.Photograph };
        static string ResidueName(EntityKind k) => k switch { EntityKind.Werewolf => "Spent silver", EntityKind.Vampire => "Ash and an old coat", EntityKind.Possession => "The last page of the rite", EntityKind.Revenant => "Broken anchor", EntityKind.Shapeshifter => "Plaster cast, unfinished face", EntityKind.Banshee => "Eleven seconds of silent tape", EntityKind.Shadow => "A burned stencil of nobody", _ => "The captured plate" };
    }
}

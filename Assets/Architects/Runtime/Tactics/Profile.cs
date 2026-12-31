using System;
using System.Collections.Generic;
using System.Linq;

namespace Architects.Tactics
{
    [Serializable]
    public sealed class Item
    {
        public int Id; public ItemKind Kind; public Rarity Rarity;
        public string Name => Catalog.ItemName(Kind, Rarity);
    }

    /// <summary>
    /// What the organisation owns between cases: money, equipment and the verses it has found. A stand-in for the strategic layer;
    /// plain data, saved by the presentation. Economy values are provisional.
    /// </summary>
    [Serializable]
    public sealed class Profile
    {
        public int Funds = 600, NextId = 1, Cases, Closed; public List<Item> Items = new(); public List<int> Verses = new();

        public static Profile Fresh()
        {
            var p = new Profile();
            foreach (var k in new[] { ItemKind.SilverRevolver, ItemKind.StakeThrower, ItemKind.RiteBook, ItemKind.AnchorScanner, ItemKind.CaptureCamera, ItemKind.EmfMeter, ItemKind.EmfMeter, ItemKind.UvLamp, ItemKind.MedicalBag, ItemKind.MedicalBag, ItemKind.FormStabiliser, ItemKind.PhaseRecorder, ItemKind.ArcLantern })
                p.Add(k, Rarity.Common);
            return p;
        }
        public Item Add(ItemKind k, Rarity r) { var i = new Item { Id = NextId++, Kind = k, Rarity = r }; Items.Add(i); return i; }
        public bool Buy(ItemKind k, Rarity r, out string why)
        {
            int price = Catalog.Price(k, r); if (price > Funds) { why = $"Costs ${price}; the fund has ${Funds}."; return false; }
            Funds -= price; Add(k, r); why = null; return true;
        }
        public int Sell(Item i) { if (!Items.Remove(i)) return 0; int v = Catalog.Price(i.Kind, i.Rarity) * 2 / 5; Funds += v; return v; }
        public IEnumerable<Item> Sorted => Items.OrderBy(i => i.Kind).ThenByDescending(i => i.Rarity);
    }

    /// <summary>Everything a mission needs from the preparation screens.</summary>
    public sealed class Setup
    {
        public Case Case; public readonly List<(Catalog.Person who, List<Item> kit)> Team = new(); public readonly List<int> Verses = new();
        /// <summary>From the campaign: entities the team has studied and handles more calmly, extra uses in every belt tool, and how unsettled the place already is.</summary>
        public int Insight, BeltCharges; public float Unrest; /// <summary>Teaching mode: what it is, is known from the start.</summary>
        public bool Teaching; public Difficulty Difficulty;
        /// <summary>What they are sent to do, what else is wanted if it can be had, and the words for it.</summary>
        public Aim Aim; public readonly List<Aim> Also = new(); public Brief Brief;
        /// <summary>From earlier nights at the same place: evidence already read, places already searched, how often we have been and how badly it went. Prepared: the laboratory has finished with what the last stage brought in.</summary>
        public readonly List<int> Known = new(), Emptied = new(); public int Visits, Roused; public bool Prepared; /// <summary>A ghost was seen in its own room on an earlier night.</summary>
        public bool SeenAtHome; /// <summary>The Listening Room has placed something on the property.</summary>
        public bool Heard; /// <summary>Whose creature it is, if it is anybody's, and whether its owner is sitting there.</summary>
        public Patron Bound; public bool BoundKnown, Audience;
        public static Setup Quick(Case c, Profile p, int size = 4)
        {   // a sensible default team: one of everything that reads evidence, and the counters to the remaining suspects
            var s = new Setup { Case = c }; s.Verses.AddRange(p.Verses); var free = p.Items.ToList();
            foreach (var who in Catalog.Roster.Take(size)) s.Team.Add((who, new List<Item>()));
            void Give(int t, ItemKind k) { var i = free.Where(x => x.Kind == k).OrderByDescending(x => x.Rarity).FirstOrDefault(); bool Room(int x) => s.Team[x].kit.Count < s.Team[x].who.Capacity; if (t >= size || !Room(t)) t = Enumerable.Range(0, size).Where(Room).DefaultIfEmpty(-1).First(); if (i != null && t >= 0) { s.Team[t].kit.Add(i); free.Remove(i); } }
            Give(0, ItemKind.MedicalBag); Give(2, ItemKind.CaptureCamera); Give(3, ItemKind.RiteBook); Give(1, ItemKind.SilverRevolver); Give(0, ItemKind.StakeThrower); Give(2, ItemKind.AnchorScanner); Give(2, ItemKind.EmfMeter); Give(1, ItemKind.UvLamp); if ((c.Candidates & ~Catalog.Classic) != 0) foreach (var k in Catalog.In(c.Candidates & ~Catalog.Classic)) Make(k);
            foreach (var (who, kit) in s.Team) kit.AddRange(Catalog.Issue(who, Catalog.Belt(who)));
            return s;
            void Make(EntityKind k)
            {   // full hands: whoever carries something no suspect answers to leaves that at home
                var tool = Catalog.Def(k).Tool; if (s.Team.Any(t => t.kit.Any(i => i.Kind == tool))) return; Give(size - 1, tool); if (s.Team.Any(t => t.kit.Any(i => i.Kind == tool)) || free.FirstOrDefault(x => x.Kind == tool) is not { } it) return;
                foreach (var (_, kit) in s.Team) { int n = kit.FindIndex(i => Catalog.Entities.Any(d => d.Tool == i.Kind && (c.Candidates & Catalog.Bit(d.Kind)) == 0)); if (n < 0) continue; free.Add(kit[n]); kit[n] = it; free.Remove(it); return; }
            }
        }
        /// <summary>Teaching mode: the people who read this entity's traces best, and what it takes to end it. New equipment that belongs to nobody.</summary>
        public static Setup Lesson(Case c, int size, Aim aim = Aim.Neutralize)
        {
            var s = new Setup { Case = c, Teaching = true, Aim = aim }; int id = 1;
            foreach (int who in (c.Truth switch { EntityKind.Werewolf => new[] { 1, 0, 4, 2 }, EntityKind.Vampire => new[] { 4, 0, 1, 3 }, EntityKind.Possession => new[] { 3, 0, 5, 2 }, EntityKind.Revenant => new[] { 2, 3, 1, 4 }, EntityKind.Shapeshifter => new[] { 4, 1, 0, 2 }, EntityKind.Banshee => new[] { 2, 1, 3, 0 }, EntityKind.Shadow => new[] { 2, 4, 0, 3 }, _ => new[] { 2, 3, 4, 0 } }).Take(size)) s.Team.Add((Catalog.Roster[who], new List<Item>()));
            void Give(int t, ItemKind k) { bool Room(int x) => x < size && s.Team[x].kit.Count < s.Team[x].who.Capacity; if (!Room(t)) t = Enumerable.Range(0, size).Where(Room).DefaultIfEmpty(-1).First(); if (t >= 0) s.Team[t].kit.Add(new Item { Id = id++, Kind = k, Rarity = Rarity.Common }); }
            if (aim != Aim.Recon) { Give(0, Catalog.Def(c.Truth).Tool); Give(1, ItemKind.MedicalBag); } foreach (var k in new[] { ItemKind.EmfMeter, ItemKind.UvLamp }) if (Catalog.Evidence.Any(e => e.Tool == k && (e.Fits & Catalog.Bit(c.Truth)) != 0)) Give(1, k); if (aim == Aim.Recon) { Give(0, Catalog.Def(c.Truth).Tool); Give(1, ItemKind.MedicalBag); }
            if (size > 2) { if (c.Truth == EntityKind.Possession) Give(2, ItemKind.RiteBook); Give(2, ItemKind.MedicalBag); }
            foreach (var (who, kit) in s.Team) kit.AddRange(Catalog.Issue(who, Catalog.Belt(who))); return s;
        }
    }
}

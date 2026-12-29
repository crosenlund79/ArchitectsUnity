using System;
using System.Collections.Generic;
using System.Linq;

namespace Architects.Strategy
{
    /// <summary>
    /// What grows between people. Work makes colleagues; nights in the field, rescues and evenings at the station make friends; and now and then, between two people
    /// who could and with time, more than that. Nothing here is ordered by the player, and nothing here makes anybody better at fighting.
    /// </summary>
    public sealed partial class Campaign
    {
        public Bond Between(Agent x, Agent y) { int a = Math.Min(x.Id, y.Id), b = Math.Max(x.Id, y.Id); foreach (var l in Bonds) if (l.A == a && l.B == b) return l; return null; }
        public IEnumerable<Bond> Ties(Agent a) => Bonds.Where(b => b.Has(a.Id));
        bool Free(Agent a) => Partner(a) is not { } p || !p.Alive && Day - p.Died >= PersonnelCatalog.MourningDays;
        /// <summary>Could these two become more than friends? Both adults, both inclined, both free, and something there from the start.</summary>
        bool Could(Bond b) { var (x, y) = (Person(b.A), Person(b.B)); return x.Alive && y.Alive && b.Spark >= 45 && PersonnelCatalog.Suited(x, y, DateOf(Day).Year) && Free(x) && Free(y); }

        /// <summary>A day at the same bench. It makes for respect up to a point, and for friction between some.</summary>
        void Work()
        {
            foreach (var g in Living.Where(a => a.Duty is Duty.Research or Duty.Construction or Duty.Workshop).GroupBy(a => (a.Duty, a.Job)))
            {
                var l = g.ToList(); for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
                {
                    var b = Between(l[i], l[j]); b.Shifts++; if (b.Shifts <= PersonnelCatalog.ShiftCap) b.Warmth++; if (!b.Strained && b.Shifts >= 4 && Day - b.StrainEnds > 14 && PersonnelCatalog.Quarrel(l[i], l[j]) is { } why && Hearts.Chance(b.Stage >= BondStage.Close ? .02f : .06f)) FallOut(b, why);
                }
            }
        }

        /// <summary>Every few days somebody spends an evening with somebody. Those who get on do so more often.</summary>
        void Evening()
        {
            if (Day < NextTalk) return; NextTalk = Day + PersonnelCatalog.TalkEvery + Hearts.Next(PersonnelCatalog.TalkSpread);
            var about = Living.Where(a => a.Duty != Duty.Leave).ToList(); var mourner = about.FirstOrDefault(a => a.Burden > 4 && Agents.Any(d => !d.Alive && Day - d.Died is > 3 and < 30 && Between(a, d) is { Stage: >= BondStage.Friend })); if (mourner != null && Hearts.Chance(.4f)) { var gone = Agents.Last(d => !d.Alive && Between(mourner, d) is { Stage: >= BondStage.Friend }); Notice(PersonnelCatalog.InMourning, mourner, gone); return; }
            var pairs = Bonds.Where(b => about.Any(a => a.Id == b.A) && about.Any(a => a.Id == b.B)).ToList(); if (pairs.Count == 0) return;
            int Pull(Bond b) => b.Strained ? 2 : Math.Max(1, 3 + PersonnelCatalog.Affinity(Person(b.A), Person(b.B)) + (int)b.Stage * 3 + Math.Min(4, b.Nights)); int at = Hearts.Next(pairs.Sum(Pull)); var pick = pairs[0]; foreach (var b in pairs) { at -= Pull(b); if (at < 0) { pick = b; break; } }
            var (x, y) = (Person(pick.A), Person(pick.B)); if (Hearts.Chance(.5f)) (x, y) = (y, x); if (pick.Strained) { Notice(PersonnelCatalog.AsStrained, x, y); return; }
            if (Day - pick.StrainEnds > 14 && Day > 6 && PersonnelCatalog.Quarrel(x, y) is { } why && Hearts.Chance(pick.Stage >= BondStage.Close ? .06f : .2f)) { FallOut(pick, why); return; }
            pick.Evenings++; if (pick.Evenings * 3 <= PersonnelCatalog.EveningCap) pick.Warmth += 3; Notice(PersonnelCatalog.Lines(pick.Stage), x, y);
        }
        void Notice(IReadOnlyList<string> lines, Agent a, Agent b)
        {
            var fresh = lines.Select(t => PersonnelCatalog.Say(t, a, b)).Where(t => Moments.All(m => m.Text != t)).ToList(); if (fresh.Count == 0) return; Moments.Add(new Moment { Day = Day, A = a.Id, B = b.Id, Text = Hearts.Pick(fresh) }); if (Moments.Count > 24) Moments.RemoveAt(0);
        }

        /// <summary>One day of whatever there is between two people: slow, one step at a time, and only when there is something behind it.</summary>
        void Grow(Bond b)
        {
            var (x, y) = (Person(b.A), Person(b.B)); if (!x.Alive || !y.Alive) return; if (b.Strained) { if (Day >= b.StrainEnds) Reconcile(b, null); return; }
            if (b.Stage == BondStage.Couple) Separation(b, x, y); int days = Day - b.Since;
            switch (b.Stage)
            {
                case BondStage.Acquaintance when b.Warmth >= PersonnelCatalog.FriendWarmth && Day - b.Met >= PersonnelCatalog.FriendDays && b.Nights + b.Evenings > 0: Step(b, BondStage.Friend, MemoryKind.Friendship, "Has made a friend of {b}."); break;
                case BondStage.Friend when b.Warmth >= PersonnelCatalog.CloseWarmth && days >= PersonnelCatalog.CloseDays && (b.Nights >= 3 || b.Rescues > 0): Step(b, BondStage.Close, MemoryKind.Friendship, "Would trust {b} with anything, and has."); break;
                case BondStage.Close when b.Warmth >= PersonnelCatalog.CourtWarmth && days >= PersonnelCatalog.CourtDays && !x.Burdened && !y.Burdened && Could(b) && Hearts.Chance(.2f): Step(b, BondStage.Courting, MemoryKind.Love, "Went to the pictures with {b}. Neither of them could say afterwards what was on."); break;
                case BondStage.Courting when b.Warmth >= PersonnelCatalog.CoupleWarmth && days >= PersonnelCatalog.CoupleDays && Hearts.Chance(.12f): Step(b, BondStage.Couple, MemoryKind.Love, "{b}. There is no more to say about it than that."); Write($"{x.First} and {y.First}", "It is no secret any more, if it ever was. Somebody has put flowers in the watch room."); break;
                case BondStage.Couple when !b.Home && days >= PersonnelCatalog.HomeDays && Hearts.Chance(.1f): b.Home = true; foreach (var (a, o) in new[] { (x, y), (y, x) }) Remember(a, MemoryKind.Home, $"Took the rooms above the chemist's with {o.First}. Two chairs, one good lamp.", o.Id); Write($"{x.First} and {y.First} have taken rooms", "Above the chemist's, four minutes from the station. The whole watch carried the wardrobe."); break;
            }
        }
        void Step(Bond b, BondStage to, MemoryKind kind, string text) { var (x, y) = (Person(b.A), Person(b.B)); b.Stage = to; b.Since = Day; Remember(x, kind, PersonnelCatalog.Say(text, x, y), y.Id); Remember(y, kind, PersonnelCatalog.Say(text, y, x), x.Id); }

        /// <summary>One of a couple on the night receivers and the other not: they live in the same house and never meet.</summary>
        void Separation(Bond b, Agent x, Agent y)
        {
            bool apart = (x.Duty == Duty.Monitoring) != (y.Duty == Duty.Monitoring); if (!apart) { b.Apart = 0; return; } b.Apart++; var night = x.Duty == Duty.Monitoring ? x : y; var day = night == x ? y : x;
            if (b.Apart == PersonnelCatalog.ApartDays) { Remember(day, MemoryKind.Apart, $"{night.First} has the night receivers. They leave each other notes.", night.Id); Remember(night, MemoryKind.Apart, $"Has not had supper with {day.First} for a week.", day.Id); Write($"{night.First} and {day.First} hardly meet", $"{night.First} is at the receivers all night and asleep all day. A change of duties would mend it."); }
            else if (b.Apart == PersonnelCatalog.ApartDays * 2) FallOut(b, "Too many nights at the receivers, and too few words between them.");
        }
        void FallOut(Bond b, string why)
        {
            var (x, y) = (Person(b.A), Person(b.B)); b.Strain = why; b.StrainedOn = Day; b.StrainEnds = Day + 9 + Hearts.Next(8); b.Warmth = Math.Max(0, b.Warmth - 3); foreach (var (a, o) in new[] { (x, y), (y, x) }) Remember(a, MemoryKind.Quarrel, $"Has fallen out with {o.First}. {why}", o.Id);
            Write($"Words between {x.First} and {y.First}", $"{why} They will get less done on the same job until it blows over.");
        }
        void Reconcile(Bond b, string how)
        {
            var (x, y) = (Person(b.A), Person(b.B)); b.Strain = ""; b.StrainedOn = -1; b.StrainEnds = Day; b.Apart = 0; if (how != null) { b.Warmth += 6; foreach (var (a, o) in new[] { (x, y), (y, x) }) Remember(a, MemoryKind.Peace, $"Made it up with {o.First}, {how}.", o.Id); } else foreach (var (a, o) in new[] { (x, y), (y, x) }) Remember(a, MemoryKind.Peace, $"On speaking terms with {o.First} again.", o.Id);
        }

        /// <summary>What anybody at the station could tell you about these two.</summary>
        public string Seen(Agent a, Bond b)
        {
            var o = Person(b.Other(a.Id)); string he = o.Female ? "She" : "He"; if (!o.Alive) return b.Stage switch { BondStage.Couple => $"They were together until {Short(o.Died)}.", BondStage.Courting => $"They were walking out together. {he} died on {Short(o.Died)}.", BondStage.Close => $"They were close. {he} died on {Short(o.Died)}.", BondStage.Friend => $"They were friends. {he} died on {Short(o.Died)}.", _ => $"Worked together until {Short(o.Died)}." };
            if (b.Strained) return b.Strain; string nights = b.Nights == 0 ? "" : b.Nights == 1 ? " One night in the field together." : $" {b.Nights} nights in the field together."; string saved = b.Rescues > 0 ? " One has got the other out alive." : "";
            return b.Stage switch { BondStage.Couple => (b.Home ? "They share the rooms above the chemist's." : "They have stopped pretending.") + nights, BondStage.Courting => "Seen together rather more than the work explains." + nights, BondStage.Close => "Each other's first telephone call." + saved + nights, BondStage.Friend => (b.Met < 0 ? "Knew each other before the station." : "They sit together without being told to.") + saved + nights, _ => nights.Length > 0 || saved.Length > 0 ? (saved + nights).Trim() : b.Shifts > 3 ? "They have shared a bench." : "On nodding terms." };
        }
    }
}

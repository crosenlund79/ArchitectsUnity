using System;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;

namespace Architects.Strategy
{
    public sealed partial class Campaign
    {
        public const string Prime = "prime";
        static Work Get(List<Work> l, string id) => l.Find(w => w.Id == id);
        public bool Studied(string id) => Get(Studies, id) is { Finished: true };
        public bool Built(string id) => Get(Buildings, id) is { Finished: true };
        public int Progress(string id) => (Get(Studies, id) ?? Get(Buildings, id) ?? Get(Refits, id))?.Done ?? 0;
        public Item Item(string id) => Stores.Items.Find(i => i.Id.ToString() == id);

        // ---- the laboratory ----------------------------------------------------------------------------------

        /// <summary>Exhibits that say something about this entity: those from cases where the team knows what it was.</summary>
        public int Samples(EntityKind k) => Exhibits.Count(e => Find(e.Incident) is { Established: true } i && i.Truth == k);
        public int Readings => Recordings.Count(r => r.Read);
        /// <summary>Why a study cannot be worked on, or null.</summary>
        public string CanStudy(string id)
        {
            var s = StrategyCatalog.Research(id); if (s == null) return "Nothing to study"; if (Studied(id)) return "Finished"; if (s.Patron != Patron.None && (With(s.Patron)?.Contacts ?? 0) < s.Messages) return With(s.Patron) is { Contacts: > 0 } w ? $"Needs {s.Messages} messages from {NameOf(s.Patron)}; there {(w.Contacts == 1 ? "is one" : "are " + w.Contacts)}" : "Nothing to go on"; if (s.Needs != null && !Studied(s.Needs)) return $"Needs \"{StrategyCatalog.Research(s.Needs).Name}\"";
            if (s.Kind is { } k && Samples(k) < s.Exhibits) return $"Needs {s.Exhibits} exhibits from established cases; there {(Samples(k) == 1 ? "is" : "are")} {Samples(k)}"; if (Readings < s.Recordings) return $"Needs {s.Recordings} interpreted recordings; there {(Readings == 1 ? "is" : "are")} {Readings}"; if (Observations.Count < s.Observations) return "Needs somebody to have used the observation desk"; return null;
        }
        /// <summary>The best quality the store can supply: common always, better only once somebody has done the work.</summary>
        public Rarity Supplies(ItemKind k)
        {
            foreach (EntityKind e in Enum.GetValues(typeof(EntityKind))) if (Catalog.Def(e).Tool == k) return Studied(StrategyCatalog.Method(e)) ? Built("shop") ? Rarity.Epic : Rarity.Rare : Studied(StrategyCatalog.Notes(e)) ? Rarity.Uncommon : Rarity.Common;
            bool done = k is ItemKind.EmfMeter or ItemKind.UvLamp ? Studied("instruments") : k == ItemKind.MedicalBag && Studied("medicine"); return done ? Built("shop") ? Rarity.Epic : Rarity.Rare : Rarity.Common;
        }
        public string WhatUnlocks(ItemKind k, Rarity r)
        {
            if (r <= Supplies(k)) return null; if (r == Rarity.Legendary) return "Nobody makes these any more. They are found, not bought.";
            foreach (EntityKind e in Enum.GetValues(typeof(EntityKind))) if (Catalog.Def(e).Tool == k) return "Needs " + (r == Rarity.Uncommon || !Studied(StrategyCatalog.Notes(e)) ? StrategyCatalog.Research(StrategyCatalog.Notes(e)).Name : !Studied(StrategyCatalog.Method(e)) ? StrategyCatalog.Research(StrategyCatalog.Method(e)).Name : "the machine shop");
            string s = k == ItemKind.MedicalBag ? "medicine" : "instruments"; return "Needs " + (Studied(s) ? "the machine shop" : StrategyCatalog.Research(s).Name);
        }
        public bool Buy(ItemKind k, Rarity r) => WhatUnlocks(k, r) == null && Stores.Buy(k, r, out _);

        // ---- building ----------------------------------------------------------------------------------------

        /// <summary>Has the plan been drawn? Some are there from the start, others come out of research.</summary>
        public bool Drawn(StrategyCatalog.Facility f) => f.From == null || (f.From == "notes" ? StrategyCatalog.Studies.Any(s => s.Kind != null && Studied(s.Id)) : Studied(f.From)) || f.Id == "apparatus" && List is { Phase: >= 2 };
        public string CanBuild(string id)
        {
            var f = StrategyCatalog.Building(id); if (Built(id)) return "Built"; if (!Drawn(f)) return f.From == "notes" ? "No blueprint yet: finish any field notes" : $"No blueprint yet: comes from \"{StrategyCatalog.Research(f.From).Name}\"";
            return Get(Buildings, id) != null ? null : f.Cost > Stores.Funds ? $"Materials cost ${f.Cost}; the fund has ${Stores.Funds}" : null;
        }
        /// <summary>Buys the materials. From then on it takes only people and days.</summary>
        public bool Break(string id) { if (CanBuild(id) != null || Get(Buildings, id) != null) return false; var f = StrategyCatalog.Building(id); Stores.Funds -= f.Cost; Buildings.Add(new Work { Id = id }); Write($"Work ordered: {f.Name}", $"${f.Cost} in materials, delivered to the engine bay."); return true; }

        // ---- the workshop ------------------------------------------------------------------------------------

        public int RefitCost(Item i) => (int)Math.Round((Catalog.Price(i.Kind, i.Rarity + 1) - Catalog.Price(i.Kind, i.Rarity)) * .4f / 10f) * 10;
        public int RefitWork(Item i) => 6 + 4 * (int)i.Rarity;
        public string CanRefit(Item i)
        {
            if (i == null) return "Gone"; if (i.Rarity >= Rarity.Epic) return "Cannot be improved here"; if (Get(Refits, i.Id.ToString()) != null) return null;
            return WhatUnlocks(i.Kind, i.Rarity + 1) ?? (RefitCost(i) > Stores.Funds ? $"Parts cost ${RefitCost(i)}" : null);
        }
        /// <summary>Pays for the parts and puts the piece on the bench. It cannot go out until it is finished or taken off again.</summary>
        public bool Refit(Agent a, Item i)
        {
            string id = i.Id.ToString(); if (Refuse(a, Duty.Workshop, id) != null) return false; if (Get(Refits, id) == null) { Stores.Funds -= RefitCost(i); Refits.Add(new Work { Id = id }); } return Assign(a, Duty.Workshop, id);
        }
        public bool OnBench(Item i) => On(Duty.Workshop, i.Id.ToString()).Any();

        // ---- a day's work ------------------------------------------------------------------------------------

        /// <summary>What a day of theirs is worth: training or long practice, a gift for the work, and whether their mind is on it.</summary>
        public int Effort(Agent a, Expertise fits)
        {
            int n = (a.Skill & fits) != 0 || Practised(a, a.Duty) ? StrategyCatalog.WorkSkilled : StrategyCatalog.WorkPerDay; if ((a.Strength, a.Duty) is (Strength.NightOwl, Duty.Monitoring) or (Strength.PatientReader, Duty.Interpretation) or (Strength.CleverHands, Duty.Workshop)) n++;
            if (a.Burdened || On(a.Duty, a.Job).Any(x => x != a && Between(a, x) is { Strained: true })) n--; return Math.Max(1, n);
        }
        void Labour()
        {
            foreach (var g in On(Duty.Research).GroupBy(a => a.Job).ToList())
            {
                var s = StrategyCatalog.Research(g.Key); var w = Get(Studies, s.Id); if (w == null) Studies.Add(w = new Work { Id = s.Id }); w.Done += g.Sum(a => Effort(a, s.Skill) + (Built("bench") ? 1 : 0)); if (w.Done < s.Work) continue;
                w.Done = s.Work; w.Finished = true; w.FinishedOn = Day; foreach (var a in g.ToList()) Stand(a); Write($"Research finished: {s.Name}", $"{s.Finding} {s.Gives}", true);
            }
            foreach (var g in On(Duty.Construction).GroupBy(a => a.Job).ToList())
            {
                var f = StrategyCatalog.Building(g.Key); var w = Get(Buildings, f.Id); w.Done += g.Sum(a => Effort(a, Expertise.Technician)); if (w.Done < f.Work) continue;
                w.Done = f.Work; w.Finished = true; w.FinishedOn = Day; foreach (var a in g.ToList()) Stand(a); Write($"Built: {f.Name}", f.Gives, true);
            }
            foreach (var g in On(Duty.Workshop).GroupBy(a => a.Job).ToList())
            {
                int done = g.Sum(a => Effort(a, Expertise.Technician)) * (Built("shop") ? 2 : 1);
                if (g.Key == Prime) { Priming += done; while (Priming >= StrategyCatalog.PrimeWork && Primed < StrategyCatalog.MaxPrimed) { Priming -= StrategyCatalog.PrimeWork; Primed++; Write("Field tools primed", "Fresh cells, fresh bulbs, tested line. The next team out has one more use in everything on its belts."); } if (Primed >= StrategyCatalog.MaxPrimed) { Priming = 0; foreach (var a in g.ToList()) Stand(a); } continue; }
                var i = Item(g.Key); var w = Get(Refits, g.Key); if (i == null || w == null) { foreach (var a in g.ToList()) Stand(a); continue; } w.Done += done; if (w.Done < RefitWork(i)) continue;
                i.Rarity++; Refits.Remove(w); foreach (var a in g.ToList()) Stand(a); Write($"Refitted: {i.Name}", Catalog.Effect(i.Kind, i.Rarity) + ".", true);
            }
        }

        // ---- the listening room ------------------------------------------------------------------------------

        public IEnumerable<Recording> Unread => Recordings.Where(r => !r.Read);
        void Listen()
        {
            Receive();
            foreach (var a in On(Duty.Interpretation).ToList())
            {
                var r = NextToRead; if (r == null) { Stand(a); continue; } r.Progress += Effort(a, Expertise.Occultist | Expertise.Detective); if (r.Progress < ReadingWork) continue; r.Read = true; r.Meaning = r.Story ? Locate(r) : Meaning(r); Write("A recording interpreted", r.Meaning, true, r.Sure ? r.About > 0 ? r.About : -1 : -1); if (!Unread.Any()) Stand(a);
            }
        }
        /// <summary>What a recording turns out to be: a warning about a place, or something the laboratory can use.</summary>
        string Meaning(Recording r)
        {
            int rules = (Studied("pulses") ? 2 : 1) + (string.IsNullOrEmpty(r.Window) ? 0 : 1); bool places = Studied("filters") || !string.IsNullOrEmpty(r.Window); r.About = 0;
            if (Dice.Chance(Focus switch { Focus.Cases or Focus.Places => .9f, Focus.Laboratory => .15f, _ => .6f }))
            {
                var blind = Live.Where(i => Catalog.Count(File(i).Candidates) > 1).OrderByDescending(i => Catalog.Count(File(i).Candidates)).ToList();
                if ((blind.Count == 0 && Focus != Focus.Cases || Dice.Chance(Focus switch { Focus.Cases => .05f, Focus.Places => .85f, _ => .35f })) && Live.Count() < StrategyCatalog.MaxOpen && Open(null, "The Listening Room") is { } early) { early.NextOn += 3; RuleOut(early, rules); r.About = early.Id; r.Sure = true; if (places) Placed(early); return $"It names a place: {File(early).Title}. Nobody has reported anything there yet. We are early, for once."; }
                if (blind.Count > 0) { var i = blind[0]; var gone = RuleOut(i, rules); r.About = i.Id; r.Sure = true; if (places) Placed(i); return $"It describes {File(i).Title}, or something that has been there. Whatever it is, it is not {string.Join(" or ", gone)}.{(places ? " With the voices separated it can be heard which room it keeps to; the team will be told." : "")}"; }
            }
            var open = StrategyCatalog.Studies.Where(s => CanStudy(s.Id) == null).ToList(); if (open.Count == 0) return "Eleven pulses, a gap, and a word nobody will agree on. Filed."; var pick = Dice.Pick(open); Push(pick, 4 + (Focus == Focus.Laboratory ? 1 : 0));
            return $"There is a pattern in it that the laboratory recognises. It helps with \"{pick.Name}\".";
        }
        List<string> RuleOut(Incident i, int n)
        {
            var said = new List<string>(); for (int k = 0; k < n; k++) { var c = File(i); var l = Catalog.In(c.Candidates).Where(x => x != c.Truth).ToList(); if (l.Count == 0) break; var x = Dice.Pick(l); i.Cleared |= Catalog.Bit(x); string name = Catalog.Def(x).Name.ToLowerInvariant(); said.Add((name[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an " : "a ") + name); } return said.Count > 0 ? said : new List<string> { "what we feared" };
        }
    }
}

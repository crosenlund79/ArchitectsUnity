using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// Every hunter matters (M004): field tools anyone can use on anything, the short-lived conditions they cause, and equipment changing hands.
    /// A condition costs the entity something on its next turn and is an opening until then. None of them ends anything.
    /// </summary>
    public sealed partial class Mission
    {
        public readonly List<Pile> Piles = new(); int tetherTurn;

        // ---- conditions ------------------------------------------------------------------------------------------

        /// <summary>What stops it outright. These share a guard, so it is never stopped two turns running.</summary>
        bool Stops(Status s) => s is Status.Restrained or Status.Disrupted || s == Status.Staggered && Entity.Kind == EntityKind.Revenant;
        static readonly Status[] AllStatus = (Status[])Enum.GetValues(typeof(Status));

        void Put(Status s, Hunter by)
        {
            var e = Entity; if (e.Neutralized || e.Is(s)) return; if (Grafted && by != null) lastHand = by.Id; e.Put(s, worldTurn ? 2 : 1); Emit(Ev.Status, (int)s, to: e.Cell, value: 1, other: by?.Id ?? -1); ThingShaken(s, by); if (s != Status.Distracted && Struggler is { } held) EndStruggle(by, $"It lets go of {held.Name}."); ShowTether(by);
        }
        /// <summary>Its turn starts (drop what was put on it during the last one) or has ended (drop what it has now served). It is on its guard afterwards.</summary>
        void Wear(bool start)
        {
            var e = Entity; if (!start) foreach (var s in AllStatus) if (!StillStitched(s)) e.Guard(s, false);
            foreach (var s in AllStatus)
            {
                if (e.Until(s) != (start ? 2 : 1)) continue; e.Drop(s); Emit(Ev.Status, (int)s, to: e.Cell, value: 0); if (s == Status.Distracted) continue;
                e.Guard(s, true); if (Grafted) stitched[(int)s] = 2; if (Stops(s)) foreach (var o in AllStatus) if (Stops(o)) e.Guard(o, true);
            }
        }
        /// <summary>Nothing it is doing can go on: finished, driven off, held, broken off or knocked down.</summary>
        bool Halted => Entity.Neutralized || Entity.Broken || Over || Entity.Is(Status.Restrained) || CannotAct;
        bool CannotAct => Entity.Is(Status.Disrupted) || Entity.Is(Status.Staggered) && Entity.Kind == EntityKind.Revenant;

        /// <summary>Why this condition cannot be put on it now, or null.</summary>
        string Resists(Status s)
        {
            var e = Entity; if (e.Is(s)) return $"It is already {s.ToString().ToLowerInvariant()}."; if (Captive != null || Struggler != null || !e.Guards(s)) return null;
            if (e.HostileTurns == 0) return "It has only just shown itself and is watching all of you. It has to move first.";
            if (Stitched(s)) return $"The stitches have learned that one. It cannot be {s.ToString().ToLowerInvariant()} again for two turns: try something else."; return Stops(s) ? "It was stopped a moment ago and is on its guard. It cannot be stopped two turns running." : $"It was {s.ToString().ToLowerInvariant()} a moment ago and is on its guard. That works again after its next turn.";
        }

        // ---- using a field tool ------------------------------------------------------------------------------------

        /// <summary>How likely a bullet, lead, silver or ash is to be on target.</summary>
        float Accuracy(Hunter h, bool reaction)
        {
            var e = Entity; float d = h.Cell.Dist(e.Cell); var light = e.Manifest > 0 ? Light3.Lit : LightAt(e.Cell);
            return Mathf.Clamp(.9f - .035f * Mathf.Max(0, d - 3) - (light == Light3.Dark ? .2f : light == Light3.Dim ? .08f : 0) + (reaction ? .05f : 0), .2f, .95f);
        }
        /// <summary>Something is already on it, so it cannot step out of the way of this investigator's tool.</summary>
        bool OffBalance(Hunter h) => Entity.Shaken || Entity.Baited && Entity.Prey != h.Id;

        Odds FieldOdds(Hunter h, Gear g, bool reaction)
        {
            var e = Entity; bool off = OffBalance(h); var o = new Odds { Hit = 1, OnHit = Catalog.Gives(g.Kind) switch { Status.Staggered => UseResult.Staggered, Status.Disoriented => UseResult.Disoriented, Status.Restrained => UseResult.Restrained, _ => UseResult.Disrupted } };
            if (g.Kind == ItemKind.ServiceRevolver) { o.Hit = Accuracy(h, reaction); o.Evade = off ? 0 : e.Kind == EntityKind.Werewolf ? Cfg.WolfDodge : e.Kind == EntityKind.Vampire ? Cfg.VampireDodge : 0; }
            else if (g.Kind is ItemKind.Resonator or ItemKind.BindingLine && !off) { o.Hit = g.Kind == ItemKind.Resonator ? Cfg.ResonatorHold : Cfg.LineHold; o.Note = "Certain once anything else is on it"; }
            o.Win = o.Hit * (1 - o.Evade); return o;
        }

        /// <summary>What a tool would do right now, for how long, and what that opens for the others.</summary>
        string FieldPreview(Hunter h, Gear g)
        {
            var e = Entity; var s = Catalog.Gives(g.Kind); string t = Catalog.Against(g.Kind, e.Kind);
            if (g.Kind == ItemKind.DisruptionCharge && Captive is { } c) t = $"It lets go of {c.Name} at once. {t}"; else if (Captive is { } held) t = $"Loosens its hold: somebody beside it can pull {held.Name} free. {t}";
            bool breaks = e.Kind == EntityKind.Banshee && e.Breath == Breath.Drawing && s == Status.Disrupted; if (breaks && !Voice) t += " But her cry is not on the tape yet: break this breath, and there is still nothing to play back.";
            return $"{t}\n{OpensFor(h, breaks ? 2 : 1)} {Catalog.WhyNot(e.Kind)}";
        }
        /// <summary>Who gains from one more opening, and how much is still missing.</summary>
        string OpensFor(Hunter h, int more)
        {
            int n = OpeningCount() + more, need = OpeningsNeeded; var with = Active.FirstOrDefault(x => x != h && x.Find(Entity.Def.Tool) is { } k && k.Charges != 0) ?? (h.Find(Entity.Def.Tool) != null ? h : null); string tool = Catalog.Spec(Entity.Def.Tool).Name.ToLowerInvariant();
            string who = Entity.Kind == EntityKind.Revenant ? "" : with == null ? $" Nobody standing has the {tool}." : with == h ? $" {h.Name} has the {tool}." : $" {with.Name} has the {tool}.";
            return n >= need ? $"Exposes it until your turn ends: {Lower(Worth)}{who}" : $"Opening {n} of {need} until your turn ends.{who}";
        }
        /// <summary>What being exposed is worth right now. A banshee nobody has on tape cannot be finished, however many openings there are.</summary>
        public string Worth => Untaped ? $"Her cry is not on the tape yet, and without it there is nothing to play back. The recorder has to hear one through, within {Cfg.VoiceRange:0} m." : Catalog.ExposedGives(Entity.Kind);
        public bool Untaped => Entity.Kind == EntityKind.Banshee && !Voice;
        static string Lower(string s) => char.ToLowerInvariant(s[0]) + s[1..];

        /// <summary>Why this field tool cannot be used on it, beyond sight and range.</summary>
        string CannotAffect(Gear g)
        {
            var e = Entity;
            if (Catalog.Against(g.Kind, e.Kind) == null) return e.Kind == EntityKind.Ghost ? e.Manifest > 0 ? "Lead goes straight through it. Use another tool, or call it out." : "Nothing to aim at." : e.Kind == EntityKind.Shadow ? "There is nothing there for a bullet to hit. Use another tool, or call it out." : e.Revealed ? $"Not at the host. {Occupant?.First ?? "They"} is innocent. Use another tool, or call it out." : null;
            if (e.Kind == EntityKind.Ghost) return e.Manifest == 0 ? "Nothing is manifesting. Wait for it, or hold this ready." : null; return null;
        }

        void UseField(Hunter h, Gear g, bool reaction)
        {
            if (g.Kind == ItemKind.Flashbang) { Bang(h, g, Entity.Cell, reaction); return; } var e = Entity; var o = FieldOdds(h, g, reaction); var s = Catalog.Gives(g.Kind); g.Charges--; string name = e.Def.Name.ToLowerInvariant();
            var res = rng.NextDouble() >= o.Hit ? UseResult.Miss : rng.NextDouble() < o.Evade ? UseResult.Evaded : o.OnHit; Emit(Ev.Use, h.Id, h.Cell, e.Cell, (int)res, other: (int)g.Kind, text: reaction ? "reaction" : null);
            if (res == UseResult.Miss) { Radio(h.Id, "Missed. Missed!", g.Kind switch { ItemKind.Resonator => $"The tone slides off the {name}. It holds for certain once something else is on it.", ItemKind.BindingLine => $"The line goes wide. It holds for certain once something else is on the {name}.", _ => $"{h.Name} misses." }); return; }
            if (res == UseResult.Evaded) { Radio(h.Id, "It moved. Too fast.", $"The {name} steps out of the way. Distract it, blind it or hold it, and it cannot."); return; }
            bool freed = g.Kind == ItemKind.DisruptionCharge && Captive != null; if (freed) { LetGo(h, "The charge goes off and its grip fails."); e.Plan = Plan.Stalk; e.Prey = -1; }
            Put(s, h); int n = OpeningCount(); string open = n >= OpeningsNeeded ? $" It is exposed. {Worth}" : "";
            Radio(h.Id, s switch { Status.Staggered => "Hit. It's reeling.", Status.Disoriented => "It's blind. Go, go.", Status.Restrained => "Line's holding. Not for long.", _ => "Signal's in. It's lost the thread." }, $"{Catalog.Against(g.Kind, e.Kind)}{open}", n >= OpeningsNeeded); if (freed || PlanLine != null) Announce();
        }

        /// <summary>Exposed, a revenant's tether can be seen: the area to search closes in on the anchor, with or without a scanner.</summary>
        void ShowTether(Hunter by)
        {
            if (Entity.Kind != EntityKind.Revenant || by == null || tetherTurn == Turn || !Exposed || Entity.Anchor is not { Destroyed: false }) return; tetherTurn = Turn;
            var c = Mark(by, Mathf.Max(Cfg.TetherMin, Scans.Count > 0 ? Scans[^1].Radius * .6f : 5));
            Radio(by.Id, "I can see the thread. It runs back to something.", $"Exposed, its tether shows for a moment: the anchor is within {Scans[^1].Radius:0.#} m of the marked spot, in the {Layout.NameOf(c)}.", true);
        }

        // ---- equipment changing hands ---------------------------------------------------------------------------------

        void Spill(Hunter h, Cell at, bool belt, bool van = false)
        {
            var l = h.Gear.Where(g => belt || !g.Field).ToList(); if (l.Count == 0) return; var p = new Pile { Id = nextId++, Cell = at, From = h.Name, Van = van }; p.Gear.AddRange(l); foreach (var g in l) h.Gear.Remove(g); Piles.Add(p);
            Emit(Ev.Spill, p.Id, to: at, text: van ? null : $"{h.Name}'s equipment is lying in the {Layout.NameOf(at)}: {string.Join(", ", l.Select(g => g.Spec.Name.ToLowerInvariant()))}.");
        }
        void PileOptions(Hunter h, Adder add)
        {
            foreach (var p in Piles)
            {
                if (p.Gear.Count == 0 || p.Cell != h.Cell && !Near(h, p.Cell)) continue; var pp = p;
                foreach (var g in p.Gear)
                {
                    var gg = g; bool key = g.Kind == Entity.Def.Tool && Identified == Entity.Kind;
                    add($"pick:{p.Id}:{g.Item.Id}", $"{(p.Van ? "Take from the van" : "Pick up")}: {g.Spec.Name.ToLowerInvariant()}", Cfg.HandOverAp, () => { pp.Gear.Remove(gg); h.Gear.Add(gg); if (pp.Gear.Count == 0) Piles.Remove(pp); Emit(Ev.Recover, pp.Id, to: h.Cell, other: h.Id, text: gg.Spec.Name.ToLowerInvariant()); },
                        h.NoRoomFor(g), $"{(p.Van ? "Left in the van by" : "It belonged to")} {p.From}. {Catalog.Effect(g.Kind, g.Rarity)}.", at: p.Cell, world: Layout.World(p.Cell) + Vector3.up * .5f, rank: key ? 0 : 3);
                }
            }
            foreach (var g in h.Gear)
            {
                var gg = g; add($"drop:{g.Item.Id}", $"Put down {g.Spec.Name.ToLowerInvariant()}", 0, () =>
                {
                    h.Gear.Remove(gg); if (h.Ready == gg.Kind) h.Ready = null; var p = Piles.FirstOrDefault(x => x.Cell == h.Cell && !x.Van); if (p == null) Piles.Add(p = new Pile { Id = nextId++, Cell = h.Cell, From = h.Name }); p.Gear.Add(gg); Emit(Ev.Spill, p.Id, to: h.Cell, text: $"{h.Name} puts down the {gg.Spec.Name.ToLowerInvariant()}.");
                }, null, "It stays where it lies until somebody picks it up.", rank: 9);
            }
        }
        /// <summary>Equipment nobody brought home.</summary>
        public IEnumerable<Item> Abandoned => Entity.Neutralized ? Enumerable.Empty<Item>() : Hunters.Where(h => h.State == Condition.Lost).SelectMany(h => h.Gear).Concat(Piles.Where(p => !p.Van).SelectMany(p => p.Gear)).Select(g => g.Item).Where(i => i.Id >= 0);
    }
}

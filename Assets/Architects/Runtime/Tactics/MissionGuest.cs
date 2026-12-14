using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// The Guest. It acts only on what it has seen or heard, avoids light, and cannot move while someone watches it in good light.
    /// </summary>
    public sealed partial class Mission
    {
        bool wasVisible, called, brokeRing; Cell? roamTo; int lastSighting = -9;

        void Noise(Cell at, float radius) { if (!Guest.Banished && Guest.Cell.Dist(at) <= radius) Guest.Noise = (at, Turn); }

        void NoticeGuest()
        {
            bool v = GuestVisible; if (v == wasVisible) return; wasVisible = v;
            if (!v) { Emit(Ev.GuestGone, to: Guest.Cell); return; }
            var by = Hunters.Where(h => Sees(h, Guest.Cell)).OrderBy(h => h.Cell.Flat(Guest.Cell)).FirstOrDefault(); bool held = HeldAt(Guest.Cell);
            Emit(Ev.GuestSeen, by?.Id ?? -1, to: Guest.Cell, value: held ? 1 : 0, seen: true);
            if (Turn - lastSighting > 2)
                Log(ClueKind.Sighting, "Something in the " + Layout.NameOf(Guest.Cell), held ? "A figure, too tall for the room, standing where nobody was. It did not move while the light was on it." : "A shape in the dark, darker than the rest. Then it was not there.", Guest.Cell, lastSighting < 0);
            lastSighting = Turn;
            if (held) Learn("held", "It does not move when it is watched", "While someone looks at it in good light, it stays where it is. Look away and it is closer.", Guest.Cell);
        }

        void Sense()
        {
            foreach (var h in Hunters)
            {
                if (!h.Active) { Guest.Beliefs.Remove(h.Id); continue; }
                bool known = Guest.Beliefs.TryGetValue(h.Id, out var b);
                if (h.Hidden) { if (!known || b.cell != h.Cell || b.turn < Turn - 1) Guest.Beliefs.Remove(h.Id); continue; }
                float range = h.Torch || LightAt(h.Cell) == Light3.Lit ? Cfg.GuestLitSight : Cfg.GuestDarkSight;
                if (h.Cell.Dist(Guest.Cell) <= 2.1f || (h.Cell.Flat(Guest.Cell) <= range && Map.Sight(Guest.Cell, h.Cell))) Guest.Beliefs[h.Id] = (h.Cell, Turn);
                else if (known && b.turn < Turn - 4) Guest.Beliefs.Remove(h.Id);
            }
        }

        void BeginHunt()
        {
            if (Guest.Mode == GuestMode.Hunt) return; if (Guest.Dormant > 0) Return();
            Guest.Mode = GuestMode.Hunt; Guest.HuntTurns = rng.Next(Cfg.HuntMin, Cfg.HuntMax + 1); Guest.Omen = false; Emit(Ev.GuestOmen, value: 2, text: "It is coming.");
            Learn("hunt", "It hunts", "When the house goes silent it has made up its mind. Light, wards and other people are the only shelter.", Guest.Cell);
        }
        void Recede()
        {
            Guest.Mode = GuestMode.Recede; Disturb(-Cfg.RecedeRelief); Guest.Dormant = rng.Next(1, 3) + (Guest.Temper == Temper.Patient ? 1 : 0); Guest.Beliefs.Clear(); Guest.Noise = null; roamTo = null; wasVisible = false;
            Emit(Ev.GuestGone, to: Guest.Cell, value: 1, text: "The pressure in the house lets go.");
        }
        void Return()
        {
            Guest.Dormant = 0; Guest.Mode = GuestMode.Roam; var spots = Layout.GuestStarts.Select(c => Nearest(c, _ => true)).ToList(); if (Anchor.Holder == null) spots.Add(Nearest(Anchor.Cell, _ => true));
            spots = spots.Where(c => !AnyoneSees(c) && !Warded(c) && Active.All(h => h.Cell.Dist(c) > 6)).ToList(); if (spots.Count > 0) Guest.Cell = Pick(spots);
        }

        void GuestTurn()
        {
            if (Guest.Banished) return; bool rite = Circle is { Dead: false, Verses: > 0 };
            Disturb(Cfg.PerTurn + Cfg.Near * .5f * Active.Count(h => h.Cell.Dist(Anchor.Cell) < 5) + (Anchor.Holder != null ? 1.5f : 0));
            if (Guest.Dormant > 0) { Guest.Dormant--; if (Guest.Dormant > 0 && !rite) { Ambient(false); return; } Return(); }
            if (Guest.Flash > 0) { Emit(Ev.GuestHeld, to: Guest.Cell, value: 1); Sense(); return; }

            // whatever holds it strains and fails; a fresh pair of eyes with a fresh light keeps it held
            bool held = HeldAt(Guest.Cell); foreach (var h in Hunters) h.Gaze = held && Sees(h, Guest.Cell) ? h.Gaze + 1 : 0;
            if (held)
            {
                StrainLights(Disturbance > 65 ? 1 : Cfg.HoldTurns);
                if (HeldAt(Guest.Cell))
                {
                    Emit(Ev.GuestHeld, to: Guest.Cell); Emit(Ev.GuestOmen, value: 1, text: "The lights holding it are straining.");
                    Learn("strain", "It wears the light out", "Any one light holds it for a turn or two, then fails. Take turns.", Guest.Cell); Sense(); return;
                }
                Emit(Ev.GuestLoose, to: Guest.Cell, text: "The light fails.");
            }
            else { foreach (var p in Map.Lamps) p.Strain = 0; foreach (var l in Lanterns) l.Strain = 0; }

            Sense(); Choose(rite);
            Act(rite); if (Guest.Dormant == 0) Sense(); if (rite && brokeRing) { brokeRing = false; Act(true); Sense(); }   // a ring costs it a moment, not the whole night
            if (Guest.Mode == GuestMode.Hunt && Disturbance > 55 && HeldAt(Guest.Cell) && Active.Where(h => h.Torch && h.Cell.Dist(Guest.Cell) < 6).OrderBy(h => h.Cell.Dist(Guest.Cell)).FirstOrDefault() is { } close)
            {   // furious, it reaches for the nearest light even while pinned; others must keep it held. Then it gets its second chance
                KillTorch(close, 1); if (!HeldAt(Guest.Cell)) Act(rite);
            }
            Ambient(Guest.Mode == GuestMode.Hunt); NoticeGuest(); called = false;
        }

        void StrainLights(int limit)
        {
            var g = Guest.Cell;
            foreach (var p in Map.Lamps) if (p.Shines && p.Cell.L == g.L && p.Cell.Flat(g) <= p.Radius && Map.Sight(p.Cell, g) && ++p.Strain >= limit) KillLamp(p);
            foreach (var l in Lanterns) if (l.Lit && l.Cell.L == g.L && l.Cell.Flat(g) <= Cfg.Spec(Tool.Lanterns).Range && Map.Sight(l.Cell, g) && ++l.Strain >= limit) { l.Lit = false; Emit(Ev.LanternOut, l.Id, to: l.Cell); }
            foreach (var h in Hunters) if (h.Gaze >= limit && h.Torch) KillTorch(h, 2);
            RelightTorches();
        }
        void KillLamp(Lamp p) { p.On = false; p.Strain = 0; if (Disturbance > 55 && Chance(.35)) p.Blown = true; Emit(Ev.LampBlow, p.Id, to: p.Cell, value: p.Blown ? 1 : 0); Map.RelightLamps(); }
        void KillTorch(Hunter h, int turns) { h.TorchDead = turns + 1; h.Gaze = 0; Emit(Ev.TorchFail, h.Id, to: h.Cell, value: turns); RelightTorches(); }

        void Choose(bool rite)
        {
            if (rite) { BeginHunt(); Guest.HuntTurns = Mathf.Max(Guest.HuntTurns, 1); return; }
            if (Guest.Mode == GuestMode.Hunt) { if (Guest.HuntTurns-- <= 0) Recede(); return; }
            if (Guest.Omen) { Guest.Omen = false; if (Guest.Beliefs.Count > 0 || Guest.Noise != null || Disturbance > 60) { BeginHunt(); return; } }
            float p = (Disturbance - Cfg.HuntFrom) / Cfg.HuntSpan * (Guest.Temper == Temper.Patient ? .75f : 1); if (Guest.Temper == Temper.Jealous && Anchor.Holder != null) p += .3f; if (called) p += .25f + Disturbance / 250;
            if (p > 0 && Chance(p)) { Guest.Omen = true; Emit(Ev.GuestOmen, text: "Every small sound in the house stops at once."); }
            if (Guest.Beliefs.Count == 0) { Guest.Mode = GuestMode.Roam; return; }
            bool alone = Guest.Beliefs.Keys.Any(i => !Active.Any(o => o.Id != i && o.Cell.Dist(Hunters[i].Cell) < 6)); Guest.Mode = alone && Disturbance > 18 ? GuestMode.Stalk : GuestMode.Observe;
        }

        TacticalMap.Field GuestReach(float max, bool bold) => Map.Reach(Guest.Cell, max, c =>
        {
            if (Warded(c) || Hunters.Any(h => h.Active && h.Cell == c)) return float.PositiveInfinity;
            var l = LightAt(c); if (l != Light3.Lit) return l == Light3.Dim ? .3f : 0;
            return Cfg.LitPenalty * (bold ? .25f : 1) + (AnyoneSees(c) ? Cfg.WatchedPenalty * (bold ? .3f : 1) : 0);
        });

        void Act(bool rite)
        {
            float speed = Guest.Mode switch { GuestMode.Hunt => Cfg.GuestHunt, GuestMode.Stalk => Cfg.GuestStalk, _ => Cfg.GuestRoam } + (Guest.Temper == Temper.Restless ? 1.5f : 0);
            if (Guest.Mode == GuestMode.Hunt) { Hunt(speed, rite); return; }
            if (Guest.Noise is { } heard && Turn - heard.turn < 3 && (called || Chance(.6))) { Guest.Noise = null; Walk(heard.cell, called ? Cfg.GuestHunt : speed, called, called ? 2 : 4); return; }
            if (Guest.Beliefs.Count > 0) { Lurk(speed); return; }
            Wander(speed);
        }

        void Hunt(float speed, bool rite)
        {
            Hunter prey = null; Cell? goal = null;
            if (rite && Chance(Guest.Temper == Temper.Jealous ? .1 : .25)) goal = Circle.Cell;
            else
            {
                var f = Map.Reach(Guest.Cell, 60); float best = 1e9f;
                foreach (var (id, b) in Guest.Beliefs)
                {
                    var h = Hunters[id]; float d = f.Cost.TryGetValue(b.cell, out float k) ? k : 99; d += (Warded(b.cell) ? 8 : 0) + (LightAt(b.cell) == Light3.Lit ? 3 : 0) - (h.Held == Anchor ? 8 : 0);
                    if (d < best) { best = d; prey = h; goal = b.cell; }
                }
                goal ??= Guest.Noise?.cell ?? (rite ? Circle.Cell : null);
            }
            if (goal == null) { Wander(speed); return; }
            Walk(goal.Value, speed, true); prey ??= Active.FirstOrDefault(h => !h.Hidden && Map.Touching(h.Cell, Guest.Cell)); Strike(prey, goal.Value, rite);
        }

        /// <summary>Watches from the dark: close when stalking someone alone, across the room otherwise.</summary>
        void Lurk(float speed)
        {
            var target = Guest.Beliefs.Values.OrderByDescending(b => b.turn).ThenBy(b => b.cell.Dist(Guest.Cell)).First().cell; float want = Guest.Mode == GuestMode.Stalk ? 3.5f : 8, bs = -1e9f; var f = GuestReach(speed, false); var best = Guest.Cell;
            foreach (var (c, cost) in f.Cost)
            {
                var l = LightAt(c); float s = -Mathf.Abs(c.Dist(target) - want) - (l == Light3.Lit ? 6 : l == Light3.Dim ? 1 : 0) + (c.L == target.L && Map.Sight(c, target) ? 3 : 0) - cost * .05f + (float)rng.NextDouble();
                if (s > bs) { bs = s; best = c; }
            }
            StepAlong(f.PathTo(best));
        }

        void Wander(float speed)
        {
            if (roamTo == null || roamTo == Guest.Cell || Chance(.15))
            {
                var opts = new List<Cell>(Layout.GuestStarts) { Layout.C(6, 3), Layout.C(10, 5), Layout.C(6, 7, 1), Layout.C(2, 2), Layout.C(10, 7, 1) }; if (Anchor.Holder == null) { opts.Add(Anchor.Cell); opts.Add(Anchor.Cell); }
                roamTo = Nearest(Pick(opts), _ => true);
            }
            Walk(roamTo.Value, speed, false);
        }

        /// <summary>Heads for a cell beside the goal by the darkest reasonable way, as far as this turn's stride allows.</summary>
        void Walk(Cell goal, float speed, bool bold, float stop = 1)
        {
            if (Guest.Cell == goal || Map.Touching(Guest.Cell, goal)) return;
            var f = GuestReach(140, bold); var best = Guest.Cell; float bd = 1e9f;
            foreach (var (c, cost) in f.Cost)
            {   // a cell that already reaches the goal beats any that is merely near it through a wall
                bool there = stop > 1 ? c.L == goal.L && c.Flat(goal) <= stop + 1 && c.Flat(goal) >= stop - 1 && Map.Sight(c, goal) : Map.Touching(c, goal);
                float d = there ? cost * .1f : 100 + c.Dist(goal) * 4 + cost * .1f; if (d < bd) { bd = d; best = c; }
            }
            float used = 0; var prev = Guest.Cell; var walk = new List<Cell>();
            foreach (var c in f.PathTo(best)) { used += prev.L == c.L && c.X != prev.X && c.Z != prev.Z ? 1.5f : 1; if (used > speed) break; walk.Add(c); prev = c; }
            StepAlong(walk);
        }

        void StepAlong(List<Cell> path)
        {
            bool door = false; int n = 0;
            foreach (var c in path)
            {
                if (Map.DoorBetween(Guest.Cell, c) is { Open: false } d) { SetDoor(d, true, -1); door = true; }
                var from = Guest.Cell; Guest.Cell = c; n++; Emit(Ev.GuestStep, from: from, to: c, seen: GuestVisible); NoticeGuest();
                if (HeldAt(c)) { Emit(Ev.GuestHeld, to: c); break; }
            }
            if (n < 2 || GuestVisible) return; var ear = Active.OrderBy(h => h.Cell.Dist(Guest.Cell)).FirstOrDefault();
            if (ear != null && ear.Cell.Dist(Guest.Cell) < 11 && (door || Chance(.55))) Emit(Ev.Heard, ear.Id, to: Guest.Cell, value: door ? 1 : 0, text: Where(ear, Guest.Cell, door ? "A door opens" : Guest.Mode == GuestMode.Hunt ? "Fast footsteps" : "Footsteps"));
        }
        /// <summary>Rough direction only: the player is never given the cell of something they cannot see.</summary>
        static string Where(Hunter who, Cell at, string what) => Where(who.Cell, who.Name, at, what);
        static string Where(Cell ear, string name, Cell at, string what) =>
            at.L > ear.L ? $"{what}, above {name}." : at.L < ear.L ? $"{what}, below {name}." : at.Flat(ear) < 3.5f ? $"{what}, very close to {name}." : $"{what}, {Compass(Mathf.Atan2(at.X - ear.X, at.Z - ear.Z) * Mathf.Rad2Deg)} of {name}.";

        void Strike(Hunter prey, Cell goal, bool rite)
        {
            var g = Guest.Cell; if (HeldAt(g)) return;
            var ward = Wards.Where(w => w.Cell.L == g.L && w.Cell.Flat(g) < 2.9f && Map.Sight(w.Cell, g) && (InWard(w, goal) || prey != null && InWard(w, prey.Cell))).OrderBy(w => w.Cell.Flat(g)).FirstOrDefault();
            if (ward != null)
            {
                ward.Strength -= rite ? 2 : 1; Disturb(-4); Emit(Ev.WardHit, ward.Id, g, ward.Cell, Mathf.Max(0, ward.Strength));
                Learn("ward", "It cannot cross the ring", "It walked up to the ward and stopped as if at a window. Each time, the chalk burns thinner.", ward.Cell);
                if (ward.Strength <= 0) { brokeRing = rite; Wards.Remove(ward); Emit(Ev.WardBreak, ward.Id, to: ward.Cell); } if (!brokeRing) StepBack(ward.Cell); return;
            }
            if (rite && (goal == Circle.Cell || prey == null) && Circle is { Dead: false, Verses: > 0 } c && g.L == c.Cell.L && Map.Touching(g, c.Cell))
            {
                c.Verses--; Emit(Ev.VerseBroken, c.Id, to: c.Cell, value: c.Verses); if (c.Verses == 0) c.Element = null; StepBack(c.Cell); return;
            }
            if (prey is not { Active: true, Hidden: false } || Warded(prey.Cell) || !Map.Touching(prey.Cell, g)) return;
            int dmg = LightAt(prey.Cell) == Light3.Lit ? Cfg.DamageLit : Cfg.DamageDark; prey.Hp = Mathf.Max(0, prey.Hp - dmg); Disturb(-Cfg.AttackRelief);
            Emit(Ev.GuestAttack, prey.Id, g, prey.Cell, dmg, seen: true); if (prey.TorchDead == 0) KillTorch(prey, 1);
            if (dmg > 1) Learn("dark", "Worse in the dark", "Its touch goes deeper where there is no light.", prey.Cell);
            if (prey.Hp > 0) { Emit(Ev.Damage, prey.Id, to: prey.Cell, value: prey.Hp); if (!rite && Chance(.55)) Recede(); else StepBack(prey.Cell); return; }
            prey.State = Condition.Down; prey.Fade = Cfg.FadeTurns; prey.Steadied = false; prey.Ap = 0; if (prey.Carrying != null) PutDown(prey); if (prey.Held != null) Drop(prey);
            Emit(Ev.Down, prey.Id, to: prey.Cell, text: $"{prey.Name} is down."); Recede();
        }
        void StepBack(Cell from)
        {
            var f = GuestReach(5, false); var best = Guest.Cell; float bs = -1;
            foreach (var c in f.Cost.Keys) { float s = Mathf.Min(c.Dist(from), 5) - (LightAt(c) == Light3.Lit ? 2 : 0); if (s > bs) { bs = s; best = c; } }
            StepAlong(f.PathTo(best));
        }

        /// <summary>The house itself misbehaving, more with every provocation.</summary>
        void Ambient(bool hunting)
        {
            float d = Disturbance / 100; var g = Guest.Cell; bool here = Guest.Dormant == 0; var near = Active.OrderBy(h => h.Cell.Dist(g)).FirstOrDefault(); if (near == null) return;
            if (here && Disturbance > 14 && Chance(.25 + d * .6))
            {
                var lantern = Lanterns.Find(l => l.Lit && l.Cell.L == g.L && l.Cell.Flat(g) < 2.5f && !Warded(l.Cell)); var lamp = Map.Lamps.Find(p => p.Shines && p.Cell.L == g.L && p.Cell.Flat(g) < 5 && Map.Sight(p.Cell, g));
                if (lantern != null) { lantern.Lit = false; Emit(Ev.LanternOut, lantern.Id, to: lantern.Cell); RelightTorches(); return; }
                if (lamp != null) { if (Disturbance > 30) KillLamp(lamp); else Emit(Ev.Flicker, lamp.Id, to: lamp.Cell, value: .4f); return; }
            }
            if (here && Disturbance > 50 && near.Torch && near.Cell.Dist(g) < 9 && Chance(.3)) { KillTorch(near, 1); return; }
            if (hunting || !Chance(.2 + d * .7)) return;
            var at = here ? g : Nearest(Pick(Layout.GuestStarts), _ => true);
            switch (rng.Next(5))
            {
                case 0:
                    var doors = Map.Doors.Where(x => !x.Garage && x.A.L == at.L && x.A.Flat(at) < 6 && !Hunters.Any(h => h.Present && (h.Cell == x.A || h.Cell == x.B))).ToList();
                    if (doors.Count > 0) { var door = Pick(doors); SetDoor(door, !door.Open, -1); } break;
                case 1: Emit(Ev.Flicker, -1, to: at, value: .3f + d); break;
                case 2: Emit(Ev.Meddle, 0, to: at, text: Where(near, at, "Knocking")); break;
                case 3: Emit(Ev.Meddle, 1, to: at, text: Where(near, at, "Something heavy is dragged")); break;
                case 4: Emit(Ev.Meddle, 2, to: Layout.C(1, 8), text: "The radio in the study wakes up. Eleven pulses."); break;
            }
        }
    }
}

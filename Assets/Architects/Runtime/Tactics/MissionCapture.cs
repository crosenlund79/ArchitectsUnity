using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// Capture and rescue (M003). A werewolf or vampire does not kill where it stands: it overpowers someone who is alone or nearly finished and drags
    /// them off. The others always get at least one complete turn to make it let go. Nothing here is rolled: where people stand decides it.
    /// </summary>
    public sealed partial class Mission
    {
        /// <summary>The investigator it has hold of, or null.</summary>
        public Hunter Captive => Entity.Captive >= 0 ? Hunters[Entity.Captive] : null;
        /// <summary>Complete player turns left to get the captive back, counting this one.</summary>
        public int CaptiveTurns => Captive == null ? 0 : Mathf.Max(1, Entity.Doom);
        bool Seizes(Hunter t, int dmg) => Hunts && !Entity.Is(Status.Staggered) && !Entity.Is(Status.Restrained) && !Entity.Is(Status.Disrupted) && Entity.Captive < 0 && Active.Any(h => h != t) && (Alone(t) || t.Hp <= dmg);

        void Seize(Hunter t)
        {
            var e = Entity; bool alone = Alone(t); t.Hp = Mathf.Max(1, t.Hp - 1); t.Ap = 0; t.Stride = 0; t.Hidden = false; t.Ready = null; t.Braced = null; t.Guard = false; LoseHold(t); if (t.Carrying != null) PutDown(t);
            t.State = Condition.Taken; e.Captive = t.Id; e.Lunged = false; e.Plan = Plan.Drag; e.Prey = t.Id; e.Drop(Status.Distracted); Spill(t, t.Cell, false);
            e.Doom = (worldTurn ? 1 : 2) + Cfg.Respite + (Active.Count() == 1 ? Cfg.LoneRespite : 0) + (e.Kind == EntityKind.Vampire && e.CoffinSealed ? Cfg.SealedRespite : 0);   // seized in the middle of the team's turn: the rest of that one does not count
            Emit(Ev.Seize, t.Id, t.Cell, e.Cell, e.Doom, other: (int)e.Kind, text: $"The {e.Def.Name.ToLowerInvariant()} overpowers {t.Name}{(alone ? ", alone and out of reach" : ", who had nothing left")}.", seen: true);
            Radio(t.Id, "It's got me. It's got—", $"The {e.Def.Name.ToLowerInvariant()} has {t.Name} and is dragging them off. You have {(CaptiveTurns == 1 ? "one turn" : CaptiveTurns + " turns")}.", true);
            t.Cell = e.Cell; RelightTorches(); DragAway();
        }

        /// <summary>The ways to break its hold, and which of them are in place now. Any one is enough for somebody beside it to pull the captive free.</summary>
        public List<Opening> Holds()
        {
            var l = new List<Opening>(); if (Captive == null) return l; var e = Entity;
            l.Add(new Opening("Two beside it", Active.Count(h => !h.Hidden && Map.Touching(h.Cell, e.Cell)) >= 2, "One takes the captive, the other takes its attention."));
            l.Add(new Opening("Shaken", e.Shaken, $"Stagger it, blind it, bind it or disrupt it.{(e.Kind == EntityKind.Werewolf ? " A flashlight in its eyes will do." : "")} A disruption charge makes it let go by itself."));
            if (e.Kind == EntityKind.Werewolf) { l.Add(new Opening("Cornered", Cornered, "Every way out of the room is shut or guarded.")); }
            else { l.Add(new Opening("In lamplight", Map.LampLight(e.Cell) == Light3.Lit, "Switch on a lamp where it stands.")); l.Add(new Opening("Cut off", e.CoffinSealed, "With its coffin sealed it has nowhere to take anyone. Also buys a turn.")); }
            return l;
        }
        public string RescueLine
        {
            get
            {
                var e = Entity; if (Captive is not { } c) return null; int n = CaptiveTurns;
                string end = e.Kind == EntityKind.Vampire ? "it turns" : "it kills";
                return $"{(n == 1 ? "This turn is all you have before" : $"{n} turns before")} {end} {c.Name}. Pull {c.Name} free from beside it, or make it let go with a disruption charge, or {(e.Kind == EntityKind.Vampire ? "a stake" : "silver")}. You do not have to finish it.";
            }
        }

        /// <summary>Its turn with somebody in its grip: either the time is up, or it drags them further.</summary>
        void HoldTurn()
        {
            var e = Entity; var c = Captive;
            if (e.Is(Status.Disrupted)) { Emit(Ev.Message, c.Id, to: e.Cell, text: $"It has lost the thread, and crouches over {c.Name}. That bought a turn."); return; }
            if (--e.Doom <= 0) { Claim(c); return; }
            if (e.Is(Status.Restrained)) { Emit(Ev.Message, c.Id, to: e.Cell, text: $"The line holds. It cannot drag {c.Name} any further."); return; }
            DragAway();
        }

        /// <summary>
        /// Towards its lair, or away from everyone once there. Investigators in the way and braced doors stop it; shut doors cost it time, as its hands are full.
        /// </summary>
        void DragAway()
        {
            var e = Entity; var c = Captive; float speed = (e.Kind == EntityKind.Werewolf ? Cfg.WolfDrag : Cfg.VampireDrag) * Slowed;
            var f = Map.Reach(e.Cell, 200, x => Hunters.Any(h => h.Present && h.CarriedBy == null && h.Cell == x) ? float.PositiveInfinity : 0); Cell? goal = null; float best = float.MaxValue;
            foreach (var kv in f.Cost)
            {
                var x = kv.Key; if (TacticalMap.IsStair(x) || Occupied(x) && x != e.Cell) continue; bool den = e.Coffin != null ? x.Dist(e.Coffin.Cell) < 2.5f : Map.RoomOf(x) == e.Lair;
                if (den && kv.Value < best) { best = kv.Value; goal = x; }
            }
            if (goal == null || best < 1.5f)
            {   // already home, or cut off from it: as far from them as it can get
                float far = float.MinValue; foreach (var kv in f.Cost) { if (kv.Value > speed || TacticalMap.IsStair(kv.Key) || Occupied(kv.Key) && kv.Key != e.Cell) continue; float near = 99; foreach (var h in Active) near = Mathf.Min(near, h.Cell.Dist(kv.Key)); float s = near - (LightAt(kv.Key) == Light3.Dark ? 0 : 2) - kv.Value * .05f; if (s > far) { far = s; goal = kv.Key; } }
            }
            float extra = 0; var start = e.Cell; bool held = false, was = slipping; var path = goal is { } to ? f.PathTo(to) : new List<Cell>(); var stop = path.LastOrDefault(x => f.Cost[x] <= speed && !TacticalMap.IsStair(x) && !Occupied(x));   // never rests on the stairs
            foreach (var x in path)
            {
                if (stop == default || e.Cell == stop && e.Cell != start) break;
                if (Map.DoorBetween(e.Cell, x) is { Open: false } d)
                {
                    if (Hunters.FirstOrDefault(h => h.Active && h.Braced == d) is { } by) { held = true; Emit(Ev.DoorBreak, d.Id, e.Cell, x, 1, other: by.Id, text: $"{by.Name} holds the {d.Name} shut. It cannot get through with {c.Name} in its grip."); break; }
                    extra += Cfg.DragDoor;
                }
                if (f.Cost[x] + extra > speed + .01f && !TacticalMap.IsStair(e.Cell)) break;
                StepEntity(x); if (e.Captive < 0 || e.Neutralized || Over) return; c.Cell = e.Cell; if (Halted) break;
            }
            slipping = was; if (e.Captive < 0) return;
            string where = Layout.NameOf(e.Cell); Emit(Ev.Message, c.Id, to: e.Cell, text: e.Cell == start ? held ? $"It is stuck in the {where} with {c.Name}." : $"It stays where it is, crouched over {c.Name}." : $"It drags {c.Name} to the {where}."); RelightTorches();
        }

        /// <summary>It loses its grip: the captive drops beside it, shaken, with just enough in the legs to get clear.</summary>
        void LetGo(Hunter by, string how)
        {
            var e = Entity; if (Captive is not { } c) return; e.Captive = -1; e.Doom = 0; c.State = Condition.Active; c.Ap = worldTurn ? 0 : 1; c.Stride = 0;
            var near = by?.Cell ?? e.Cell; var f = Map.Reach(e.Cell, 4); Cell at = e.Cell; float bd = float.MaxValue;
            foreach (var kv in f.Cost) { if (kv.Key == e.Cell || TacticalMap.IsStair(kv.Key) || Occupied(kv.Key, c)) continue; float d = kv.Value + kv.Key.Dist(near) * .5f; if (d < bd) { bd = d; at = kv.Key; } }
            c.Cell = at; if (!Rescued.Contains(c)) Rescued.Add(c); Did(DeedKind.Freed, by, c); Noted(Tie.Shielded, by); Emit(Ev.Freed, c.Id, e.Cell, at, other: by?.Id ?? -1, text: how, seen: true); RelightTorches();
            Radio(c.Id, "I'm out. I'm clear.", $"{how} {c.Name} has {c.Hp} of {Cfg.Health} left{(worldTurn ? "" : " and one action point to get clear")}.", true);
        }

        /// <summary>Nobody came in time. It is worse than a death: it makes the entity stronger for the rest of the night.</summary>
        void Claim(Hunter c)
        {
            var e = Entity; e.Captive = -1; e.Doom = 0; c.Cell = e.Cell; Spill(c, e.Cell, true); e.Marked = false; e.Circled = 0; e.Fed++; bool vampire = e.Kind == EntityKind.Vampire, opened = vampire && e.CoffinSealed; if (opened) e.CoffinSealed = false;
            c.State = Condition.Lost; c.Hp = 0; string how = vampire ? $"The vampire has turned {c.Name}." : $"The werewolf has killed {c.Name}.";
            Emit(Ev.Lost, c.Id, to: e.Cell, value: vampire ? 2 : 1, text: how, seen: true); Log(vampire ? $"{c.Name} was turned" : $"{c.Name} was killed", "It had hold of them for a whole turn, and nobody broke its grip.", e.Cell, true);
            Radio(-1, null, vampire ? $"{how} {(opened ? $"What was {c.Name} has torn the nails out of the coffin, and any" : "Any")} wound in it has closed. It is faster now." : $"{how} It has fed: any wound in it has closed, and it is faster now.", true);
            e.Plan = Plan.Stalk; e.Prey = -1;
        }

        void RescueOptions(Hunter h, Adder add)
        {
            if (Struggler != null) { StruggleOptions(h, add); return; } var e = Entity; if (Captive is not { } c) return; bool beside = Map.Touching(h.Cell, e.Cell), loose = Holds().Any(x => x.On);
            add("pull", $"Pull {c.Name} free", Cfg.PullAp, () =>
            {
                LetGo(h, $"{h.Name} drags {c.Name} out of its grip."); e.Plan = Plan.Stalk; e.Prey = -1; e.Drop(Status.Distracted); Announce();
            }, !beside ? "Get right beside it first." : !loose ? $"It will not let go for one person alone. {string.Join(" Or: ", Holds().Select(x => $"{x.Name.ToLowerInvariant()}."))}" : null,
                $"No roll. Works once its hold is loosened: two of you beside it, any field tool that takes hold, or {(e.Kind == EntityKind.Vampire ? "lamplight on it, or its coffin sealed" : "a flashlight in its eyes, or no way out of the room")}. It backs off for a turn, which is enough to withdraw.", at: e.Cell, rank: 0);
        }
    }
}

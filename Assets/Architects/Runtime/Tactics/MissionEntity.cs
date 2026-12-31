using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>The entity and the occupant: what they do in the world turn, how they turn hostile, and how they are put down.</summary>
    public sealed partial class Mission
    {
        /// <summary>Provisional fee from the county for a neutralised entity.</summary>
        public int Fee { get; private set; }
        bool entitySeen, pendingStrike; int occupantRest;

        static readonly Dictionary<EntityKind, string[]> Tells = new()
        {
            [EntityKind.Vampire] = new[] { "Forgive me if I keep the lamps low. My eyes.", "I have already eaten, thank you.", "Such a quiet county. Nobody asks questions." },
            [EntityKind.Possession] = new[] { "I keep finding myself in rooms without knowing why.", "Do you hear it too? Under everything?", "Leave that room upstairs. Please. It's... private." },
            [EntityKind.Shapeshifter] = new[] { "I was born in this house. Wasn't I? Yes.", "Say that again. The way you said it.", "You have a lovely face. Has anyone told you?" },
        };

        // ---- the world turn ----------------------------------------------------------------------------------

        void EntityTurn()
        {
            var e = Entity; if (e.Neutralized) return;
            e.Lunged = e.Broken = false; Wear(true);
            if (e.Manifest > 0 && !e.Is(Status.Restrained) && --e.Manifest == 0) Emit(Ev.ManifestEnd, to: e.Cell);
            if (e.Hostile) HostileAct(); else CalmTurn();
            if (!e.Neutralized) Wear(false); NoticeEntity();
        }

        void CalmTurn()
        {
            var e = Entity; var o = Occupant;
            if (o is { Present: true, Inside: true } && !o.Freed)
            {
                if (--occupantRest <= 0 && !Hunters.Any(h => h.Active && h.Cell.Flat(o.Cell) < 2.5f))
                { occupantRest = 2 + rng.Next(3); var goal = Nearest(Pick(Layout.Haunts), c => !Occupied(c)); WalkOccupant(goal); }
                else if (Loudest is { } loud) { occupantRest = 2; WalkOccupant(Nearest(loud.Cell, c => !Occupied(c) && c.Flat(loud.Cell) > 1.5f)); Emit(Ev.Message, loud.Id, to: o.Cell, text: $"{o.First} is coming to see what that was."); }
                if (Chance(.22) && Hunters.Any(h => h.Active && Map.Sight(h.Cell, o.Cell) && h.Cell.Flat(o.Cell) < 7))
                {
                    var tells = o.Def.Role != OccupantRole.Innocent && e.Kind == EntityKind.Werewolf ? Site.Story.WolfTells : o.Def.Role != OccupantRole.Innocent && Tells.TryGetValue(e.Kind, out var t) ? t : null;
                    Emit(Ev.Say, 1, to: o.Cell, text: $"{o.First}: \"{(tells != null && Chance(.5) ? Pick(tells) : Pick(Site.Story.Small))}\"");
                }
                if (o.Def.Role != OccupantRole.Innocent)
                {
                    var shown = Hunters.FirstOrDefault(h => h.Active && h.Ready is ItemKind.ServiceRevolver or ItemKind.SilverRevolver or ItemKind.StakeThrower or ItemKind.RiteBook or ItemKind.FormStabiliser && h.Cell.Flat(o.Cell) < 8 && Map.Sight(h.Cell, o.Cell));
                    if (shown != null) Provoked(Cfg.Display, $"{shown.Name} is holding the {Catalog.Spec(shown.Ready.Value).Short.ToLowerInvariant()} where {o.First} can see it");
                }
            }
            switch (e.Kind)
            {
                case EntityKind.Ghost: GhostCalm(); break;
                case EntityKind.Banshee: BansheeCalm(); break;
                case EntityKind.Shadow: ShadowCalm(); break;
                case EntityKind.Possession: if (Chance(.15)) Meddle(); break;
                case EntityKind.Revenant:
                    var close = Hunters.FirstOrDefault(h => h.Active && h.Cell.Flat(e.Cell) < 4 && h.Cell.L == e.Cell.L);
                    if (close != null) Provoked(10, $"{close.Name} went too close to the figure by the fence");
                    else if (Chance(.3)) { var to = Nearest(e.Cell.Step(rng.Next(5) - 2, rng.Next(5) - 2), c => Map.Outdoors(c) && c.Flat(Layout.GraveSide) < 6 && !Occupied(c)); var path = Map.Reach(e.Cell, 4).PathTo(to); foreach (var c in path) StepEntity(c); }
                    break;
            }
        }

        void GhostCalm()
        {
            var e = Entity; bool force = forceManifest > 0; forceManifest = 0;
            if (e.Manifest == 0 && (force || Chance(Cfg.ManifestChance + Aggression / 250f)))
            {
                var room = Layout.HauntRooms[e.Haunt]; var near = force ? Hunters.Where(h => h.Active && !Map.Outdoors(h.Cell)).OrderBy(_ => rng.Next()).FirstOrDefault() : null;
                Manifest(near != null ? Nearest(near.Cell.Step(rng.Next(5) - 2, rng.Next(5) - 2), c => !Occupied(c) && c.Flat(near.Cell) > 1.5f) : Nearest(room, c => !Occupied(c)), false);
            }
            else if (Chance(.35)) Meddle();
        }

        void Manifest(Cell at, bool raging)
        {
            var e = Entity; double s = rng.NextDouble() + Aggression / 150f; e.Strength = raging ? 2 : s < .55 ? 0 : s < 1.05 ? 1 : 2;
            e.Manifest = raging ? 1 : 1 + rng.Next(2) + (e.Strength == 2 ? 1 : 0); var from = e.Cell; e.Cell = at;
            Emit(Ev.Manifest, e.Strength, from, at, e.Manifest, seen: AnyoneSees(at, true), text: e.Strength == 0 ? "faint" : e.Strength == 1 ? "clear" : "full");
            if (AnyoneSees(at, true)) Radio(-1, null, $"Manifestation in the {Layout.NameOf(at)}: {(e.Strength == 0 ? "faint" : e.Strength == 1 ? "clear" : "full")}, for {(e.Manifest == 1 ? "a moment" : $"{e.Manifest} turns")}. The capture camera works best on strong ones.", true);
            if (AnyoneSees(at, true)) Sighted(at, raging || at.Flat(Layout.HauntRooms[e.Haunt]) > 2.5f || at.L != Layout.HauntRooms[e.Haunt].L); NoticeEntity(); Reactions();
        }

        /// <summary>The house misbehaves: a lamp flickers or dies, a door slams, a flashlight fails.</summary>
        void Meddle()
        {
            var h = Hunters.Where(x => x.Active && !Map.Outdoors(x.Cell)).OrderBy(_ => rng.Next()).FirstOrDefault(); if (h == null) return;
            switch (rng.Next(3))
            {
                case 0:
                    var lamp = Map.Lamps.Where(l => l.Shines && !l.Outdoor && l.Cell.Flat(h.Cell) < 9).OrderBy(_ => rng.Next()).FirstOrDefault();
                    if (lamp != null) { Emit(Ev.Flicker, lamp.Id, to: lamp.Cell); Emit(Ev.Meddle, h.Id, to: lamp.Cell, text: $"The {lamp.Name} flickers."); }
                    break;
                case 1:
                    var door = Map.Doors.Where(d => !d.Garage && d.Id != 0 && d.Open && d.A.Flat(h.Cell) < 9 && !Occupied(d.A) && !Occupied(d.B)).OrderBy(_ => rng.Next()).FirstOrDefault();
                    if (door != null) { SetDoor(door, false, -1); Emit(Ev.Meddle, h.Id, to: door.A, text: $"The {door.Name} slams shut."); }
                    break;
                default:
                    if (h.TorchOn && h.TorchDead == 0) { h.TorchDead = 2; Emit(Ev.TorchFail, h.Id, to: h.Cell); Emit(Ev.Meddle, h.Id, to: h.Cell, text: $"{h.Name}'s flashlight dies."); RelightTorches(); }
                    break;
            }
        }

        void WalkOccupant(Cell goal)
        {
            var o = Occupant; var f = Map.Reach(o.Cell, 40, c => Hunters.Any(h => h.Present && h.Cell == c) ? float.PositiveInfinity : 0);
            foreach (var c in f.PathTo(goal))
            {
                if (f.Cost[c] > Cfg.OccupantSpeed) break;
                if (Map.DoorBetween(o.Cell, c) is { Open: false } d) SetDoor(d, true, -1);
                var from = o.Cell; o.Cell = c; o.Facing = Mathf.Repeat(Mathf.Atan2(c.X - from.X, c.Z - from.Z) * Mathf.Rad2Deg, 360);
                if (o.Def.Role != OccupantRole.Innocent && !Entity.Revealed) Entity.Cell = c;
                Emit(Ev.OccupantStep, 0, from, c, seen: AnyoneSees(c));
            }
            PerceiveAll();
        }

        // ---- hostility ---------------------------------------------------------------------------------------

        /// <summary>
        /// The entity drops the pretence. Premature means aggression ran out and it strikes at once; otherwise someone confronted it
        /// and the team keeps the initiative.
        /// </summary>
        void BecomeHostile(bool premature, Hunter by = null)
        {
            var e = Entity; if (e.Hostile || e.Neutralized) return;
            e.Hostile = true; e.Revealed = true; Roused = true; e.HostileTurns = 0; Aggression = 100; band = 3;
            var o = Occupant;
            if (o is { Present: true })
            {
                if (o.Def.Role != OccupantRole.Innocent) { e.Cell = o.Cell; o.Present = false; }
                else { o.Present = false; Emit(Ev.Say, 0, to: o.Cell, text: $"{o.First} runs for the door and does not come back."); }
            }
            if (e.Kind == EntityKind.Ghost)
            {
                var near = Active.Where(h => !Map.Outdoors(h.Cell)).OrderBy(h => h.Cell.Flat(e.Cell)).FirstOrDefault();
                Manifest(near != null ? Nearest(near.Cell.Step(2, 0), c => !Occupied(c)) : e.Cell, true);
            }
            if (e.Kind == EntityKind.Shapeshifter) { e.Masked = true; e.Face = Case.Occupant?.Avatar ?? "Guest"; e.FaceName = o?.First ?? "somebody"; }
            Emit(Ev.Hostile, (int)e.Kind, to: e.Cell, value: premature ? 1 : 0, text: e.Def.Hostile, seen: AnyoneSees(e.Cell, true));
            Witnessed(e.Kind switch
            {
                EntityKind.Werewolf => $"{o?.First ?? "It"} changed in front of you",
                EntityKind.Vampire => $"{o?.First ?? "It"} showed you its teeth",
                EntityKind.Possession => $"Something looked out of {o?.First ?? "the host"}'s face",
                EntityKind.Revenant => "The dead man came for you",
                EntityKind.Shapeshifter => $"{o?.First ?? "It"}'s face stopped moving, and the rest did not",
                EntityKind.Banshee => "A woman with no breath in her drew one",
                EntityKind.Shadow => "The dark stood up and had a shape",
                _ => $"The {Noun} turned on you",
            });
            string how = premature ? "It has had enough, and it is moving before you are ready." : by != null ? $"{by.Name} forced its hand. You have the first move." : Primary == Aim.Recon ? "You have been found out. You have the first move: get out, hide, or fight." : Primary == Aim.Survive ? "It is between you and the road, or it soon will be. You have the first move." : "It is out in the open now. You have the first move.";
            Radio(-1, null, $"{e.Def.Hostile} {how} {e.Def.Counter}", true);
            if (!premature) foreach (var s in AllStatus) if (s == Status.Distracted || Stops(s)) e.Guard(s, true);   // it has just shown itself and is watching everyone
            if (premature) { pendingStrike = true; e.Plan = Plan.Attack; e.Prey = ChoosePrey()?.Id ?? -1; } else { if (e.Kind == EntityKind.Vampire) PutOutLamps("The lamps die as it stops pretending."); PlanNext(); }
        }

        /// <summary>A strike the entity owes from turning hostile mid-order. Runs once the order has finished.</summary>
        public void ResolvePending()
        {
            if (!pendingStrike || Over) return; pendingStrike = false;
            if (Entity.Kind is EntityKind.Werewolf or EntityKind.Vampire or EntityKind.Revenant or EntityKind.Shapeshifter or EntityKind.Shadow) HostileAct(); else if (Entity.Kind == EntityKind.Banshee) PlanNext();
            NoticeEntity(); CheckOver();
        }

        void HostileAct()
        {
            var e = Entity; e.HostileTurns++; acting = true; e.Run = 0;
            switch (e.Kind)
            {
                case EntityKind.Werewolf: WolfTurn(); break;
                case EntityKind.Vampire: VampireTurn(); break;
                case EntityKind.Shapeshifter: ShifterTurn(); break;
                case EntityKind.Banshee: BansheeTurn(); break;
                case EntityKind.Shadow: ShadowTurn(); break;
                case EntityKind.Possession:
                {
                    if (!Hunters.Any(h => h.ChantTurn == Turn) && e.Attachment < 100 && !e.Is(Status.Disrupted)) { e.Attachment = Mathf.Min(100, e.Attachment + 3); Emit(Ev.Chant, -1, to: e.Cell, value: e.Attachment, other: 2); }
                    if (e.Is(Status.Disrupted)) { Emit(Ev.Message, -1, to: e.Cell, text: "The host sways on their feet, and nothing in the room moves."); break; }
                    var t = Prey is { Active: true, Hidden: false } p ? p : Target(false); if (t == null) break;
                    if (t.Cell.Flat(e.Cell) > 4 && !e.Is(Status.Restrained)) Approach(t, Cfg.HostSpeed, 3.5f);
                    var aim = Active.Where(h => !h.Hidden && h.Cell.Flat(e.Cell) < 9 && Map.Sight(e.Cell, h.Cell)).OrderBy(h => h == t ? -1 : rng.Next()).FirstOrDefault(); if (Halted && !e.Is(Status.Restrained)) break;
                    if (aim != null) Throw(aim, "The host's arm comes up and the room comes with it");
                    if (Chance(.25)) { foreach (var h in Active.Where(h => h.Cell.Flat(e.Cell) < 8 && h.TorchOn && h.TorchDead == 0)) { h.TorchDead = 1; Emit(Ev.TorchFail, h.Id, to: h.Cell); } Emit(Ev.Meddle, -1, to: e.Cell, text: $"The host screams with a voice that is not {Pron(Case.Occupant ?? new OccupantDef("", "", false, 0, ""), true)}. Every flashlight in the room dies."); RelightTorches(); }
                    break;
                }
                case EntityKind.Revenant:
                {
                    if (AnswerCall()) break; if (CannotAct) { Emit(Ev.Message, -1, to: e.Cell, text: e.Is(Status.Staggered) ? "The revenant gets back up." : "The revenant stands swaying, as if it had forgotten why it came."); break; }
                    var t = Prey is { Active: true } p ? p : Target(true); if (t == null) break; if (e.Is(Status.Restrained)) { if (!Map.Touching(e.Cell, t.Cell)) t = Active.FirstOrDefault(h => Map.Touching(e.Cell, h.Cell)); if (t == null) { Emit(Ev.Message, -1, to: e.Cell, text: "The revenant leans into the line, and does not get anywhere."); break; } }
                    else Approach(t, Cfg.RevenantSpeed * Slowed); if (e.Neutralized || CannotAct) break;
                    if (Clerk && !Map.Touching(e.Cell, t.Cell) && Active.FirstOrDefault(h => Map.Touching(e.Cell, h.Cell)) is { } bar) t = bar;   // whoever stands in its way
                    if (Map.Touching(e.Cell, t.Cell) && t.Active) { if (t.Hidden) { t.Hidden = false; Emit(Ev.Hide, t.Id, to: t.Cell, value: 0); } Strike(t, "tears at"); }
                    break;
                }
                default:
                {
                    if (e.HostileTurns > Cfg.GhostCalmAfter || !Active.Any(h => !Map.Outdoors(h.Cell))) { CalmGhost(); break; }
                    var t = Prey is { Active: true, Hidden: false } p ? p : Target(false); if (t == null) break; bool pinned = e.Is(Status.Restrained) && e.Manifest > 0;
                    if (!pinned) Manifest(Nearest(t.Cell.Step(rng.Next(5) - 2, rng.Next(5) - 2), c => !Occupied(c) && c.Flat(t.Cell) > 1.5f), true); if (e.Neutralized) break; if (CannotAct) { Emit(Ev.Message, -1, to: e.Cell, text: $"The {Noun} holds its breath. Nothing moves."); break; }
                    var aim = Active.Where(h => !h.Hidden && h.Cell.Flat(e.Cell) < 8 && Map.Sight(e.Cell, h.Cell)).OrderBy(h => h == t ? -1 : rng.Next()).FirstOrDefault();
                    if (aim != null) Throw(aim, "A chair lifts off the floor and flies");
                    if (Chance(.5)) Meddle();
                    break;
                }
            }
            acting = false; e.Run = 0; PlanNext();
        }

        void CalmGhost()
        {
            var e = Entity; e.Hostile = false; e.Manifest = 0; Emit(Ev.ManifestEnd, to: e.Cell); Aggression = Cfg.Agitated - 10; band = 1;
            AggressionLog.Add((-35, "It spent its rage", Turn)); Emit(Ev.Aggression, value: -35, text: "It spent its rage");
            Radio(-1, null, $"The {Noun} goes quiet. It has spent itself, for now. It will show itself again.", true);
        }

        /// <summary>Werewolf and revenant hit harder when the victim has nobody beside them.</summary>
        void Strike(Hunter t, string verb)
        {
            var e = Entity; e.Lunged = true; bool alone = Alone(t);
            bool cornered = e.Kind == EntityKind.Werewolf && Cornered; int dmg = e.Is(Status.Staggered) ? 1 : cornered ? 2 : 1 + (alone && (e.Kind is EntityKind.Werewolf or EntityKind.Revenant || e.Kind == EntityKind.Shadow && LightAt(t.Cell) == Light3.Dark) ? 1 : 0);
            Emit(Ev.EntityAttack, (int)e.Kind, e.Cell, t.Cell, dmg, other: t.Id, text: verb, seen: true);
            if (t.Guard && Withstands(t, ref dmg)) return;
            if (Seizes(t, dmg)) { Seize(t); return; }
            Wound(t, dmg, $"The {e.Def.Name.ToLowerInvariant()} {verb} {t.Name}{(cornered ? ", with nowhere left to run" : dmg > 1 ? ", alone and with nobody to pull it off" : "")}.");
        }
        void Throw(Hunter t, string how)
        {
            bool hit = Chance(Cfg.ThrowHit * (t.Guard ? Cfg.GuardThrow : 1)) && !Entity.Blinded; Emit(Ev.Throw, (int)Entity.Kind, Entity.Cell, t.Cell, hit ? 1 : 0, other: t.Id, text: how, seen: true);
            if (hit) Wound(t, 1, $"{how}, and catches {t.Name}."); else Emit(Ev.Message, t.Id, to: t.Cell, text: $"{how}. It misses {t.Name}.");
        }

        Hunter Target(bool seesHidden) => Active.Where(h => seesHidden || !h.Hidden).OrderBy(h => h.Cell.Dist(Entity.Cell)).FirstOrDefault();

        /// <summary>Walks toward the target up to its speed, stopping next to it (or within <paramref name="stopAt"/> with a clear line).</summary>
        void Approach(Hunter t, float speed, float stopAt = 0)
        {
            var e = Entity; if (stopAt == 0 ? Map.Touching(e.Cell, t.Cell) : e.Cell.Dist(t.Cell) <= stopAt && Map.Sight(e.Cell, t.Cell)) return;
            var f = Map.Reach(e.Cell, 80, c => Hunters.Any(h => h.Present && h.CarriedBy == null && h.Cell == c) || Occupant is { Present: true } o && o.Cell == c || Guest is { Here: true } g && g.Cell == c ? float.PositiveInfinity : 0);
            Cell best = e.Cell; float bc = float.MaxValue, bd = e.Cell.Dist(t.Cell); bool goal = false;
            foreach (var kv in f.Cost)
            {
                var c = kv.Key; bool ok = stopAt == 0 ? Map.Touching(c, t.Cell) : c.Dist(t.Cell) <= stopAt && Map.Sight(c, t.Cell);
                if (ok && kv.Value < bc) { bc = kv.Value; best = c; goal = true; }
                else if (!goal && c.Dist(t.Cell) < bd) { bd = c.Dist(t.Cell); best = c; }
            }
            float extra = 0;
            foreach (var c in f.PathTo(best))
            {
                var shut = e.Kind == EntityKind.Werewolf && Map.DoorBetween(e.Cell, c) is { Open: false } d ? d : null; if (shut != null) extra += Cfg.DoorSmash;
                if (f.Cost[c] + extra > speed + .01f) break; if (shut != null) Emit(Ev.DoorBreak, shut.Id, e.Cell, c, text: $"The {shut.Name} bursts open.");
                StepEntity(c); if (Halted) return;
            }
        }
        void StepEntity(Cell c)
        {
            var e = Entity; var from = e.Cell; if (Map.DoorBetween(from, c) is { Open: false } d) SetDoor(d, true, -1);
            e.Cell = c; Emit(Ev.EntityStep, (int)e.Kind, from, c, seen: EntityVisible); NoticeEntity(); if (acting && !slipping) e.Run++; if (Captive is { } held) held.Cell = c; if (e.Hostile && !slipping && (!Hunts || e.Run >= 2)) Reactions();
        }

        /// <summary>Anyone holding a countermeasure ready uses it the moment the entity is a valid target.</summary>
        void Reactions()
        {
            for (int i = 0; i < Hunters.Count * 2; i++)
            {   // field tools first: they make the openings the others need
                if (Entity.Masked) return;   // nobody raises a hand to a face they know
                var h = Hunters[i % Hunters.Count]; if (Entity.Neutralized || Entity.Broken || Over) return;
                if (!h.Active || h.Ready is not { } k || Catalog.IsField(k) != i < Hunters.Count) continue; var g = h.Find(k); if (g == null || CannotTarget(h, g) != null) continue;
                h.Ready = null; Emit(Ev.Message, h.Id, text: k is ItemKind.ServiceRevolver or ItemKind.SilverRevolver or ItemKind.StakeThrower ? $"{h.Name} fires as it comes." : $"{h.Name} was ready for it."); Use(h, g, true);
            }
        }

        /// <summary>Tells the presentation when the entity comes into or out of view; a clear look at it can settle the identification.</summary>
        void NoticeEntity()
        {
            var e = Entity; bool now = EntityVisible;
            if (now != entitySeen) { entitySeen = now; Emit(now ? Ev.EntitySeen : Ev.EntityGone, (int)e.Kind, to: e.Cell); }
            LookBound(); if (!now || Identified == e.Kind) return;
            if (e.Kind == EntityKind.Ghost && (e.Strength > 1 || e.Hostile)) Witnessed("A figure that is not there");
            else if (e.Kind == EntityKind.Revenant && Hunters.Any(h => Sees(h, e.Cell) && h.Cell.Flat(e.Cell) < 9 && LightAt(e.Cell) != Light3.Dark)) Witnessed("A dead man standing at the fence");
        }

        void Wound(Hunter h, int dmg, string how)
        {
            if (!h.Active) return; Noted(Tie.Bled, h); h.Hp -= dmg; h.Hidden = false; h.Ready = null; h.Braced = null; h.Guard = false; if (h.Struggling) { h.Struggling = false; Entity.Grip = -1; }
            Emit(Ev.Damage, h.Id, to: h.Cell, value: dmg, text: how);
            if (h.Hp > 0) { Radio(h.Id, "I'm hit. Still up.", $"{how} {h.Name} has {h.Hp} of {Cfg.Health} left."); return; }
            h.Hp = 0; h.State = Condition.Down; h.Fade = Cfg.FadeTurns; h.Steadied = false; h.Ap = 0; LoseHold(h); if (h.Carrying != null) PutDown(h);
            Emit(Ev.Down, h.Id, to: h.Cell, text: how);
            Radio(h.Id, "Man down. I'm down.", $"{h.Name} is down. Reach them within {Cfg.FadeTurns} turns: a medical bag gets them up, steadying stops the fading, carrying them keeps them alive.", true);
        }

        void Neutralize(Hunter by, string text)
        {
            var e = Entity; if (e.Neutralized) return; KnowBound(by); Noted(Tie.Broke, by); LetGo(by, "Its grip goes slack."); EndStruggle(by, null); Did(DeedKind.Neutralized, by); e.Neutralized = true; e.Hostile = false; e.Manifest = 0; e.Breath = Breath.Calm; Fee = 400; pendingStrike = false;
            foreach (var h in Hunters) h.Ready = null;
            Emit(Ev.Neutralized, (int)e.Kind, to: e.Cell, other: by?.Id ?? -1, text: text, seen: true);
            var f = Identified != e.Kind ? Conclude($"{e.Def.Name} neutralised", by, Catalog.Bit(e.Kind), "What ended it shows what it was.", Layout.NameOf(e.Cell), how: "Proved") : null;
            Log($"{e.Def.Name} neutralised", text, e.Cell, true, finding: f);
            Radio(by?.Id ?? -1, "It's done. It's done.", $"{text} Bring everyone back to the van, or close the case from here. Nobody fades now.", true);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// The art of the hunt (M003): werewolf and vampire fights. A countermeasure only ends it while enough openings are on at once; any other
    /// hit wounds it and it breaks away. After each of its turns the entity settles on a plan, and the team is told, so it can answer.
    /// </summary>
    public sealed partial class Mission
    {
        bool acting, slipping, worldTurn; readonly HashSet<int> cracked = new();

        /// <summary>Does this entity hunt: lie in wait, break away and drag people off? The other three keep their own ways of moving.</summary>
        public bool Hunts => Entity.Kind is EntityKind.Werewolf or EntityKind.Vampire;
        /// <summary>Whom it means to go for next, or null.</summary>
        public Hunter Prey => Entity.Hostile && Entity.Prey >= 0 ? Hunters[Entity.Prey] : null;
        bool Alone(Hunter h) => !Active.Any(x => x != h && x.Cell.Flat(h.Cell) <= 3 && x.Cell.L == h.Cell.L);

        // ---- openings ------------------------------------------------------------------------------------------

        /// <summary>Everything that can make it vulnerable, and whether it does right now. Each one is something the team brings about.</summary>
        public List<Opening> Openings(bool reaction = false, Hunter who = null)
        {
            var e = Entity; var l = new List<Opening>();
            foreach (var s in AllStatus)
            {   // whoever has its attention gets no opening out of it, and what the team did in its own turn is no longer one while the entity moves
                if (s == Status.Staggered && e.Kind is EntityKind.Possession or EntityKind.Ghost or EntityKind.Shadow) continue; l.Add(new Opening(s.ToString(), e.Is(s) && !(acting && e.Until(s) == 1) && (s != Status.Distracted || who == null || who.Id != e.Prey), Catalog.StatusHelp(s), s));
            }
            foreach (var (name, how) in OwnOpenings(e.Kind, Cfg)) if (name != CaughtComing) l.Add(new Opening(name, name switch
            {
                "Overextended" => e.Lunged, "Cornered" => Cornered, "Silver in it" or "Staked once" or "Half set" or "Out of tune" or "Scorched" => e.Marked, "Its own face" => !e.Masked && e.Hostile, "Out of breath" => e.Breath == Breath.Spent, "In a beam" => torchLight[e.Cell.L, e.Cell.X, e.Cell.Z] > 0, "Nowhere dark" => NowhereDark, "Cut off" => e.CoffinSealed, "In lamplight" => Map.LampLight(e.Cell) == Light3.Lit,
                "Crowded" => Active.Count(h => !h.Hidden && Map.Touching(h.Cell, e.Cell)) >= 2, _ => e.Manifest > 0 && e.Strength == 2,
            }, how));
            if (reaction && Hunts && e.Run >= 2) l.Add(new Opening(CaughtComing, true, "A shot held ready takes it as it attacks."));
            return l;
        }
        const string CaughtComing = "Caught coming in";
        /// <summary>The openings that belong to one entity and how each comes about. The fight, the lessons and the compendium all read them here.</summary>
        public static (string name, string how)[] OwnOpenings(EntityKind k, MissionConfig cfg) => k switch
        {
            EntityKind.Werewolf => new[] { ("Overextended", "Right after it has attacked, or slammed into a braced door. Lasts until your turn ends."), ("Cornered", "Every way out of the room is shut or guarded. It cannot flee, and it hits for two."), ("Silver in it", $"One silver hit. Closes if it circles undisturbed for {cfg.WoundCloses} turns."), (CaughtComing, "A shot held ready takes it as it attacks.") },
            EntityKind.Vampire => new[] { ("Cut off", "Seal its coffin. It can no longer flit or turn to mist."), ("In lamplight", "It stands in the light of a lamp. Flashlights are not enough."), ("Crowded", "Two investigators stand right beside it."), ("Staked once", "One stake hit. Closes if it feeds on someone alone."), (CaughtComing, "A shot held ready takes it as it attacks.") },
            EntityKind.Ghost => new[] { ("Full manifestation", "It shows itself completely, as it does when it rages.") },
            EntityKind.Shapeshifter => new[] { ("Its own face", $"{cfg.OtherOpenings} openings at once force it out of the face it is wearing. It keeps its own until it gets out of everybody's sight."), ("Cornered", "Every way out of the room is shut or guarded. It cannot slip away for a new face."), ("Half set", "One hit with the stabiliser. Gone with the next face it takes.") },
            EntityKind.Banshee => new[] { ("Out of breath", "Right after she has cried, or once her breath is broken. Lasts until she moves again."), ("Out of tune", "One answer from the phase recorder. Gone when she next cries to the end.") },
            EntityKind.Shadow => new[] { ("In a beam", "A flashlight is on it. Any flashlight, from any side."), ("In lamplight", "A lamp lights the place where it stands."), ("Nowhere dark", "No unlit ground within 3 m for it to go to."), ("Scorched", $"One arc has caught it. Mends after {cfg.WoundCloses} turns unseen in the dark.") }, _ => System.Array.Empty<(string, string)>(),
        };
        public int OpeningsNeeded => NeededFor(Entity.Kind);
        /// <summary>Fewer hands make fewer openings: two investigators need one less against a werewolf. Counted by who came, not by who is left.</summary>
        public int NeededFor(EntityKind k) => k switch { EntityKind.Vampire => Cfg.VampireOpenings, EntityKind.Werewolf => Hunters.Count <= 2 ? Cfg.WolfOpeningsPair : Cfg.WolfOpenings, EntityKind.Shapeshifter when Entity.Kind == k && Entity.Masked => Cfg.OtherOpenings, EntityKind.Shapeshifter or EntityKind.Banshee or EntityKind.Shadow => Hunters.Count <= 2 ? Cfg.ThingOpeningsPair : Cfg.ThingOpenings, _ => Cfg.OtherOpenings };
        public int OpeningCount(bool reaction = false, Hunter who = null) => Openings(reaction, who).Count(o => o.On);
        /// <summary>Enough openings at once: the moment for the definitive countermeasure.</summary>
        public bool Exposed => !Entity.Neutralized && EntityBody && OpeningCount() >= OpeningsNeeded;
        string OpeningNote(bool reaction, Hunter who)
        {
            var on = Openings(reaction, who).Where(o => o.On).Select(o => o.Name.ToLowerInvariant()).ToList(); string have = on.Count == 0 ? "No opening" : $"Openings: {string.Join(", ", on)}";
            return on.Count >= OpeningsNeeded ? have : $"{have}. A hit wounds it and drives it off; it takes {OpeningsNeeded} openings at once to finish it";
        }

        /// <summary>No way out of the room it is in: exits are closed doors, or an investigator stands beside them.</summary>
        public bool Cornered
        {
            get
            {
                var start = Entity.Cell; if (Map.Outdoors(start)) return false; char room = Map.RoomOf(start); var seen = new HashSet<Cell> { start }; var todo = new Queue<Cell>(); todo.Enqueue(start);
                bool Held(Cell c) { foreach (var h in Hunters) if (h.Active && !h.Hidden && h.Cell.L == c.L && h.Cell.Flat(c) <= 1.5f) return true; return false; }
                while (todo.Count > 0)
                {
                    var c = todo.Dequeue(); if (c != start && Map.RoomOf(c) != room) return false;
                    if (TacticalMap.StairLink(c) is { } s && !Held(s)) return false;
                    for (int i = 0; i < 4; i++) { var n = c.Step(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0); if (TacticalMap.In(n) && Map.Walkable(n) && Map.Touching(c, n) && !Held(n) && seen.Add(n)) todo.Enqueue(n); }
                }
                return true;
            }
        }

        // ---- plans ---------------------------------------------------------------------------------------------

        /// <summary>What the team can tell about its next move, in one line.</summary>
        public string PlanLine
        {
            get
            {
                var e = Entity; if (!e.Hostile || e.Neutralized || Level == Difficulty.Expert && Captive == null && Struggler == null) return null; var p = Prey;
                if (Struggler is { } grip) return $"It is fighting {grip.Name}, who cannot hold it past this turn. Pull {grip.Name} clear, or shake it, hold it or wound it.";
                if (Captive is { } held) return $"It has {held.Name}. {RescueLine}";
                if (Uncanny) return ThingPlan; if (CalledTo is { } sent) return $"{sent.Name}'s name has been read out, and the wire is humming. On its next turn it will stand a few steps from {sent.Name}. Interrupt the reading, or stop it, and it stays where it is."; if (Called) return "The wire round its wrists is humming. On its next turn it will be standing beside what holds it, unless something stops it.";
                if (e.Is(Status.Disrupted)) return "Its next attack is broken off. It will not reach anyone this turn.";
                if (CannotAct) return "It is on the ground. It gets up instead of attacking.";
                if (e.Is(Status.Restrained) && e.Kind is EntityKind.Werewolf or EntityKind.Vampire or EntityKind.Revenant or EntityKind.Shapeshifter or EntityKind.Shadow) return "It is held where it stands. It can only strike someone right beside it.";
                if (!Hunts && p != null) return e.Kind switch
                {
                    EntityKind.Possession => $"The host is turning to {p.Name}. Whatever is loose in the room will follow.",
                    EntityKind.Revenant when Principal is { Named: >= 0 } => $"{p.Name}'s name has been read out, and it is walking towards {p.Name}. Interrupt the reading and it turns away.",
                    EntityKind.Revenant when Clerk && BoundKnown => $"It is walking towards {p.Name}, who is nearest to what holds it here.",
                    EntityKind.Revenant => $"It is walking towards {p.Name}, and it will not stop.",
                    _ => $"The air is gathering around {p.Name}. It will show itself there and throw what it finds.",
                }; if (!Hunts) return "It is looking for somebody.";
                return e.Plan switch
                {
                    Plan.Attack when p != null => e.Baited ? $"{p.Name} has its attention. It is coming for {p.Name}." : $"It means to take {p.Name}{(Alone(p) ? ", who is alone" : "")}.",
                    Plan.Snuff => "It means to put out the lamps and slip away.",
                    Plan.Stalk when e.Kind == EntityKind.Vampire => "It is drawing back into the dark. You have a moment: regroup, light the lamps, or get out.",
                    _ => "It is circling in the dark. Close up, shut doors, or draw it in.",
                };
            }
        }
        void Announce() => Emit(Ev.Plan, (int)Entity.Plan, to: Prey?.Cell ?? Entity.Cell, other: Entity.Prey, text: PlanLine);

        /// <summary>The nearest, with a strong taste for anyone alone or badly hurt. Someone hidden is safe.</summary>
        Hunter ChoosePrey() => Clerk ? ClerkPrey() : Grafted && Grudge() is { } hand ? hand : Active.Where(h => !h.Hidden).OrderBy(h => h.Cell.Dist(Entity.Cell) - (Alone(h) ? 6 : 0) - (h.Hp == 1 ? 3 : 0) - (Wants(Aim.Protect) && Guest is { Here: true } g && g.Cell.Dist(h.Cell) <= 3 ? 4 : 0)).FirstOrDefault();

        void PlanNext()
        {
            var e = Entity; if (!e.Hostile || e.Neutralized || Over) return; if (Captive != null) { e.Plan = Plan.Drag; e.Prey = e.Captive; Announce(); return; }
            if (Struggler != null) { e.Plan = Plan.Attack; e.Prey = e.Grip; Announce(); return; }
            var was = e.Plan; e.Drop(Status.Distracted); e.Prey = ChoosePrey()?.Id ?? -1;
            HearCall(); if (Uncanny) { PlanThing(was); Announce(); return; } if (e.Prey < 0) e.Plan = Plan.Stalk; else if (!Hunts) e.Plan = Plan.Attack;
            else if (e.Kind == EntityKind.Werewolf) e.Plan = was == Plan.Attack && !e.Broken && !Cornered && Active.Any(h => h.Find(ItemKind.SilverRevolver) is { Charges: > 0 } && h.Cell.Dist(e.Cell) < 8) ? Plan.Stalk : Plan.Attack;
            else e.Plan = was != Plan.Snuff && (Map.LampLight(e.Cell) == Light3.Lit || Active.Count(h => h.Cell.L == e.Cell.L && h.Cell.Flat(e.Cell) <= 3) >= 2) ? Plan.Snuff : Plan.Attack;
            Announce();
        }

        /// <summary>Its prey, or whoever stands in the only way to them: holding the stairs means taking the hit.</summary>
        Hunter Quarry()
        {
            var t = Prey is { Active: true, Hidden: false } p ? p : Target(false); if (t == null || Map.Touching(Entity.Cell, t.Cell)) return t;
            Hunter At(Cell c) => Hunters.FirstOrDefault(h => h.Active && !h.Hidden && h.Cell == c);
            if (Map.Reach(Entity.Cell, 80, c => At(c) != null ? float.PositiveInfinity : 0).Cost.Keys.Any(c => Map.Touching(c, t.Cell))) return t;
            foreach (var c in Map.Reach(Entity.Cell, 80).PathTo(t.Cell)) if (At(c) is { } inTheWay) return inTheWay;
            return t;
        }

        void WolfTurn()
        {
            var e = Entity; if (Captive != null) { HoldTurn(); return; } if (Struggler != null) { Resume("claws"); return; } if (Stopped("claws")) return; var t = Quarry(); var gun = e.Plan == Plan.Attack && e.Marked && !e.Baited && !Cornered ? Active.FirstOrDefault(h => h.Ready == ItemKind.SilverRevolver && h.Cell.Dist(e.Cell) < 14) : null;
            if ((e.Plan == Plan.Stalk || t == null || gun != null) && Slip(Cfg.StalkSpeed * Slowed))
            {
                e.Plan = Plan.Stalk; if (gun != null) Radio(-1, null, $"It knows what {gun.Name} is holding, and it will not come to it. Draw it in, or lower the gun.");
                if (e.Marked && !Grafted && ++e.Circled >= Cfg.WoundCloses) { e.Marked = false; e.Circled = 0; Radio(-1, null, "Left alone this long, the silver has worked its way out. The wound has closed.", true); }
                Hear("claws on the boards"); return;
            }
            e.Circled = 0; if (t == null) return;
            float speed = (Cfg.WolfSpeed + e.Fed * Cfg.FedSpeed) * Slowed; if (SlamDoor(t, speed)) return;
            Approach(t, speed); if (StillOn(t)) Strike(t, "claws");
        }

        float Slowed => Entity.Blinded ? Cfg.BlindSlow : 1;
        /// <summary>Its turn when a tool has broken off its attack, or holds it where it stands. False when nothing does.</summary>
        bool Stopped(string verb)
        {
            var e = Entity;
            if (e.Is(Status.Disrupted)) { bool away = !e.Is(Status.Restrained) && Hunts && Slip(Cfg.StalkSpeed * .5f); Emit(Ev.Message, -1, to: e.Cell, text: away ? "It breaks off and draws back." : "It stands there and shudders, and does nothing."); return true; }
            if (!e.Is(Status.Restrained)) return false; var t = Prey is { Active: true, Hidden: false } p && Map.Touching(e.Cell, p.Cell) ? p : Active.Where(h => !h.Hidden && Map.Touching(e.Cell, h.Cell)).OrderBy(h => h.Hp).FirstOrDefault();
            if (t == null) Emit(Ev.Message, -1, to: e.Cell, text: "It tears at the line and cannot reach anyone."); else if (StillOn(t)) Strike(t, verb); return true;
        }

        void VampireTurn()
        {
            var e = Entity; if (Captive != null) { HoldTurn(); return; } if (Struggler != null) { Resume("bites"); return; } if (Stopped("bites")) return; if (e.Plan == Plan.Stalk && Vanish()) return; var t = Quarry(); float walk = (Cfg.VampireWalk + e.Fed * Cfg.FedSpeed) * Slowed;
            if (e.Plan == Plan.Snuff)
            {
                bool dark = PutOutLamps("It has put the lamps out."); if (Vanish() || dark) return;
            }
            if (t == null) return;
            if (!Map.Touching(e.Cell, t.Cell) && !e.CoffinSealed && t.Cell.L == e.Cell.L && t.Cell.Flat(e.Cell) <= Cfg.VampireBlink * Slowed + 1.5f)
            {
                var to = Nearest(t.Cell, c => !Occupied(c) && Map.Touching(c, t.Cell));
                if (Map.Touching(to, t.Cell)) { Blink(to); e.Run = 9; Reactions(); if (e.Neutralized || e.Broken || CannotAct) return; }
            }
            if (SlamDoor(t, walk)) return;
            Approach(t, walk); if (StillOn(t)) { bool alone = Alone(t); Strike(t, "bites"); if (alone && e.Marked && Struggler == null) { e.Marked = false; Radio(-1, null, $"It fed on {t.Name}, and the stake wound has closed. Nobody should face it alone.", true); } }
            if (e.Broken || e.Neutralized || Captive != null || Struggler != null || e.Blinded || CannotAct) return;
            var mark = Active.Where(h => h != t && !h.Hidden && h.Cell.Flat(e.Cell) < 9 && Map.Sight(h.Cell, e.Cell)).OrderBy(h => h.Cell.Flat(e.Cell)).FirstOrDefault(); if (mark == null) return;
            bool backed = mark.Guard || Active.Any(x => x != mark && x.Cell.Flat(mark.Cell) <= 2.1f && x.Cell.L == mark.Cell.L);
            if (backed) Emit(Ev.Message, mark.Id, text: $"{mark.Name} shakes off its stare; {(mark.Guard ? "braced, and looking at its hands" : "someone is at their shoulder")}.");
            else { mark.Entranced = 1; Emit(Ev.Entrance, mark.Id, e.Cell, mark.Cell); Radio(mark.Id, "Can't... think.", $"{mark.Name} meets its eyes and loses the thread: one action point fewer next turn. Investigators standing together resist it."); }
        }

        /// <summary>The two nearest lamps go out. The team can switch them on again.</summary>
        bool PutOutLamps(string how, int most = 2)
        {
            var e = Entity; var lamps = Map.Lamps.Where(p => p.Shines && p.Cell.L == e.Cell.L && p.Cell.Flat(e.Cell) < 9).OrderBy(p => p.Cell.Flat(e.Cell)).Take(most).ToList(); if (lamps.Count == 0) return false;
            foreach (var p in lamps) { p.On = false; Emit(Ev.Lamp, p.Id, to: p.Cell, other: -1); }
            Map.RelightLamps(); Radio(-1, null, $"{how} The switches still work, and lamplight is an opening."); return true;
        }

        /// <summary>Next to its quarry, and still there after everyone holding a shot has taken it.</summary>
        bool StillOn(Hunter t)
        {
            var e = Entity; if (e.Neutralized || e.Broken || Over || e.Captive >= 0 || !t.Active || !Map.Touching(e.Cell, t.Cell)) return false;
            Reactions(); return !e.Neutralized && !e.Broken && !Over && !CannotAct && t.Active;
        }

        // ---- breaking away ---------------------------------------------------------------------------------------

        /// <summary>Wounded but not finished: it gets out of sight, unless the team has left it nowhere to go.</summary>
        void BreakAway()
        {
            var e = Entity; LetGo(null, "The hit makes it drop what it was holding."); EndStruggle(null, "The hit drives it off."); e.Broken = true; e.Lunged = false; e.Circled = 0;
            bool away = !e.Is(Status.Restrained) && (e.Kind == EntityKind.Vampire ? Vanish() : !Cornered && Slip(e.Kind == EntityKind.Werewolf ? Cfg.StalkSpeed : Cfg.StalkSpeed * .7f)); if (away) foreach (var s in AllStatus) if (e.Is(s)) { e.Drop(s); Emit(Ev.Status, (int)s, to: e.Cell, value: 0); }   // out of sight, it shakes everything off
            if (!away) { e.Broken = false; Radio(-1, null, "It has nowhere to go, and it knows. Finish it.", true); }
            if (acting) return;
            e.Plan = away && e.Kind is EntityKind.Werewolf or EntityKind.Shapeshifter ? Plan.Stalk : Plan.Attack; e.Prey = ChoosePrey()?.Id ?? -1; e.Drop(Status.Distracted); Announce();
        }

        /// <summary>A spot nobody can see, a few metres from everyone, dark if possible.</summary>
        Cell? Lurk(float range)
        {
            var e = Entity; var f = Map.Reach(e.Cell, range, Barred); Cell? best = null; float bs = float.MinValue;
            foreach (var c in f.Cost.Keys)
            {
                if (c == e.Cell || TacticalMap.IsStair(c) || Occupied(c) || AnyoneSees(c)) continue; float near = 99; foreach (var h in Active) near = Mathf.Min(near, h.Cell.Dist(c)); if (near < 4) continue;
                float s = -Mathf.Abs(near - 8) - (LightAt(c) == Light3.Dark ? 0 : 3); if (s > bs) { bs = s; best = c; }
            }
            return best;
        }
        /// <summary>Where it cannot go: over anybody, and for a shadow through lamplight.</summary>
        float Barred(Cell c) => Hunters.Any(h => h.Present && h.CarriedBy == null && h.Cell == c) || Entity.Kind == EntityKind.Shadow && Map.LampLight(c) == Light3.Lit ? float.PositiveInfinity : 0;
        bool Slip(float range)
        {
            if (Lurk(range) is not { } to) return false; slipping = true;
            foreach (var c in Map.Reach(Entity.Cell, range, Barred).PathTo(to)) StepEntity(c);
            slipping = false; return true;
        }
        /// <summary>Mist, back to its coffin or into the dark. Cut off from its earth it has to walk like anyone.</summary>
        bool Vanish()
        {
            var e = Entity; if (e.CoffinSealed || e.Is(Status.Disrupted)) return Slip(Cfg.VampireWalk + 3);
            Cell? to = null; if (e.Coffin != null) { var c = Nearest(e.Coffin.Cell, x => !Occupied(x)); if (!AnyoneSees(c) && c.Dist(e.Cell) > 4) to = c; }
            to ??= Lurk(Cfg.StalkSpeed); if (to is not { } at) return false; Blink(at); return true;
        }
        void Blink(Cell to) { var e = Entity; var from = e.Cell; e.Cell = to; Emit(Ev.EntityBlink, (int)e.Kind, from, to, seen: AnyoneSees(to) || AnyoneSees(from)); NoticeEntity(); }
        void Hear(string what)
        {
            var by = Active.OrderBy(h => h.Cell.Dist(Entity.Cell)).FirstOrDefault(); if (by == null || EntityVisible || by.Cell.Dist(Entity.Cell) > 14) return;
            Emit(Ev.Message, by.Id, by.Cell, Entity.Cell, text: $"{by.Name} hears {what}: the {Layout.NameOf(Entity.Cell)}.");
        }

        /// <summary>
        /// Its quickest way to its prey is a door someone is bracing: it goes for the door and that is its attack. The door holds once and leaves it
        /// off balance; a cracked door gives way and hurts whoever is behind it. With another way round in reach it takes that instead.
        /// </summary>
        bool SlamDoor(Hunter t, float speed)
        {
            var e = Entity; if (Map.Touching(e.Cell, t.Cell) || !Hunters.Any(h => h.Active && h.Braced != null)) return false;
            bool Stands(Cell c) => Hunters.Any(h => h.Present && h.CarriedBy == null && h.Cell == c);
            var round = Map.Reach(e.Cell, speed, c => Stands(c) ? float.PositiveInfinity : 0);
            foreach (var kv in round.Cost)
            {
                if (!Map.Touching(kv.Key, t.Cell)) continue; float cost = kv.Value; var at = e.Cell;
                if (e.Kind == EntityKind.Werewolf) foreach (var c in round.PathTo(kv.Key)) { if (Map.DoorBetween(at, c) is { Open: false }) cost += Cfg.DoorSmash; at = c; }
                if (cost <= speed + .01f) return false;
            }
            var f = Map.Reach(e.Cell, 80); var way = new List<Cell>(); var from = e.Cell;
            foreach (var c in f.PathTo(t.Cell))
            {
                if (Map.DoorBetween(from, c) is { Open: false } d && Hunters.FirstOrDefault(h => h.Active && h.Braced == d) is { } by)
                {
                    foreach (var w in way) { StepEntity(w); if (Halted) return true; }
                    by.Braced = null; e.Lunged = true;
                    if (cracked.Add(d.Id)) { Emit(Ev.DoorBreak, d.Id, from, c, 1, other: by.Id, text: $"Something slams into the {d.Name}. {by.Name} holds it. It will not hold twice."); return true; }
                    Emit(Ev.DoorBreak, d.Id, from, c, text: $"The {d.Name} gives way."); SetDoor(d, true, -1); Wound(by, 1, $"The {d.Name} comes in on {by.Name}."); return true;
                }
                if (f.Cost[c] > speed + .01f || Stands(c)) return false; way.Add(c); from = c;
            }
            return false;
        }

        // ---- what the team can do about it -------------------------------------------------------------------------

        void HuntOptions(Hunter h, Adder add)
        {
            var e = Entity; if (e.Neutralized) return;
            RescueOptions(h, add);
            if (e.Hostile)
            {
                if (e.Kind == EntityKind.Werewolf)
                    add("blind", "Blind it with the light", Cfg.BlindAp, () => { h.Facing = Mathf.Repeat(Mathf.Atan2(e.Cell.X - h.Cell.X, e.Cell.Z - h.Cell.Z) * Mathf.Rad2Deg, 360); Emit(Ev.Blind, h.Id, h.Cell, e.Cell, text: $"{h.Name} puts the light in its eyes."); Put(Status.Disoriented, h); Announce(); },
                        Resists(Status.Disoriented) is { } no ? no : !h.Torch ? "Needs a working flashlight, switched on." : !EntityVisible || !Map.Sight(h.Cell, e.Cell) ? "There has to be a clear line to it." : h.Cell.Dist(e.Cell) > Cfg.BlindRange ? $"Within {Cfg.BlindRange:0} m; it is {h.Cell.Dist(e.Cell):0} m away." : null,
                        Captive != null ? $"Loosens its grip: whoever is beside it can pull {Captive.Name} free. Also an opening." : $"Its eyes shine in the dark, and the beam hurts them. {Catalog.Against(ItemKind.FlashGun, e.Kind)} {OpensFor(h, 1)}", rank: 1);
                add("draw", "Draw it in", Cfg.DrawAp, () => { e.Prey = h.Id; e.Plan = Plan.Attack; Emit(Ev.Draw, h.Id, h.Cell, e.Cell, text: $"{h.Name}: \"Here! Over here!\""); Put(Status.Distracted, h); Announce(); },
                    Captive != null ? "It has what it came for. It will not be drawn off." : Struggler != null ? $"It has its hands full with {Struggler.Name}. Pull {Struggler.Name} clear first." : e.Baited && e.Prey == h.Id ? $"It is already coming for {h.Name}." : !e.Baited && Resists(Status.Distracted) is { } busy ? busy : h.Cell.Dist(e.Cell) > Cfg.DrawRange ? "Too far away to hear." : null,
                    (Hunts ? $"It drops what it was doing and comes for {h.Name} next, even into a raised gun. " : $"It turns on {h.Name} next, and leaves the others alone. ") + $"Distracted, it cannot dodge the others' tools. An opening for everyone but {h.Name}.", rank: 1);
            }
            if (Hunts) foreach (var d in Map.Doors)
            {
                if (d.Open || d.Garage || d.Nailed || d.A != h.Cell && d.B != h.Cell) continue; var dd = d;
                add("brace:" + d.Id, $"Brace the {d.Name}", Cfg.BraceAp, () => { h.Braced = dd; h.Ready = null; h.Guard = false; Emit(Ev.Brace, h.Id, h.Cell, dd.A == h.Cell ? dd.B : dd.A, text: $"{h.Name} puts a shoulder to the {dd.Name}."); },
                    !e.Hostile ? "Nothing is trying to get in." : h.Braced == d ? "Already braced." : null, cracked.Contains(d.Id) ? "It is cracked. It will not hold again, and whoever is behind it gets hurt." : "If it comes this way, the door takes its attack and leaves it overextended. Holds once.", rank: 2);
            }
        }
    }
}

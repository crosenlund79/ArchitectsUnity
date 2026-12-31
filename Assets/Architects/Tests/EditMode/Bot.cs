using System;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Tests
{
    /// <summary>A plain but competent player that uses only what the game shows it: smoke test for every encounter and a rough balance gauge.</summary>
    sealed class Bot
    {
        readonly Mission m; public int Actions, Wounds, Downs, Shots, Seized, Freed, Rounds, Tools; public bool UseTools = true; readonly System.Collections.Generic.List<Cell> rooms = new(); readonly System.Collections.Generic.HashSet<Cell> visited = new(); readonly System.Collections.Generic.Dictionary<int, Cell> claimed = new();
        public Bot(Mission m) => this.m = m;

        public void Play(int maxTurns)
        {
            if (!m.Arrived) m.Arrive();
            while (!m.Over && m.Turn <= maxTurns)
            {
                if (m.Entity.Hostile) Rounds++;
                foreach (var h in m.Hunters.OrderBy(x => m.Entity.Hostile && x.Find(m.Entity.Def.Tool) != null ? 1 : 0).ToList()) for (int guard = 0; guard < 14 && h.Active && !m.Over; guard++) if (!Act(h)) break;
                Count(); if (!m.Over) m.EndTurn(); Count();
            }
        }
        void Count() { foreach (var e in m.Drain()) { if (e.Type == Ev.Damage) Wounds++; if (e.Type == Ev.Down) Downs++; if (e.Type == Ev.Seize) Seized++; if (e.Type == Ev.Freed) Freed++; if (e.Type == Ev.Use) { Shots++; if (Catalog.IsField((ItemKind)e.Other)) Tools++; } if (e.Type == Ev.Message && e.Text != null && e.Text.Contains(" hears ")) last = e.To; } }
        Cell? last;
        bool Do(Hunter h, Func<Interaction, bool> pick) { var o = m.Options(h).FirstOrDefault(i => i.Ok && pick(i)); if (o == null) return false; o.Do(); Actions++; return true; }

        /// <summary>Moves toward a spot until within <paramref name="within"/> metres with a clear view of it. False when already there or stuck.</summary>
        bool Go(Hunter h, Cell c, float within = 0)
        {
            bool There(Cell at) => at.L == c.L && (within > 0 ? at.Flat(c) <= within && m.Map.Sight(at, c) : at.Flat(c) < (m.Map.Walkable(c) ? 1.6f : 2.3f) && m.Map.Sight(at, c));
            if (There(h.Cell) || h.Ap == 0) return false; var far = m.Map.Reach(h.Cell, 120); Cell? goal = null; float bd = 1e9f;
            foreach (var kv in far.Cost) { if (!There(kv.Key) || m.Occupied(kv.Key, h)) continue; if (kv.Value < bd) { bd = kv.Value; goal = kv.Key; } }
            if (goal == null) return false; var reach = m.ReachOf(h); var stop = far.PathTo(goal.Value).LastOrDefault(x => reach.Cost.ContainsKey(x) && !m.Occupied(x, h));
            return stop != default && stop != h.Cell && m.Move(h, stop);
        }
        void Face(Hunter h, Cell c) { if (c != h.Cell) m.Face(h, UnityEngine.Mathf.Atan2(c.X - h.Cell.X, c.Z - h.Cell.Z) * 57.3f); }

        public bool Act(Hunter h)
        {
            var e = m.Entity; if (!m.Arrived) { m.Arrive(); return true; }
            if (e.Neutralized) return Do(h, i => i.Key == "close");
            if (m.Struggler is { } held) return h != held && Intervene(h);
            if (m.Captive != null) return Rescue(h);
            if (m.Primary != Aim.Neutralize && m.Primary != Aim.Anchor) return Assigned(h);
            if (m.Hunts && e.Hostile && h.Hp == 1 && m.Active.Count() == 1) return Do(h, i => i.Key == "leave") || Go(h, Layout.Starts[h.Id % Layout.Starts.Length]);   // the last one standing gets out
            if (Recover(h)) return true;
            if (Do(h, i => i.Key.StartsWith("heal:") && i.Label.StartsWith("Revive")) || Do(h, i => i.Key.StartsWith("steady:") && h.Find(ItemKind.MedicalBag) is not { Charges: > 0 })) return true;
            var down = m.Hunters.FirstOrDefault(o => o.State == Condition.Down && !o.Steadied && o.CarriedBy == null); if (down != null && (h.Find(ItemKind.MedicalBag) is { Charges: > 0 } || down.Fade <= 2) && Go(h, down.Cell)) return true;
            if (h.Hp == 1 && Do(h, i => i.Key == "heal:" + h.Id)) return true;
            var tool = e.Def.Tool; bool armed = m.Identified == e.Kind && h.Find(tool) != null || e.Hostile && h.Find(tool) != null;
            return e.Hostile ? Fight(h, armed) : m.Identified == e.Kind ? Prepare(h, armed) : Investigate(h);
        }

        /// <summary>Somebody is holding it off alone: whatever breaks that up, nearest first.</summary>
        bool Intervene(Hunter h) { if (m.EntityBody) Face(h, m.Entity.Cell); return Do(h, i => i.Key == "pull") || Tool(h) || Do(h, i => i.Key == "blind") || !m.Map.Touching(h.Cell, m.Entity.Cell) && Beside(h, m.Entity.Cell); }

        /// <summary>Nights with something else to do than win: do it, and get out.</summary>
        bool Assigned(Hunter h)
        {
            bool done = m.Primary switch { Aim.Recon => m.Useful || m.Entity.Hostile, Aim.Survive => true, Aim.Recover => m.Relic.Safe || m.Relic.By >= 0, _ => m.Guest.Safe || m.Guest.Lost || m.Guest.With >= 0 };
            if (done || m.Turn > 35) return Do(h, i => i.Key == "leave") || Exit(h);
            if (m.Principal is { Met: true, Gone: false } p && p.Asked.Count < 3 && p.Left > 2) { if (Do(h, i => i.Key.StartsWith("ask:"))) return true; if (!p.Hushed && m.Active.Where(x => x.Id != p.By).OrderBy(x => x.Cell.Dist(p.Cell)).FirstOrDefault() == h) return Go(h, p.Cell, 2.5f); if (m.EntityVisible && Tool(h)) return true; if (h.Cell.Dist(p.Cell) < 4) return false; }
            if (m.Primary == Aim.Recon) { if (!h.Quiet && Do(h, i => i.Key == "sneak")) return true; return Investigate(h, false); }
            if (Do(h, i => i.Key is "lead" or "relic")) return true; Cell? at = m.Guest is { Met: true } g ? g.Cell : m.Relic is { Seen: true } r ? r.Cell : null; if (at is { } c && m.Active.OrderBy(x => x.Cell.Dist(c)).First() == h) return Go(h, c);
            if (m.Guest is { Met: false } lost && h.Id % 2 == 0 && m.Turn > 3 && Go(h, lost.Cell)) return true;   // the assignment names the rooms
            return m.Entity.Hostile && Away(h) || Investigate(h, true);
        }
        bool Exit(Hunter h)
        {
            if (h.Ap == 0) return false; var far = m.Map.Reach(h.Cell, 400); Cell? goal = null; float bd = 1e9f; foreach (var kv in far.Cost) if (kv.Value < bd && m.CanLeaveAt(kv.Key) && !m.Occupied(kv.Key, h)) { bd = kv.Value; goal = kv.Key; } if (goal == null) return false;
            var reach = m.ReachOf(h); var stop = far.PathTo(goal.Value).LastOrDefault(x => reach.Cost.ContainsKey(x) && !m.Occupied(x, h)); return stop != default && stop != h.Cell && m.Move(h, stop);
        }

        /// <summary>The countermeasure is lying about, or on somebody who is down: whoever is nearest fetches it.</summary>
        bool Recover(Hunter h)
        {
            var k = m.Entity.Def.Tool; if (m.Identified != m.Entity.Kind || m.Active.Any(x => x.Find(k) is { Charges: not 0 })) return false; Cell? at = m.Piles.FirstOrDefault(p => p.Gear.Any(g => g.Kind == k && g.Charges != 0))?.Cell ?? m.Hunters.FirstOrDefault(x => x.State == Condition.Down && x.Find(k) is { Charges: not 0 })?.Cell;
            if (at is not { } c || m.Active.OrderBy(x => x.Cell.Dist(c)).First() != h) return false; if (h.Load >= h.Who.Capacity) Do(h, i => i.Key.StartsWith("drop:") && !i.Key.StartsWith("drop:-")); string name = Catalog.Spec(k).Name.ToLowerInvariant();
            return Do(h, i => (i.Key.StartsWith("pick:") || i.Key.StartsWith("take:")) && i.Label.Contains(name)) || Go(h, c);
        }
        /// <summary>A field tool that would take hold of it now, cheapest first.</summary>
        bool Tool(Hunter h, bool hard = true)
        {
            if (!UseTools) return false; foreach (var k in new[] { ItemKind.FlashGun, ItemKind.ServiceRevolver, ItemKind.BindingLine, ItemKind.Resonator, ItemKind.Flashbang, ItemKind.DisruptionCharge }) if ((hard || k is ItemKind.FlashGun or ItemKind.ServiceRevolver) && h.Find(k) is { } g && (k != ItemKind.Flashbang || m.BlastAt(h, m.Entity.Cell) is { Entity: true, Caught: { Count: 0 }, Why: null }) && Do(h, i => i.Key == "use:" + g.Item.Id)) return true; return false;
        }

        /// <summary>Someone has been taken: everyone drops what they were doing.</summary>
        bool Rescue(Hunter h)
        {
            var e = m.Entity; bool beside = m.Map.Touching(h.Cell, e.Cell); if (m.EntityBody) Face(h, e.Cell); if (Do(h, i => i.Key == "pull") || Do(h, i => i.Key.StartsWith("use:") && i.Label.StartsWith("Disruption")) || Do(h, i => Own(h, i, "use:") && i.Odds.Count > 0 && i.Odds[0].p >= .45f)) return true;
            if (!e.Shaken && (Held(h, ItemKind.BindingLine) || Held(h, ItemKind.Resonator))) return true;   // stops it where it is, from a distance
            if (!beside && (h.Ap == 3 || e.Shaken) && Beside(h, e.Cell)) return true; if (!e.Shaken && Tool(h)) return true;
            if (e.Kind == EntityKind.Werewolf ? !e.Blinded && h.Ap != 2 && Do(h, i => i.Key == "blind") : Do(h, i => i.Key.StartsWith("lamp:") && i.Label.StartsWith("Switch on"))) return true;
            return !beside && Beside(h, e.Cell);
        }
        bool Held(Hunter h, ItemKind k) => UseTools && h.Find(k) is { } g && Do(h, i => i.Key == "use:" + g.Item.Id);
        /// <summary>Is this the countermeasure for what is actually here, rather than one of the other specialists'?</summary>
        bool Own(Hunter h, Interaction i, string verb) => h.Find(m.Entity.Def.Tool) is { } g && i.Key == verb + g.Item.Id;
        bool Beside(Hunter h, Cell c)
        {
            if (h.Ap == 0) return false; var far = m.Map.Reach(h.Cell, 120); Cell? goal = null; float bd = 1e9f; foreach (var kv in far.Cost) if (kv.Value < bd && m.Map.Touching(kv.Key, c) && !m.Occupied(kv.Key, h)) { bd = kv.Value; goal = kv.Key; }
            if (goal == null) return false; var reach = m.ReachOf(h); var stop = far.PathTo(goal.Value).LastOrDefault(x => reach.Cost.ContainsKey(x) && !m.Occupied(x, h)); return stop != default && stop != h.Cell && m.Move(h, stop);
        }

        bool Fight(Hunter h, bool armed)
        {
            var e = m.Entity;
            if (!m.Hunts && m.EntityBody && !h.Hidden && m.Map.Sight(h.Cell, e.Cell)) Face(h, e.Cell);
            if (e.Kind == EntityKind.Revenant) return (e.Cell.Dist(h.Cell) < 7 || !m.Exposed && m.Scans.Count == 0) && m.EntityVisible && !m.Exposed && Tool(h) || Anchor(h) || Away(h);
            if (m.Hunts) return Hunt(h, armed);
            if (m.Uncanny) return Dark(h, armed);
            if (!armed) return (e.Kind != EntityKind.Ghost || e.Manifest > 0) && !m.Exposed && Tool(h) || Support(h) || Away(h);
            if (Do(h, i => i.Key.StartsWith("chant:")) || Do(h, i => i.Key.StartsWith("use:") && !i.Key.StartsWith("use:-") && i.Odds.Count > 0 && i.Odds[0].p >= .2f)) return true;
            if (e.Kind == EntityKind.Possession) return Go(h, e.Cell, 5);
            if (e.Kind == EntityKind.Ghost) return e.Manifest > 0 ? Go(h, e.Cell, 6) : h.Ready == null && Do(h, i => i.Key.StartsWith("ready:"));
            if (m.EntityVisible || e.Cell.Flat(h.Cell) < 12) { Face(h, e.Cell); return h.Ready == null && Do(h, i => i.Key.StartsWith("ready:")); }
            return Go(h, e.Cell, 6);
        }
        /// <summary>M009: the others make openings, whoever has the countermeasure waits for them. A breath is broken or braced for; a face is taken off first.</summary>
        bool Dark(Hunter h, bool armed)
        {
            var e = m.Entity; bool visible = m.EntityVisible, near = h.Cell.Dist(e.Cell) < 8 && m.Map.Sight(h.Cell, e.Cell); float close = near ? 5 : 2;
            if (e.Kind == EntityKind.Banshee && e.Breath == Breath.Drawing && !m.Exposed) { if (UseTools && m.Voice) foreach (var k in new[] { ItemKind.Resonator, ItemKind.DisruptionCharge }) if (!e.Is(Status.Disrupted) && Held(h, k)) return true; if (armed && Do(h, i => Own(h, i, "use:") && i.Odds[0].p > .4f)) return true; return !h.Guard && Do(h, i => i.Key == "guard"); }
            if (e.Kind == EntityKind.Shadow && m.Map.LampLight(h.Cell) != Light3.Lit && Do(h, i => i.Key.StartsWith("lamp:") && i.Label.StartsWith("Switch on"))) return true;
            if (armed && (m.Exposed || m.Active.Count(x => x != h && x.Ap > 0) == 0 && h.Ap == 2) && Do(h, i => Own(h, i, "use:"))) return true;
            if (visible && !m.Exposed && (!armed || h.Ap == 3) && (Tool(h, !armed) || Do(h, i => i.Key == "blind") || !armed && !e.Baited && h.Hp > 1 && Do(h, i => i.Key == "draw"))) return true;
            if (!(visible && near) && Go(h, e.Cell, close)) return true;
            if (e.Kind == EntityKind.Shapeshifter && !e.Masked && armed && h.Ap >= 2 && Do(h, i => Own(h, i, "use:"))) return true;
            return !h.Guard && h.Ready == null && m.Prey == h && Do(h, i => i.Key == "guard");
        }
        /// <summary>Stay near enough to the thing for the tools to reach, and take its eye off a reader or photographer who is hurt.</summary>
        bool Support(Hunter h)
        {
            var e = m.Entity; if (!UseTools || !m.EntityBody) return false; var lead = m.Active.FirstOrDefault(x => x != h && x.Find(e.Def.Tool) is { Charges: not 0 });
            if (lead != null && h.Hp > 1 && !e.Baited && m.Prey == lead && Do(h, i => i.Key == "draw")) return true; return h.Hp > 1 && Go(h, e.Cell, 5);
        }
        /// <summary>Werewolf and vampire: bring about two openings, then use the countermeasure; otherwise stay together and hold it ready.</summary>
        bool Hunt(Hunter h, bool armed)
        {
            var e = m.Entity; int open = m.OpeningCount(false, h); bool visible = m.EntityVisible; if (visible) last = e.Cell; // where it was last seen or heard, not where it is
            if (armed && (open >= m.OpeningsNeeded || open > 0 && !e.Marked && h.Ap == 2) && Do(h, i => Own(h, i, "use:"))) return true;
            if (visible && open < m.OpeningsNeeded && (!armed || h.Ap == 3) && (Do(h, i => i.Key == "blind") || Tool(h, !armed))) return true;
            if (Do(h, i => i.Key == "seal")) return true;
            if (e.Kind == EntityKind.Vampire && Do(h, i => i.Key.StartsWith("lamp:") && i.Label.StartsWith("Switch on"))) return true;
            if (armed && m.Prey is { } p && p != h && p.Cell.Dist(h.Cell) > 5 && h.Ap == 3 && Go(h, p.Cell, 3)) return true; // do not leave anyone to face it alone
            if (!armed && m.Active.FirstOrDefault(x => x != h && x.Find(e.Def.Tool) is { Charges: > 0 }) is { } friend && friend.Cell.Dist(h.Cell) > 4 && Go(h, friend.Cell, 2.5f)) return true;
            if (armed && h.Ap <= 2 && h.Ready == null) { if (last is { } a) Face(h, a); return Do(h, i => Own(h, i, "ready:")); }
            var mate = m.Active.Where(x => x != h).OrderBy(x => x.Cell.Dist(h.Cell)).FirstOrDefault();
            if (e.Kind == EntityKind.Vampire && visible && Go(h, e.Cell, 1.5f)) return true;
            var gun = m.Active.FirstOrDefault(x => x != h && x.Find(e.Def.Tool) is { Charges: > 0 }); if (!armed && gun != null && gun.Cell.L == h.Cell.L && gun.Cell.Flat(h.Cell) < 6 && !e.Baited && (e.Marked || e.Plan != Plan.Attack) && Do(h, i => i.Key == "draw")) return true;
            if (mate != null && mate.Cell.Dist(h.Cell) > 2.5f && Go(h, mate.Cell, 2)) return true;
            if (armed && h.Ready == null) { if (last is { } b) Face(h, b); return Do(h, i => Own(h, i, "ready:")); }
            if (UseTools && !armed && h.Ready == null && m.Prey == h) { if (last is { } t) Face(h, t); foreach (var k in new[] { ItemKind.DisruptionCharge, ItemKind.BindingLine, ItemKind.Resonator }) if (h.Find(k) is { Charges: > 0 } g && Do(h, i => i.Key == "ready:" + g.Item.Id)) return true; }
            if (m.Prey == h && h.Ready == null && Do(h, i => i.Key == "guard")) return true;
            return false;
        }
        bool Away(Hunter h) => m.Entity.Cell.L == h.Cell.L && m.Entity.Cell.Flat(h.Cell) < 4 && Go(h, Layout.Starts[h.Id % Layout.Starts.Length]);

        /// <summary>Identified and still calm: get into position, then confront on our terms.</summary>
        bool Prepare(Hunter h, bool armed)
        {
            var e = m.Entity; var o = m.Occupant;
            switch (e.Kind)
            {
                case EntityKind.Revenant: return Anchor(h);
                case EntityKind.Ghost:
                    if (armed) { if (e.Manifest > 0 && Do(h, i => i.Key.StartsWith("use:"))) return true; if (Go(h, Layout.HauntRooms[e.Haunt], 4)) return true; return h.Ready == null && h.Ap > 0 && Do(h, i => i.Key.StartsWith("ready:")); }
                    return m.Hunters.Any(x => x.Ready == ItemKind.CaptureCamera) && m.Turn % 2 == 0 && !Map(h) && Do(h, i => i.Key == "provoke");
                case EntityKind.Banshee: case EntityKind.Shadow:
                                        if (Go(h, Layout.HauntRooms[e.Haunt], 4)) return true; Face(h, e.Cell); return m.Active.All(x => x.Cell.Dist(e.Cell) < 9 || x.Hp == 1) && h.Ap >= 1 && (h.Id == 0 || m.Turn > 14) && Do(h, i => i.Key == "provoke");
                case EntityKind.Vampire:
                    if (e.Coffin is { Found: true } c && !e.CoffinSealed) return Do(h, i => i.Key == "seal") || Go(h, c.Cell);
                    goto default;
                default:
                    if (!armed || o is not { Present: true }) return m.Turn > 14 && h.Ap >= 1 && m.Active.Any(x => x != h && x.Find(e.Def.Tool) != null && x.Cell.Dist(h.Cell) < 6) && Do(h, i => i.Key == "confront");   // whoever carries it cannot always get a clear view
                    float close = e.Kind == EntityKind.Vampire ? 1.5f : e.Kind == EntityKind.Possession ? 5 : 4;
                    if (h.Cell.Flat(o.Cell) > close || !m.Map.Sight(h.Cell, o.Cell)) return Go(h, o.Cell, close);
                    Face(h, o.Cell); if (e.Kind == EntityKind.Possession) return Do(h, i => i.Key.StartsWith("chant:"));
                    return h.Ap >= 3 && Do(h, i => i.Key == "confront");
            }
        }
        bool Map(Hunter h) => m.Map.Outdoors(h.Cell);

        bool Anchor(Hunter h)
        {
            if (Do(h, i => i.Key.StartsWith("destroy:") && m.Keepsakes.Any(k => i.Key == "destroy:" + k.Id && (k.Known && k.Anchor || InScan(k))))) return true;
            if (m.Scans.Count == 0) return h.Find(ItemKind.AnchorScanner) != null && Do(h, i => i.Key.StartsWith("scan:"));
            var s = m.Scans[^1]; var next = m.Keepsakes.Where(k => k.Seen && !(k.Known && !k.Anchor) && !k.Destroyed && InScan(k)).OrderBy(k => k.Cell.Dist(s.Centre)).Skip(h.Id % 2).FirstOrDefault() ?? m.Keepsakes.Where(k => k.Seen && !(k.Known && !k.Anchor) && !k.Destroyed && InScan(k)).FirstOrDefault();
            if (next == null) foreach (var r in SearchSpots(s)) if (Go(h, r, 1.5f)) return true; else searched.Add((m.Scans.Count, r));   // nothing seen there yet: walk the area
            if (next == null) return h.Find(ItemKind.AnchorScanner) != null && Do(h, i => i.Key.StartsWith("scan:"));
            return Go(h, next.Cell);
        }
        readonly System.Collections.Generic.HashSet<(int, Cell)> searched = new();
        System.Collections.Generic.List<Cell> SearchSpots(Scan s) => m.Map.Reach(s.Centre, 60).Cost.Keys.Where(c => c.L == s.Centre.L && c.Flat(s.Centre) <= s.Radius && c.X % 3 == 0 && c.Z % 3 == 0 && !searched.Contains((m.Scans.Count, c))).OrderBy(c => c.Flat(s.Centre)).ToList();
        /// <summary>One walkable spot near the middle of every room, both storeys, and the workshop and yard.</summary>
        void Rooms()
        {
            if (rooms.Count > 0) return; var all = new System.Collections.Generic.Dictionary<(char, int), System.Collections.Generic.List<Cell>>();
            for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { var c = new Cell(x, z, l); char r = m.Map.RoomOf(c); if (!m.Map.Walkable(c) || r is ' ' or 's' or 'v' || r == '.' && (x < 3 || z > 36)) continue; if (!all.TryGetValue((r, l), out var list)) all[(r, l)] = list = new(); list.Add(c); }
            foreach (var list in all.Values) { float cx = (float)list.Average(c => c.X), cz = (float)list.Average(c => c.Z); rooms.Add(list.OrderBy(c => (c.X - cx) * (c.X - cx) + (c.Z - cz) * (c.Z - cz)).First()); }
            rooms.AddRange(Layout.Remains);
        }
        bool InScan(Keepsake k) => m.Scans.Count > 0 && k.Cell.L == m.Scans[^1].Centre.L && k.Cell.Flat(m.Scans[^1].Centre) <= m.Scans[^1].Radius + .5f;

        bool Investigate(Hunter h, bool lamps = true)
        {
            if (lamps && Do(h, i => i.Key.StartsWith("lamp:") && i.Label.StartsWith("Switch on") && m.Aggression < 60)) return true;
            if (m.Primary != Aim.Recon && m.Turn >= 3 && m.Scans.Count == 0 && (m.Candidates & Catalog.Bit(EntityKind.Revenant)) != 0 && Do(h, i => i.Key.StartsWith("scan:"))) return true;
            if (m.Primary != Aim.Recon && m.Turn >= 7 && m.Identified == null && (m.Candidates & Catalog.Bit(EntityKind.Possession)) != 0 && m.Occupant is { Present: true } o && h.Find(ItemKind.RiteBook) != null) { if (Do(h, i => i.Key.StartsWith("chant:"))) return true; if (Go(h, o.Cell, 5)) return true; }
            if (m.Aggression < 45 && Do(h, i => i.Key.StartsWith("cache:"))) return true;
            // like a player: stay with the occupant if this one reads people, otherwise sweep rooms nobody has looked through yet
            if (m.Occupant is { Present: true } occ && (h.Who.Skill & (Expertise.Physician | Expertise.Detective | Expertise.Occultist)) != 0 && m.Evidence.Any(x => x.OnOccupant && !x.Found && (h.Who.Skill & x.Skill) != 0) && h.Id % 2 == 0 && lamps && Go(h, occ.Cell, 2.4f)) return true;
            Rooms(); var plates = m.Hunters.Count < 4 && (m.Candidates & Catalog.Bit(EntityKind.Ghost)) != 0 ? m.Active.FirstOrDefault(x => x.Find(ItemKind.CaptureCamera) != null) : null;   // a small team lets the camera see every room
            foreach (var r in rooms) if (m.Active.Any(x => (plates == null || x == plates) && x.Cell.L == r.L && m.Map.RoomOf(x.Cell) == m.Map.RoomOf(r) && (!m.Map.Outdoors(r) || x.Cell.Flat(r) < 5))) visited.Add(r);
            var next = rooms.Where(r => !visited.Contains(r) && (h == plates || !claimed.Any(c => c.Key != h.Id && c.Value == r))).OrderBy(r => r.Dist(h.Cell)).FirstOrDefault();
            if (next == default) { visited.Clear(); return false; }
            claimed[h.Id] = next; if (Go(h, next, 1.5f)) return true; if (h.Ap > 0) visited.Add(next); return false;
        }
    }
}

using System;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Tests
{
    /// <summary>A plain but competent player that uses only what the game shows it: smoke test for every encounter and a rough balance gauge.</summary>
    sealed class Bot
    {
        readonly Mission m; public int Actions, Wounds, Downs, Shots; int wander;
        public Bot(Mission m) => this.m = m;

        public void Play(int maxTurns)
        {
            if (!m.Arrived) m.Arrive();
            while (!m.Over && m.Turn <= maxTurns)
            {
                foreach (var h in m.Hunters) for (int guard = 0; guard < 14 && h.Active && !m.Over; guard++) if (!Act(h)) break;
                Count(); if (!m.Over) m.EndTurn(); Count();
            }
        }
        void Count() { foreach (var e in m.Drain()) { if (e.Type == Ev.Damage) Wounds++; if (e.Type == Ev.Down) Downs++; if (e.Type == Ev.Use) Shots++; } }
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
            if (Do(h, i => i.Key.StartsWith("heal:") && i.Label.StartsWith("Revive")) || Do(h, i => i.Key.StartsWith("steady:") && h.Find(ItemKind.MedicalBag) is not { Charges: > 0 })) return true;
            var down = m.Hunters.FirstOrDefault(o => o.State == Condition.Down && !o.Steadied && o.CarriedBy == null); if (down != null && (h.Find(ItemKind.MedicalBag) is { Charges: > 0 } || down.Fade <= 2) && Go(h, down.Cell)) return true;
            if (h.Hp == 1 && Do(h, i => i.Key == "heal:" + h.Id)) return true;
            var tool = e.Def.Tool; bool armed = m.Identified == e.Kind && h.Find(tool) != null || e.Hostile && h.Find(tool) != null;
            return e.Hostile ? Fight(h, armed) : m.Identified == e.Kind ? Prepare(h, armed) : Investigate(h);
        }

        bool Fight(Hunter h, bool armed)
        {
            var e = m.Entity;
            if (e.Kind == EntityKind.Revenant) return Anchor(h) || Do(h, i => i.Key.StartsWith("use:") && i.Odds.Count > 0 && m.Entity.Cell.Flat(h.Cell) < 4) || Away(h);
            if (!armed) return Away(h);
            if (Do(h, i => i.Key.StartsWith("chant:")) || Do(h, i => i.Key.StartsWith("use:") && i.Odds.Count > 0 && i.Odds[0].p >= .2f)) return true;
            if (e.Kind == EntityKind.Possession) return Go(h, e.Cell, 5);
            if (e.Kind == EntityKind.Ghost) return e.Manifest > 0 ? Go(h, e.Cell, 6) : h.Ready == null && Do(h, i => i.Key.StartsWith("ready:"));
            if (e.Kind == EntityKind.Vampire && Go(h, e.Cell, 1.5f)) return true;
            if (m.EntityVisible || e.Cell.Flat(h.Cell) < 12) { Face(h, e.Cell); return h.Ready == null && Do(h, i => i.Key.StartsWith("ready:")); }
            return Go(h, e.Cell, 6);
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
                case EntityKind.Vampire:
                    if (e.Coffin is { Found: true } c && !e.CoffinSealed) return Do(h, i => i.Key == "seal") || Go(h, c.Cell);
                    goto default;
                default:
                    if (!armed || o is not { Present: true }) return false;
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
            var s = m.Scans[^1]; var next = m.Keepsakes.Where(k => !k.Destroyed && InScan(k)).OrderBy(k => k.Cell.Dist(s.Centre)).Skip(h.Id % 2).FirstOrDefault() ?? m.Keepsakes.Where(k => !k.Destroyed && InScan(k)).FirstOrDefault();
            if (next == null) return h.Find(ItemKind.AnchorScanner) != null && Do(h, i => i.Key.StartsWith("scan:"));
            return Go(h, next.Cell);
        }
        bool InScan(Keepsake k) => m.Scans.Count > 0 && k.Cell.L == m.Scans[^1].Centre.L && k.Cell.Flat(m.Scans[^1].Centre) <= m.Scans[^1].Radius + .5f;

        bool Investigate(Hunter h)
        {
            if (Do(h, i => i.Key.StartsWith("lamp:") && i.Label.StartsWith("Switch on") && m.Aggression < 60)) return true;
            if (m.Turn >= 3 && m.Scans.Count == 0 && (m.Candidates & Catalog.Bit(EntityKind.Revenant)) != 0 && Do(h, i => i.Key.StartsWith("scan:"))) return true;
            if (m.Turn >= 7 && m.Identified == null && (m.Candidates & Catalog.Bit(EntityKind.Possession)) != 0 && m.Occupant is { Present: true } o && h.Find(ItemKind.RiteBook) != null) { if (Do(h, i => i.Key.StartsWith("chant:"))) return true; if (Go(h, o.Cell, 5)) return true; }
            if (m.Aggression < 45 && Do(h, i => i.Key.StartsWith("cache:"))) return true;
            // what can this one read that nobody has yet?
            var todo = m.Evidence.Where(x => !x.Found && (x.Tool is { } t ? h.Find(t) != null : (h.Who.Skill & x.Skill) != 0)).Select(x => x.OnOccupant ? m.Occupant?.Cell ?? x.Cell : x.Cell).OrderBy(c => c.Dist(h.Cell)).ToList();
            foreach (var c in todo) if (Go(h, c, m.Occupant != null && c == m.Occupant.Cell ? 2.5f : 4)) return true;
            var rooms = Layout.HauntRooms.Concat(Layout.Haunts).ToList(); for (int k = 0; k < rooms.Count; k++) { var r = rooms[(wander + h.Id * 3 + k) % rooms.Count]; if (Go(h, r, 2)) { return true; } wander++; }
            return false;
        }
    }
}

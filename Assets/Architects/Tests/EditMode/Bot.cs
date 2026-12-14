using System;
using System.Linq;
using Architects.Tactics;
using Architects.World;

namespace Architects.Tests
{
    /// <summary>A plain but competent player that uses only what the game shows it. Smoke test and rough balance gauge.</summary>
    sealed class Bot
    {
        readonly Mission m; public int Actions, Wounds, Downs; Cell? site;
        public Bot(Mission m) => this.m = m;

        public void Play(int maxTurns)
        {
            while (!m.Over && m.Turn <= maxTurns)
            {
                foreach (var h in m.Hunters) for (int guard = 0; guard < 14 && h.Active && !m.Over; guard++) if (!Act(h)) break;
                m.Drain(); if (!m.Over) m.EndTurn(); foreach (var e in m.Events) { if (e.Type == Ev.GuestAttack) Wounds++; if (e.Type == Ev.Down) Downs++; }
            }
        }
        bool Do(Hunter h, Func<Interaction, bool> pick) { var o = m.Options(h).FirstOrDefault(i => i.Ok && pick(i)); if (o == null) return false; o.Do(); Actions++; return true; }

        bool Go(Hunter h, Cell c)
        {
            if (m.Near(h, c)) return false; var far = m.Map.Reach(h.Cell, 90); Cell? goal = null; float bd = 1e9f;
            foreach (var kv in far.Cost) { if (kv.Key.L != c.L || kv.Key.Flat(c) >= (m.Map.Walkable(c) ? 1.6f : 2.3f)) continue; float d = kv.Value + kv.Key.Flat(c); if (d < bd && !m.Occupied(kv.Key, h) && m.Map.Sight(kv.Key, c)) { bd = d; goal = kv.Key; } }
            if (goal == null) return false; var reach = m.ReachOf(h); var stop = far.PathTo(goal.Value).LastOrDefault(x => reach.Cost.ContainsKey(x) && !m.Occupied(x, h)); return stop != default && m.Move(h, stop);
        }

        bool Act(Hunter h)
        {
            if (Do(h, i => i.Key.StartsWith("heal:")) || Do(h, i => i.Key.StartsWith("steady:") && h.Find(Tool.MedKit) == null)) return true;
            var down = m.Hunters.FirstOrDefault(o => o.State == Condition.Down && !o.Steadied); if (down != null && h.Find(Tool.MedKit) != null && Go(h, down.Cell)) return true;
            var known = m.Keepsakes.FirstOrDefault(k => k.Confirmed); var c = m.Circle is { Dead: false } ? m.Circle : null;
            var boss = m.Hunters.FirstOrDefault(x => x.Active && x.Find(Tool.RiteKit) is { Charges: > 0 });
            if (c != null && known != null)
            {
                if (m.GuestVisible && m.Guest.Cell.L == h.Cell.L) m.Face(h, UnityEngine.Mathf.Atan2(m.Guest.Cell.X - h.Cell.X, m.Guest.Cell.Z - h.Cell.Z) * 57.3f);
                if (Do(h, i => i.Key == "seat")) return true;
                int e = Array.IndexOf(m.Minds, true); if (e < 0) e = Array.IndexOf(m.Minds, null);
                if (Do(h, i => i.Key == "verse" || i.Key == "verse:" + e)) return true;
                if (known.Holder != h && !known.InCircle && known.Holder == null) { if (Do(h, i => i.Key == "take:" + known.Id)) return true; return Go(h, known.Cell); }
                if (Go(h, c.Cell)) return true;
                if (m.Near(h, c.Cell) && Do(h, i => i.Key == "ward")) return true;
                return m.Near(h, c.Cell) && c.Verses == 3 && c.LastTurn != m.Turn && !m.GuestNearCircle && Do(h, i => i.Key == "bell");
            }
            foreach (var k in m.Keepsakes) if (k.Inspected && !k.RuledOut && !k.Confirmed && k.Holder == null && h.Find(Tool.EmfDetector) != null && (m.Near(h, k.Cell) && k.Cell.Flat(h.Cell) < 2.4f ? Do(h, i => i.Key == "emf") : Go(h, k.Cell))) return true;
            if (Do(h, i => i.Key.StartsWith("inspect:") || i.Key.StartsWith("look:"))) return true;
            if (Do(h, i => i.Key.StartsWith("lamp:") && i.Label.StartsWith("Switch on"))) return true;
            if (known != null && (m.Minds.Any(x => x == true) || m.Turn > 22))
            {
                site ??= known.Cell; if (boss == null) { if (Do(h, i => i.Key == "take:nobody" || i.Key.StartsWith("take:") && i.Key.EndsWith("RiteKit"))) return true; var fallen = m.Hunters.FirstOrDefault(o => o.Present && !o.Active && o.Find(Tool.RiteKit) is { Charges: > 0 }); return fallen != null ? Go(h, fallen.Cell) : Do(h, i => i.Key == "leave") || Go(h, Layout.Starts[h.Id]); }
                if (h == boss && m.Near(h, site.Value) && Do(h, i => i.Key == "circle")) return true; return Go(h, site.Value);
            }
            if (h.Find(Tool.UVLamp) != null && m.Turn > 2 && h.Ap == 1 && Do(h, i => i.Key == "uv")) return true;
            // share out what is left: keepsakes by proximity, the traces of what the family tried
            var todo = m.Keepsakes.Where(k => !k.Inspected && known == null).Select(k => k.Cell).Concat(m.Clues.Where(x => x.Kind == ClueKind.Trace && !x.Logged && !m.Minds.Any(y => y == true)).Select(x => x.Cell)).OrderBy(x => x.Dist(h.Cell)).ToList();
            foreach (var t in todo.Skip(todo.Count > h.Id ? h.Id % 2 : 0)) if (Go(h, t)) return true;
            return false;
        }
    }
}

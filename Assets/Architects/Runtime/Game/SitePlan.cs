using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// A pencil plan of a place, as far as our own people have walked it. Drawn from the same layout the night is played on, but only the rooms somebody has stood in,
    /// with what was found there. Whatever is hidden, below ground or merely unvisited is simply not on it.
    /// </summary>
    static class SitePlan
    {
        static readonly Color Pencil = new(.17f, .16f, .15f), Floor = new(1, 1, 1, .34f), Teal = new(.10f, .42f, .38f), Red = new(.66f, .15f, .08f);
        /// <summary>The rooms anybody from the station has been in, over every case at this place.</summary>
        public static HashSet<char> Known(Campaign c, string site)
        {
            var known = new HashSet<char>(); Layout.Use(Sites.Get(site)); var names = Layout.Site.Names; foreach (var i in c.Incidents.Where(i => i.Site == site)) { foreach (char r in i.Rooms ?? "") known.Add(r); foreach (var e in c.Exhibits.Where(e => e.Incident == i.Id)) foreach (var n in names) if (n.Value == e.Where && !Layout.IsOutdoors(n.Key)) known.Add(n.Key); }
            known.RemoveWhere(r => Layout.IsOutdoors(r) || !Layout.CanStand(r)); return known;
        }
        /// <summary>False when nobody has been inside, and nothing was drawn.</summary>
        public static bool Draw(VisualElement p, Campaign c, Incident i, ViewAssets a)
        {
            var known = Known(c, i.Site); if (known.Count == 0) return false; var row = p.Box("row plans"); var here = c.Incidents.Where(x => x.Site == i.Site).Select(x => x.Id).ToHashSet(); string haunt = i.Room; bool sure = i.RoomSure;
            foreach (int l in new[] { 0, 1, Layout.Below })
            {
                var cells = new Dictionary<(int x, int z), char>(); for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { char r = Layout.RoomAt(x, z, l); if (known.Contains(r)) cells[(x, z)] = r; } if (cells.Count == 0) continue;
                int x0 = cells.Keys.Min(k => k.x), x1 = cells.Keys.Max(k => k.x) + 1, z0 = cells.Keys.Min(k => k.z), z1 = cells.Keys.Max(k => k.z) + 1; float s = Mathf.Min(20, 470f / (x1 - x0), 330f / (z1 - z0)); int level = l; var f = row.Box("plan"); f.Text(l == 0 ? "GROUND FLOOR" : l == 1 ? "UPPER FLOOR" : "BELOW", "plan-head"); var d = f.Box("plan-sheet"); d.style.width = (x1 - x0) * s; d.style.height = (z1 - z0) * s;
                d.generateVisualContent += g => Ink(g.painter2D, cells, x0, z1, s, level);
                foreach (var g in cells.GroupBy(k => k.Value))
                {
                    if (g.Key == 's' || !Layout.Site.Names.TryGetValue(g.Key, out var name)) continue; float cx = (float)g.Average(k => k.Key.x + .5f), cz = (float)g.Average(k => k.Key.z + .5f); var spot = d.Box("plan-room"); spot.style.left = (cx - x0) * s; spot.style.top = (z1 - cz) * s; var found = c.Exhibits.Where(e => here.Contains(e.Incident) && e.Where == name).ToList(); var marks = spot.Box("row");
                    if (name == haunt) marks.Icon(a, sure ? "haunt_confirmed" : "haunt_suspected", "plan-icon").Hover(sure ? "Haunting room: confirmed" : "Haunting room: suspected", "Left to itself a ghost only shows itself here, on this night as on any other.");
                    if (found.Count > 0) { var m = marks.Icon(a, "evidence", "plan-icon"); if (found.Count > 1) m.Text(found.Count.ToString(), "plan-count"); m.Hover(b => { b.Text($"Found in the {name}", "tip-title"); foreach (var e in found) b.Text($"{e.Title}, {Campaign.Short(e.Day)}", "tip-text"); }); } if (g.Count() > 5 || marks.childCount > 0) spot.Text(name, "plan-name");
                }
            }
            return true;
        }
        static void Ink(Painter2D p, Dictionary<(int x, int z), char> cells, int x0, int z1, float s, int l)
        {
            Vector2 At(float x, float z) => new((x - x0) * s, (z1 - z) * s); p.fillColor = Floor; foreach (var (x, z) in cells.Keys) { p.BeginPath(); p.MoveTo(At(x, z)); p.LineTo(At(x + 1, z)); p.LineTo(At(x + 1, z + 1)); p.LineTo(At(x, z + 1)); p.ClosePath(); p.Fill(); }
            p.lineCap = LineCap.Round; foreach (var ((x, z), r) in cells) for (int d = 0; d < 4; d++)
            {
                var (dx, dz) = d switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), _ => (0, -1) }; bool other = cells.TryGetValue((x + dx, z + dz), out char o); if (other && (o == r || d is 1 or 3)) continue; Cell a = new(x, z, l), b = new(x + dx, z + dz, l); bool door = false; foreach (var q in Layout.Doors) { var w = q.A.Step(q.Dx, q.Dz); if (q.A == a && w == b || q.A == b && w == a) door = true; }
                Vector2 s0 = d == 0 ? At(x + 1, z) : d == 1 ? At(x, z) : d == 2 ? At(x, z + 1) : At(x, z), s1 = d == 0 ? At(x + 1, z + 1) : d == 1 ? At(x, z + 1) : d == 2 ? At(x + 1, z + 1) : At(x + 1, z); p.strokeColor = door ? new Color(Pencil.r, Pencil.g, Pencil.b, .28f) : Pencil; p.lineWidth = door ? 1 : other ? 1.8f : 3; p.BeginPath(); p.MoveTo(s0); p.LineTo(s1); p.Stroke();
            }
        }
    }
}

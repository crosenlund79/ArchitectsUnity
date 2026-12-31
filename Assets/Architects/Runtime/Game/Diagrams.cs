using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>The compendium's technical drawings, in ink on squared paper. Drawn here, so they stay sharp and need no pictures.</summary>
    static class Diagrams
    {
        static readonly Color Pen = new(.16f, .19f, .24f), Pale = new(.16f, .19f, .24f, .16f), Red = new(.66f, .15f, .08f);
        public static void Draw(VisualElement p, string which)
        {
            var box = p.Box("codex-diagram"); var d = box.Box("fill"); d.generateVisualContent += g => { var c = g.painter2D; var r = d.contentRect; if (r.width < 10) return; Grid(c, r); switch (which) { case "openings": Openings(c); break; case "camera": Camera(c); break; default: Pulses(c, r); break; } };
            void Note(string t, float x, float y, string cls = "codex-label") { var l = box.Text(t, cls); l.style.left = x; l.style.top = y; }
            switch (which)
            {
                case "openings": Note("restrained", 8, 14); Note("off balance", 218, 14); Note("disrupted", 174, 178); Note("each one is an opening", 70, 214, "codex-label red"); break;
                case "camera": Note("to 5 m: nothing lost", 30, 14); Note("beyond: 3% a metre", 176, 188); Note("a clear line, no wall", 30, 210, "codex-label red"); break;
                default: Note("pulses", 14, 14); Note("the gap is never the same twice", 14, 210, "codex-label red"); break;
            }
        }
        static void Line(Painter2D c, float x0, float y0, float x1, float y1) { c.BeginPath(); c.MoveTo(new(x0, y0)); c.LineTo(new(x1, y1)); c.Stroke(); }
        static void Ring(Painter2D c, float x, float y, float r) { c.BeginPath(); c.Arc(new(x, y), r, 0, 360); c.Stroke(); }
        static void Arrow(Painter2D c, Vector2 a, Vector2 b) { Line(c, a.x, a.y, b.x, b.y); var d = (b - a).normalized; var s = new Vector2(-d.y, d.x); c.BeginPath(); c.MoveTo(b - d * 10 + s * 5); c.LineTo(b); c.LineTo(b - d * 10 - s * 5); c.Stroke(); }
        static void Grid(Painter2D c, Rect r) { c.strokeColor = Pale; c.lineWidth = 1; for (float x = 0; x <= r.width; x += 16) Line(c, x, 0, x, r.height); for (float y = 0; y <= r.height; y += 16) Line(c, 0, y, r.width, y); c.strokeColor = Pen; c.lineWidth = 2; c.lineCap = LineCap.Round; }
        static void Openings(Painter2D c)
        {
            Vector2 at = new(158, 112); c.fillColor = Pen; c.BeginPath(); c.Arc(at, 15, 0, 360); c.Fill(); Ring(c, at.x, at.y, 24); foreach (var from in new[] { new Vector2(52, 46), new Vector2(264, 46), new Vector2(158, 186) }) { Ring(c, from.x, from.y, 8); var d = (at - from).normalized; Arrow(c, from + d * 12, at - d * 30); }
            c.strokeColor = Red; for (int i = 0; i < 12; i++) { c.BeginPath(); c.Arc(at, 42, i * 30, i * 30 + 18); c.Stroke(); }
        }
        static void Camera(Painter2D c)
        {
            c.BeginPath(); c.MoveTo(new(22, 96)); c.LineTo(new(56, 96)); c.LineTo(new(56, 126)); c.LineTo(new(22, 126)); c.ClosePath(); c.Stroke(); Ring(c, 56, 111, 9); Line(c, 66, 105, 292, 48); Line(c, 66, 117, 292, 174); c.strokeColor = Red; for (float y = 74; y < 150; y += 12) Line(c, 180, y, 180, y + 6); c.strokeColor = Pen;
            c.lineWidth = 1.5f; Ring(c, 150, 88, 8); c.BeginPath(); c.MoveTo(new(150, 97)); c.BezierCurveTo(new(134, 106), new(138, 132), new(134, 146)); c.LineTo(new(166, 146)); c.BezierCurveTo(new(162, 132), new(166, 106), new(150, 97)); c.Stroke(); for (int i = 0; i < 6; i++) Line(c, 66 + i * 38, 178, 66 + i * 38, i == 3 ? 166 : 172); Line(c, 66, 178, 292, 178);
        }
        static void Pulses(Painter2D c, Rect r)
        {
            c.BeginPath(); c.MoveTo(new(8, 120)); float x = 8; foreach (float gap in new[] { 18f, 24, 15, 31, 20, 27, 14, 36, 19, 23, 17 }) { x += gap; if (x > r.width - 12) break; c.LineTo(new(x - 3, 120)); c.LineTo(new(x, 52)); c.LineTo(new(x + 2, 146)); c.LineTo(new(x + 5, 120)); } c.LineTo(new(r.width - 8, 120)); c.Stroke();
        }
    }
}

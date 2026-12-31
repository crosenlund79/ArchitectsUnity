using Architects.Strategy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>
    /// The set in the hose tower: a green tube, a tuning dial and four lamps. It shows how things really are: a pulse every so often, more on a good night,
    /// a flat line when the signal has gone away, and noise when the valves have.
    /// </summary>
    static class Scope
    {
        static readonly Color Green = new(.52f, .95f, .72f), Dim = new(.30f, .55f, .44f, .35f), Bone = new(.86f, .83f, .74f, .85f), Red = new(.86f, .30f, .20f);
        // the gaps are the ones on the first plate: never even, and always the same
        static readonly float[] Gaps = { .52f, .74f, .44f, .88f, .58f, .80f, .40f, 1.04f, .56f, .70f, .48f }; const float Round = 9.6f;

        public static void Build(VisualElement p, ViewAssets a, Campaign c)
        {
            bool dead = c.Repairs > 0, still = c.Silent, good = c.Tonight != null, held = c.Watch.On; float power = dead ? 0 : still ? .02f : good ? 1 : .62f; var tube = p.Box("scope-tube"); var trace = tube.Box("fill"); trace.generateVisualContent += g => Trace(g, trace.contentRect, power, dead, held); trace.schedule.Execute(trace.MarkDirtyRepaint).Every(50);
            var side = p.Box("scope-side"); var dial = side.Box("scope-dial"); dial.generateVisualContent += g => Dial(g, dial.contentRect, dead ? 0 : still ? .03f : .28f + .062f * c.Attention); side.Text("ATTENTION", "scope-label"); var lamps = side.Box("scope-lamps");
            void Lamp(string name, bool on, string cls, string help) { var l = lamps.Box("scope-lamp"); l.Box(on ? "bulb on " + cls : "bulb"); l.Text(name, "scope-label"); l.Hover(name, help); }
            bool monitored = false; foreach (var _ in c.On(Duty.Monitoring)) monitored = true; Lamp("CARRIER", !dead && !still, "green", dead ? "The set is damaged." : still ? "Nothing is on the air." : "The signal is there."); Lamp("TAPE", monitored && !dead, "amber", monitored ? "Somebody is at the receivers." : "Nobody is at the receivers."); Lamp("DESK", held, "red", held ? "An observation is being held." : "Nobody is listening back."); Lamp("FAULT", dead, "red", dead ? "The valves have to be replaced." : "The set is in order.");
        }
        static float Beat(float t, float power, bool dead)
        {
            if (dead) return (Mathf.PerlinNoise(t * 31, 3) - .5f) * (Mathf.PerlinNoise(t * 1.3f, 9) > .52f ? 1.6f : .12f); float x = Mathf.Repeat(t, Round), at = 0; float y = (Mathf.PerlinNoise(t * 14, 1) - .5f) * .05f; foreach (float g in Gaps) { at += g; float d = x - at; if (d > -.05f && d < .16f) y += power * (Mathf.Exp(-d * d * 4200) * 1.5f - Mathf.Exp(-(d - .055f) * (d - .055f) * 2600) * .7f); } return y;
        }
        static void Trace(MeshGenerationContext g, Rect r, float power, bool dead, bool held)
        {
            if (r.width < 10) return; var p = g.painter2D; p.strokeColor = Dim; p.lineWidth = 1; for (int i = 1; i < 8; i++) { float x = r.width * i / 8; p.BeginPath(); p.MoveTo(new(x, 0)); p.LineTo(new(x, r.height)); p.Stroke(); } for (int i = 1; i < 6; i++) { float y = r.height * i / 6; p.BeginPath(); p.MoveTo(new(0, y)); p.LineTo(new(r.width, y)); p.Stroke(); }
            float now = Time.unscaledTime * .55f; for (int pass = 0; pass < 2; pass++) { p.strokeColor = pass == 0 ? new Color(Green.r, Green.g, Green.b, .22f) : Green; p.lineWidth = pass == 0 ? 6 : 1.8f; p.lineJoin = LineJoin.Round; p.BeginPath(); for (float x = 0; x <= r.width; x += 2) { var q = new Vector2(x, r.height * (.55f - .30f * Beat(now + x / r.width * 4.2f, power, dead))); if (x == 0) p.MoveTo(q); else p.LineTo(q); } p.Stroke(); }
            if (!held) return; p.strokeColor = new Color(Red.r, Red.g, Red.b, .5f + .4f * Mathf.Sin(Time.unscaledTime * 2)); p.lineWidth = 2; p.BeginPath(); p.Arc(new Vector2(r.width - 18, 18), 6, 0, 360); p.Stroke();
        }
        static void Dial(MeshGenerationContext g, Rect r, float value)
        {
            if (r.width < 10) return; var p = g.painter2D; var c = new Vector2(r.width / 2, r.height - 8); float R = Mathf.Min(r.width / 2, r.height) - 10; p.strokeColor = Bone; p.lineWidth = 1.5f; for (int i = 0; i <= 10; i++) { float t = Mathf.Deg2Rad * (200 + i * 14); var d = new Vector2(Mathf.Cos(t), Mathf.Sin(t)); if (i == 7) p.strokeColor = Red; p.BeginPath(); p.MoveTo(c + d * (R - (i % 5 == 0 ? 11 : 6))); p.LineTo(c + d * R); p.Stroke(); }
            float a = Mathf.Deg2Rad * (200 + 140 * Mathf.Clamp01(value)); p.strokeColor = Bone; p.lineWidth = 2.5f; p.BeginPath(); p.MoveTo(c); p.LineTo(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R - 4)); p.Stroke();
        }
    }
}

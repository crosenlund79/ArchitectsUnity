using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>
    /// Motor vehicles of about 1960, modelled as sheet metal: lofted bodywork with proper shoulders, wrapped glass, wheel arches, brightwork. Original designs, no maker's.
    /// Every model points towards +x, stands on y = 0 and is centred on its wheels.
    /// </summary>
    static class Vehicles
    {
        static readonly Material White = S.Flat("CoachWhite", new Color(.74f, .72f, .65f), .86f, .05f), Red = S.Flat("CoachRed", new Color(.42f, .045f, .035f), .86f, .1f), Green = S.Flat("CoachGreen", new Color(.13f, .25f, .21f), .86f, .15f), Cream = S.Flat("CoachCream", new Color(.66f, .59f, .43f), .84f, .05f), Blue = S.Flat("CoachBlue", new Color(.17f, .28f, .36f), .7f, .1f), Yellow = S.Flat("PlantYellow", new Color(.62f, .4f, .08f), .5f, .1f), Rust = S.Flat("OldRust", new Color(.24f, .12f, .07f), .2f, .2f), Dark = S.Flat("Underbody", new Color(.012f, .012f, .013f), .1f), Glass = S.Flat("AutoGlass", new Color(.035f, .05f, .058f), .97f), Seal = S.Rubber, Bright = S.Chrome, Curtain = S.Flat("AutoCurtain", new Color(.42f, .44f, .4f), .3f);
        static Material Lamp => S.Emissive("Headlamp", new Color(.9f, .9f, .85f), new Color(5, 4.2f, 3), .9f); static Material DarkLamp => S.Flat("HeadlampOff", new Color(.6f, .62f, .6f), .96f, .3f); static Material Tail => S.Emissive("TailLamp", new Color(.4f, .02f, .02f), new Color(1.6f, .05f, .03f), .8f); static Material Amber => S.Flat("Indicator", new Color(.6f, .24f, .03f), .9f); static Material Beacon => S.Flat("Beacon", new Color(.5f, .03f, .025f), .95f);

        // ---- sheet metal ---------------------------------------------------------------------------------------

        /// <summary>Outline of a body at one height: a rectangle in plan with rounded corners. Stops divide the long sides, so that windows and pillars fall where they should.</summary>
        static Vector3[] Plan(float y, float rear, float front, float half, float rr, float rf, float[] stops)
        {
            var p = new List<Vector3>(); const int c = 6; half = Mathf.Max(half, .001f); rr = Mathf.Min(rr, half); rf = Mathf.Min(rf, half); float bow = .05f * half;
            foreach (float t in stops) p.Add(new Vector3(Mathf.Lerp(rear + rr, front - rf, t), y, half)); for (int i = 1; i < c; i++) { float a = i * Mathf.PI / 2 / c; p.Add(new Vector3(front - rf + Mathf.Sin(a) * rf, y, half - rf + Mathf.Cos(a) * rf)); }
            for (int i = 0; i <= 4; i++) { float t = i / 4f; p.Add(new Vector3(front + bow * Mathf.Sin(t * Mathf.PI), y, Mathf.Lerp(half - rf, rf - half, t))); } for (int i = c - 1; i > 0; i--) { float a = i * Mathf.PI / 2 / c; p.Add(new Vector3(front - rf + Mathf.Sin(a) * rf, y, -(half - rf + Mathf.Cos(a) * rf))); }
            foreach (float t in stops.Reverse()) p.Add(new Vector3(Mathf.Lerp(rear + rr, front - rf, t), y, -half)); for (int i = 1; i < c; i++) { float a = i * Mathf.PI / 2 / c; p.Add(new Vector3(rear + rr - Mathf.Sin(a) * rr, y, -(half - rr + Mathf.Cos(a) * rr))); }
            for (int i = 0; i <= 4; i++) p.Add(new Vector3(rear - bow * .5f * Mathf.Sin(i / 4f * Mathf.PI), y, Mathf.Lerp(rr - half, half - rr, i / 4f))); for (int i = c - 1; i > 0; i--) { float a = i * Mathf.PI / 2 / c; p.Add(new Vector3(rear + rr - Mathf.Sin(a) * rr, y, half - rr + Mathf.Cos(a) * rr)); } p.Add(p[0]); return p.ToArray();
        }
        enum Zone { Side, Front, Rear }
        /// <summary>Which part of the outline a segment is on, and for the long sides which stretch between two stops.</summary>
        static (Zone zone, int stretch) Where(int seg, int stops) { int side = stops - 1, front = 16; if (seg < side) return (Zone.Side, seg); if (seg < side + front) return (Zone.Front, 0); int s2 = seg - side - front; if (s2 < side) return (Zone.Side, side - 1 - s2); return (Zone.Rear, 0); }
        static void Trim(MeshKit k, Vector3[] line, float r, Material m, float out_ = .006f) { for (int i = 0; i < line.Length - 1; i++) { var a = line[i]; var b = line[i + 1]; if ((a - b).sqrMagnitude < 1e-6f) continue; Vector3 O(Vector3 v) { var d = new Vector3(0, 0, Mathf.Sign(v.z)); return v + (Mathf.Abs(v.z) > .3f ? d * out_ : new Vector3(Mathf.Sign(v.x), 0, 0) * out_); } k.Rod(O(a), O(b), r, m, 6); } }

        /// <summary>One cross-section of a car's lower body: half width, height of the shoulder, height in the middle.</summary>
        readonly struct Rib { public readonly float X, W, Shoulder, Top; public Rib(float x, float w, float s, float t) { X = x; W = w; Shoulder = s; Top = t; } }
        static void Tub(MeshKit k, float sill, float lo, float hi, Material paint, Material band, params Rib[] ribs)
        {
            foreach (int s in new[] { -1, 1 })
            {
                var g = ribs.Select(r => new[] { new Vector2(r.W * .86f, sill), new Vector2(r.W * .965f, sill + .05f), new Vector2(r.W * .995f, Mathf.Min(lo, r.Shoulder - .22f)), new Vector2(r.W, Mathf.Min(hi, r.Shoulder - .12f)), new Vector2(r.W * .985f, r.Shoulder - .06f), new Vector2(r.W * .955f, r.Shoulder - .012f), new Vector2(r.W * .9f, r.Shoulder), new Vector2(r.W * .82f, Mathf.Lerp(r.Shoulder, r.Top, .55f)), new Vector2(r.W * .6f, Mathf.Lerp(r.Shoulder, r.Top, .92f)), new Vector2(r.W * .3f, r.Top), new Vector2(0, r.Top + .006f) }.Select(p => new Vector3(r.X, p.y, p.x * s)).ToArray()).ToArray();
                k.Skin(g, (i, j) => j == 2 ? band : paint, new Vector3(0, .6f, 0));
            }
            foreach (var r in new[] { ribs[0], ribs[^1] }) { Vector3 V(float y, float w) => new(r.X, y, r.W * w); var (a, b, c, d) = (V(sill, .86f), V(r.Shoulder, .9f), V(r.Shoulder, -.9f), V(sill, -.86f)); if (r.X > 0) k.Quad(d, c, b, a, paint); else k.Quad(a, b, c, d, paint); }
        }
        static void Wheel(MeshKit k, float x, float z, float r, float body, Material arch, bool whitewall = false, bool cap = true, float width = .2f, Material rim = null)
        {
            int s = z > 0 ? 1 : -1; float edge = body + .006f; const int n = 20; if (arch) for (int i = 0; i < n; i++)
            {   // the opening in the bodywork, and its rolled lip
                float a0 = Mathf.Lerp(3, 177, i / (float)n) * Mathf.Deg2Rad, a1 = Mathf.Lerp(3, 177, (i + 1f) / n) * Mathf.Deg2Rad; float R = r + .075f; Vector3 At(float a, float q, float o) => new(x + Mathf.Cos(a) * q, r + Mathf.Sin(a) * q, s * (edge + o)); if (s < 0) k.Tri(new Vector3(x, r, s * edge), At(a1, R, 0), At(a0, R, 0), Dark); else k.Tri(new Vector3(x, r, s * edge), At(a0, R, 0), At(a1, R, 0), Dark); k.Rod(At(a0, R, .004f), At(a1, R, .004f), .014f, arch, 6);
            }
            var old = k.M; k.M = old * Matrix4x4.TRS(new Vector3(x, r, s * (edge - width * .35f)), Quaternion.Euler(s * 90, 0, 0), Vector3.one); float h = width * .5f; k.Lathe(Vector3.zero, S.Rubber, 32, new(0, -h), new(r * .9f, -h), new(r, -h * .6f), new(r, h * .55f), new(r * .93f, h * .92f), new(r * .68f, h)); if (whitewall) k.Lathe(Vector3.zero, White, 32, new(r * .9f, h * .955f), new(r * .74f, h * 1.012f)); else for (int i = 0; i < 3; i++) k.Lathe(Vector3.zero, Dark, 32, new(r * 1.003f, h * (-.4f + i * .35f)), new(r * 1.003f, h * (-.34f + i * .35f)));
            k.Lathe(Vector3.zero, cap ? Bright : rim ? rim : arch, 28, new(r * .69f, h * .98f), new(r * .64f, h * .78f), new(r * .5f, h * .7f), new(r * .44f, h * .95f), new(r * .3f, h * 1.12f), new(0, h * 1.18f)); if (!cap) for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Lathe(new Vector3(Mathf.Cos(a) * r * .28f, h * 1.02f, Mathf.Sin(a) * r * .28f), S.Iron, 8, new(.022f, 0), new(.022f, .04f), new(0, .045f)); } k.M = old;
        }
        static void Round(MeshKit k, Vector3 at, float yaw, float r, Material lens, Material rim) { var old = k.M; k.M = old * Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, -90), Vector3.one); k.Lathe(Vector3.zero, rim, 24, new(r * 1.28f, -.05f), new(r * 1.3f, .015f), new(r * 1.12f, .045f), new(r, .025f)); k.Lathe(Vector3.zero, lens, 24, new(r * 1.02f, .02f), new(r * .7f, .055f), new(0, .072f)); k.M = old; }
        static void Bumper(MeshKit k, float x, float y, float half, float h, bool guards) { int d = x > 0 ? 1 : -1; k.Soft(new Vector3(x, y, 0), new Vector3(.09f, h, half * 2 - .26f), h * .32f, Bright, 4); foreach (int s in new[] { -1, 1 }) { var o = k.M; k.M = o * Matrix4x4.TRS(new Vector3(x - d * .075f, y, s * (half - .1f)), Quaternion.Euler(0, s * d * 32, 0), Vector3.one); k.Soft(Vector3.zero, new Vector3(.085f, h * .96f, .34f), h * .32f, Bright, 4); k.M = o; if (guards) k.Soft(new Vector3(x + d * .045f, y + .03f, s * half * .42f), new Vector3(.09f, h * 1.75f, .1f), .035f, Bright, 4); } }
        static void Seam(MeshKit k, float x, float y0, float y1, float half0, float half1) { foreach (int s in new[] { -1, 1 }) k.Rod(new Vector3(x, y0, s * (half0 + .001f)), new Vector3(x, y1, s * (half1 + .001f)), .005f, Seal, 4); }
        static void Handle(MeshKit k, float x, float y, float half) { foreach (int s in new[] { -1, 1 }) { k.Soft(new Vector3(x, y, s * (half + .03f)), new Vector3(.17f, .028f, .022f), .009f, Bright, 2); foreach (int t in new[] { -1, 1 }) k.Rod(new Vector3(x + t * .065f, y, s * half), new Vector3(x + t * .065f, y, s * (half + .03f)), .011f, Bright, 6); } }
        static void Plate(MeshKit k, float x, float y) { float d = Mathf.Sign(x); k.Soft(new Vector3(x, y, 0), new Vector3(.018f, .15f, .31f), .007f, Bright, 1); k.BoxAt(new Vector3(x + d * .011f, y, 0), new Vector3(.004f, .12f, .275f), Cream); for (int i = 0; i < 6; i++) if (i != 3) k.BoxAt(new Vector3(x + d * .014f, y, -.1f + i * .04f), new Vector3(.004f, .06f, .018f), Green); }
        static void Mirror(MeshKit k, float x, float y, float half) { foreach (int s in new[] { -1, 1 }) { k.Rod(new Vector3(x, y - .05f, s * half), new Vector3(x + .05f, y + .04f, s * (half + .15f)), .008f, Bright, 6); Round(k, new Vector3(x + .05f, y + .05f, s * (half + .17f)), 180, .062f, DarkLamp, Bright); } }

        // ---- the station's van ------------------------------------------------------------------------------------

        /// <summary>A forward-control panel van: two colours, split glass round the nose, instrument cases and an aerial on the roof.</summary>
        public static MeshKit Van()
        {
            var k = new MeshKit(); var t = new[] { 0f, .035f, .30f, .335f, .60f, .66f, .70f, .955f, 1f }; Vector3[] P(float y, float r, float f, float w, float c = .24f) => Plan(y, r, f, w, .12f, c, t);
            var g = new[] { P(.3f, -2.12f, 2.1f, .86f), P(.36f, -2.2f, 2.2f, .95f), P(.62f, -2.23f, 2.26f, .985f), P(1.02f, -2.23f, 2.27f, .985f), P(1.1f, -2.225f, 2.25f, .975f), P(1.2f, -2.21f, 2.2f, .955f, .27f), P(1.72f, -2.15f, 1.96f, .895f, .3f), P(1.82f, -2.13f, 1.9f, .875f, .32f), P(1.94f, -2.07f, 1.8f, .81f, .36f), P(2.02f, -1.94f, 1.62f, .66f, .36f), P(2.055f, -1.7f, 1.3f, .4f, .3f), P(2.06f, -1.2f, .9f, 0) };
            k.Skin(g, (i, j) => { var (z, n) = Where(j, t.Length); if (i == 5) { if (z == Zone.Front || z == Zone.Side && n is 1 or 3 or 6 && z == Zone.Side) return Glass; if (z == Zone.Rear) return Cream; } return i < 4 ? Green : Cream; }, new Vector3(0, 1.1f, 0));
            Trim(k, g[4], .013f, Bright); Trim(k, g[5], .009f, Seal, .003f); Trim(k, g[6], .009f, Seal, .003f); Trim(k, g[7], .014f, Cream, .012f); k.BoxAt(new Vector3(2.12f, 1.46f, 0), new Vector3(.07f, .55f, .045f), Cream);   // rain gutter, and the post between the front glasses
            foreach (int s in new[] { -1, 1 }) { k.Quad(new Vector3(-2.24f, 1.24f, s * .16f), new Vector3(-2.185f, 1.66f, s * .16f), new Vector3(-2.185f, 1.66f, s * .68f), new Vector3(-2.24f, 1.24f, s * .7f), Glass); k.Quad(new Vector3(-2.24f, 1.24f, s * .7f), new Vector3(-2.185f, 1.66f, s * .68f), new Vector3(-2.185f, 1.66f, s * .16f), new Vector3(-2.24f, 1.24f, s * .16f), Glass); Round(k, new Vector3(2.29f, .8f, s * .66f), 0, .1f, Lamp, Bright); Round(k, new Vector3(2.27f, .57f, s * .7f), 0, .036f, Amber, Bright); k.Soft(new Vector3(-2.24f, .86f, s * .8f), new Vector3(.05f, .2f, .085f), .024f, Tail, 3); k.Soft(new Vector3(-2.25f, .72f, s * .8f), new Vector3(.05f, .07f, .1f), .02f, Bright, 2); k.Rod(new Vector3(2.215f, 1.23f, s * .42f), new Vector3(2.13f, 1.55f, s * .16f), .007f, S.Iron, 5); }
            k.Rod(new Vector3(-2.243f, .42f, 0), new Vector3(-2.17f, 1.75f, 0), .006f, Seal, 4); k.Soft(new Vector3(-2.255f, 1.02f, .08f), new Vector3(.03f, .035f, .14f), .012f, Bright, 2); foreach (var (x, w0, w1) in new[] { (.62f, .985f, .9f), (1.62f, .985f, .9f), (-.62f, .985f, .9f), (-1.62f, .985f, .9f) }.Take(3)) Seam(k, x, .4f, 1.76f, w0, w1); Handle(k, .8f, 1.0f, .985f); Handle(k, -.45f, 1.0f, .985f); Mirror(k, 1.72f, 1.32f, .93f);
            Bumper(k, 2.33f, .46f, .98f, .13f, false); Bumper(k, -2.3f, .46f, .98f, .13f, false); Plate(k, 2.385f, .47f); Plate(k, -2.27f, .68f); for (int i = 0; i < 4; i++) k.Soft(new Vector3(2.305f, .72f + i * .045f, 0), new Vector3(.018f, .016f, .74f), .005f, Bright, 1); Round(k, new Vector3(2.3f, 1.0f, 0), 0, .055f, Cream, Bright);
            foreach (float x in new[] { -1.32f, 1.42f }) foreach (int s in new[] { -1, 1 }) Wheel(k, x, s, .335f, .985f, Green); k.Box(new Vector3(-2.05f, .24f, -.8f), new Vector3(2.0f, .34f, .8f), Dark);
            foreach (int s in new[] { -1, 1 }) { k.Rod(new Vector3(-1.95f, 2.24f, s * .68f), new Vector3(.95f, 2.24f, s * .68f), .016f, Bright); foreach (float x in new[] { -1.85f, -.5f, .85f }) k.Rod(new Vector3(x, 1.93f, s * .74f), new Vector3(x, 2.24f, s * .68f), .013f, S.Iron); } for (int i = 0; i < 6; i++) k.Rod(new Vector3(-1.9f + i * .55f, 2.21f, -.68f), new Vector3(-1.9f + i * .55f, 2.21f, .68f), .012f, S.Iron, 6);
            Case(k, new Vector3(-1.25f, 2.36f, .16f), new Vector3(.96f, .24f, .56f), S.Leather); Case(k, new Vector3(-.2f, 2.34f, -.2f), new Vector3(.7f, .2f, .46f), Green); k.Rod(new Vector3(-1.95f, 2.2f, -.6f), new Vector3(-2.05f, 3.6f, -.62f), .007f, S.Iron, 5); k.Rod(new Vector3(1.3f, 2.0f, .5f), new Vector3(1.3f, 2.14f, .5f), .02f, Bright); Round(k, new Vector3(1.34f, 2.2f, .5f), 0, .1f, DarkLamp, Bright); return k;
        }
        static void Case(MeshKit k, Vector3 c, Vector3 s, Material m) { k.Soft(c, s, .025f, m, 2); foreach (float t in new[] { -.3f, .3f }) k.BoxAt(c + new Vector3(s.x * t, 0, 0), new Vector3(.03f, s.y + .008f, s.z + .008f), S.Iron); }

        // ---- the county ambulance -----------------------------------------------------------------------------------

        /// <summary>A long professional car on a limousine chassis: raised roof, wrapped windscreen, curtained windows, small fins, beacons.</summary>
        public static MeshKit Ambulance()
        {
            var k = new MeshKit(); Tub(k, .3f, .66f, .8f, White, Red, new Rib(3.06f, .9f, .9f, .86f), new Rib(3.0f, .95f, .96f, .95f), new Rib(2.8f, .985f, 1.0f, 1.01f), new Rib(2.2f, 1.0f, 1.02f, 1.05f), new Rib(1.4f, 1.0f, 1.03f, 1.08f), new Rib(.5f, 1.0f, 1.03f, 1.0f), new Rib(-1.2f, 1.0f, 1.03f, 1.0f), new Rib(-2.0f, 1.0f, 1.05f, 1.0f), new Rib(-2.6f, .99f, 1.13f, .98f), new Rib(-2.95f, .97f, 1.2f, .95f), new Rib(-3.08f, .94f, 1.22f, .93f));
            var t = new[] { 0f, .03f, .235f, .265f, .47f, .50f, .735f, .765f, .955f, 1f }; Vector3[] P(float y, float r, float f, float w, float c = .4f) => Plan(y, r, f, w, .2f, c, t);
            var g = new[] { P(.98f, -2.88f, 1.62f, .9f), P(1.08f, -2.88f, 1.55f, .89f), P(1.64f, -2.78f, .98f, .82f, .42f), P(1.72f, -2.76f, .9f, .81f, .42f), P(1.92f, -2.74f, .72f, .78f, .42f), P(2.03f, -2.68f, .55f, .7f, .4f), P(2.09f, -2.5f, .3f, .5f, .35f), P(2.11f, -2.0f, -.2f, 0) };
            k.Skin(g, (i, j) => { if (i != 1) return White; var (z, n) = Where(j, t.Length); return z == Zone.Front ? Glass : z == Zone.Side ? n is 1 or 3 ? Curtain : n is 5 or 7 ? Glass : White : White; }, new Vector3(-.6f, 1.3f, 0));
            Trim(k, g[1], .011f, Bright); Trim(k, g[2], .01f, Bright); Trim(k, g[3], .015f, White, .014f); foreach (int s in new[] { -1, 1 })
            {
                k.Quad(new Vector3(-2.9f, 1.12f, s * .05f), new Vector3(-2.82f, 1.62f, s * .05f), new Vector3(-2.82f, 1.62f, s * .6f), new Vector3(-2.9f, 1.12f, s * .62f), Curtain); k.Quad(new Vector3(-2.9f, 1.12f, s * .62f), new Vector3(-2.82f, 1.62f, s * .6f), new Vector3(-2.82f, 1.62f, s * .05f), new Vector3(-2.9f, 1.12f, s * .05f), Curtain);
                foreach (float z in new[] { .56f, .78f }) Round(k, new Vector3(3.08f, .78f, s * z), 0, .078f, DarkLamp, Bright); k.Soft(new Vector3(-3.09f, 1.02f, s * .9f), new Vector3(.07f, .3f, .1f), .04f, Tail, 4); k.Soft(new Vector3(-3.09f, .7f, s * .82f), new Vector3(.06f, .12f, .2f), .03f, Bright, 3);
                k.Soft(new Vector3(-.6f, .62f, s * 1.003f), new Vector3(4.2f, .022f, .014f), .006f, Bright, 1); k.Soft(new Vector3(-.6f, .835f, s * 1.004f), new Vector3(4.9f, .02f, .014f), .006f, Bright, 1); k.Rod(new Vector3(1.5f, 1.1f, s * .5f), new Vector3(1.2f, 1.42f, s * .2f), .007f, S.Iron, 5);
                Round(k, new Vector3(.55f, 1.98f, s * .55f), 0, .075f, Beacon, Bright); Round(k, new Vector3(-2.7f, 1.95f, s * .55f), 180, .06f, Beacon, Bright);
                float cx = -1.75f, cy = .73f; k.BoxAt(new Vector3(cx, cy, s * 1.004f), new Vector3(.46f, .46f, .008f), White); k.BoxAt(new Vector3(cx, cy, s * 1.01f), new Vector3(.36f, .115f, .008f), Red); k.BoxAt(new Vector3(cx, cy, s * 1.01f), new Vector3(.115f, .36f, .008f), Red);
            }
            foreach (float x in new[] { 1.05f, .08f, -1.05f }) Seam(k, x, .36f, 1.02f, 1.0f, .96f); Handle(k, .22f, .93f, 1.0f); Handle(k, -.9f, .93f, 1.0f); Mirror(k, 1.0f, 1.12f, .96f);
            k.Soft(new Vector3(3.07f, .8f, 0), new Vector3(.03f, .22f, .88f), .012f, Dark, 1); for (int i = 0; i < 5; i++) k.Soft(new Vector3(3.09f, .71f + i * .045f, 0), new Vector3(.02f, .014f, .86f), .005f, Bright, 1); for (int i = 0; i < 9; i++) k.Soft(new Vector3(3.092f, .8f, -.4f + i * .1f), new Vector3(.016f, .21f, .012f), .004f, Bright, 1); k.Rod(new Vector3(2.95f, 1.0f, 0), new Vector3(1.6f, 1.085f, 0), .012f, Bright, 6);
            Bumper(k, 3.17f, .5f, 1.0f, .17f, true); Bumper(k, -3.19f, .5f, .98f, .17f, true); Plate(k, -3.1f, .84f); foreach (float x in new[] { -1.72f + .02f, 2.0f }) foreach (int s in new[] { -1, 1 }) Wheel(k, x == 2.0f ? x : -2.35f + .45f - .1f, s, .355f, 1.0f, White, true); k.Box(new Vector3(-2.9f, .22f, -.78f), new Vector3(2.9f, .32f, .78f), Dark);
            k.Lathe(new Vector3(.12f, 2.08f, 0), Bright, 24, new(.13f, 0), new(.13f, .035f), new(.1f, .05f)); k.Lathe(new Vector3(.12f, 2.13f, 0), Beacon, 24, new(.1f, 0), new(.1f, .1f), new(.075f, .17f), new(0, .19f)); var o = k.M; k.M = o * Matrix4x4.TRS(new Vector3(.42f, 2.13f, 0), Quaternion.Euler(0, 0, -90), Vector3.one); k.Lathe(Vector3.zero, Bright, 20, new(.03f, -.16f), new(.07f, -.1f), new(.07f, 0), new(.12f, .12f), new(.1f, .1f), new(0, .02f)); k.M = o; k.Rod(new Vector3(-2.2f, 2.05f, .5f), new Vector3(-2.35f, 3.0f, .52f), .006f, S.Iron, 5); return k;
        }

        // ---- farm and works -----------------------------------------------------------------------------------------

        /// <summary>A well used pick-up with a slatted bed.</summary>
        public static MeshKit Pickup()
        {
            var k = new MeshKit(); Tub(k, .42f, .7f, .82f, Blue, Blue, new Rib(2.36f, .8f, .92f, .88f), new Rib(2.3f, .86f, .98f, 1.0f), new Rib(2.0f, .9f, 1.02f, 1.1f), new Rib(1.2f, .91f, 1.05f, 1.16f), new Rib(.75f, .91f, 1.06f, 1.16f), new Rib(-.32f, .91f, 1.06f, 1.0f)); var t = new[] { 0f, .1f, .88f, 1f }; Vector3[] P(float y, float r, float f, float w, float c = .22f) => Plan(y, r, f, w, .14f, c, t);
            var g = new[] { P(1.02f, -.36f, 1.0f, .88f), P(1.14f, -.36f, .95f, .86f), P(1.62f, -.3f, .68f, .76f), P(1.7f, -.28f, .64f, .75f), P(1.8f, -.2f, .52f, .66f), P(1.84f, 0, .3f, .3f), P(1.845f, .1f, .16f, 0) }; k.Skin(g, (i, j) => { if (i != 1) return i > 2 ? White : Blue; var (z, n) = Where(j, t.Length); return z == Zone.Side ? n == 1 ? Glass : Blue : Glass; }, new Vector3(.3f, 1.3f, 0)); Trim(k, g[1], .009f, Seal, .003f); Trim(k, g[2], .009f, Seal, .003f); Trim(k, g[3], .012f, Blue, .01f);
            k.Box(new Vector3(-2.35f, .72f, -.72f), new Vector3(-.42f, .78f, .72f), S.BarnWood); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) k.Box(new Vector3(-2.35f, .82f + i * .15f, s * .72f - .02f), new Vector3(-.42f, .93f + i * .15f, s * .72f + .02f), S.BarnWood); foreach (float x in new[] { -2.3f, -1.4f, -.5f }) k.BoxAt(new Vector3(x, 1.0f, s * .75f), new Vector3(.05f, .6f, .035f), S.Iron); Round(k, new Vector3(2.35f, .82f, s * .62f), 0, .1f, DarkLamp, Bright); k.Soft(new Vector3(-2.38f, .82f, s * .8f), new Vector3(.04f, .12f, .09f), .02f, Tail, 3); k.Soft(new Vector3(-1.45f, .8f, s * .86f), new Vector3(.92f, .1f, .24f), .05f, Blue, 4); }
            for (int i = 0; i < 3; i++) k.Box(new Vector3(-2.37f, .82f + i * .15f, -.72f), new Vector3(-2.33f, .93f + i * .15f, .72f), S.BarnWood); for (int i = 0; i < 5; i++) k.Soft(new Vector3(2.37f, .7f + i * .05f, 0), new Vector3(.02f, .018f, .9f), .005f, Cream, 1); Seam(k, .82f, .5f, 1.06f, .91f, .88f); Seam(k, -.2f, .5f, 1.06f, .91f, .88f); Handle(k, -.05f, .96f, .91f); Mirror(k, .8f, 1.18f, .88f); Bumper(k, 2.45f, .52f, .9f, .13f, false); Plate(k, 2.51f, .52f); foreach (int s in new[] { -1, 1 }) { Wheel(k, 1.6f, s, .36f, .91f, Blue, cap: false); Wheel(k, -1.45f, s, .36f, .82f, null, cap: false, rim: Rust); } k.Box(new Vector3(-2.3f, .4f, -.4f), new Vector3(2.1f, .6f, .4f), Dark);
            foreach (var (x, z) in new[] { (-1.9f, .3f), (-1.5f, -.25f) }) k.Lathe(new Vector3(x, .78f, z), Rust, 20, new(0, 0), new(.2f, 0), new(.2f, .55f), new(.18f, .55f), new(0, .53f)); return k;
        }
        /// <summary>A quarry tipper: bonnet, narrow cab, ribbed steel body, double rear wheels.</summary>
        public static MeshKit Tipper(bool loaded = true)
        {
            var k = new MeshKit(); Tub(k, .7f, 1.0f, 1.2f, Yellow, Yellow, new Rib(3.3f, .62f, 1.42f, 1.42f), new Rib(3.2f, .68f, 1.5f, 1.54f), new Rib(2.4f, .74f, 1.56f, 1.66f), new Rib(1.7f, .86f, 1.58f, 1.7f), new Rib(.5f, 1.0f, 1.5f, 1.5f)); var t = new[] { 0f, .14f, .86f, 1f }; Vector3[] P(float y, float r, float f, float w) => Plan(y, r, f, w, .1f, .16f, t);
            var g = new[] { P(.75f, .42f, 1.75f, 1.02f), P(1.62f, .42f, 1.78f, 1.02f), P(2.2f, .44f, 1.62f, .97f), P(2.3f, .44f, 1.6f, .95f), P(2.4f, .55f, 1.5f, .82f), P(2.42f, .8f, 1.2f, 0) }; k.Skin(g, (i, j) => { if (i != 1) return Yellow; var (z, n) = Where(j, t.Length); return z == Zone.Front || z == Zone.Side && n == 1 ? Glass : Yellow; }, new Vector3(1.1f, 1.5f, 0)); Trim(k, g[1], .011f, Seal, .003f); Trim(k, g[2], .011f, Seal, .003f); Seam(k, 1.62f, .8f, 1.6f, 1.02f, 1.02f); Seam(k, .58f, .8f, 1.6f, 1.02f, 1.02f); Handle(k, .75f, 1.45f, 1.02f); Mirror(k, 1.6f, 1.9f, 1.0f);
            foreach (int s in new[] { -1, 1 })
            {   // body sides lean out; ribs; mudguards; lamps
                Vector3 V(float x, float y, float z) => new(x, y, s * z); void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { k.Quad(a, b, c, d, Yellow); k.Quad(d, c, b, a, Rust); } Panel(V(-3.2f, 1.2f, 1.0f), V(-3.35f, 2.15f, 1.2f), V(.2f, 2.15f, 1.2f), V(.2f, 1.2f, 1.0f)); k.Box(new Vector3(-3.4f, 2.12f, s > 0 ? 1.14f : -1.26f), new Vector3(.26f, 2.22f, s > 0 ? 1.26f : -1.14f), Yellow); for (int i = 0; i < 6; i++) k.Rod(V(-3.05f + i * .62f, 1.18f, 1.03f), V(-3.12f + i * .62f, 2.15f, 1.24f), .045f, Yellow, 6);
                Wheel(k, 2.35f, s, .5f, .98f, null, cap: false, width: .28f, rim: Yellow); Wheel(k, -1.5f, s, .5f, 1.0f, null, cap: false, width: .5f, rim: Yellow); Wheel(k, -2.62f, s, .5f, 1.0f, null, cap: false, width: .5f, rim: Yellow); k.Soft(new Vector3(2.35f, 1.13f, s * .87f), new Vector3(1.25f, .08f, .36f), .035f, Yellow, 3); Round(k, new Vector3(3.24f, 1.1f, s * .82f), 0, .12f, DarkLamp, S.Iron); k.Box(new Vector3(-3.3f, .85f, s * .42f - .07f), new Vector3(3.2f, 1.08f, s * .42f + .07f), S.Iron);
            }
            k.Box(new Vector3(-3.2f, 1.14f, -1.0f), new Vector3(.2f, 1.2f, 1.0f), Rust); k.Quad(new Vector3(.2f, 1.2f, 1f), new Vector3(.2f, 2.5f, 1.2f), new Vector3(.2f, 2.5f, -1.2f), new Vector3(.2f, 1.2f, -1f), Rust); k.Quad(new Vector3(.24f, 1.2f, -1f), new Vector3(.24f, 2.5f, -1.2f), new Vector3(.24f, 2.5f, 1.2f), new Vector3(.24f, 1.2f, 1f), Yellow); k.Box(new Vector3(.2f, 2.46f, -1.2f), new Vector3(1.35f, 2.52f, 1.2f), Yellow); k.Quad(new Vector3(-3.2f, 1.2f, -1), new Vector3(-3.35f, 2.1f, -1.2f), new Vector3(-3.35f, 2.1f, 1.2f), new Vector3(-3.2f, 1.2f, 1), Yellow);
            for (int i = 0; i < 9; i++) k.Soft(new Vector3(3.32f, .95f + i * .06f, 0), new Vector3(.02f, .025f, .98f), .008f, S.Iron, 1); k.Soft(new Vector3(3.42f, .72f, 0), new Vector3(.12f, .24f, 2.05f), .03f, S.Iron, 2); k.Rod(new Vector3(1.9f, 1.2f, .95f), new Vector3(1.9f, 2.75f, .95f), .045f, S.Iron);
            if (loaded) { var r = new System.Random(5); for (int i = 0; i < 46; i++) { float x = -2.9f + (float)r.NextDouble() * 2.8f, z = -.85f + (float)r.NextDouble() * 1.7f, q = .16f + (float)r.NextDouble() * .3f; var o = k.M; k.M = o * Matrix4x4.TRS(new Vector3(x, 1.5f + (1 - Mathf.Abs(z)) * .5f * (1 - Mathf.Abs(x + 1.5f) / 2.2f), z), Quaternion.Euler((float)r.NextDouble() * 360, (float)r.NextDouble() * 360, 0), Vector3.one); k.Soft(Vector3.zero, new Vector3(q * 1.6f, q * 1.1f, q * 1.3f), q * .2f, S.Rock, 1); k.M = o; } }
            return k;
        }
    }
}

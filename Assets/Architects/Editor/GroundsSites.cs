using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>What stands outside at each site: garden beds, gravestones, the mill wheel, the ambulance yard.</summary>
    sealed partial class Grounds
    {
        void Details() { switch (Layout.Site.Key) { case "Chapel": Graveyard(); break; case "Mill": Pond(); break; case "Hospital": WardGarden(); break; case "Quarry": Workings(); break; case "Transmitter": Mast(); break; case "Motel": Court(); break; case "Estate": Park(); break; default: Beds(); Corn(); break; } }

        /// <summary>Iron railings instead of pickets, for the chapel and the hospital.</summary>
        bool Railings(MeshKit k, int d, int x, int z)
        {
            if (Layout.Site.Key is "Transmitter" or "Motel")
            {   // chain link on steel posts, with a strand of barbed wire
                var b = d == 0 ? new Vector3(x + 1, 0, z) : new Vector3(x, 0, z + 1); var v = d == 0 ? Vector3.forward : Vector3.right; foreach (var p in new[] { b, b + v }) k.Rod(p, p + Vector3.up * 1.75f, .035f, S.Tin, 6); foreach (float y in new[] { .08f, 1.5f, 1.68f }) k.Rod(b + Vector3.up * y, b + v + Vector3.up * y, y > 1.6f ? .008f : .016f, S.Tin, 4);
                for (int i = 0; i < 7; i++) foreach (int t in new[] { -1, 1 }) { float u0 = i / 7f, len = Mathf.Min(1.42f, t > 0 ? (1 - u0) * 1.42f : u0 * 1.42f + .2f); if (len > .15f) k.Rod(b + v * u0 + Vector3.up * .08f, b + v * Mathf.Clamp01(u0 + t * len / 1.42f) + Vector3.up * (.08f + len), .006f, S.Tin, 3); if (i > 0) k.Rod(b + v * (t > 0 ? 0 : 1) + Vector3.up * (.08f + i * .2f), b + v * (t > 0 ? 1 - i / 7f : i / 7f) + Vector3.up * 1.5f, .006f, S.Tin, 3); } return true;
            }
            if (Layout.Site.Key is not ("Chapel" or "Hospital" or "Estate")) return false;
            var a = d == 0 ? new Vector3(x + 1, 0, z) : new Vector3(x, 0, z + 1); var u = d == 0 ? Vector3.forward : Vector3.right; var s = d == 0 ? Vector3.right : Vector3.forward;
            k.BoxAt(a + u * .5f + Vector3.up * .1f, u + s * .22f + Vector3.up * .3f, S.Plinth); foreach (float y in new[] { .42f, 1.08f }) k.BoxAt(a + u * .5f + Vector3.up * y, u + (s + Vector3.up) * .035f, S.Iron);
            for (int i = 0; i < 7; i++) { if (r.NextDouble() < .05) continue; var p = a + u * ((i + .5f) / 7); k.Rod(p + Vector3.up * .2f, p + Vector3.up * 1.24f, .011f, S.Iron, 5); k.Lathe(p + Vector3.up * 1.22f, S.Iron, 5, new(.022f, 0), new(.026f, .03f), new(0, .11f)); } k.BoxAt(a + Vector3.up * .68f, new Vector3(.06f, 1.36f, .06f), S.Iron); return true;
        }

        /// <summary>Last summer's corn, higher than a man, with lanes between the rows: nothing sees across it.</summary>
        void Corn()
        {
            var leaf = S.Blade("CornLeaf", new Color(.5f, .45f, .2f)); var stalk = S.Blade("CornStalk", new Color(.36f, .36f, .15f));
            for (int row = 0; row < 4; row++) foreach (var (a, b) in new[] { (2f, 6.9f), (8.1f, 12f) })
            {
                var k = new MeshKit(); float z = 19.5f + row * 2; for (float x = a + .15f; x < b; x += .2f) for (int d = -1; d <= 1; d++)
                {
                    var p = new Vector3(x + R(-.06f, .06f), 0, z + d * .24f + R(-.06f, .06f)); float h = R(1.7f, 2.25f); var lean = new Vector3(R(-.12f, .12f), 0, R(-.12f, .12f)); k.Blade(p, new Vector3(.02f, 0, .012f), lean, h, stalk);
                    for (int i = 0; i < 6; i++) { float an = R(0, 6.28f), y = h * R(.2f, .85f); var o = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); k.Blade(p + lean * (y / h) + Vector3.up * y, new Vector3(-o.z, 0, o.x) * .03f, o * R(.35f, .6f), R(.1f, .4f), leaf); }
                }
                k.Make("Corn", root); Block(new Vector3((a + b) / 2, 0, z), new Vector3(b - a, 2.1f, .8f));
            }
        }

        void Graveyard()
        {
            var plots = new[] { 32.6f, 34.4f, 39.4f, 41.4f }; int n = 0;
            for (int row = 0; row < 6; row++) for (int c = 0; c < 4; c++)
            {
                float x = plots[c] + R(-.12f, .12f), z = 15.9f + row * 3.3f + R(-.15f, .15f); if (c >= 2 && row is (2 or 3)) continue;   // the vault stands here
                var k = new MeshKit { M = Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.Euler(R(-7, 5), R(-6, 6), R(-5, 5)), Vector3.one) }; float w = R(.55f, .8f), h = R(.75f, 1.15f); int kind = n++ % 4;
                if (kind == 0) { k.Soft(new Vector3(0, h / 2, 0), new Vector3(w, h, .14f), .06f, S.Plinth, 3); var old = k.M; k.M *= Matrix4x4.TRS(new Vector3(0, h - .04f, 0), Quaternion.Euler(90, 0, 0), Vector3.one); k.Lathe(new Vector3(0, -.07f, 0), S.Plinth, 24, new(0, 0), new(w / 2, 0), new(w / 2, .14f), new(0, .14f)); k.M = old; }
                else if (kind == 1) { k.Soft(new Vector3(0, .14f, 0), new Vector3(w, .28f, .4f), .02f, S.Concrete, 1); k.BoxAt(new Vector3(0, .9f, 0), new Vector3(.15f, 1.3f, .13f), S.Plinth); k.BoxAt(new Vector3(0, 1.15f, 0), new Vector3(.68f, .15f, .13f), S.Plinth); }
                else if (kind == 2) { k.Soft(new Vector3(0, h * .4f, 0), new Vector3(w, h * .8f, .16f), .02f, S.Concrete, 1); k.Soft(new Vector3(0, .08f, 0), new Vector3(w + .2f, .16f, .36f), .02f, S.Plinth, 1); }
                else { k.Rod(new Vector3(0, 0, 0), new Vector3(0, 1.0f, 0), .035f, S.Boards, 6); k.BoxAt(new Vector3(0, .74f, 0), new Vector3(.5f, .07f, .05f), S.Boards); }
                var g = k.Make("Gravestone", root); Block(new Vector3(x, 0, z), new Vector3(.95f, h, .75f)); var m = new MeshKit(); m.Soft(new Vector3(x, .0f, z - 1.05f), new Vector3(.95f, .3f, 1.75f), .13f, n % 7 == 3 ? S.Pile : S.Moss, 3); m.Make("Grave", root);
            }
            // the fresh one: open, with the spade still in the heap
            var open = new MeshKit(); open.Box(new Vector3(36.35f, -.02f, 29.0f), new Vector3(37.55f, .015f, 31.0f), S.Hole); open.Soft(new Vector3(35.6f, .16f, 30), new Vector3(1.0f, .6f, 2.1f), .28f, S.Pile, 4); open.Make("Open grave", root); Block(new Vector3(35.6f, 0, 30), new Vector3(.9f, .5f, 1.9f));
            // the Ashby vault
            var v = new MeshKit(); v.Box(new Vector3(38.6f, 0, 22.6f), new Vector3(41.6f, 2.5f, 25.6f), S.Plinth); v.Box(new Vector3(38.3f, 0, 22.3f), new Vector3(41.9f, .25f, 25.9f), S.Concrete); v.Box(new Vector3(38.4f, 2.5f, 22.4f), new Vector3(41.8f, 2.7f, 25.8f), S.Concrete); v.Tri(new Vector3(38.4f, 2.7f, 25.8f), new Vector3(38.4f, 3.6f, 24.1f), new Vector3(38.4f, 2.7f, 22.4f), S.Plinth); v.Tri(new Vector3(41.8f, 2.7f, 22.4f), new Vector3(41.8f, 3.6f, 24.1f), new Vector3(41.8f, 2.7f, 25.8f), S.Plinth);
            v.Quad(new Vector3(38.4f, 2.7f, 22.4f), new Vector3(38.4f, 3.6f, 24.1f), new Vector3(41.8f, 3.6f, 24.1f), new Vector3(41.8f, 2.7f, 22.4f), S.Concrete); v.Quad(new Vector3(41.8f, 2.7f, 25.8f), new Vector3(41.8f, 3.6f, 24.1f), new Vector3(38.4f, 3.6f, 24.1f), new Vector3(38.4f, 2.7f, 25.8f), S.Concrete);
            v.Box(new Vector3(38.56f, .25f, 23.4f), new Vector3(38.62f, 2.05f, 24.8f), S.Iron); for (int i = 0; i < 5; i++) v.Rod(new Vector3(38.53f, .3f, 23.5f + i * .3f), new Vector3(38.53f, 2f, 23.5f + i * .3f), .018f, S.DarkTrim, 6); v.Make("Vault", root); Block(new Vector3(40.1f, 0, 24.1f), new Vector3(3, 3.4f, 3));
        }

        void Pond()
        {
            var w = Layout.Site.Water; var k = new MeshKit(); var up = Vector3.up; float x0 = w.xMin - 5, x1 = w.xMax + .4f, z0 = w.yMin - 1.6f, z1 = w.yMax + 1.6f; k.Quad(new Vector3(x0, -.2f, z0), new Vector3(x0, -.2f, z1), new Vector3(x1, -.2f, z1), new Vector3(x1, -.2f, z0), S.Water); var g = k.Make("Pond", root); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the wheel on the west wall, turning on nothing
            var q = new MeshKit(); float cx = Layout.HX - 1.0f, cz = Layout.HZ + 5.2f, cy = 1.75f, rad = 2.5f; q.Rod(new Vector3(cx - .8f, cy, cz), new Vector3(cx + 1, cy, cz), .11f, S.BarnWood, 10);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8 + .1f, b = a + Mathf.PI / 8; Vector3 P(float t, float rr, float x) => new(cx + x, cy + Mathf.Sin(t) * rr, cz + Mathf.Cos(t) * rr);
                foreach (float s in new[] { -.5f, .5f }) { q.Rod(P(a, rad, s), P(b, rad, s), .055f, S.BarnWood, 5); q.Rod(P(a, rad * .84f, s), P(b, rad * .84f, s), .045f, S.BarnWood, 5); if (i % 2 == 0) q.Rod(P(a, .1f, s), P(a, rad, s), .05f, S.BarnWood, 5); }
                var c = P(a, rad * .94f, 0); var old = q.M; q.M = Matrix4x4.TRS(c, Quaternion.Euler(-a * Mathf.Rad2Deg, 0, 0), Vector3.one); q.BoxAt(Vector3.zero, new Vector3(1.02f, .035f, .5f), S.Boards); q.M = old;
            }
            q.Make("Water wheel", root); var post = new MeshKit(); post.BoxAt(new Vector3(cx - .9f, .6f, cz), new Vector3(.24f, 2.6f, .34f), S.BarnWood); post.BoxAt(new Vector3(cx - .3f, 4.55f, cz + 3.4f), new Vector3(.9f, .1f, 5), S.Boards); foreach (int s in new[] { -1, 1 }) post.BoxAt(new Vector3(cx - .3f + s * .42f, 4.72f, cz + 3.4f), new Vector3(.06f, .34f, 5), S.Boards); foreach (float z in new[] { 2.6f, 5.4f }) post.BoxAt(new Vector3(cx - .3f, 2, cz + z), new Vector3(.16f, 5, .16f), S.BarnWood); post.Make("Flume", root);
            var reed = new MeshKit(); var ms = new[] { S.Blade("GrassB", new Color(.27f, .29f, .13f)), S.Blade("GrassDry", new Color(.42f, .37f, .2f)) }; for (int i = 0; i < 1500; i++) { float t = R(0, 1), x, z; if (i % 3 == 0) { x = Mathf.Lerp(w.xMin, w.xMax - 2, t); z = w.yMin - .3f + R(-.7f, .5f); } else if (i % 3 == 1) { x = Mathf.Lerp(w.xMin, w.xMax, t); z = w.yMax + .2f + R(-.6f, .7f); } else { x = w.xMin - 2.9f + R(-.8f, .8f); z = Mathf.Lerp(w.yMin, w.yMax, t); } if (N(x, z, .4f) < .45f) continue; float a = R(0, 6.28f); reed.Blade(new Vector3(x, Height(x, z), z), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .012f, new Vector3(R(-.2f, .2f), 0, R(-.2f, .2f)), R(.7f, 1.4f), ms[i % 2]); } var rg = reed.Make("Reeds", root); rg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // worn-out millstones stacked behind the mill
            foreach (var (x, z, n, lean) in new[] { (20.6f, 34.6f, 3, false), (23.5f, 35.2f, 2, false), (27.4f, 31.5f, 1, true) }) { var m = new MeshKit(); if (lean) m.M = Matrix4x4.TRS(new Vector3(x, .5f, z), Quaternion.Euler(72, 30, 0), Vector3.one); else m.M = Matrix4x4.Translate(new Vector3(x, 0, z)); for (int i = 0; i < n; i++) m.Lathe(new Vector3(R(-.08f, .08f), i * .27f, R(-.08f, .08f)), S.Concrete, 32, new(.11f, 0), new(.68f, 0), new(.7f, .03f), new(.7f, .23f), new(.67f, .26f), new(.12f, .26f), new(.11f, 0)); m.Make("Millstones", root); Block(new Vector3(x, 0, z), new Vector3(1.4f, Mathf.Max(.4f, n * .27f), 1.4f)); }
        }

        void WardGarden()
        {
            var k = new MeshKit(); foreach (var (x, z, w, d) in new[] { (6.5f, 31.5f, 4f, 1.4f), (12.5f, 31.5f, 4f, 1.4f), (6.5f, 35f, 4f, 1.2f), (12.5f, 35f, 4f, 1.2f) }) { k.Soft(new Vector3(x, .06f, z), new Vector3(w, .3f, d), .1f, S.Pile, 3); foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(x, .1f, z + s * (d / 2 + .06f)), new Vector3(w + .2f, .24f, .08f), S.Concrete); }
            // a shelter for people in dressing gowns
            k.Box(new Vector3(3.2f, 0, 32.4f), new Vector3(3.32f, 2.3f, 34.4f), S.Boards); foreach (float z in new[] { 32.4f, 34.3f }) k.Box(new Vector3(3.2f, 0, z), new Vector3(5, 2.1f, z + .1f), S.Boards); k.Box(new Vector3(3, 2.2f, 32.1f), new Vector3(5.3f, 2.3f, 34.7f), S.Tin); k.Box(new Vector3(3.4f, .4f, 32.6f), new Vector3(3.85f, .47f, 34.2f), S.Boards); k.Make("Ward garden", root); Block(new Vector3(3.5f, 0, 33.4f), new Vector3(.8f, .9f, 1.8f)); Block(new Vector3(4.1f, 0, 34.35f), new Vector3(1.8f, 2.1f, .3f));
            // a sign that still says which way to go
            var s0 = new MeshKit(); foreach (float x in new[] { 16.4f, 18.2f }) s0.BoxAt(new Vector3(x, .8f, 9.4f), new Vector3(.08f, 1.6f, .08f), S.DarkTrim); s0.BoxAt(new Vector3(17.3f, 1.35f, 9.36f), new Vector3(2.1f, .7f, .05f), S.Enamel); s0.BoxAt(new Vector3(16.6f, 1.35f, 9.33f), new Vector3(.36f, .1f, .02f), S.Cross); s0.BoxAt(new Vector3(16.6f, 1.35f, 9.33f), new Vector3(.1f, .36f, .02f), S.Cross); for (int i = 0; i < 3; i++) s0.BoxAt(new Vector3(17.55f, 1.55f - i * .18f, 9.33f), new Vector3(1.1f - i * .2f, .05f, .012f), S.Rubber); s0.Make("Sign", root);
        }

        // ---- the motel --------------------------------------------------------------------------------------------

        /// <summary>The pool nobody has filled since the summer, the lines on the parking court, and the pole under the sign.</summary>
        void Court()
        {
            var w = Layout.Site.Water; var k = new MeshKit(); float x0 = w.xMin, x1 = w.xMax, z0 = w.yMin, z1 = w.yMax, deep = -1.35f, shallow = -.8f; var tile = S.Turquoise;
            k.Quad(new Vector3(x0, shallow, z0), new Vector3(x0, shallow, z1), new Vector3(x1, deep, z1), new Vector3(x1, deep, z0), S.BathTile); k.Quad(new Vector3(x0, shallow, z1), new Vector3(x0, .02f, z1), new Vector3(x1, .02f, z1), new Vector3(x1, deep, z1), S.BathTile); k.Quad(new Vector3(x1, deep, z0), new Vector3(x1, .02f, z0), new Vector3(x0, .02f, z0), new Vector3(x0, shallow, z0), S.BathTile); k.Quad(new Vector3(x0, shallow, z0), new Vector3(x0, .02f, z0), new Vector3(x0, .02f, z1), new Vector3(x0, shallow, z1), S.BathTile); k.Quad(new Vector3(x1, deep, z1), new Vector3(x1, .02f, z1), new Vector3(x1, .02f, z0), new Vector3(x1, deep, z0), S.BathTile);
            const float C = .8f; foreach (var (a, b, c, d) in new[] { (x0 - C, x1 + C, z0 - C, z0), (x0 - C, x1 + C, z1, z1 + C), (x0 - C, x0, z0, z1), (x1, x1 + C, z0, z1) }) k.Box(new Vector3(a, -.3f, c), new Vector3(b, .06f, d), S.Concrete); foreach (float z in new[] { z0 - .03f, z1 + .03f }) k.BoxAt(new Vector3((x0 + x1) / 2, .065f, z), new Vector3(x1 - x0, .012f, .12f), tile); k.Quad(new Vector3(x1 - 3.4f, deep + .3f, z0), new Vector3(x1 - 3.4f, deep + .3f, z1), new Vector3(x1, deep + .3f, z1), new Vector3(x1, deep + .3f, z0), S.Water);
            foreach (float z in new[] { z0 + 1.6f, z0 + 2.1f }) { k.Rod(new Vector3(x0 + .05f, -.6f, z), new Vector3(x0 + .05f, .7f, z), .022f, S.Chrome, 8); k.Rod(new Vector3(x0 + .05f, .7f, z), new Vector3(x0 - .45f, .7f, z), .022f, S.Chrome, 8); k.Rod(new Vector3(x0 - .45f, .7f, z), new Vector3(x0 - .45f, 0, z), .022f, S.Chrome, 8); } k.Make("Swimming pool", root);
            var b0 = new MeshKit(); float zm = (z0 + z1) / 2; b0.Box(new Vector3(x1 + .3f, 0, zm - .22f), new Vector3(x1 + .75f, .42f, zm + .22f), S.Concrete); b0.Soft(new Vector3(x1 - .1f, .48f, zm), new Vector3(2.0f, .05f, .4f), .02f, S.Turquoise, 2); b0.Make("Diving board", root); Block(new Vector3(x1 + .5f, 0, zm), new Vector3(.6f, .5f, .9f));
            // bays, painted once
            var p = new MeshKit(); for (int i = 0; i <= 7; i++) p.Box(new Vector3(Layout.HX + 9.6f + i * 2.7f, .0f, Layout.HZ + .4f), new Vector3(Layout.HX + 9.7f + i * 2.7f, .012f, Layout.HZ + 5.2f), S.Trim); p.Make("Parking lines", root); for (int i = 0; i < 7; i++) { var s = new MeshKit(); s.Soft(new Vector3(Layout.HX + 10.95f + i * 2.7f, .08f, Layout.HZ + 5.45f), new Vector3(1.6f, .16f, .2f), .04f, S.Concrete, 2); s.Make("Kerb", root); }
            var q = new MeshKit(); foreach (float s in new[] { -.7f, .7f }) q.Rod(new Vector3(12.5f + s, 0, 10.5f), new Vector3(12.5f + s, 5.2f, 10.5f), .07f, S.Iron, 10); q.Box(new Vector3(11.5f, 0, 10.1f), new Vector3(13.5f, .5f, 10.9f), S.Brick); q.Make("Sign posts", root); Block(new Vector3(12.5f, 0, 10.5f), new Vector3(1.9f, 1.2f, .9f));
        }

        // ---- the park at Aldermoor ----------------------------------------------------------------------------------

        void HedgeRun(float x0, float z0, float x1, float z1, float h = 1.05f)
        {
            var k = new MeshKit(); var c = new Vector3((x0 + x1) / 2, h / 2, (z0 + z1) / 2); var s = new Vector3(x1 - x0, h, z1 - z0); k.Soft(c, s, .09f, S.Hedge, 3); var leaf = S.Blade("HedgeLeaf", new Color(.12f, .18f, .08f)); int n = Mathf.RoundToInt((s.x * s.z + (s.x + s.z) * h * 2) * 34); for (int i = 0; i < n; i++) { var o = new Vector3(R(-.5f, .5f), R(-.5f, .5f), R(-.5f, .5f)); int f = r.Next(3); if (f == 0) o.y = .5f; else if (f == 1) o.x = o.x > 0 ? .5f : -.5f; else o.z = o.z > 0 ? .5f : -.5f; var at = c + Vector3.Scale(o, s); float a = R(0, 6.28f); k.Blade(at, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .012f, new Vector3(R(-.06f, .06f), 0, R(-.06f, .06f)), R(.05f, .11f), leaf); } k.Make("Hedge", root); Block(new Vector3(c.x, 0, c.z), s);
        }
        /// <summary>A yew clipped to a cone, some years ago.</summary>
        void Yew(float x, float z, float h) { var k = new MeshKit(); k.Lathe(new Vector3(x, 0, z), S.Hedge, 18, new(.12f, 0), new(.62f, .18f), new(.66f, .4f), new(.42f, h * .6f), new(.12f, h * .95f), new(0, h)); var leaf = S.Blade("HedgeLeaf", new Color(.12f, .18f, .08f)); for (int i = 0; i < 420; i++) { float t = R(.05f, .98f), a = R(0, 6.28f), q = Mathf.Lerp(.68f, .04f, Mathf.Pow(t, 1.2f)); k.Blade(new Vector3(x + Mathf.Cos(a) * q, .2f + t * (h - .25f), z + Mathf.Sin(a) * q), new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * .014f, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .09f, R(.05f, .13f), leaf); } k.Make("Yew", root); Block(new Vector3(x, 0, z), new Vector3(1.0f, h, 1.0f)); }
        /// <summary>An old fruit tree with nothing on it.</summary>
        void Apple(float x, float z)
        {
            var k = new MeshKit(); void Limb(Vector3 a, Vector3 d, float len, float rad, int depth) { var b = a + d * len; k.Rod(a, b, rad, S.Bark, 6); if (depth == 0) return; int n = depth > 2 ? 3 : 2; for (int i = 0; i < n; i++) Limb(b, (d + new Vector3(R(-.9f, .9f), R(-.15f, .5f), R(-.9f, .9f))).normalized, len * R(.62f, .82f), rad * .62f, depth - 1); } Limb(new Vector3(x, -.1f, z), new Vector3(R(-.15f, .15f), 1, R(-.15f, .15f)).normalized, 1.25f, .13f, 4); k.Make("Apple tree", trees); Block(new Vector3(x, 0, z), new Vector3(.9f, 3, .9f));
        }
        void Park()
        {   // four box parterres round a dry fountain
            foreach (float x in new[] { 12.6f, 24.6f }) foreach (float z in new[] { 31.7f, 36.6f }) { float w = 6.9f, d = z < 33 ? 2.3f : 2.7f; HedgeRun(x, z, x + 2.6f, z + .7f); HedgeRun(x + 4.2f, z, x + w, z + .7f); HedgeRun(x, z + d - .7f, x + w, z + d); HedgeRun(x < 20 ? x : x + w - .7f, z + .7f, x < 20 ? x + .7f : x + w, z + d - .7f); }
            foreach (var (x, z) in new[] { (20.4f, 33.4f), (24.0f, 33.4f), (20.4f, 36.9f), (24.0f, 36.9f), (12.4f, 35.1f), (32.6f, 35.1f) }) Yew(x, z, x < 20 || x > 30 ? 2.6f : 1.9f);
            var k = new MeshKit(); var f = new Vector3(22.0f, 0, 35.0f); k.Lathe(f, S.Stone, 36, new(1.1f, 0), new(1.12f, .38f), new(1.18f, .42f), new(1.16f, .5f), new(.96f, .5f), new(.93f, .14f), new(0, .14f)); k.Lathe(f, S.Water, 36, new(.94f, .3f), new(0, .3f)); k.Lathe(f, S.Stone, 20, new(.22f, .1f), new(.14f, .3f), new(.12f, .8f), new(.2f, .95f), new(.55f, 1.12f), new(.58f, 1.18f), new(.4f, 1.12f), new(.1f, 1.08f), new(.08f, 1.5f), new(.14f, 1.62f), new(0, 1.75f)); k.Make("Fountain", root); Block(f, new Vector3(1.9f, .9f, 1.9f));
            foreach (var (x, z) in new[] { (3.2f, 30.2f), (6.8f, 32.8f), (3.0f, 34.6f), (7.4f, 36.8f), (4.0f, 38.6f), (9.0f, 39.4f) }) Apple(x, z);
            // the kitchen garden, still dug by somebody
            var b = new MeshKit(); for (int row = 0; row < 4; row++) { float z = 25.2f + row * 1.6f; b.Soft(new Vector3(39.6f, .04f, z), new Vector3(6, .24f, .8f), .1f, S.Pile, 3); if (row % 2 == 0) for (int i = 0; i < 8; i++) { var at = new Vector3(37.1f + i * .72f, .14f, z); for (int q = 0; q < 7; q++) { float a = q * .9f; b.Card(at + new Vector3(Mathf.Cos(a) * .1f, .06f, Mathf.Sin(a) * .1f), new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * .09f, new Vector3(Mathf.Cos(a) * .7f, .6f, Mathf.Sin(a) * .7f) * .12f, S.Card("fir_bough", new Color(.62f, .8f, .5f))); } } } b.Make("Kitchen garden", root);
            // gate piers with stone balls
            foreach (float x in new[] { 17.8f, 26.2f }) { var g = new MeshKit(); g.Box(new Vector3(x - .4f, 0, 8.6f), new Vector3(x + .4f, 2.3f, 9.4f), S.Stone); g.Box(new Vector3(x - .5f, 2.3f, 8.5f), new Vector3(x + .5f, 2.45f, 9.5f), S.Concrete); g.Lathe(new Vector3(x, 2.45f, 9), S.Stone, 20, new(.12f, 0), new(.1f, .08f), new(.27f, .24f), new(.3f, .38f), new(.24f, .56f), new(0, .68f)); g.Make("Gate pier", root); Block(new Vector3(x, 0, 9), new Vector3(.8f, 2.4f, .8f)); }
        }

        // ---- the quarry -----------------------------------------------------------------------------------------

        /// <summary>Broken rock faces wherever the rules say the ground is too steep to walk.</summary>
        void Cliffs()
        {
            var map = new Architects.Tactics.TacticalMap(null); var k = new MeshKit();
            Vector3 Jag(Vector3 p, Vector3 low, float t) => p + low * (.12f + .5f * N(p.x + p.y * 1.7f, p.z - p.y * 1.3f, 1.1f)) * (1 - t * .55f) + Vector3.up * (N(p.z, p.x + p.y, 1.9f) - .5f) * .2f;
            for (int d = 0; d < 2; d++) for (int x = -9; x < Layout.W + 9; x++) for (int z = 3; z < Layout.H + 3; z++)
            {
                int x2 = x + (d == 0 ? 1 : 0), z2 = z + (d == 1 ? 1 : 0); float a = Rim(x, z), b = Rim(x2, z2); if (Mathf.Abs(a - b) < .75f) continue; float roll = Height(x2 + .5f, z2 + .5f) - b; float lo = Mathf.Min(a, b) - .15f + roll, hi = Mathf.Max(a, b) + roll; var dir = d == 0 ? Vector3.right : Vector3.forward; var low = a < b ? -dir : dir; var o = d == 0 ? new Vector3(x + 1, 0, z) : new Vector3(x, 0, z + 1); var u = d == 0 ? Vector3.forward : Vector3.right;
                const int N0 = 4; int rows = Mathf.CeilToInt((hi - lo) / .45f); Vector3 P(int i, int j) => Jag(o + u * (i / (float)N0) + Vector3.up * Mathf.Lerp(lo, hi, j / (float)rows), low, j / (float)rows);
                bool flip = Vector3.Dot(Vector3.Cross(u, Vector3.up), low) > 0; for (int i = 0; i < N0; i++) { for (int j = 0; j < rows; j++) { if (flip) k.Quad(P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), P(i, j), S.Rock); else k.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), S.Rock); } var back = -low * .75f - Vector3.up * .12f; if (flip) k.Quad(P(i + 1, rows), P(i + 1, rows) + back, P(i, rows) + back, P(i, rows), S.Rock); else k.Quad(P(i, rows), P(i, rows) + back, P(i + 1, rows) + back, P(i + 1, rows), S.Rock); }
                if (r.NextDouble() < .45) { var c = o + u * R(.1f, .9f) + low * R(.4f, .6f) + Vector3.up * (lo + .16f); float s = R(.18f, .42f); k.M = Matrix4x4.TRS(c, Quaternion.Euler(R(0, 90), R(0, 360), R(0, 90)), Vector3.one); k.Soft(Vector3.zero, new Vector3(s, s * .8f, s * .7f), s * .18f, S.Rock, 1); k.M = Matrix4x4.identity; }
            }
            k.Make("Rock faces", root);
        }
        void Heap(float x, float z, float w, float d, float h)
        {
            var k = new MeshKit(); float y0 = Height(x, z); const int A = 22, Rr = 6; Vector3 P(int i, int j) { float an = i % A * Mathf.PI * 2 / A, q = j / (float)Rr; float wob = 1 + (N(Mathf.Cos(an) * 2 + x, Mathf.Sin(an) * 2 + z, .9f) - .5f) * .45f * q; return new Vector3(x + Mathf.Cos(an) * q * w / 2 * wob, y0 - .1f + h * Mathf.Pow(1 - q, .85f) * (1 + (N(x + i, z + j, .7f) - .5f) * .3f), z + Mathf.Sin(an) * q * d / 2 * wob); }
            for (int i = 0; i < A; i++) for (int j = 0; j < Rr; j++) k.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), S.Spoil); for (int i = 0; i < 26; i++) { float an = R(0, 6.28f), q = R(.3f, 1.02f), s = R(.1f, .32f); k.M = Matrix4x4.TRS(new Vector3(x + Mathf.Cos(an) * q * w / 2, y0 + h * Mathf.Max(0, 1 - q) * .8f + s * .2f, z + Mathf.Sin(an) * q * d / 2), Quaternion.Euler(R(0, 90), R(0, 360), 0), Vector3.one); k.Soft(Vector3.zero, new Vector3(s, s * .7f, s * .9f), s * .18f, S.Spoil, 1); } k.M = Matrix4x4.identity;
            k.Make("Spoil heap", root); Block(new Vector3(x, y0, z), new Vector3(w * .78f, h, d * .78f));
        }
        void Workings()
        {
            Cliffs(); Heap(4.2f, 12.6f, 4.6f, 4.2f, 2.6f); Heap(8.6f, 16.8f, 4.2f, 3.2f, 2.1f); Heap(3.6f, 18.3f, 3.6f, 3.0f, 1.9f); Heap(9.6f, 8.0f, 3.2f, 2.6f, 1.6f); Heap(41.6f, 9.6f, 4.4f, 3.8f, 2.4f); Heap(28.4f, 22.2f, 2.8f, 2.4f, 1.5f); Heap(37.5f, 29.4f, 3.0f, 2.6f, 1.6f); Heap(6.6f, 29.6f, 2.8f, 2.4f, 1.4f);
            // dressed blocks waiting for a train that stopped coming
            foreach (var (x, z, n) in new[] { (21.5f, 35.4f, 2), (23.6f, 38.2f, 1), (12.6f, 28.6f, 2), (30.2f, 31.6f, 1), (42.6f, 19.4f, 2), (36.6f, 36.4f, 2), (40.4f, 37.6f, 1), (27.6f, 12.4f, 1) }) { float y = Height(x, z); var k = new MeshKit(); for (int i = 0; i < n; i++) { k.M = Matrix4x4.TRS(new Vector3(x, y + .42f + i * .82f, z), Quaternion.Euler(0, R(-6, 6), 0), Vector3.one); k.Soft(Vector3.zero, new Vector3(1.7f, .8f, .95f), .03f, S.Rock, 1); } k.Make("Dressed stone", root); Block(new Vector3(x, y, z), new Vector3(1.7f, n * .82f, .95f)); }
            // a tipper left where it was, on the yard, and one up on the lower bench
            foreach (var (x, z, yaw, load) in new[] { (38.1f, 12.6f, 90f, true), (26.6f, 30.4f, 0f, false) }) { float y = Height(x, z); var g = Vehicles.Tipper(load).Make("Tipper", root); g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); var b = g.GetComponent<Renderer>().bounds; Block(new Vector3(b.center.x, y, b.center.z), new Vector3(b.size.x * .9f, 2.2f, b.size.z * .9f)); }
            // the derrick on the top bench, its boom still out over the drop
            var m = new MeshKit(); var f = new Vector3(18.5f, 3.6f, 34.6f); m.Soft(f + Vector3.up * .15f, new Vector3(1.3f, .5f, 1.3f), .05f, S.Concrete, 1); m.Rod(f, f + Vector3.up * 2.2f, .17f, S.BarnWood, 10); m.Make("Derrick foot", root); Block(f, new Vector3(1.2f, 2.2f, 1.2f));
            var t = new MeshKit(); var top = f + Vector3.up * 7.6f; var tip = f + new Vector3(2.6f, 5.4f, -5.6f); t.Rod(f + Vector3.up * 2.2f, top, .15f, S.BarnWood, 10); t.Rod(f + Vector3.up * .9f, tip, .12f, S.BarnWood, 8); t.Rod(top, tip, .02f, S.Iron, 5); t.Rod(tip, tip + Vector3.down * 3.1f, .018f, S.Iron, 5); t.Lathe(tip + Vector3.down * 3.5f, S.Iron, 12, new(0, 0), new(.09f, .08f), new(.05f, .4f), new(0, .42f)); foreach (var g in new[] { new Vector3(-5.5f, 0, 1.2f), new Vector3(-1.5f, 0, 5.6f), new Vector3(5.2f, 0, 4.4f) }) t.Rod(top, f + g, .016f, S.Iron, 4); t.Make("Derrick", Over());
            // a warning nobody reads twice
            var s = new MeshKit(); foreach (float x in new[] { 11.2f, 12.6f }) s.BoxAt(new Vector3(x, .8f, 24.4f), new Vector3(.08f, 1.6f, .08f), S.BarnWood); s.BoxAt(new Vector3(11.9f, 1.3f, 24.36f), new Vector3(1.6f, .7f, .05f), S.Enamel); for (int i = 0; i < 2; i++) s.BoxAt(new Vector3(11.9f, 1.42f - i * .24f, 24.33f), new Vector3(1.2f - i * .3f, .1f, .012f), i == 0 ? S.Cross : S.Rubber); s.Make("Sign", root);
        }

        // ---- the mast -------------------------------------------------------------------------------------------

        void Mast()
        {
            var foot = new Vector3(25, 0, 33.5f); const float Hw = .72f, Tall = 27, Step = 1.35f; var low = new MeshKit(); low.Soft(foot + Vector3.up * .14f, new Vector3(2.4f, .6f, 2.4f), .05f, S.Concrete, 1);
            void Lattice(MeshKit k, float y0, float y1)
            {
                var c = new[] { new Vector3(-Hw, 0, -Hw), new Vector3(Hw, 0, -Hw), new Vector3(Hw, 0, Hw), new Vector3(-Hw, 0, Hw) }; for (int i = 0; i < 4; i++) k.Rod(foot + c[i] + Vector3.up * y0, foot + c[i] + Vector3.up * y1, .055f, (int)(y0 / Step / 4) % 2 == 0 ? S.RustRed : S.Tin, 6);
                int q = 0; for (float y = y0; y < y1 - .1f; y += Step, q++) for (int i = 0; i < 4; i++) { var a = foot + c[i]; var b = foot + c[(i + 1) % 4]; k.Rod(a + Vector3.up * y, b + Vector3.up * y, .025f, S.Tin, 4); if ((q + i) % 2 == 0) k.Rod(a + Vector3.up * y, b + Vector3.up * (y + Step), .02f, S.Tin, 4); else k.Rod(b + Vector3.up * y, a + Vector3.up * (y + Step), .02f, S.Tin, 4); }
            }
            Lattice(low, .4f, .4f + Step * 2); low.Make("Mast foot", root); Block(foot, new Vector3(1.9f, 4, 1.9f));
            for (float y = .4f + Step * 2; y < Tall; y += Step * 4) { var k = new MeshKit(); Lattice(k, y, y + Step * 4); k.Make("Mast", Over()); }
            float end = .4f + Step * 22; var tip = new MeshKit(); tip.Rod(foot + Vector3.up * end, foot + Vector3.up * (end + 4), .04f, S.Tin, 6); var red = S.Emissive("MastBeacon", new Color(.5f, .03f, .02f), new Color(9, .4f, .2f), .5f); foreach (float y in new[] { end, 14.5f }) tip.Lathe(foot + Vector3.up * y + (y < end ? new Vector3(-Hw - .1f, 0, -Hw - .1f) : Vector3.zero), red, 14, new(0, 0), new(.16f, .04f), new(.17f, .24f), new(.08f, .36f), new(0, .38f)); foreach (float a in new[] { 0f, 90f }) { var u = Quaternion.Euler(0, a + 45, 0) * Vector3.right; tip.Rod(foot + Vector3.up * 20 - u * 2.4f, foot + Vector3.up * 20 + u * 2.4f, .035f, S.Tin, 5); } tip.Make("Mast head", Over());
            var glow = new GameObject("Beacon").AddComponent<Light>(); glow.transform.SetParent(root, false); glow.transform.position = foot + new Vector3(-1.2f, 14.4f, -1.2f); glow.type = LightType.Point; glow.range = 19; glow.intensity = 9; glow.color = new Color(1, .16f, .08f);
            foreach (var at in new[] { new Vector3(21.5f, 0, 28.5f), new Vector3(35.5f, 0, 27.6f), new Vector3(34.5f, 0, 37.4f), new Vector3(21.4f, 0, 37.5f) }) { var a = new MeshKit(); a.Soft(at + Vector3.up * .2f, new Vector3(.8f, .6f, .8f), .05f, S.Concrete, 1); a.Make("Anchor block", root); Block(at, new Vector3(.8f, .5f, .8f)); foreach (float y in new[] { 11f, 21f }) { var g = new MeshKit(); g.Rod(at + Vector3.up * .5f, foot + Vector3.up * y, .014f, S.Iron, 4); g.Make("Guy", Over()); } }
            // the open feeder from the hall to the tuning hut, on short posts
            var line = new MeshKit(); var pts = new[] { new Vector3(21.5f, 2.6f, 24.1f), new Vector3(21.8f, 2.4f, 26.4f), new Vector3(27.4f, 2.4f, 28.4f), new Vector3(30.1f, 2.4f, 31.8f) }; for (int i = 0; i < pts.Length; i++) { if (i is 1 or 2) { line.Rod(new Vector3(pts[i].x, 0, pts[i].z), pts[i] + Vector3.up * .1f, .06f, S.BarnWood, 7); line.BoxAt(pts[i], new Vector3(.6f, .06f, .06f), S.BarnWood); foreach (int s in new[] { -1, 1 }) line.Lathe(pts[i] + new Vector3(s * .24f, .03f, 0), S.Porcelain, 10, new(.03f, 0), new(.05f, .04f), new(.03f, .1f), new(0, .11f)); } if (i > 0) foreach (int s in new[] { -1, 1 }) line.Rod(pts[i - 1] + new Vector3(s * .24f, .12f, 0), pts[i] + new Vector3(s * .24f, .12f, 0), .012f, S.Brass, 4); } line.Make("Feeder", root);
            // transformer, the keeper's woodpile, and the service truck
            var tr = new MeshKit(); tr.Soft(new Vector3(35.4f, .75f, 19.5f), new Vector3(1.1f, 1.4f, 1.5f), .04f, S.EngineGreen, 1); for (int i = 0; i < 7; i++) tr.BoxAt(new Vector3(34.8f, .75f, 18.95f + i * .18f), new Vector3(.22f, 1.1f, .04f), S.EngineGreen); foreach (float z in new[] { 19.1f, 19.5f, 19.9f }) tr.Lathe(new Vector3(35.4f, 1.45f, z), S.Porcelain, 12, new(.05f, 0), new(.09f, .05f), new(.05f, .1f), new(.09f, .15f), new(.05f, .2f), new(.08f, .25f), new(.02f, .32f), new(0, .33f)); tr.Make("Transformer", root); Block(new Vector3(35.3f, 0, 19.5f), new Vector3(1.3f, 1.8f, 1.6f));
            var logs = new MeshKit(); for (int row = 0; row < 4; row++) for (int i = 0; i < 9 - row; i++) logs.Rod(new Vector3(11.5f, .13f + row * .22f, 28.4f + i * .24f + row * .12f), new Vector3(12.3f, .13f + row * .22f, 28.4f + i * .24f + row * .12f), .115f, i % 2 == 0 ? S.Bark : S.BarnWood, 8); logs.Make("Woodpile", root); Block(new Vector3(11.9f, 0, 29.4f), new Vector3(.85f, .95f, 2.2f));
            var truck = Vehicles.Pickup().Make("Service truck", root); truck.transform.SetPositionAndRotation(new Vector3(37.4f, 0, 11.4f), Quaternion.Euler(0, 24, 0)); var tb = truck.GetComponent<Renderer>().bounds; Block(new Vector3(tb.center.x, 0, tb.center.z), new Vector3(tb.size.x * .8f, 1.6f, tb.size.z * .75f));
        }
    }
}

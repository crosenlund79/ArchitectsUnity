using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>What stands outside at each site: garden beds, gravestones, the mill wheel, the ambulance yard.</summary>
    sealed partial class Grounds
    {
        void Details() { switch (Layout.Site.Key) { case "Chapel": Graveyard(); break; case "Mill": Pond(); break; case "Hospital": WardGarden(); break; default: Beds(); break; } }

        /// <summary>Iron railings instead of pickets, for the chapel and the hospital.</summary>
        bool Railings(MeshKit k, int d, int x, int z)
        {
            if (Layout.Site.Key is not ("Chapel" or "Hospital")) return false;
            var a = d == 0 ? new Vector3(x + 1, 0, z) : new Vector3(x, 0, z + 1); var u = d == 0 ? Vector3.forward : Vector3.right; var s = d == 0 ? Vector3.right : Vector3.forward;
            k.BoxAt(a + u * .5f + Vector3.up * .1f, u + s * .22f + Vector3.up * .3f, S.Plinth); foreach (float y in new[] { .42f, 1.08f }) k.BoxAt(a + u * .5f + Vector3.up * y, u + (s + Vector3.up) * .035f, S.Iron);
            for (int i = 0; i < 7; i++) { if (r.NextDouble() < .05) continue; var p = a + u * ((i + .5f) / 7); k.Rod(p + Vector3.up * .2f, p + Vector3.up * 1.24f, .011f, S.Iron, 5); k.Lathe(p + Vector3.up * 1.22f, S.Iron, 5, new(.022f, 0), new(.026f, .03f), new(0, .11f)); } k.BoxAt(a + Vector3.up * .68f, new Vector3(.06f, 1.36f, .06f), S.Iron); return true;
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
            foreach (var (x, z, n, lean) in new[] { (18.5f, 32f, 3, false), (21.5f, 33.6f, 2, false), (24.4f, 31.5f, 1, true) }) { var m = new MeshKit(); if (lean) m.M = Matrix4x4.TRS(new Vector3(x, .5f, z), Quaternion.Euler(72, 30, 0), Vector3.one); else m.M = Matrix4x4.Translate(new Vector3(x, 0, z)); for (int i = 0; i < n; i++) m.Lathe(new Vector3(R(-.08f, .08f), i * .27f, R(-.08f, .08f)), S.Concrete, 32, new(.11f, 0), new(.68f, 0), new(.7f, .03f), new(.7f, .23f), new(.67f, .26f), new(.12f, .26f), new(.11f, 0)); m.Make("Millstones", root); Block(new Vector3(x, 0, z), new Vector3(1.4f, Mathf.Max(.4f, n * .27f), 1.4f)); }
        }

        void WardGarden()
        {
            var k = new MeshKit(); foreach (var (x, z, w, d) in new[] { (6.5f, 31.5f, 4f, 1.4f), (12.5f, 31.5f, 4f, 1.4f), (6.5f, 35f, 4f, 1.2f), (12.5f, 35f, 4f, 1.2f) }) { k.Soft(new Vector3(x, .06f, z), new Vector3(w, .3f, d), .1f, S.Pile, 3); foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(x, .1f, z + s * (d / 2 + .06f)), new Vector3(w + .2f, .24f, .08f), S.Concrete); }
            // a shelter for people in dressing gowns
            k.Box(new Vector3(3.2f, 0, 32.4f), new Vector3(3.32f, 2.3f, 34.4f), S.Boards); foreach (float z in new[] { 32.4f, 34.3f }) k.Box(new Vector3(3.2f, 0, z), new Vector3(5, 2.1f, z + .1f), S.Boards); k.Box(new Vector3(3, 2.2f, 32.1f), new Vector3(5.3f, 2.3f, 34.7f), S.Tin); k.Box(new Vector3(3.4f, .4f, 32.6f), new Vector3(3.85f, .47f, 34.2f), S.Boards); k.Make("Ward garden", root); Block(new Vector3(3.5f, 0, 33.4f), new Vector3(.8f, .9f, 1.8f)); Block(new Vector3(4.1f, 0, 34.35f), new Vector3(1.8f, 2.1f, .3f));
            // a sign that still says which way to go
            var s0 = new MeshKit(); foreach (float x in new[] { 16.4f, 18.2f }) s0.BoxAt(new Vector3(x, .8f, 9.4f), new Vector3(.08f, 1.6f, .08f), S.DarkTrim); s0.BoxAt(new Vector3(17.3f, 1.35f, 9.36f), new Vector3(2.1f, .7f, .05f), S.Enamel); s0.BoxAt(new Vector3(16.6f, 1.35f, 9.33f), new Vector3(.36f, .1f, .02f), S.Cross); s0.BoxAt(new Vector3(16.6f, 1.35f, 9.33f), new Vector3(.1f, .36f, .02f), S.Cross); for (int i = 0; i < 3; i++) s0.BoxAt(new Vector3(17.55f, 1.55f - i * .18f, 9.33f), new Vector3(1.1f - i * .2f, .05f, .012f), S.Rubber); s0.Make("Sign", root);
        }
    }
}

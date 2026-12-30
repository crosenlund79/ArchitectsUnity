using System;
using System.Collections.Generic;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>What stands round the rooms of The Old Station: brickwork, slate, chimneys, gutters, aerials, the street and the houses next door. Only ever photographed, by <see cref="StationSet"/>.</summary>
    static class StationFront
    {
        static readonly Material Brick = S.Brick, Stone = S.Trim, Slate = S.Slate, Lead = S.Flat("RoofLead", new Color(.16f, .175f, .19f), .45f, .3f), Pipe = S.Flat("RainPipe", new Color(.07f, .085f, .08f), .55f, .2f), Pot = S.Flat("ChimneyPot", new Color(.42f, .2f, .12f), .25f), Bark = S.Bark;
        static Material Lit => S.Emissive("HouseWindow", new Color(.9f, .62f, .3f), new Color(1.7f, .95f, .38f), .3f); static Material Net => S.Emissive("HouseWindowDim", new Color(.5f, .4f, .26f), new Color(.42f, .24f, .1f), .3f);

        /// <summary>A pitched slate roof, ridge along x, with hips where asked, ridge tiles, and gutters front and back.</summary>
        static void Pitch(MeshKit k, float x0, float x1, float z0, float z1, float y, float h, float hipL, float hipR, Material m)
        {
            float mid = (z0 + z1) / 2; Vector3 a = new(x0, y, z0), b = new(x1, y, z0), c = new(x1, y, z1), d = new(x0, y, z1), l = new(x0 + hipL, y + h, mid), r = new(x1 - hipR, y + h, mid); float s = new Vector2(mid - z0, h).magnitude;
            k.Quad(a, l, r, b, m, new[] { new Vector2(a.x, 0) / 2, new Vector2(l.x, s) / 2, new Vector2(r.x, s) / 2, new Vector2(b.x, 0) / 2 }); k.Quad(c, r, l, d, m); if (hipL > 0) k.Tri(d, l, a, m); else k.Tri(d, l, a, Brick); if (hipR > 0) k.Tri(b, r, c, m); else k.Tri(b, r, c, Brick);
            for (float x = l.x; x < r.x - .1f; x += .42f) k.Soft(new(x + .2f, l.y + .03f, mid), new(.4f, .12f, .2f), .04f, Lead, 2); if (hipL > 0) k.Rod(a, l, .07f, Lead); if (hipR > 0) k.Rod(b, r, .07f, Lead); k.Rod(new(x0 - .1f, y - .03f, z0 - .1f), new(x1 + .1f, y - .03f, z0 - .1f), .085f, Pipe);
        }
        static void Stack(MeshKit k, float x, float z, float y, float h, int pots)
        {
            float w = .34f + pots * .3f; k.Box(new(x - w / 2, y, z - .38f), new(x + w / 2, y + h, z + .38f), Brick); for (int i = 0; i < 3; i++) k.Box(new(x - w / 2 - .05f * (i + 1), y + h - .1f + i * .09f, z - .38f - .05f * (i + 1)), new(x + w / 2 + .05f * (i + 1), y + h - .01f + i * .09f, z + .38f + .05f * (i + 1)), i == 2 ? Stone : Brick); k.Box(new(x - w / 2 - .06f, y - .05f, z - .44f), new(x + w / 2 + .06f, y + .12f, z + .44f), Lead);
            for (int i = 0; i < pots; i++) { float px = x + (i - (pots - 1) / 2f) * .32f; k.Lathe(new(px, y + h + .17f, z), Pot, 18, new(.13f, 0), new(.115f, .06f), new(.1f, .42f + i % 2 * .16f), new(.135f, .45f + i % 2 * .16f), new(.135f, .52f + i % 2 * .16f), new(.09f, .52f + i % 2 * .16f)); }
        }
        /// <summary>A sash window in a stone surround, seen from the street.</summary>
        static void Sash(MeshKit k, float x, float y, float z, float w, float h, Material light)
        {
            k.BoxAt(new(x, y, z - .01f), new(w, h, .03f), light); k.BoxAt(new(x, y - h / 2 - .08f, z - .1f), new(w + .3f, .12f, .2f), Stone); k.BoxAt(new(x, y + h / 2 + .13f, z - .04f), new(w + .36f, .26f, .1f), Stone); k.BoxAt(new(x, y + h / 2 + .13f, z - .07f), new(.18f, .32f, .12f), Stone); foreach (int s in new[] { -1, 1 }) k.BoxAt(new(x + s * w / 2, y, z - .04f), new(.07f, h, .07f), Stone); foreach (float t in new[] { -.5f, 0, .5f }) k.BoxAt(new(x, y + t * h, z - .04f), new(w, t == 0 ? .06f : .07f, .06f), Stone); k.BoxAt(new(x, y, z - .035f), new(.03f, h, .04f), Stone);
            if (light != S.DarkGlass) foreach (int s in new[] { -1, 1 }) k.BoxAt(new(x + s * w * .36f, y, z - .028f), new(w * .24f, h, .01f), S.Curtain);
        }
        static void Quoins(MeshKit k, float x, float z, float y0, float y1, int dir) { int i = 0; for (float y = y0; y < y1 - .1f; y += .34f, i++) { float w = i % 2 == 0 ? .42f : .28f; k.Soft(new(x + dir * w / 2, y + .17f, z), new(w, .31f, .1f), .02f, Stone, 1); } }
        static void Downpipe(MeshKit k, float x, float z, float y0, float y1) { k.Rod(new(x, y0, z), new(x, y1, z), .055f, Pipe, 10); k.BoxAt(new(x, y1, z), new(.26f, .24f, .2f), Pipe); for (float y = y0 + .8f; y < y1; y += 1.9f) k.BoxAt(new(x, y, z), new(.19f, .06f, .14f), Pipe); k.Rod(new(x, y0, z), new(x, y0 - .08f, z - .22f), .055f, Pipe, 10); }

        /// <summary>A brick town house: door with steps, sashes, cornice, pitched roof and stacks.</summary>
        static void House(MeshKit k, float x0, float x1, float z0, float z1, int floors, int seed, float g = -.32f)
        {
            var r = new System.Random(seed); float fh = 3.05f, top = g + .5f + floors * fh; k.Box(new(x0, g, z0), new(x1, top, z1), Brick); k.Box(new(x0 - .05f, g, z0 - .06f), new(x1 + .05f, g + .5f, z1), S.Stone); for (int f = 1; f < floors; f++) k.Box(new(x0 - .03f, g + .42f + f * fh, z0 - .06f), new(x1 + .03f, g + .56f + f * fh, z0), Stone);
            k.Box(new(x0 - .1f, top - .22f, z0 - .16f), new(x1 + .1f, top, z0), Stone); for (float x = x0; x < x1; x += .34f) k.BoxAt(new(x + .1f, top - .3f, z0 - .07f), new(.14f, .16f, .12f), Stone); Quoins(k, x0 - .02f, z0 - .02f, g + .5f, top - .3f, 1); Quoins(k, x1 + .02f, z0 - .02f, g + .5f, top - .3f, -1); Pitch(k, x0 - .2f, x1 + .2f, z0 - .2f, z1, top, 2.3f, 0, 0, Slate); Stack(k, x0 + .7f, (z0 + z1) / 2, top + 1.2f, 2.3f, 3); Stack(k, x1 - .7f, (z0 + z1) / 2, top + 1.2f, 2.3f, 2);
            int n = Mathf.RoundToInt((x1 - x0) / 1.95f), door = seed % n; for (int f = 0; f < floors; f++) for (int i = 0; i < n; i++)
            {
                float x = x0 + (i + .5f) * (x1 - x0) / n, y = g + .5f + f * fh + 1.55f; if (f == 0 && i == door) { k.BoxAt(new(x, g + 1.6f, z0 - .02f), new(1.05f, 2.2f, .06f), S.CabinetPaint); k.BoxAt(new(x, g + 2.95f, z0 - .02f), new(1.05f, .4f, .05f), Lit); foreach (int s in new[] { -1, 1 }) k.BoxAt(new(x + s * .66f, g + 1.8f, z0 - .08f), new(.2f, 2.7f, .2f), Stone); k.BoxAt(new(x, g + 3.25f, z0 - .2f), new(1.7f, .16f, .5f), Stone); for (int s = 0; s < 3; s++) k.Box(new(x - .75f, g, z0 - .25f * (3 - s)), new(x + .75f, g + .17f * (s + 1), z0), S.Stone); continue; }
                Sash(k, x, y, z0, 1.0f, 1.75f - f * .12f, r.Next(5) switch { 0 => Lit, 1 => Net, _ => S.DarkGlass });
            }
            Downpipe(k, x1 - .5f, z0 - .1f, g + .1f, top - .1f);
        }
        /// <summary>A bare street tree.</summary>
        static void Tree(MeshKit k, Vector3 at, float h, int seed)
        {
            var r = new System.Random(seed); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); void Limb(Vector3 p, Vector3 d, float len, float w, int depth)
            {
                for (int i = 0; i < 3; i++) { var q = p + d * len / 3; k.Rod(p, q, w * (1 - i * .13f), Bark, depth > 3 ? 8 : 4); p = q; d = (d + new Vector3(R(-.16f, .16f), R(-.02f, .14f), R(-.16f, .16f))).normalized; if (depth > 0 && i == 1) Fork(p, d, len, w, depth - 1); } if (depth > 0) for (int i = 0; i < 2; i++) Fork(p, d, len, w, depth - 1);
            }
            void Fork(Vector3 p, Vector3 d, float len, float w, int depth) => Limb(p, (d + new Vector3(R(-.85f, .85f), R(-.1f, .4f), R(-.7f, .7f))).normalized, len * R(.62f, .8f), w * .58f, depth);
            Limb(at, Vector3.up, h * .36f, h * .024f, 6); k.Lathe(at, S.Iron, 20, new(.62f, 0), new(.62f, .03f), new(.2f, .03f)); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; k.Rod(at + new Vector3(Mathf.Cos(a) * .3f, 0, Mathf.Sin(a) * .3f), at + new Vector3(Mathf.Cos(a) * .3f, 1.5f, Mathf.Sin(a) * .3f), .012f, S.Iron, 5); }
        }
        static void StreetLamp(MeshKit k, float x, float z, int dir, float g = -.32f)
        {
            k.Lathe(new(x, g, z), S.Iron, 20, new(0, 0), new(.2f, 0), new(.2f, .12f), new(.13f, .2f), new(.11f, .9f), new(.14f, .95f), new(.075f, 1.1f), new(.055f, 4.3f), new(.09f, 4.36f), new(.05f, 4.5f), new(0, 4.52f)); Vector3 P(float t) => new(x + dir * Mathf.Sin(t * Mathf.PI / 2) * .85f, g + 4.4f + Mathf.Sin(t * Mathf.PI) * .35f + t * .1f, z); for (int i = 0; i < 8; i++) k.Rod(P(i / 8f), P((i + 1) / 8f), .032f, S.Iron); var e = P(1); k.Lathe(e + Vector3.down * .3f, S.Enamel, 24, new(.3f, 0), new(.27f, .06f), new(.08f, .2f), new(.05f, .32f)); k.Lathe(e + Vector3.down * .4f, S.Bulb, 16, new(0, 0), new(.09f, .03f), new(.12f, .11f), new(.06f, .2f));
        }
        static void Mast(MeshKit k, Vector3 at, float h)
        {
            Vector3 C(int i, float y) { float a = i * Mathf.PI * 2 / 3 + .5f, w = Mathf.Lerp(.42f, .1f, y / h); return at + new Vector3(Mathf.Cos(a) * w, y, Mathf.Sin(a) * w); } int n = Mathf.RoundToInt(h / .55f); for (int j = 0; j < n; j++) for (int i = 0; i < 3; i++) { float a = j * h / n, b = (j + 1) * h / n; k.Rod(C(i, a), C(i, b), .024f, S.Iron, 5); k.Rod(C(i, a), C((i + 1) % 3, b), .011f, S.Iron, 4); k.Rod(C(i, b), C((i + 1) % 3, b), .011f, S.Iron, 4); }
            var t = at + Vector3.up * h; k.Rod(t, t + Vector3.up * 1.0f, .018f, S.Chrome, 6); for (int i = 0; i < 6; i++) { float y = -.5f + i * .02f, w = .95f - i * .1f, z = -.7f + i * .28f; k.Rod(t + new Vector3(-w, -.35f, z), t + new Vector3(w, -.35f, z), .012f, S.Chrome, 5); } k.Rod(t + new Vector3(0, -.35f, -.75f), t + new Vector3(0, -.35f, .75f), .018f, S.Iron, 6); foreach (float x in new[] { -3.2f, 3.2f }) k.Rod(at + Vector3.up * h * .8f, at + new Vector3(x, .4f, 0), .008f, S.Iron, 4); k.Lathe(t + Vector3.up * 1.0f, S.Emissive("MastLight", new Color(.5f, .03f, .02f), new Color(7, .3f, .15f), .5f), 12, new(0, 0), new(.05f, .03f), new(.05f, .1f), new(0, .13f));
        }

        public static void Shell(MeshKit k, float floor, float roomH, float depth, IReadOnlyList<(float x, float y, float w)> rooms)
        {
            const float w = 22.1f, t = .42f, e = .008f; float top = floor * 2; var cut = S.Cap; void Wall(float x0, float x1, float y0, float y1, float z0, float z1, Material m, Material face) => k.Box(new(x0 + e, y0 + e, z0), new(x1 - e, y1 - e, z1 + e), m, m, m, m, face, m);
            Wall(-t, 0, -.4f, top, 0, depth + t, Brick, Brick); Wall(w, w + t, -.4f, top, 0, depth + t, Brick, Brick); foreach (var r in rooms) if (r.x > 2) Wall(r.x - .25f, r.x, r.y, r.y + roomH + .01f, 0, depth, Brick, cut); Wall(0, w, -.4f, 0, 0, depth + t, S.Concrete, cut); Wall(0, w, roomH, floor, 0, depth + t, S.Concrete, cut); Wall(0, w, floor + roomH, top, 0, depth + t, S.Concrete, cut);
            // the front wall has been taken away, but its ends stand, with quoins, plinth and string courses
            foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? -t : w + t; k.Box(new(s < 0 ? x : w, -.4f, -.12f), new(s < 0 ? 0 : x, top, .0f), Brick); Quoins(k, x, -.13f, -.4f, top - .05f, -s); foreach (float y in new[] { .0f, floor - .12f }) k.Soft(new(s < 0 ? -t / 2 : w + t / 2, y + .02f, -.12f), new(t + .16f, .2f, .22f), .04f, Stone, 2); Downpipe(k, s < 0 ? -t - .14f : w + t + .14f, .35f, -.3f, top + .1f); }
            // cornice, parapet and roof, open where the hose tower goes up
            foreach (var (a, b) in new[] { (-t, 1.18f), (7.42f, w + t) }) { k.Box(new(a - .05f, top, -.28f), new(b + .05f, top + .16f, .3f), Stone); for (float x = a + .1f; x < b - .1f; x += .4f) k.BoxAt(new(x + .1f, top - .09f, -.12f), new(.17f, .17f, .2f), Stone); k.Box(new(a, top + .16f, -.1f), new(b, top + .74f, .2f), Brick); k.Box(new(a - .05f, top + .74f, -.17f), new(b + .05f, top + .86f, .27f), Stone); for (float x = a + .2f; x < b - 1; x += 2.42f) k.BoxAt(new(x, top + .46f, -.12f), new(.34f, .6f, .1f), Brick); }
            float ry = top + .5f; Pitch(k, 7.42f, w + t - .1f, .3f, depth + .2f, ry, 2.15f, 0, 2.2f, Slate);
            foreach (float x in new[] { 10.4f, 18.6f }) { k.Box(new(x - .72f, ry + .3f, .72f), new(x + .72f, ry + 1.52f, 2.4f), Slate); Sash(k, x, ry + .95f, .72f, .86f, .92f, x < 12 ? Lit : S.DarkGlass); k.Quad(new(x - .9f, ry + 1.5f, .55f), new(x, ry + 2.05f, .55f), new(x, ry + 2.05f, 2.6f), new(x - .9f, ry + 1.5f, 2.6f), Lead); k.Quad(new(x, ry + 2.05f, .55f), new(x + .9f, ry + 1.5f, .55f), new(x + .9f, ry + 1.5f, 2.6f), new(x, ry + 2.05f, 2.6f), Lead); k.Tri(new(x - .82f, ry + 1.5f, .62f), new(x, ry + 2.0f, .62f), new(x + .82f, ry + 1.5f, .62f), Stone); }
            Stack(k, 13.0f, 2.7f, ry + 1.5f, 1.9f, 4); Stack(k, 21.0f, 3.2f, ry + .5f, 2.7f, 3); Mast(k, new(15.6f, ry + 2.0f, 2.8f), 3.4f); k.Rod(new(8.1f, ry + 2.1f, 2.7f), new(8.1f, ry + 4.2f, 2.7f), .025f, S.Iron); foreach (float y in new[] { 3.4f, 3.75f, 4.1f }) k.Rod(new(7.5f + y * .05f, ry + y, 2.7f), new(8.7f - y * .05f, ry + y, 2.7f), .012f, S.Iron, 5);
            // the hose tower with the Listening Room: brick corners, louvres above, a hipped slate roof and the loop aerial
            float lx = 1.6f, lw = 5.4f, ly = top + roomH; foreach (var (a, b) in new[] { (lx - t, lx), (lx + lw, lx + lw + t) }) { Wall(a, b, top, ly, 0, depth + t, Brick, Brick); k.Box(new(a, top, -.12f), new(b, ly, 0), Brick); } Quoins(k, lx - t, -.13f, top + .9f, ly - .1f, 1); Quoins(k, lx + lw + t, -.13f, top + .9f, ly - .1f, -1);
            k.Box(new(lx - t - .16f, ly, -.3f), new(lx + lw + t + .16f, ly + .17f, depth + t), Stone); for (float x = lx - t + .05f; x < lx + lw + t; x += .38f) k.BoxAt(new(x + .1f, ly + .24f, -.13f), new(.16f, .15f, .22f), Stone); k.Box(new(lx - t, ly + .17f, -.05f), new(lx + lw + t, ly + .55f, depth + t), Brick); Pitch(k, lx - t - .25f, lx + lw + t + .25f, -.35f, depth + t + .1f, ly + .55f, 1.75f, 2.5f, 2.5f, Slate);
            var c = new Vector3(lx + lw / 2, ly + 2.25f, depth / 2 + .1f); k.Rod(c, c + Vector3.up * .75f, .05f, S.Iron); for (int i = 0; i < 36; i++) { float a = i / 36f * Mathf.PI * 2, b = (i + 1) / 36f * Mathf.PI * 2; foreach (float z in new[] { -.05f, .05f }) k.Rod(c + new Vector3(Mathf.Cos(a) * .55f, 1.28f + Mathf.Sin(a) * .55f, z), c + new Vector3(Mathf.Cos(b) * .55f, 1.28f + Mathf.Sin(b) * .55f, z), .018f, S.Brass, 5); } k.Rod(c + new Vector3(-.55f, 1.28f, 0), c + new Vector3(.55f, 1.28f, 0), .014f, S.Walnut, 5); foreach (var (x, h) in new[] { (lx - .1f, 2.3f), (lx + lw + .1f, 1.9f) }) k.Rod(new(x, ly + .5f, .6f), new(x, ly + .5f + h, .6f), .014f, S.Iron, 5);
            for (int j = 0; j < 14; j++) { Vector3 P(float f) => Vector3.Lerp(c + Vector3.up * .7f, new Vector3(15.6f, ry + 5.2f, 2.8f), f) + Vector3.down * Mathf.Sin(f * Mathf.PI) * .8f; k.Rod(P(j / 14f), P((j + 1) / 14f), .01f, S.Rubber, 4); }
            // street: wet asphalt, kerb, paving; the neighbours, a lane on either side
            k.Box(new(-40, -.62f, -14), new(62, -.48f, 46), S.Tar); k.Box(new(-40, -.5f, -2.3f), new(62, -.32f, 1), S.Flags); k.Box(new(-40, -.5f, -2.5f), new(62, -.3f, -2.28f), S.Stone); House(k, -11.8f, -2.5f, 2.2f, 9, 2, 13); House(k, 24.6f, 33.4f, 1.4f, 8.6f, 2, 22); House(k, -22, -13, 7, 14, 3, 5); House(k, 35, 45, 6, 13, 3, 8); foreach (var (a, b, z, s) in new[] { (-14f, -4f, 22f, 3), (-3f, 6f, 26f, 4), (8f, 18f, 24f, 6), (19f, 27f, 27f, 9), (28f, 38f, 21f, 11) }) House(k, a, b, z, z + 7, 2, s);
            Tree(k, new(-3.6f, -.32f, -.6f), 7.4f, 3); Tree(k, new(26.3f, -.32f, -.4f), 8.0f, 14); Tree(k, new(-8.6f, -.32f, 14), 11, 5); Tree(k, new(30.5f, -.32f, 14), 12, 7); Tree(k, new(11.5f, -.32f, 14), 13.5f, 9); StreetLamp(k, -1.55f, -1.5f, -1); StreetLamp(k, 23.7f, -1.5f, 1);
        }
    }
}

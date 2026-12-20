using System.Linq;
using Architects.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Architects.Game
{
    /// <summary>
    /// The farmhouse's front hall, stairs and porch again, in four-centimetre voxels and at the same coordinates, for judging the illustrated tokens
    /// against a voxel environment. It borrows the farmhouse's own lamps, so only the surfaces differ. Nothing in the game depends on it.
    /// </summary>
    public static class VoxelHall
    {
        const float X = Layout.HX, Z = Layout.HZ;
        public static GameObject Make(ViewAssets a, Vector3 shift)
        {
            var root = new GameObject("Voxel hall"); var g = new VoxelGrid(new Vector3(X + 1.6f, -.56f, Z - 3.2f), new Vector3(X + 10.8f, 2.8f, Z + 6.2f), .04f); Paint(g);
            var r = Shapes.Make("Surfaces", g.Build(), new Material(a.Voxel) { hideFlags = HideFlags.DontSave }, root.transform); r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true;
            void Unseen(Vector3 c, Vector3 s) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(b.GetComponent<Collider>()); b.transform.SetParent(root.transform, false); b.transform.localPosition = c; b.transform.localScale = s; b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
            Unseen(new Vector3(X + 6.2f, 2.9f, Z + 3.1f), new Vector3(9.2f, .1f, 6.2f)); Unseen(new Vector3(X + 6.2f, 2.75f, Z - 1), new Vector3(7, .1f, 2.2f)); Unseen(new Vector3(X + 3.4f, 1.9f, Z), new Vector3(3.6f, 1.9f, .1f)); Unseen(new Vector3(X + 9.2f, 1.9f, Z), new Vector3(3.6f, 1.9f, .1f));
            foreach (var l in Object.FindObjectsByType<LampView>().Where(l => Layout.Lamps[l.Id].Name is "hall light" or "porch light" or "dining room lights").SelectMany(l => l.Lights).Where(l => l))
            {
                var c = new GameObject("Lamp").AddComponent<Light>(); c.transform.SetParent(root.transform, false); c.transform.SetPositionAndRotation(l.transform.position, l.transform.rotation); c.type = l.type; c.color = l.color; c.intensity = l.intensity; c.range = l.range; c.spotAngle = l.spotAngle; c.innerSpotAngle = l.innerSpotAngle; c.shadows = l.shadows; c.shadowNearPlane = l.shadowNearPlane; c.shadowBias = l.shadowBias; c.LightAll();
            }
            root.transform.position = shift; return root;
        }

        static float Hash(int a, int b, int c = 0) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }

        static void Paint(VoxelGrid g)
        {
            int earth = g.Ink(.13f, .095f, .065f), stone = g.Ink(.27f, .26f, .24f), stone2 = g.Ink(.2f, .195f, .185f), grass = g.Ink(.10f, .15f, .07f), grass2 = g.Ink(.14f, .19f, .08f), grass3 = g.Ink(.19f, .2f, .1f), path = g.Ink(.25f, .22f, .18f);
            int[] wood = { g.Ink(.30f, .17f, .09f, .45f), g.Ink(.26f, .145f, .075f, .45f), g.Ink(.34f, .2f, .11f, .45f), g.Ink(.22f, .12f, .065f, .4f) }, deck = { g.Ink(.36f, .27f, .19f, .15f), g.Ink(.31f, .235f, .165f, .15f), g.Ink(.4f, .31f, .22f, .15f) }; int gap = g.Ink(.15f, .085f, .05f), deckGap = g.Ink(.2f, .15f, .105f);
            int tileA = g.Ink(.47f, .42f, .35f, .55f), tileB = g.Ink(.24f, .16f, .13f, .55f), grout = g.Ink(.16f, .14f, .12f), rugA = g.Ink(.36f, .34f, .28f), rugB = g.Ink(.22f, .27f, .31f), rugC = g.Ink(.45f, .4f, .3f), cream = g.Ink(.56f, .52f, .42f, .3f), creamShade = g.Ink(.46f, .42f, .33f, .3f), peel = g.Ink(.33f, .28f, .22f), cut = g.Ink(.035f, .035f, .04f);
            int paper = g.Ink(.33f, .36f, .27f), paper2 = g.Ink(.37f, .4f, .3f), flower = g.Ink(.5f, .38f, .28f), leaf = g.Ink(.22f, .27f, .18f), dark = g.Ink(.12f, .07f, .045f, .5f), rail = g.Ink(.2f, .09f, .05f, .6f), white = g.Ink(.62f, .6f, .54f, .3f), brass = g.Ink(.6f, .44f, .17f, .7f), black = g.Ink(.03f, .03f, .032f, .6f), red = g.Ink(.3f, .05f, .05f), shade = g.Ink(1, .78f, .45f, .2f, 1.1f), tv = g.Ink(.08f, .1f, .1f, .9f), cloth = g.Ink(.2f, .26f, .33f), cloth2 = g.Ink(.48f, .47f, .42f);
            int[] books = { g.Ink(.32f, .09f, .07f), g.Ink(.1f, .17f, .22f), g.Ink(.14f, .2f, .12f), g.Ink(.42f, .33f, .18f), g.Ink(.2f, .12f, .16f) };
            void Solid(float x0, float y0, float z0, float x1, float y1, float z1, int c) => g.Box(X + x0, y0, Z + z0, X + x1, y1, Z + z1, (byte)c);
            void Fill(float x0, float y0, float z0, float x1, float y1, float z1, System.Func<int, int, int, int> paint) => g.Box(X + x0, y0, Z + z0, X + x1, y1, Z + z1, paint);

            // ground: a cut slab of earth with stones in it, rough grass and a worn path to the steps
            Fill(1.6f, -.56f, -3.2f, 10.8f, -.04f, 6.2f, (x, y, z) => Hash(x / 5, y / 4, z / 5) > .86f ? Hash(x / 5, z / 5) > .5f ? stone : stone2 : earth);
            Fill(1.6f, -.04f, -3.2f, 10.8f, 0, 6.2f, (x, _, z) => Mathf.Abs(x * .04f - 4.9f + Mathf.Sin(z * .2f) * .12f) < .55f + Hash(x, z) * .12f ? path : Hash(x / 3, z / 3) > .6f ? grass2 : Hash(x, z) > .8f ? grass3 : grass);
            Fill(1.6f, 0, -3.2f, 10.8f, .16f, 0, (x, y, z) => Mathf.Abs(x * .04f - 4.9f) > .75f && Hash(x, z, 5) > .86f + y * .035f ? Hash(x, z, 9) > .5f ? grass2 : grass3 : 255);
            // floors: boards left and right, checkered tile in the hall with a runner
            int Boards(int x, int z) { int b = x / 4; return x % 4 == 3 && Hash(b, z / 2) > .15f || (z + b * 17) % 45 == 0 ? gap : wood[(int)(Hash(b, (z + b * 17) / 45) * 3.99f)]; }
            Fill(1.6f, 0, 0, 10.8f, .16f, 6.2f, (x, y, z) => y < 3 ? stone2 : Boards(x, z));
            Fill(5, .12f, 0, 8, .16f, 5, (x, _, z) => x % 12 == 0 || z % 12 == 0 ? grout : (x / 12 + z / 12) % 2 == 0 ? tileA : tileB);
            Fill(5.4f, .16f, .9f, 6.64f, .2f, 3.9f, (x, _, z) => x is 0 or 30 || z < 1 || z > 73 ? rugC : x % 8 == 0 || z % 8 == 0 ? rugB : rugA);
            // north wall: wainscot and papered plaster with a sprig pattern; the kitchen passage stands open in it
            Fill(1.6f, .16f, 5, 10.8f, 2.72f, 5.16f, (x, y, _) => y > 62 ? cut : y < 3 || y is 22 or 23 ? creamShade : y < 22 ? x % 5 == 4 ? creamShade : cream : y > 59 ? cream : (x + y / 9 * 5) % 10 == 5 && y % 9 == 4 ? flower : (x + y / 9 * 5) % 10 is 4 or 6 && y % 9 == 3 ? leaf : x % 10 < 2 ? paper2 : paper);
            Solid(5.5f, .16f, 5, 6.42f, 2.16f, 5.16f, 0); Solid(5.4f, .16f, 4.96f, 5.5f, 2.24f, 5.16f, cream); Solid(6.42f, .16f, 4.96f, 6.52f, 2.24f, 5.16f, cream); Solid(5.4f, 2.16f, 4.96f, 6.52f, 2.26f, 5.16f, cream);
            Fill(6.42f, .16f, 5.16f, 6.48f, 2.14f, 6.06f, (_, y, z) => z is > 3 and < 19 && y is > 5 and < 20 or > 25 and < 45 ? creamShade : z == 19 && y is > 22 and < 25 ? brass : cream);
            foreach (var (px, py, w, h) in new[] { (3.1f, 1.5f, .5f, .4f), (3.85f, 1.62f, .32f, .42f), (9.1f, 1.5f, .6f, .46f) }) { Solid(px, py, 4.92f, px + w, py + h, 5, dark); Fill(px + .06f, py + .06f, 4.92f, px + w - .06f, py + h - .06f, 4.96f, (x, y, _) => Hash(x / 2, y / 2, (int)(px * 9)) > .6f ? rugC : y < 4 ? leaf : cloth); }
            // partitions and the front wall, cut down to look in: painted inside, weathered clapboard outside
            Fill(4.92f, .16f, .1f, 5.04f, 1.04f, 3.1f, (_, y, _) => y > 20 ? cut : y < 3 ? creamShade : cream); Fill(7.96f, .16f, .1f, 8.08f, .88f, 5, (_, y, _) => y > 16 ? cut : y < 3 ? creamShade : cream);
            Fill(1.6f, 0, -.12f, 10.8f, 1.04f, .08f, (x, y, z) => y > 24 ? cut : z < 3 ? y % 4 == 0 ? peel : Hash((x + y / 4 * 7) / 11, y / 4, 3) > .84f && Hash(x / 2, y, 6) > .3f || Hash(x / 3, y) > .95f ? peel : white : cream); Solid(6, .16f, -.12f, 7, 1.04f, .08f, 0);
            foreach (float dx in new[] { 5.9f, 7 }) Solid(dx, 0, -.16f, dx + .1f, 1.08f, .12f, white);
            Fill(5.96f, .16f, .08f, 6.04f, 2.12f, 1, (_, y, z) => z is > 3 and < 20 && y is > 4 and < 18 or > 24 and < 44 ? dark : z == 20 && y is > 20 and < 23 ? brass : rail);   // the front door, standing open
            // stairs climbing north with a banister
            for (int i = 0; i < 14; i++)
            {
                int step = i; float z0 = .9f + i * .28f, y = .16f + (i + 1) * .18f; Fill(7.04f, .16f, z0, 7.96f, y - .04f, z0 + .28f, (x, h, _) => x == 0 && h % 6 == 5 ? creamShade : cream); Fill(7, y - .04f, z0 - .04f, 7.96f, y, z0 + .28f, (x, _, _) => wood[(x / 9 + step) % 3]); Solid(7.24f, y, z0 - .04f, 7.76f, y + .02f, z0 + .28f, red);
                if (y + .84f > 2.7f) continue; Solid(7.04f, y, z0 + .04f, 7.08f, y + .8f, z0 + .08f, white); Solid(7.04f, y + .09f, z0 + .18f, 7.08f, y + .89f, z0 + .22f, white); Solid(7, y + .8f, z0, 7.12f, y + .88f, z0 + .14f, rail); Solid(7, y + .88f, z0 + .14f, 7.12f, y + .96f, z0 + .28f, rail);
            }
            Solid(6.98f, .16f, .78f, 7.14f, 1.3f, .94f, rail); Solid(6.94f, 1.3f, .74f, 7.18f, 1.38f, .98f, rail); Solid(7.02f, 1.38f, .82f, 7.1f, 1.46f, .9f, rail);
            // pendant lamp
            Solid(5.98f, 2.2f, 2.48f, 6.02f, 2.8f, 2.52f, black); Fill(5.8f, 2.04f, 2.3f, 6.2f, 2.24f, 2.7f, (x, y, z) => Mathf.Sqrt((x - 4.5f) * (x - 4.5f) + (z - 4.5f) * (z - 4.5f)) < 5 - y * .8f ? y == 4 ? brass : shade : 0);
            // bench with a folded blanket
            Fill(5.04f, .52f, 1.3f, 5.4f, .6f, 2.6f, (_, _, z) => wood[z / 11 % 3]); Fill(5.04f, .6f, 1.3f, 5.12f, 1.16f, 2.6f, (_, y, z) => y > 11 || z % 4 < 2 ? rail : 0); foreach (float z in new[] { 1.3f, 2.52f }) { Solid(5.04f, .16f, z, 5.4f, .52f, z + .08f, rail); Fill(5.04f, .6f, z, 5.4f, .84f, z + .08f, (_, y, _) => y > 3 ? rail : 0); } Fill(5.12f, .6f, 2.04f, 5.4f, .72f, 2.4f, (_, _, z) => z % 3 == 0 ? cloth2 : cloth);
            // television on its stand, shelves of books
            Fill(3.9f, .16f, 3.5f, 4.6f, .6f, 4.1f, (x, y, _) => x is 0 or 1 or 16 or 17 || y > 8 || y == 3 ? dark : 0); Fill(3.94f, .6f, 3.56f, 4.56f, 1.08f, 4.04f, (x, y, z) => z == 0 ? x is > 0 and < 11 && y is > 1 and < 11 ? tv : x == 13 && y is 8 or 5 ? brass : dark : dark); Solid(4.2f, 1.08f, 3.8f, 4.24f, 1.5f, 3.84f, brass);
            Fill(2.1f, .16f, 4.6f, 3, 2, 5, (x, y, z) => x is 0 or 21 || y % 9 == 0 || z > 7 ? dark : z > 1 && y % 9 < 5 + (int)(Hash(x / 2, y / 9) * 3) && Hash(x / 2, y / 9, 4) > .12f ? books[(int)(Hash(x / 2, y / 9, 8) * 4.99f)] : 0);
            // dining table with a checked cloth, plates, two chairs
            Fill(8.9f, .8f, 1.5f, 10.3f, .88f, 3.5f, (x, _, z) => (x / 2 + z / 2) % 2 == 0 ? cloth : cloth2); Fill(8.86f, .6f, 1.46f, 10.34f, .84f, 3.54f, (x, y, z) => (x is 0 or 36 || z is 0 or 51) && y > (int)(Hash(x / 3, z / 3) * 2) ? (x / 2 + z / 2 + y / 2) % 2 == 0 ? cloth : cloth2 : 255); foreach (float x in new[] { 8.98f, 10.14f }) foreach (float z in new[] { 1.58f, 3.34f }) Solid(x, .16f, z, x + .08f, .8f, z + .08f, dark);
            foreach (var (x, z) in new[] { (9.2f, 2), (9.9f, 2.4f), (9.3f, 3) }) Fill(x, .88f, z, x + .2f, .92f, z + .2f, (i, _, k) => i is 0 or 4 && k is 0 or 4 ? 0 : white);
            foreach (var (x, z) in new[] { (9.1f, .7f), (9.8f, 3.9f) }) { Solid(x, .56f, z, x + .44f, .64f, z + .44f, rail); foreach (float i in new[] { 0, .36f }) foreach (float k in new[] { 0, .36f }) Solid(x + i, .16f, z + k, x + i + .08f, .56f, z + k + .08f, dark); float b = z < 2 ? 0 : .36f; Fill(x, .64f, z + b, x + .44f, 1.2f, z + b + .08f, (i, y, _) => i % 5 == 0 || y > 10 ? rail : 0); }
            // porch: deck, step, posts, railing, planter
            Fill(3, 0, -2.12f, 9, .16f, -.12f, (x, y, z) => y < 3 ? z == 0 ? deck[1] : stone2 : z % 4 == 3 ? deckGap : deck[(int)(Hash(z / 4, (x + z / 4 * 23) / 50) * 2.99f)]); Fill(5.8f, 0, -2.48f, 7.2f, .08f, -2.12f, (_, _, z) => z % 4 == 3 ? deckGap : deck[z / 4 % 3]);
            foreach (float x in new[] { 3.04f, 5.64f, 7.24f, 8.84f }) Fill(x, .16f, -2.08f, x + .12f, 1.2f, -1.96f, (_, y, _) => y > 24 ? cut : white);
            foreach (var (a, b) in new[] { (3.16f, 5.64f), (7.36f, 8.84f) }) { Solid(a, .88f, -2.06f, b, .96f, -1.98f, white); Solid(a, .28f, -2.04f, b, .32f, -2, white); Fill(a, .32f, -2.04f, b, .88f, -2, (x, _, _) => x % 4 == 1 ? white : 0); }
            Fill(7.8f, .16f, -.62f, 8.8f, .52f, -.2f, (x, y, z) => x is 0 or 24 || z is 0 or 10 || y < 1 ? y % 4 == 3 ? deckGap : deck[0] : y < 8 ? earth : 0); Fill(7.84f, .48f, -.58f, 8.76f, .76f, -.24f, (x, y, z) => Hash(x, z, 2) > .72f + y * .04f ? y > 3 && Hash(x, z, 7) > .7f ? flower : leaf : 0);
        }
    }
}

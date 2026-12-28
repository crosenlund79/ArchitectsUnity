using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEditor;
using UnityEngine;
using L = Architects.Editor.ArtLibrary;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>Everything outside the walls: ground, road, woods, fences, garden and the hunters' van.</summary>
    sealed partial class Grounds
    {
        readonly Transform root, trees; readonly System.Random r = new(1973); public readonly List<HouseDressing.Solid> Solids = new();
        public Grounds(Transform root, Transform trees) { this.root = root; this.trees = trees; }
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        static float N(float x, float z, float s) => Mathf.PerlinNoise(x * s + 31.7f, z * s + 12.3f);
        void Block(Vector3 c, Vector3 size) => Solids.Add(new HouseDressing.Solid { Box = new Bounds(c + Vector3.up * size.y / 2, size), Height = size.y });

        const float Size = 160, Ox = -57, Oz = -50;
        /// <summary>Flat where people walk, rolling beyond.</summary>
        static float Height(float x, float z)
        {
            float d = Mathf.Max(Mathf.Max(-x, x - Layout.W), Mathf.Max(-z - 3, z - Layout.H)); float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(d / 22)); if (z < 3 && z > -6) k *= .15f;
            float h = k * (N(x, z, .035f) * 5.5f - 1.2f + N(x, z, .11f) * .8f); var w = Layout.Site.Water; if (w.width == 0) return h;
            float shore = Mathf.Max(Mathf.Max(w.xMin - 3 - x, x - w.xMax), Mathf.Max(w.yMin - z, z - w.yMax)) + (N(x, z, .5f) - .5f) * 1.4f; return h - .85f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(.4f - shore / 1.6f));   // the bed of the pond
        }

        public void Terrain(string dir)
        {
            var path = dir + "Ground.asset"; AssetDatabase.DeleteAsset(path); var td = new TerrainData { heightmapResolution = 257, alphamapResolution = 512, baseMapResolution = 1024 }; td.size = new Vector3(Size, 12, Size); AssetDatabase.CreateAsset(td, path);
            int n = td.heightmapResolution; var h = new float[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) h[i, j] = Mathf.Clamp01((Height(Ox + j * Size / (n - 1), Oz + i * Size / (n - 1)) + 3) / 12); td.SetHeights(0, 0, h);
            TerrainLayer Layer(string name, string tex, float size, Color tint, float smooth)
            {
                string p = dir + name + ".terrainlayer"; var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p); if (!l) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); } l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(L.Tex + tex + "_diff.jpg"); l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(L.Tex + tex + "_nor.jpg"); l.tileSize = Vector2.one * size; l.smoothness = smooth; l.normalScale = name == "Gravel" ? .4f : .8f; l.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1); EditorUtility.SetDirty(l); return l;
            }
            td.terrainLayers = new[] { Layer("Grass", "leafy_grass", 2.6f, new Color(.62f, .7f, .58f), .05f), Layer("Forest", "forest_leaves_03", 2.8f, new Color(.62f, .58f, .52f), .08f), Layer("Gravel", "gravel_road", 3, new Color(.95f, .93f, .9f), .12f), Layer("Mud", "brown_mud_leaves_01", 2.6f, new Color(.8f, .76f, .72f), .25f), Layer("Asphalt", "asphalt_02", 3, new Color(.62f, .64f, .7f), .35f) };
            int a = td.alphamapResolution; var w = new float[a, a, 5];
            for (int i = 0; i < a; i++) for (int j = 0; j < a; j++)
            {
                float x = Ox + (j + .5f) * Size / a, z = Oz + (i + .5f) * Size / a, wob = (N(x, z, .35f) - .5f) * 1.2f; float road = Band(Mathf.Abs(z - .6f), 2.9f, .25f), gravel = Cover(Layout.Site.Gravel, x, z, wob);
                float garden = Cover(Layout.Site.Mud, x, z, wob), forest = Mathf.Clamp01((Layout.ClearGround(x, z) ? 1 : 0) * 1.0f + (N(x, z, .22f) - .62f) * 1.6f), trod = Mathf.Clamp01((N(x, z, .3f) - .58f) * 2.2f); float mud = Mathf.Max(garden, trod * .55f); float rest = 1; w[i, j, 4] = road; rest -= road; w[i, j, 2] = gravel * rest; rest -= w[i, j, 2]; w[i, j, 3] = mud * rest; rest -= w[i, j, 3]; w[i, j, 1] = forest * rest; rest -= w[i, j, 1]; w[i, j, 0] = rest;
            }
            td.SetAlphamaps(0, 0, w); var go = UnityEngine.Terrain.CreateTerrainGameObject(td); go.name = "Ground"; go.transform.SetParent(root, false); go.transform.position = new Vector3(Ox, -3.0f - .0f, Oz); var t = go.GetComponent<Terrain>(); t.drawInstanced = true; t.heightmapPixelError = 4; t.basemapDistance = 300; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var tm = L.Asset(L.Mats + "Surfaces/Terrain.mat", m => { }, Shader.Find("Universal Render Pipeline/Terrain/Lit")); t.materialTemplate = tm; Object.DestroyImmediate(go.GetComponent<TerrainCollider>());
        }
        static float Cover(Site.Patch[] ps, float x, float z, float wob) { float m = 0; foreach (var p in ps) m = Mathf.Max(m, Rect(x, z, p.X0, p.Z0, p.X1, p.Z1, wob * p.Wobble, p.Soft)); return m; }
        static float Band(float d, float half, float soft) => Mathf.Clamp01((half - d) / soft + .5f);
        static float Rect(float x, float z, float x0, float z0, float x1, float z1, float wob, float soft) { float d = Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(z0 - z, z - z1)) + wob; return Mathf.Clamp01(.5f - d / soft); }

        // ---- woods -------------------------------------------------------------------------------------------

        public void Woods()
        {
            var firs = new List<(Mesh m, Material[] mats)>(); for (int i = 0; i < 5; i++) { var k = new MeshKit(); Fir(k, R(8.5f, 13)); firs.Add((k.Bake("Fir " + i, out var mats), mats)); }
            for (int x = 1; x < Layout.W - 1; x++) for (int z = 5; z < Layout.H - 1; z++) if (Layout.ClearGround(x + .5f, z + .5f) && Layout.ClearGround(x - .4f, z + .5f) && Layout.ClearGround(x + 1.4f, z + .5f) && r.NextDouble() < Layout.Site.Firs) { Tree(firs, x + .5f + R(-.15f, .15f), z + .5f + R(-.15f, .15f)); Block(new Vector3(x + .5f, 0, z + .5f), new Vector3(.9f, 6, .9f)); }
            for (int i = 0; i < 520; i++) { float x = R(-42, 90), z = R(-32, 88); if (x > -.5f && x < Layout.W + .5f && z > -5 && z < Layout.H + .5f) continue; if (z > -5.5f && z < 6) continue; Tree(firs, x, z); }
            // undergrowth
            var fern = AssetDatabase.LoadAssetAtPath<GameObject>(L.Models + "fern_02/fern_02.fbx"); var shrub = AssetDatabase.LoadAssetAtPath<GameObject>(L.Models + "shrub_03/shrub_03.fbx"); var rock = AssetDatabase.LoadAssetAtPath<GameObject>(L.Models + "rock_moss_set_01/rock_moss_set_01.fbx");
            for (int i = 0; i < 230; i++) { float x = R(-6, 52), z = R(5, 50); if (Layout.ClearGround(x, z)) Part(fern, x, z, R(.8f, 1.5f)); } for (int i = 0; i < 150; i++) { float x = R(0, 46), z = R(5, 42); if (Layout.RoomAt((int)x, (int)z, 0) == '.' && !Trod(x, z)) Part(shrub, x, z, R(1, 2)); } for (int i = 0; i < 26; i++) { float x = R(-8, 54), z = R(6, 52); if (Layout.ClearGround(x, z)) Part(rock, x, z, R(.16f, .42f)); }
            Grass();
        }
        static bool Trod(float x, float z) { foreach (var t in Layout.Site.Trod) if (t.Contains(new Vector2(x, z))) return true; return false; }
        static bool Built(float x, float z) { var g = Layout.Garage; return x > Layout.HX - .4f && x < Layout.HX + Layout.HouseW + .4f && z > Layout.Porch.yMin - .4f && z < Layout.HZ + Layout.HouseD + .6f || x > g.xMin - .2f && x < g.xMax + .2f && z > g.yMin - .2f && z < g.yMax + .2f; }
        void Tree(List<(Mesh m, Material[] mats)> firs, float x, float z)
        {
            var (m, mats) = firs[r.Next(firs.Count)]; var g = new GameObject("Fir"); g.transform.SetParent(trees, false); g.transform.position = new Vector3(x, Height(x, z) - .05f, z); g.transform.rotation = Quaternion.Euler(R(-2, 2), R(0, 360), R(-2, 2)); float s = R(.8f, 1.25f); g.transform.localScale = new Vector3(s, s * R(.9f, 1.15f), s); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = mats;
        }
        void Part(GameObject src, float x, float z, float s)
        {
            var rs = src.GetComponentsInChildren<MeshRenderer>(); var pick = rs[r.Next(rs.Length)]; var g = new GameObject(src.name); g.transform.SetParent(root, false); var mesh = pick.GetComponent<MeshFilter>().sharedMesh; g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = pick.sharedMaterials; var rot = Quaternion.Euler(0, R(0, 360), 0) * pick.transform.rotation; g.transform.rotation = rot; g.transform.localScale = pick.transform.lossyScale * s; var b = g.GetComponent<Renderer>().bounds; g.transform.position += new Vector3(x - b.center.x, Height(x, z) - b.min.y - .02f * s, z - b.center.z);
        }

        void Fir(MeshKit k, float h)
        {
            k.Lathe(Vector3.zero, S.Bark, 9, new(.26f, -.2f), new(.19f, .25f), new(.15f, h * .35f), new(.02f, h * .97f)); var bough = S.Card("fir_bough", new Color(.62f, .72f, .62f)); int whorls = (int)(h * 2.1f);
            for (int w = 0; w < whorls; w++)
            {
                float t = (w + .5f) / whorls, y = Mathf.Lerp(h * .16f, h * .97f, t), len = Mathf.Lerp(2.5f, .35f, Mathf.Pow(t, .85f)) * R(.85f, 1.12f); int n = t < .7f ? 7 : 5; float a0 = R(0, 360);
                for (int i = 0; i < n; i++)
                {
                    float a = (a0 + i * 360f / n + R(-14, 14)) * Mathf.Deg2Rad, droop = Mathf.Lerp(.42f, -.1f, t) + R(-.08f, .08f); var outV = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var dir = (outV - Vector3.up * droop).normalized; var side = new Vector3(-outV.z, 0, outV.x); var c = new Vector3(0, y, 0) + dir * len * .5f; var nrm = (Vector3.up * .75f + outV * .55f).normalized; float ww = len * .36f;
                    k.Card(c, side * ww, dir * len * .5f, bough, nrm); k.Card(c - Vector3.up * .05f, (side * .35f + Vector3.up * .5f).normalized * ww * .7f, dir * len * .5f, bough, nrm);
                }
            }
            k.Card(new Vector3(0, h, 0), Vector3.right * .22f, Vector3.up * .5f, bough, Vector3.up); k.Card(new Vector3(0, h, 0), Vector3.forward * .22f, Vector3.up * .5f, bough, Vector3.up);
        }

        void Grass()
        {
            var ms = new[] { S.Blade("GrassA", new Color(.2f, .25f, .1f)), S.Blade("GrassB", new Color(.27f, .29f, .13f)), S.Blade("GrassDry", new Color(.42f, .37f, .2f)) }; const int chunk = 8;
            for (int cx = -16; cx < 64; cx += chunk) for (int cz = 3; cz < 60; cz += chunk)
            {
                var k = new MeshKit(); bool near = cx > -8 && cx < 48 && cz < 44; int n = near ? Layout.Site.Key == "Farmhouse" ? 900 : 420 : 90;
                for (int i = 0; i < n; i++)
                {
                    float x = cx + R(0, chunk), z = cz + R(0, chunk); int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z); bool play = ix >= 1 && iz >= 0 && ix < Layout.W - 1 && iz < Layout.H - 1; if (play && Layout.RoomAt(ix, iz, 0) != '.' || Trod(x, z) || Built(x, z) || Height(x, z) < -.2f && Layout.Site.Water.width > 0 && play) continue;
                    bool wood = Layout.ClearGround(x, z); if (wood && r.NextDouble() < .72 || N(x, z, .3f) < .34f) continue; float edge = (play && (ix < 14 || iz > 27) ? 1.25f : 1) * (Layout.Site.Key == "Farmhouse" ? 1 : 1.25f), s = R(.1f, .23f) * edge; var m = ms[r.NextDouble() < .14 ? 2 : N(x + 30, z, .4f) > .5f ? 1 : 0]; int blades = r.Next(5, 10); for (int q = 0; q < blades; q++) { float a = R(0, Mathf.PI * 2), px = x + R(-.13f, .13f), pz = z + R(-.13f, .13f); k.Blade(new Vector3(px, Height(px, pz) - .01f, pz), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(.005f, .0095f), new Vector3(R(-.6f, .6f), 0, R(-.6f, .6f)) * s, s * R(.7f, 1.15f), m); }
                }
                if (k.Empty) continue; var g = k.Make("Grass", root); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---- fences, garden, road furniture ---------------------------------------------------------------------

        public void Yard()
        {
            var k = new MeshKit(); var map = new TacticalMap(null);
            for (int d = 0; d < 2; d++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++)
            {
                if (map.Edge(new Cell(x, z), d == 0 ? 1 : 0, d == 0 ? 0 : 1) != EdgeKind.Fence) continue; if (Railings(k, d, x, z)) continue; bool garden = z > 20; float h = garden ? 1.15f : .95f; var a = d == 0 ? new Vector3(x + 1, 0, z) : new Vector3(x, 0, z + 1); var u = d == 0 ? Vector3.forward : Vector3.right; var side = d == 0 ? Vector3.right : Vector3.forward; float lean = R(-.04f, .04f);
                foreach (var p in new[] { a, a + u }) k.BoxAt(p + Vector3.up * h * .52f, new Vector3(.1f, h * 1.04f, .1f), S.FencePaint); foreach (float y in new[] { .3f, h - .22f }) k.BoxAt(a + u * .5f + Vector3.up * y + side * .04f, u * 1.0f + Vector3.up * .08f + side * .03f, S.FencePaint);
                for (int i = 0; i < 6; i++) { if (r.NextDouble() < .07) continue; float hh = h * R(.9f, 1.04f); var c = a + u * ((i + .5f) / 6) + side * .075f; var old = k.M; k.M = Matrix4x4.TRS(c, Quaternion.AngleAxis(R(-2.5f, 2.5f) + lean * 30, side), Vector3.one); k.Box(-u * .05f - side * .011f, u * .05f + side * .011f + Vector3.up * hh, S.FencePaint); k.M = old; }
            }
            if (!k.Empty) k.Make("Fences", root); Details(); Roadside(); Van();
        }
        void Beds()
        {   // garden beds: bean rows tall enough to lose someone behind, then cabbages gone to seed
            var b = new MeshKit(); var leaf = S.Card("fir_bough", new Color(.75f, .95f, .6f));
            for (int row = 0; row < 3; row++) { float z = 28.7f + row * 2.7f; b.Soft(new Vector3(7.2f, .04f, z), new Vector3(6.4f, .22f, .9f), .1f, S.Pile, 3); if (row == 1) continue; for (int i = 0; i < 9; i++) { float x = 4.4f + i * .7f; b.Rod(new Vector3(x - .22f, 0, z), new Vector3(x, 1.9f, z), .014f, S.Boards, 5); b.Rod(new Vector3(x + .22f, 0, z), new Vector3(x, 1.9f, z), .014f, S.Boards, 5); for (int q = 0; q < 9; q++) { var o = new Vector3(x + R(-.25f, .25f), R(.2f, 1.7f), z + R(-.12f, .12f)); float a = R(0, 6.28f); b.Card(o, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .14f, new Vector3(R(-.4f, .4f), 1, R(-.4f, .4f)).normalized * .22f, leaf, (Vector3.up + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))).normalized); } } Block(new Vector3(7.3f, 0, z), new Vector3(5.4f, 1.8f, .8f)); }
            b.Make("Garden beds", root);
        }
        void Roadside()
        {   // telephone line along the road
            var t = new MeshKit(); for (int i = 0; i < 5; i++) { float x = -20 + i * 24; t.Rod(new Vector3(x, -.5f, 4.6f), new Vector3(x, 8.2f, 4.6f), .12f, S.Bark, 10); t.BoxAt(new Vector3(x, 7.6f, 4.6f), new Vector3(.1f, .12f, 1.9f), S.Boards); foreach (int s in new[] { -1, 1 }) { t.Lathe(new Vector3(x, 7.66f, 4.6f + s * .8f), S.Porcelain, 10, new(.03f, 0), new(.045f, .04f), new(.03f, .1f), new(0, .11f)); if (i < 4) for (int q = 0; q < 10; q++) { Vector3 P(float f) => new(x + f * 24, 7.75f - Mathf.Sin(f * Mathf.PI) * .9f, 4.6f + s * .8f); t.Rod(P(q / 10f), P((q + 1) / 10f), .012f, S.Rubber, 4); } } } t.Make("Telephone line", root);
            var mb = new MeshKit(); mb.Rod(new Vector3(19.2f, 0, 3.3f), new Vector3(19.2f, 1.05f, 3.3f), .045f, S.FencePaint); mb.Soft(new Vector3(19.2f, 1.17f, 3.3f), new Vector3(.2f, .24f, .48f), .09f, S.Tin, 5); mb.BoxAt(new Vector3(19.31f, 1.25f, 3.4f), new Vector3(.01f, .16f, .04f), S.Emissive("MailFlag", new Color(.6f, .08f, .06f), Color.black, .5f)); mb.Make("Mailbox", root);
        }

        // ---- the van -----------------------------------------------------------------------------------------

        void Van()
        {
            // silhouette of a 1970s panel van, front at +x; each station is (x, roof, belt, floor, half width at roof)
            var st = new (float x, float top, float belt, float w)[] { (-2.42f, 1.98f, 1.1f, .84f), (-2.36f, 2.06f, 1.1f, .88f), (-1.9f, 2.1f, 1.1f, .9f), (0, 2.12f, 1.1f, .9f), (1.05f, 2.1f, 1.1f, .88f), (1.45f, 2.0f, 1.12f, .83f), (2.06f, 1.14f, 1.06f, .8f), (2.36f, 1.02f, .95f, .8f), (2.44f, .9f, .86f, .78f) }; const float fl = .34f, hw = .98f; var k = new MeshKit();
            Vector3[] Section((float x, float top, float belt, float w) s) { float c = Mathf.Min(.14f, (s.top - s.belt) * .5f); return new[] { new Vector3(s.x, fl, hw * .93f), new Vector3(s.x, fl + .12f, hw), new Vector3(s.x, s.belt - .05f, hw), new Vector3(s.x, s.belt, hw - .02f), new Vector3(s.x, s.top - c, s.w), new Vector3(s.x, s.top - c * .3f, s.w - .06f), new Vector3(s.x, s.top, s.w - .2f), new Vector3(s.x, s.top + .015f, 0) }; }
            for (int i = 0; i < st.Length - 1; i++) { var a = Section(st[i]); var b = Section(st[i + 1]); for (int j = 0; j < 7; j++) { bool shield = st[i].x > 1.4f && st[i].x < 2 && j >= 4; var m = shield ? S.DarkGlass : j == 2 ? S.VanStripe : S.VanPaint; k.Quad(a[j], b[j], b[j + 1], a[j + 1], m); Vector3 F(Vector3 v) => new(v.x, v.y, -v.z); k.Quad(F(b[j]), F(a[j]), F(a[j + 1]), F(b[j + 1]), m); } }
            var rear = Section(st[0]); for (int j = 0; j < 7; j++) k.Quad(new Vector3(rear[j].x, rear[j].y, -rear[j].z), new Vector3(rear[j].x, rear[j].y, rear[j].z), new Vector3(rear[j].x, rear[j + 1].y, rear[j + 1].z), new Vector3(rear[j].x, rear[j + 1].y, -rear[j + 1].z), S.VanPaint); var nose = Section(st[^1]); for (int j = 0; j < 7; j++) k.Quad(new Vector3(nose[j].x, nose[j].y, nose[j].z), new Vector3(nose[j].x, nose[j].y, -nose[j].z), new Vector3(nose[j].x, nose[j + 1].y, -nose[j + 1].z), new Vector3(nose[j].x, nose[j + 1].y, nose[j + 1].z), S.VanPaint);
            foreach (int s in new[] { -1, 1 })
            {   // cab side glass, door seams, wheels
                float z = s * .905f; k.Quad(new Vector3(.55f, 1.2f, s * .955f), new Vector3(.6f, 1.82f, s * .915f), new Vector3(1.38f, 1.82f, s * .9f), new Vector3(1.72f, 1.2f, s * .935f), S.DarkGlass); k.Quad(new Vector3(1.72f, 1.2f, s * .935f), new Vector3(1.38f, 1.82f, s * .9f), new Vector3(.6f, 1.82f, s * .915f), new Vector3(.55f, 1.2f, s * .955f), S.DarkGlass);
                foreach (float x in new[] { .45f, 1.78f, -.9f }) k.BoxAt(new Vector3(x, .85f, s * .982f), new Vector3(.012f, .78f, .008f), S.Rubber); k.BoxAt(new Vector3(.62f, 1.02f, s * .99f), new Vector3(.14f, .03f, .03f), S.Chrome); k.Soft(new Vector3(1.55f, 1.28f, s * 1.1f), new Vector3(.07f, .22f, .16f), .03f, S.Iron);
                foreach (float x in new[] { -1.45f, 1.5f }) { var old = k.M; k.M = Matrix4x4.TRS(new Vector3(x, .34f, s * .86f), Quaternion.Euler(s * 90, 0, 0), Vector3.one); k.Lathe(Vector3.zero, S.Rubber, 28, new(.0f, -.12f), new(.3f, -.12f), new(.34f, -.07f), new(.34f, .09f), new(.31f, .125f), new(.2f, .125f)); k.Lathe(Vector3.zero, S.Chrome, 24, new(.205f, .12f), new(.17f, .09f), new(.1f, .1f), new(.07f, .13f), new(0, .135f)); k.Lathe(Vector3.zero, S.Iron, 28, new(.42f, .105f), new(.36f, .1f)); k.M = old; }
                k.Soft(new Vector3(2.42f, .78f, s * .62f), new Vector3(.09f, .2f, .22f), .04f, S.Emissive("Headlamp", new Color(.9f, .9f, .85f), new Color(5, 4.2f, 3), .9f), 4); k.Soft(new Vector3(-2.43f, .9f, s * .78f), new Vector3(.05f, .26f, .1f), .02f, S.Emissive("TailLamp", new Color(.4f, .02f, .02f), new Color(1.6f, .05f, .03f), .8f));
            }
            k.Soft(new Vector3(2.5f, .46f, 0), new Vector3(.1f, .15f, 1.95f), .04f, S.Chrome); k.Soft(new Vector3(-2.48f, .46f, 0), new Vector3(.1f, .15f, 1.95f), .04f, S.Chrome); for (int i = 0; i < 5; i++) k.BoxAt(new Vector3(2.445f, .68f + i * .05f, 0), new Vector3(.02f, .02f, .9f), S.Iron); k.BoxAt(new Vector3(-2.425f, 1.2f, 0), new Vector3(.012f, 1.6f, .012f), S.Rubber); foreach (int s in new[] { -1, 1 }) k.BoxAt(new Vector3(-2.427f, 1.6f, s * .42f), new Vector3(.012f, .42f, .58f), S.DarkGlass);
            // roof rack with instrument cases and a whip aerial
            foreach (int s in new[] { -1, 1 }) { k.Rod(new Vector3(-2.1f, 2.28f, s * .72f), new Vector3(.9f, 2.28f, s * .72f), .018f, S.Iron); foreach (float x in new[] { -2, -.6f, .8f }) k.Rod(new Vector3(x, 2.05f, s * .72f), new Vector3(x, 2.28f, s * .72f), .014f, S.Iron); } for (int i = 0; i < 6; i++) k.Rod(new Vector3(-2 + i * .56f, 2.28f, -.72f), new Vector3(-2 + i * .56f, 2.28f, .72f), .012f, S.Iron); k.Soft(new Vector3(-1.3f, 2.42f, .1f), new Vector3(1.0f, .25f, .6f), .03f, S.Iron); k.Soft(new Vector3(-.1f, 2.4f, -.2f), new Vector3(.8f, .2f, .45f), .03f, S.VanStripe); k.Rod(new Vector3(.95f, 2.1f, .6f), new Vector3(.7f, 3.5f, .62f), .006f, S.Iron, 5);
            var g = k.Make("Van", root); g.transform.SetPositionAndRotation(new Vector3(26.2f, 0, 4.6f), Quaternion.Euler(0, 172, 0)); Block(new Vector3(26.2f, 0, 4.6f), new Vector3(5, 2.1f, 1.9f));
            foreach (int s in new[] { -1, 1 }) { var l = new GameObject("Headlight").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(2.55f, .8f, s * .62f); l.transform.localRotation = Quaternion.Euler(4, 90, 0); l.type = LightType.Spot; l.spotAngle = 62; l.innerSpotAngle = 20; l.range = 20; l.intensity = 34; l.color = new Color(1, .86f, .66f); l.shadows = s < 0 ? LightShadows.Soft : LightShadows.None; l.shadowNearPlane = .2f; }
        }
    }
}

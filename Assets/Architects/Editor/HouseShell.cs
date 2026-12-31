using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using S = Architects.Editor.Surfaces;

namespace Architects.Editor
{
    /// <summary>Walls, openings, floors, stairs and roofs, generated from <see cref="Layout"/> so the scene can never disagree with the rules.</summary>
    sealed class HouseShell
    {
        const float T = .08f, H = Layout.Storey, LowH = .92f, DoorW = .88f, DoorH = 2.08f, Sill = .85f, Head = 2.15f, WinW = .84f;
        readonly Transform l0, l1, below, roof, lowRoof, garage, garageRoof; static string Key => Layout.Site.Key;
        Transform Storey(int l) => l == 0 ? l0 : l == 1 ? l1 : below;
        public HouseShell(Transform l0, Transform l1, Transform below, Transform roof, Transform lowRoof, Transform garage, Transform garageRoof) { this.below = below; this.lowRoof = lowRoof; this.l0 = l0; this.l1 = l1; this.roof = roof; this.garage = garage; this.garageRoof = garageRoof; }

        internal static bool Inside(char r) => r != ' ' && !Layout.IsOutdoors(r);
        enum K { None, Solid, Door, Gate, Window, Climb, Arch }

        static K Kind(TacticalMap map, int x, int z, int l, int d)
        {
            var a = new Cell(x, z, l); int dx = d == 0 ? 1 : 0, dz = d == 1 ? 1 : 0; char ra = Layout.RoomAt(x, z, l), rb = Layout.RoomAt(x + dx, z + dz, l);
            if (!Inside(ra) && !Inside(rb)) return K.None;
            switch (map.Edge(a, dx, dz))
            {
                case EdgeKind.Wall: return K.Solid;
                case EdgeKind.Window: return K.Window;
                case EdgeKind.ClimbWindow: return K.Climb;
                case EdgeKind.Door: return map.DoorBetween(a, a.Step(dx, dz)).Garage ? K.Gate : K.Door;
                case EdgeKind.Open: return ra != rb && ra != 's' && rb != 's' ? K.Arch : K.None;
                default: return K.None;
            }
        }

        public void Build()
        {
            var map = new TacticalMap(null);
            for (int l = 0; l < Layout.Levels; l++) for (int d = 0; d < 2; d++)
            {
                int lines = d == 0 ? Layout.W : Layout.H, len = d == 0 ? Layout.H : Layout.W;
                for (int p = -1; p < lines; p++)
                {
                    (int x, int z) At(int i) => d == 0 ? (p, i) : (i, p);
                    for (int i = 0; i < len;)
                    {
                        var (x, z) = At(i); var k = Kind(map, x, z, l, d); if (k == K.None) { i++; continue; }
                        char minus = Layout.RoomAt(x, z, l), plus = Layout.RoomAt(x + (d == 0 ? 1 : 0), z + (d == 1 ? 1 : 0), l); var run = new List<K>(); int j = i;
                        while (j < len) { var (x2, z2) = At(j); var k2 = Kind(map, x2, z2, l, d); if (k2 == K.None || Layout.RoomAt(x2, z2, l) != minus || Layout.RoomAt(x2 + (d == 0 ? 1 : 0), z2 + (d == 1 ? 1 : 0), l) != plus) break; run.Add(k2); j++; }
                        bool Wall(int at) { var (x3, z3) = At(at); return at >= 0 && at < len && Kind(map, x3, z3, l, d) != K.None; }
                        Run(map, l, d, p + 1, i, run, minus, plus, !Wall(i - 1), !Wall(j)); i = j;
                    }
                }
            }
            Corners(); Floors(); Stairs(); Railings(); Roofs(); Doors(map);
        }

        static bool Shed(char a, char b) => Layout.IsShed(a) || Layout.IsShed(b);
        /// <summary>Floor height along an edge: sheds sit on the ground, and the ground may be raised.</summary>
        static float BaseY(char a, char b, int l, int x, int z) { if (l != 0 || !Shed(a, b)) return .3f + Layout.Height(l) * H; char at = Layout.RoomAt(x, z, 0); return .05f + (Layout.IsShed(at) ? Layout.Rise(x, z) : Mathf.Max(Layout.IsShed(Layout.RoomAt(x + 1, z, 0)) ? Layout.Rise(x + 1, z) : 0, Layout.IsShed(Layout.RoomAt(x, z + 1, 0)) ? Layout.Rise(x, z + 1) : 0)); }

        void Run(TacticalMap map, int l, int d, int line, int start, List<K> run, char minus, char plus, bool capStart, bool capEnd)
        {
            bool isGarage = l == 0 && Shed(minus, plus), alongX = d == 1; float y = alongX ? BaseY(minus, plus, l, start, line - 1) : BaseY(minus, plus, l, line - 1, start); var parent = isGarage ? garage : Storey(l);
            Material mMinus = Mat(minus, isGarage, l, plus), mPlus = Mat(plus, isGarage, l, minus);
            var go = new GameObject($"Wall {minus}{plus} {line},{start}"); go.transform.SetParent(parent, false); var wp = go.AddComponent<WallPiece>(); wp.AlongX = alongX; wp.Level = Layout.Height(l); wp.RoomPlus = Inside(plus); wp.RoomMinus = Inside(minus);
            // local frame: x runs along the wall, +z is the plus side. Walls along Z are turned a quarter, which reverses their run.
            var m = alongX ? Matrix4x4.Translate(new Vector3(0, y, line)) : Matrix4x4.TRS(new Vector3(line, y, 0), Quaternion.Euler(0, 90, 0), Vector3.one);
            var full = new MeshKit { M = m }; var low = new MeshKit { M = m }; int n = run.Count;
            for (int i = 0; i < n; i++)
            {
                float a = alongX ? start + i : -(start + i + 1), b = a + 1; bool first = i == 0, last = i == n - 1; float e = T - .001f;
                if (first && capStart) { if (alongX) a -= e; else b += e; }
                if (last && capEnd) { if (alongX) b += e; else a -= e; }
                float mid = alongX ? start + i + .5f : -(start + i + .5f); Piece(full, low, run[i], a, b, mid, mMinus, mPlus, Inside(minus), Inside(plus), isGarage, S.Curtained(minus), S.Curtained(plus));
            }
            var f = full.Make("Full", go.transform); wp.Full = new Renderer[] { f.GetComponent<Renderer>() };
            if (!low.Empty) wp.Low = new Renderer[] { low.Make("Low", go.transform).GetComponent<Renderer>() }; else wp.Low = new Renderer[0];
        }
        static Material Mat(char r, bool g, int l, char other) => Inside(r) ? S.Wall(r) : l == Layout.Below ? S.Plinth : g ? S.ShedWall(other) : S.Exterior;

        void Piece(MeshKit f, MeshKit w, K k, float a, float b, float mid, Material mn, Material pl, bool inMinus, bool inPlus, bool gar, bool softMinus, bool softPlus)
        {
            var trim = gar ? S.DarkTrim : S.Trim; var cap = S.Cap;
            void Solid(MeshKit t, float x0, float x1, float y0, float y1, Material ends, Material top, Material bottom = null) => t.Box(new Vector3(x0, y0, -T), new Vector3(x1, y1, T), ends, ends, bottom, top, mn, pl);
            void Base(float x0, float x1) { foreach (var t in new[] { f, w }) { if (inMinus && !gar) t.Box(new Vector3(x0, 0, -T - .018f), new Vector3(x1, .12f, -T), trim); if (inPlus && !gar) t.Box(new Vector3(x0, 0, T), new Vector3(x1, .12f, T + .018f), trim); } }
            void Casing(MeshKit t, float hw, float y0, float y1, bool top) { foreach (int s in new[] { -1, 1 }) { float z0 = s < 0 ? -T - .025f : T, z1 = s < 0 ? -T : T + .025f; t.Box(new Vector3(mid - hw - .08f, y0, z0), new Vector3(mid - hw, y1, z1), trim); t.Box(new Vector3(mid + hw, y0, z0), new Vector3(mid + hw + .08f, y1, z1), trim); if (top) t.Box(new Vector3(mid - hw - .1f, y1, z0 - (s < 0 ? .01f : 0)), new Vector3(mid + hw + .1f, y1 + .11f, z1 + (s > 0 ? .01f : 0)), trim); } }
            switch (k)
            {
                case K.Solid: Solid(f, a, b, 0, H, mn, cap); Solid(w, a, b, 0, LowH, cap, cap); Base(a, b); break;
                case K.Arch: Solid(f, a, b, 2.2f, H, trim, cap, trim); break;
                case K.Gate: Solid(f, a, b, 2.4f, H, trim, cap, trim); break;
                case K.Door:
                {
                    float h = DoorW / 2; Solid(f, a, mid - h, 0, H, trim, cap); Solid(f, mid + h, b, 0, H, trim, cap); Solid(f, mid - h, mid + h, DoorH, H, trim, cap, trim); Casing(f, h, 0, DoorH, true);
                    Solid(w, a, mid - h, 0, LowH, trim, cap); Solid(w, mid + h, b, 0, LowH, trim, cap); Casing(w, h, 0, LowH, false); f.Box(new Vector3(mid - h, 0, -T), new Vector3(mid + h, .015f, T), S.DarkTrim); break;
                }
                default:
                {
                    float h = WinW / 2, fr = .05f; Solid(f, a, b, 0, Sill, mn, trim); Solid(f, a, mid - h, Sill, H, trim, cap); Solid(f, mid + h, b, Sill, H, trim, cap); Solid(f, mid - h, mid + h, Head, H, trim, cap, trim); Casing(f, h, Sill, Head, true);
                    Solid(w, a, b, 0, Sill, cap, cap); Base(a, b);
                    f.Box(new Vector3(mid - h - .1f, Sill - .045f, -T - .06f), new Vector3(mid + h + .1f, Sill, T + .06f), trim);
                    // sashes: upper fixed, lower raised when someone has left it open
                    float half = (Sill + Head) / 2; void Sash(float y0, float y1, float z) { f.Box(new Vector3(mid - h, y0, z - .02f), new Vector3(mid - h + fr, y1, z + .02f), trim); f.Box(new Vector3(mid + h - fr, y0, z - .02f), new Vector3(mid + h, y1, z + .02f), trim); f.Box(new Vector3(mid - h, y0, z - .021f), new Vector3(mid + h, y0 + fr, z + .021f), trim); f.Box(new Vector3(mid - h, y1 - fr, z - .021f), new Vector3(mid + h, y1, z + .021f), trim); f.Box(new Vector3(mid - .012f, y0, z - .014f), new Vector3(mid + .012f, y1, z + .014f), trim); f.Quad(new Vector3(mid - h, y0, z), new Vector3(mid - h, y1, z), new Vector3(mid + h, y1, z), new Vector3(mid + h, y0, z), S.Window); f.Quad(new Vector3(mid + h, y0, z), new Vector3(mid + h, y1, z), new Vector3(mid - h, y1, z), new Vector3(mid - h, y0, z), S.Window); }
                    Sash(half - .02f, Head, .022f); if (k == K.Climb) Sash(half + .03f, Head - .04f, -.022f); else Sash(Sill, half + .03f, -.022f);
                    if (!gar) { if (inPlus && softPlus) Curtains(f, mid, h, 1); if (inMinus && softMinus) Curtains(f, mid, h, -1); } break;
                }
            }
        }

        static void Curtains(MeshKit f, float mid, float h, int side)
        {
            float z = side * (T + .075f); f.Rod(new Vector3(mid - h - .17f, Head + .14f, z), new Vector3(mid + h + .17f, Head + .14f, z), .011f, S.Brass, 6);
            foreach (int s in new[] { -1, 1 })
            {
                const int N = 12; float x0 = mid + s * (h + .15f), w = -s * .34f; Vector3 P(int i, float y, float spread) => new(x0 + w * spread * i / N, y, z + Mathf.Sin(i * 1.9f) * .028f);
                for (int i = 0; i < N; i++) for (int r = 0; r < 2; r++)
                { float y0 = r == 0 ? .62f : 1.25f, y1 = r == 0 ? 1.25f : Head + .13f, s0 = r == 0 ? .8f : .62f, s1 = r == 0 ? .62f : 1; var a = P(i, y0, s0); var b = P(i, y1, s1); var c = P(i + 1, y1, s1); var d = P(i + 1, y0, s0); f.Quad(a, b, c, d, S.Curtain); f.Quad(d, c, b, a, S.Curtain); }
            }
        }

        void Corners()
        {
            void One(Transform parent, float x, float z, int sx, int sz, float y, int l, Material m)
            {
                var go = new GameObject("Corner"); go.transform.SetParent(parent, false); var wp = go.AddComponent<WallPiece>(); wp.Level = Layout.Height(l); wp.RoomPlus = wp.RoomMinus = true; wp.Corner = new Vector2(sx, sz); wp.Full = new Renderer[1]; wp.Low = new Renderer[1];
                for (int k = 0; k < 2; k++) { var kit = new MeshKit(); float h = k == 0 ? H : LowH; float cx = x + sx * .03f, cz = z + sz * .03f; kit.Box(new Vector3(cx - .075f, y, cz - .075f), new Vector3(cx + .075f, y + h, cz + .075f), m, m, null, k == 0 ? m : S.Cap, m, m); var r = kit.Make(k == 0 ? "Full" : "Low", go.transform).GetComponent<Renderer>(); if (k == 0) wp.Full[0] = r; else wp.Low[0] = r; }
            }
            // a post at every outside corner of the plan: a grid point with a room in exactly one of its four cells
            for (int l = 0; l < Layout.Levels; l++) for (int x = 1; x < Layout.W; x++) for (int z = 1; z < Layout.H; z++)
            {
                int n = 0, sx = 0, sz = 0; char room = ' '; for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { char r = Layout.RoomAt(x - a, z - b, l); if (!Inside(r)) continue; n++; room = r; sx = a == 1 ? 1 : -1; sz = b == 1 ? 1 : -1; }
                bool shed = l == 0 && Layout.IsShed(room); if (n == 1) One(shed ? garage : Storey(l), x, z, sx, sz, shed ? .05f + Layout.Rise(sx > 0 ? x - 1 : x, sz > 0 ? z - 1 : z) : .3f + Layout.Height(l) * H, l, shed ? S.DarkTrim : l == Layout.Below ? S.Plinth : S.Trim);
            }
        }

        void Floors()
        {
            for (int l = 0; l < Layout.Levels; l++)
            {
                var f = new MeshKit();
                for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++)
                {
                    char r = Layout.RoomAt(x, z, l); if (!Inside(r) || r == 'v' || l == 0 && Layout.IsShed(r)) continue; float y = .3f + (l == 1 ? H + .008f : l == 0 ? 0 : -H); var m = S.Floor(r == 's' && Layout.StairAt(new Cell(x, z, l)) is { } on ? Layout.RoomAt(on.Foot.X, on.Foot.Z, l) : r);
                    f.Quad(new Vector3(x, y, z), new Vector3(x, y, z + 1), new Vector3(x + 1, y, z + 1), new Vector3(x + 1, y, z), m);
                    if (l == 1) f.Quad(new Vector3(x, y - .24f, z + 1), new Vector3(x, y - .24f, z), new Vector3(x + 1, y - .24f, z), new Vector3(x + 1, y - .24f, z + 1), S.Ceiling);
                }
                if (l == 1) foreach (var t in Layout.Site.Stairs) if (t.Open) { f.M = Frame(t); float y = .3f + H, b = y - .24f; f.Quad(new Vector3(0, b, 1), new Vector3(0, y, 1), new Vector3(0, y, 6), new Vector3(0, b, 6), S.Trim); f.Quad(new Vector3(1, b, 1), new Vector3(1, y, 1), new Vector3(0, y, 1), new Vector3(0, b, 1), S.Trim); f.M = Matrix4x4.identity; }
                if (!f.Empty) f.Make("Floor", Storey(l));
            }
            foreach (var shed in Layout.Site.Sheds) { var g = shed.At; float gy = Layout.Rise(g.xMin, g.yMin); var gf = new MeshKit(); gf.Box(new Vector3(g.xMin - .1f, gy - .5f, g.yMin - .1f), new Vector3(g.xMax + .1f, gy + .05f, g.yMax + .1f), S.Floor(shed.Room)); gf.Make("Slab", garage); }
            Underground();
            var fd = new MeshKit(); if (Key != "Motel") fd.Box(new Vector3(Layout.HX - .05f, -.9f, Layout.HZ - .05f), new Vector3(Layout.HX + Layout.HouseW + .05f, .295f, Layout.HZ + Layout.HouseD + .05f), S.Plinth);
            else { float mx = Layout.HX, mz = Layout.HZ; fd.Box(new Vector3(mx - .05f, -.9f, mz - .05f), new Vector3(mx + 9.05f, .295f, mz + 14.05f), S.Plinth); fd.Box(new Vector3(mx + 9.05f, -.9f, mz + 6.95f), new Vector3(mx + 29.05f, .295f, mz + 14.05f), S.Plinth); fd.Box(new Vector3(mx + 9.05f, -.1f, mz + 5.9f), new Vector3(mx + 29.05f, .18f, mz + 6.95f), S.Concrete); }
            var p = Layout.Porch; fd.Box(new Vector3(p.xMin, -.1f, p.yMin), new Vector3(p.xMax, .18f, p.yMax - .05f), S.Deck); fd.Box(new Vector3(Layout.Site.StepsFrom, -.1f, p.yMin - .32f), new Vector3(Layout.Site.StepsTo + 1, .09f, p.yMin), S.Deck);
            for (int i = 1; i < Layout.Doors.Length; i++) { var d = Layout.Doors[i]; if (d.Garage || d.A.L != 0 || Layout.IsShed(Layout.RoomAt(d.A.X, d.A.Z, 0)) || Layout.RoomAt(d.A.X + d.Dx, d.A.Z + d.Dz, 0) != '.') continue; var c = new Vector3(d.A.X + .5f + d.Dx * .87f, 0, d.A.Z + .5f + d.Dz * .87f); fd.BoxAt(c + Vector3.up * .025f, new Vector3(d.Dx != 0 ? .66f : 1, .25f, d.Dz != 0 ? .66f : 1), S.Concrete); }   // a step outside every other door
            fd.Make("Foundation", l0);
        }

        /// <summary>A flight's own frame: it always climbs along +z from its foot, whichever way it runs on the plan.</summary>
        static Matrix4x4 Frame(Layout.StairSpec t) => Matrix4x4.TRS(new Vector3(t.Foot.X + .5f, 0, t.Foot.Z + .5f), Quaternion.Euler(0, Mathf.Atan2(t.Dx, t.Dz) * Mathf.Rad2Deg, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(-.5f, 0, -.5f));

        void Stairs() { foreach (var t in Layout.Site.Stairs) Flight(t); Ladders(); }

        /// <summary>The earth the rooms below are cut into, and something above them that keeps the moon out.</summary>
        void Underground()
        {
            var c = Layout.Site.Cellar; if (c == null) return; float x0 = Layout.Site.BX, z0 = Layout.Site.BZ, x1 = x0 + c[0].Length, z1 = z0 + c.Length, y = .3f - H; var k = new MeshKit(); k.Box(new Vector3(x0 - 9, y - .2f, z0 - 9), new Vector3(x1 + 9, y - .03f, z1 + 9), S.Hole); k.Make("Earth", below);
            var roofs = new MeshKit(); roofs.Box(new Vector3(x0 - 9, .1f, z0 - 9), new Vector3(x1 + 9, .16f, z1 + 9), S.Hole); roofs.Make("Ground above", below).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        void Ladders()
        {
            foreach (var (_, a, b) in Layout.Site.Ladders)
            {
                var (lo, hi) = Layout.Height(a.L) < Layout.Height(b.L) ? (a, b) : (b, a); float up = Mathf.Min(Layout.FloorY(hi) - Layout.FloorY(lo), 3.4f) + .1f; foreach (var c in new[] { lo, hi })
                {   // seen from below it is a ladder, from above an open hatch with the top of one
                    var k = new MeshKit(); float y = Layout.FloorY(c); var at = new Vector3(c.X + .5f, y, c.Z + .86f); if (c == lo) { foreach (int s in new[] { -1, 1 }) k.Rod(at + new Vector3(s * .22f, 0, -.12f), at + new Vector3(s * .22f, up, .04f), .028f, S.BarnWood, 6); for (int i = 1; i * .3f < up; i++) k.Rod(at + new Vector3(-.22f, i * .3f, -.12f + i * .048f / up), at + new Vector3(.22f, i * .3f, -.12f + i * .048f / up), .018f, S.BarnWood, 6); }
                    else { k.Box(at + new Vector3(-.36f, .005f, -.6f), at + new Vector3(.36f, .02f, .06f), S.Rubber); foreach (int s in new[] { -1, 1 }) { k.Box(at + new Vector3(s * .4f - .04f, 0, -.64f), at + new Vector3(s * .4f + .04f, .05f, .1f), S.BarnWood); k.Rod(at + new Vector3(s * .2f, 0, -.05f), at + new Vector3(s * .2f, .85f, .0f), .026f, S.BarnWood, 6); } k.Box(at + new Vector3(-.44f, 0, .04f), at + new Vector3(.44f, .05f, .12f), S.BarnWood); k.Rod(at + new Vector3(-.2f, .5f, -.02f), at + new Vector3(.2f, .5f, -.02f), .018f, S.BarnWood, 6); }
                    k.Make("Ladder", Layout.IsShed(Layout.RoomAt(c.X, c.Z, 0)) && c.L == 0 ? garage : Storey(c.L));
                }
            }
        }

        void Flight(Layout.StairSpec t)
        {
            bool under = t.Foot.L == Layout.Below; var k = new MeshKit { M = Frame(t) }; float b = .3f + Layout.Height(t.Foot.L) * H, x0 = .05f, x1 = 1 - T, z0 = 1; const int n = 15; float run = 5f / n, rise = H / n; var tread = under ? S.Plinth : S.WoodFloor; bool hollow = !under && Layout.Site.Stairs.Any(o => o != t && o.Exit.L == t.Foot.L);
            for (int i = 0; i < n; i++)
            {
                float y = b + (i + 1) * rise, z = z0 + i * run; k.Box(new Vector3(x0, hollow ? Mathf.Max(b, y - .5f) : b, z + .02f), new Vector3(x1, y - .03f, z + run), under ? S.Plinth : S.Trim, under ? S.Plinth : S.Trim, null, null, under ? S.Plinth : S.Trim, under ? S.Plinth : S.Trim); k.Box(new Vector3(x0 - .02f, y - .035f, z - .015f), new Vector3(x1, y, z + run), tread);
                if (under) continue;
                k.Rod(new Vector3(x0 + .03f, y, z + run / 2), new Vector3(x0 + .03f, y + .84f, z + run / 2), .014f, S.Trim, 6);
            }
            if (!under) { var p = new Vector3(x0 + .03f, b + rise + .86f, z0 + run / 2); k.Rod(p, p + new Vector3(0, H - rise, 5 - run), .028f, S.DarkTrim); Post(k, new Vector3(x0 + .03f, b, z0 - .03f), 1.2f); }
            k.Make("Stairs", Storey(t.Foot.L)); if (under) Mouth(t);
        }

        /// <summary>How a flight from below comes up: a doorway standing in the wall or the hillside, or a timber hatch over the last steps out in the open.</summary>
        void Mouth(Layout.StairSpec t)
        {
            var k = new MeshKit { M = Frame(t) }; char r = Layout.RoomAt(t.Exit.X, t.Exit.Z, t.Exit.L), over = Layout.RoomAt(t.Top.X, t.Top.Z, 0); if (t.Mouth == "none") return; bool open = Layout.IsOutdoors(r), shed = Layout.IsShed(r); float y = Layout.FloorY(t.Exit), z = 6; var dark = S.Rubber; var parent = shed ? garage : open ? l0 : l0;
            if (t.Mouth != "door" && (open && Layout.IsOutdoors(over) || over == r))
            {   // a cellar hatch: two leaves thrown back from sloping cheeks, and the dark between them
                foreach (int s in new[] { 0, 1 }) { float x = s * 1.1f - .05f; k.Box(new Vector3(x - .07f, y - .1f, 4.1f), new Vector3(x + .07f, y + .5f, 5.95f), S.Plinth); k.BoxAt(new Vector3(s == 0 ? -.16f : 1.16f, y + .42f, 5.0f), new Vector3(.06f, .84f, 1.75f), S.BarnWood); }
                k.Box(new Vector3(-.1f, y - .1f, 4.0f), new Vector3(1.1f, y + .75f, 4.15f), S.Plinth); k.Quad(new Vector3(0, y + .06f, 4.15f), new Vector3(0, y + .06f, 5.95f), new Vector3(1, y + .06f, 5.95f), new Vector3(1, y + .06f, 4.15f), dark); for (int i = 0; i < 3; i++) k.Box(new Vector3(.02f, y + .02f, 5.9f - i * .34f), new Vector3(.98f, y + .1f - i * .025f, 5.96f - i * .34f), S.Plinth);
            }
            else
            {   // a low dark doorway with a frame around it
                k.Quad(new Vector3(.94f, y, z + T + .012f), new Vector3(.94f, y + 1.95f, z + T + .012f), new Vector3(.06f, y + 1.95f, z + T + .012f), new Vector3(.06f, y, z + T + .012f), dark); var m = open ? S.BarnWood : S.DarkTrim; foreach (float x in new[] { 0f, 1f }) k.Box(new Vector3(x - .07f, y, z + T), new Vector3(x + .07f, y + 2.05f, z + T + .1f), m); k.Box(new Vector3(-.14f, y + 1.95f, z + T), new Vector3(1.14f, y + 2.14f, z + T + .13f), m); k.BoxAt(new Vector3(-.42f, y + 1.0f, z + T + .3f), new Vector3(.05f, 1.9f, .74f), m);
            }
            var g = k.Make("Way down", parent); if (!open)
            {   // it goes with the wall it stands in
                WallPiece best = null; float bd = .7f; var at = Frame(t).MultiplyPoint(new Vector3(.5f, y + 1, z)); foreach (var w in parent.GetComponentsInChildren<WallPiece>()) { if (w.Corner != default || w.AlongX != (t.Dz != 0)) continue; float d = Mathf.Sqrt(w.Full[0].bounds.SqrDistance(at)); if (d < bd) { bd = d; best = w; } } if (best) g.transform.SetParent(best.Full[0].transform, true);
            }
        }
        static void Post(MeshKit k, Vector3 at, float h) { k.Box(at + new Vector3(-.045f, 0, -.045f), at + new Vector3(.045f, h, .045f), S.DarkTrim); k.Lathe(at + Vector3.up * h, S.DarkTrim, 12, new(0, 0), new(.055f, 0), new(.06f, .03f), new(.03f, .05f), new(.05f, .09f), new(.035f, .13f), new(0, .145f)); }

        void Rail(MeshKit k, Vector3 a, Vector3 b, float h, bool dark)
        {
            var d = b - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / .14f)); var m = dark ? S.DarkTrim : S.Trim; for (int i = 0; i <= n; i++) { var p = a + d * i / n; k.Rod(p, p + Vector3.up * h, .014f, S.Trim, 6); }
            k.Rod(a + Vector3.up * h, b + Vector3.up * h, .028f, m); k.Rod(a + Vector3.up * .08f, b + Vector3.up * .08f, .018f, S.Trim);
        }
        void Railings()
        {
            foreach (var t in Layout.Site.Stairs)
            {
                if (!t.Open) continue; var k = new MeshKit(); float y = .3f + H; char on = Layout.RoomAt(t.Exit.X, t.Exit.Z, 1); Vector3 P(float x, float z) { var v = Frame(t).MultiplyPoint(new Vector3(x, 0, z)); v.y = y; return v; } bool Landing(int side, int back) { var c = side != 0 ? new Cell(t.Foot.X + t.Dx * 3 + (side > 0 ? t.Dz : -t.Dz), t.Foot.Z + t.Dz * 3 + (side > 0 ? -t.Dx : t.Dx), 1) : new Cell(t.Foot.X, t.Foot.Z, 1); return Layout.RoomAt(c.X, c.Z, 1) == on; }
                if (Landing(-1, 0)) Rail(k, P(0, 1), P(0, 6), .9f, true); if (Landing(1, 0)) Rail(k, P(1, 1), P(1, 6), .9f, true); if (Landing(0, 1)) Rail(k, P(0, 1), P(1, 1), .9f, true); Post(k, P(0, 1), .98f); Post(k, P(0, 6), .98f); k.Make("Landing rail", l1);
            }
            var p = Layout.Porch; if (!Layout.Site.PorchRail) return; var q = new MeshKit(); float py = .18f, e = .1f; float zs = p.yMin + e, zn = p.yMax - T - .05f, xl = p.xMin + e, xr = p.xMax - e, gl = Layout.Site.StepsFrom, gr = Layout.Site.StepsTo + 1;
            Rail(q, new Vector3(xl, py, zs), new Vector3(gl, py, zs), .85f, false); if (gr < xr) Rail(q, new Vector3(gr, py, zs), new Vector3(xr, py, zs), .85f, false); Rail(q, new Vector3(xl, py, zs), new Vector3(xl, py, zn), .85f, false); Rail(q, new Vector3(xr, py, zs), new Vector3(xr, py, zn), .85f, false); q.Make("Porch rail", l0);
            var posts = new MeshKit(); foreach (float px in new[] { xl, gl, gr, xr }) { posts.Box(new Vector3(px - .06f, py, zs - .06f), new Vector3(px + .06f, 2.55f, zs + .06f), S.Trim); posts.Box(new Vector3(px - .09f, py, zs - .09f), new Vector3(px + .09f, py + .18f, zs + .09f), S.Trim); posts.Box(new Vector3(px - .09f, 2.42f, zs - .09f), new Vector3(px + .09f, 2.56f, zs + .09f), S.Trim); }
            posts.Make("Porch posts", roof);
        }

        void Roofs()
        {
            float hx = Layout.HX, hz = Layout.HZ, w = Layout.HouseW, d0 = Layout.HouseD, top = .3f + (Layout.Site.Upper == null ? 1 : 2) * H; var g = Layout.Site.Sheds.Length > 0 ? Layout.Site.Sheds[0].At : default;
            void Attic(Transform t, float x0, float x1, float z0, float z1, float y) { var ceil = new MeshKit(); ceil.Box(new Vector3(x0 - T, y, z0 - T), new Vector3(x1 + T, y + .05f, z1 + T), S.Ceiling); ceil.Make("Attic floor", t); }
            void Flat(Transform t, float x0, float x1, float z0, float z1, float y, string n) { var f = new MeshKit(); f.Box(new Vector3(x0 - T, y, z0 - T), new Vector3(x1 + T, y + .16f, z1 + T), S.Tiles, S.Tiles, S.Ceiling, S.Tiles, S.Exterior, S.Exterior); foreach (var (a0, a1, b0, b1) in new[] { (x0 - .2f, x1 + .2f, z0 - .2f, z0 + .1f), (x0 - .2f, x1 + .2f, z1 - .1f, z1 + .2f), (x0 - .2f, x0 + .1f, z0, z1), (x1 - .1f, x1 + .2f, z0, z1) }) { f.Box(new Vector3(a0, y - .15f, b0), new Vector3(a1, y + .6f, b1), S.Exterior); f.Box(new Vector3(a0 - .05f, y + .6f, b0 - .05f), new Vector3(a1 + .05f, y + .7f, b1 + .05f), S.Concrete); } f.Make(n, t); }
            switch (Key)
            {
                case "Chapel":
                {   // a steep nave, a two-storey front across it, and a small belfry
                    Gable(lowRoof, "Nave roof", hx, hx + w, hz + 7.5f, hz + d0, .3f + H, 5.2f, .35f, S.Tiles, S.Exterior, S.DarkTrim, false); Attic(lowRoof, hx, hx + w, hz + 7, hz + d0, .3f + H); Gable(roof, "Front roof", hx, hx + w, hz, hz + 7, top, 3.4f, .4f, S.Tiles, S.Exterior, S.DarkTrim, false); Attic(roof, hx, hx + w, hz, hz + 7, top);
                    var bell = new MeshKit(); float cx = hx + w / 2, cz = hz + 1.7f, by = top + 2.2f; bell.Box(new Vector3(cx - 1.3f, by, cz - 1.3f), new Vector3(cx + 1.3f, by + 1.9f, cz + 1.3f), S.Exterior); foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) bell.BoxAt(new Vector3(cx + sx * 1.15f, by + 2.5f, cz + sz * 1.15f), new Vector3(.24f, 1.3f, .24f), S.DarkTrim);
                    bell.Lathe(new Vector3(cx, by + 2.05f, cz), S.Brass, 24, new(.52f, 0), new(.5f, .05f), new(.36f, .25f), new(.27f, .62f), new(.12f, .74f), new(0, .76f)); bell.Box(new Vector3(cx - 1.45f, by + 3.1f, cz - 1.45f), new Vector3(cx + 1.45f, by + 3.22f, cz + 1.45f), S.DarkTrim);
                    var tip = new Vector3(cx, by + 6.6f, cz); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 90 * i, 0); bell.Tri(new Vector3(cx, by + 3.2f, cz) + q * new Vector3(-1.5f, 0, -1.5f), tip, new Vector3(cx, by + 3.2f, cz) + q * new Vector3(1.5f, 0, -1.5f), S.Tiles); } bell.Rod(tip - Vector3.up * .1f, tip + Vector3.up * .9f, .03f, S.Iron); bell.BoxAt(tip + Vector3.up * .55f, new Vector3(.5f, .05f, .05f), S.Iron); bell.Make("Belfry", roof);
                    Gable(garageRoof, "Shed roof", g.xMin, g.xMax, g.yMin, g.yMax, .05f + H, 1.9f, .3f, S.Tiles, S.AnnexWall, S.DarkTrim, true); break;
                }
                case "Mill":
                {   // a long tin roof with the hoist housing sticking out over the platform
                    Gable(roof, "Mill roof", hx, hx + w, hz, hz + d0, top, 3.6f, .5f, S.Tiles, S.Exterior, S.DarkTrim, true); Attic(roof, hx, hx + w, hz, hz + d0, top); Gable(garageRoof, "Shed roof", g.xMin, g.xMax, g.yMin, g.yMax, .05f + H, 1.4f, .35f, S.Tin, S.BarnWood, S.DarkTrim, true);
                    var m = new MeshKit(); float cx = Layout.Doorstep.X + .5f; m.Box(new Vector3(cx - 1.1f, top - .3f, hz - 1.3f), new Vector3(cx + 1.1f, top + 1.9f, hz + 2.6f), S.BarnWood); foreach (int side in new[] { -1, 1 }) { Vector3 e0 = new(cx + side * 1.4f, top + 1.72f, hz - 1.7f), e1 = new(cx + side * 1.4f, top + 1.72f, hz + 2.9f), r0 = new(cx, top + 2.75f, hz - 1.7f), r1 = new(cx, top + 2.75f, hz + 3.1f); m.Quad(e0, r0, r1, e1, S.Tiles); m.Quad(e1, r1, r0, e0, S.Tiles); }
                    m.Tri(new Vector3(cx - 1.1f, top + 1.9f, hz - 1.3f), new Vector3(cx, top + 2.7f, hz - 1.3f), new Vector3(cx + 1.1f, top + 1.9f, hz - 1.3f), S.BarnWood);
                    m.Rod(new Vector3(cx, top - .3f, hz - 1), new Vector3(cx, top - 2.2f, hz - 1), .015f, S.Iron, 6); m.Lathe(new Vector3(cx, top - 2.5f, hz - 1), S.Iron, 12, new(0, 0), new(.06f, .06f), new(.03f, .3f), new(0, .32f)); m.Box(new Vector3(hx + w - 2.2f, top, hz + 7.6f), new Vector3(hx + w - 1.4f, top + 5.4f, hz + 8.4f), S.Brick); m.Make("Hoist housing", roof); break;
                }
                case "Hospital":
                {   // flat, with a parapet, two vents and the letters nobody took down
                    Flat(roof, hx, hx + w, hz, hz + d0, top, "Roof"); Flat(garageRoof, g.xMin, g.xMax, g.yMin, g.yMax, .05f + H, "Mortuary roof"); var v = new MeshKit(); foreach (float x in new[] { hx + 4, hx + 14 }) { v.Rod(new Vector3(x, top, hz + 7), new Vector3(x, top + 1.3f, hz + 7), .22f, S.Tin, 14); v.Lathe(new Vector3(x, top + 1.3f, hz + 7), S.Tin, 14, new(.4f, 0), new(.36f, .14f), new(0, .3f)); }
                    v.Box(new Vector3(hx + w - 4, top, hz + 8.4f), new Vector3(hx + w - 2.4f, top + 4.6f, hz + 10), S.Brick); v.Make("Roof plant", roof); break;
                }
                case "Quarry":
                {   // corrugated, with a raised monitor along the ridge and the hoist beam sticking out over the platform
                    Gable(roof, "Crusher roof", hx, hx + w, hz, hz + d0, top, 2.4f, .4f, S.Tiles, S.Exterior, S.DarkTrim, true); Attic(roof, hx, hx + w, hz, hz + d0, top); Gable(roof, "Monitor", hx + 2, hx + 7, hz + 2.8f, hz + 5.2f, top + 3.0f, .7f, .25f, S.Tiles, S.Exterior, S.DarkTrim, true); var m = new MeshKit(); m.Box(new Vector3(hx + 2, top + 1.4f, hz + 2.8f), new Vector3(hx + 7, top + 3.0f, hz + 5.2f), S.Exterior);
                    m.Rod(new Vector3(hx + 10.6f, top, hz + 6), new Vector3(hx + 10.6f, top + 3.6f, hz + 6), .2f, S.Iron, 12); m.BoxAt(new Vector3(hx + 4.5f, top - .25f, hz - .7f), new Vector3(.18f, .26f, 1.8f), S.Iron); m.Make("Roof plant", roof); break;
                }
                case "Transmitter":
                {
                    Flat(roof, hx, hx + w, hz, hz + d0, top, "Roof"); var v = new MeshKit(); foreach (float x in new[] { hx + 3, hx + 6.5f, hx + 14.5f }) { v.Rod(new Vector3(x, top, hz + 7), new Vector3(x, top + 1.0f, hz + 7), .24f, S.Tin, 14); v.Lathe(new Vector3(x, top + 1.0f, hz + 7), S.Tin, 14, new(.42f, 0), new(.38f, .14f), new(0, .3f)); }
                    v.Soft(new Vector3(hx + 11, top + .55f, hz + 7), new Vector3(1.8f, .9f, 1.2f), .04f, S.Tin, 1); v.Make("Roof plant", roof); break;
                }
                case "Motel":
                {   // two flat roofs with a painted edge, the lower one carried out over the walk on slanting posts
                    void Slab(Transform t, float x0, float x1, float z0, float z1, float y, string n) { var f = new MeshKit(); f.Box(new Vector3(x0, y, z0), new Vector3(x1, y + .24f, z1), S.Turquoise, S.Turquoise, S.Ceiling, S.Tar, S.Turquoise, S.Turquoise); foreach (float o in new[] { .02f, .2f }) { f.Box(new Vector3(x0 - .025f, y + o, z0 - .025f), new Vector3(x1 + .025f, y + o + .03f, z0), S.Trim); f.Box(new Vector3(x0 - .025f, y + o, z1), new Vector3(x1 + .025f, y + o + .03f, z1 + .025f), S.Trim); f.Box(new Vector3(x1, y + o, z0), new Vector3(x1 + .025f, y + o + .03f, z1), S.Trim); f.Box(new Vector3(x0 - .025f, y + o, z0), new Vector3(x0, y + o + .03f, z1), S.Trim); } f.Make(n, t); }
                    Slab(lowRoof, hx + 9.09f, hx + 29.6f, hz + 5.5f, hz + 14.4f, .3f + H, "Wing roof"); Slab(roof, hx - .5f, hx + 9.6f, hz - .6f, hz + 14.5f, top, "Office roof"); var pr = Layout.Porch; Slab(roof, pr.xMin - .5f, pr.xMax + .5f, pr.yMin - .5f, pr.yMax - T, 2.62f, "Canopy");
                    var post = new MeshKit(); for (int i = 0; i <= 5; i++) { float x = hx + 9.2f + i * 3.96f; post.Rod(new Vector3(x, .18f, hz + 6.1f), new Vector3(x + (i < 5 ? .5f : -.5f), .3f + H, hz + 5.8f), .035f, S.Trim, 8); } foreach (float x in new[] { pr.xMin + .1f, pr.xMax - .1f }) foreach (float s in new[] { 0f, .5f }) post.Rod(new Vector3(x, .18f, pr.yMin + .2f), new Vector3(x + s * (x < pr.center.x ? 1 : -1), 2.62f, pr.yMin - .1f), .04f, S.Trim, 8); post.Make("Posts", l0);
                    var v = new MeshKit(); v.Rod(new Vector3(hx + 2, top + .2f, hz + 9), new Vector3(hx + 2, top + 2.6f, hz + 9), .02f, S.Iron, 5); for (int i = 0; i < 5; i++) v.Rod(new Vector3(hx + 1.3f + i * .06f, top + 2.5f - i * .16f, hz + 9), new Vector3(hx + 2.7f - i * .06f, top + 2.5f - i * .16f, hz + 9), .009f, S.Tin, 4); v.Rod(new Vector3(hx + 6.6f, top, hz + 11), new Vector3(hx + 6.6f, top + 1.3f, hz + 11), .18f, S.Tin, 12); v.Card(new Vector3(pr.center.x, 2.98f, pr.yMin - .5f), Vector3.right * .95f, Vector3.up * .24f, S.Print("sign_office"), Vector3.back); v.Make("Aerial", roof); var u = new MeshKit(); for (int i = 0; i < 5; i++) u.Rod(new Vector3(hx + 10 + i * 4, .3f + H + .2f, hz + 12.4f), new Vector3(hx + 10 + i * 4, .3f + H + .8f, hz + 12.4f), .07f, S.Tin, 8); u.Make("Vents", lowRoof);
                    for (int i = 0; i < 5; i++) { var plate = new MeshKit(); plate.Card(new Vector3(hx + 9 + i * 4 + 2.12f, 1.95f, hz + 6.905f), Vector3.right * .11f, Vector3.up * .15f, S.Print("room_" + (i + 1)), Vector3.back); plate.Make("Number", l0); } break;
                }
                case "Estate":
                {   // slate behind a stone cornice, a pediment over the door, and more chimneys than fires
                    Gable(roof, "Roof", hx, hx + w, hz, hz + d0, top, 4.4f, .35f, S.Tiles, S.Exterior, S.Trim, true); Attic(roof, hx, hx + w, hz, hz + d0, top); Gable(roof, "Pediment", hx + 7.6f, hx + 14.4f, hz - .35f, hz + 6, top, 1.9f, .2f, S.Tiles, S.Exterior, S.Trim, false); var cor = new MeshKit(); foreach (float z in new[] { hz - .22f, hz + d0 + .02f }) { cor.Box(new Vector3(hx - .25f, top - .34f, z), new Vector3(hx + w + .25f, top - .02f, z + .2f), S.Trim); cor.Box(new Vector3(hx - .12f, .3f + H - .1f, z + .06f), new Vector3(hx + w + .12f, .3f + H + .12f, z + .16f), S.Trim); } cor.Make("Cornice", roof);
                    var stack = new MeshKit(); foreach (var (x, z) in new[] { (hx + .7f, hz + 4.5f), (hx + w - .7f, hz + 4.5f), (hx + .7f, hz + 11.5f), (hx + w - .7f, hz + 11.5f), (hx + 14f, hz + 8f) }) { stack.Box(new Vector3(x - .55f, top + .4f, z - .9f), new Vector3(x + .55f, top + 5.9f, z + .9f), S.Brick); stack.Box(new Vector3(x - .65f, top + 5.6f, z - 1f), new Vector3(x + .65f, top + 5.8f, z + 1f), S.Trim); for (int i = -1; i <= 1; i++) stack.Lathe(new Vector3(x, top + 5.9f, z + i * .55f), S.RustRed, 12, new(.17f, 0), new(.14f, .5f), new(.17f, .55f), new(0, .5f)); } stack.Make("Chimneys", roof);
                    // the portico: four columns and what they carry
                    var pr = Layout.Porch; var col = new MeshKit(); foreach (float x in new[] { pr.xMin + .35f, pr.xMin + 2.0f, pr.xMax - 2.0f, pr.xMax - .35f }) { col.BoxAt(new Vector3(x, .28f, pr.yMin + .35f), new Vector3(.52f, .2f, .52f), S.Trim); col.Lathe(new Vector3(x, .38f, pr.yMin + .35f), S.Trim, 24, new(.25f, 0), new(.25f, .05f), new(.2f, .1f), new(.205f, .8f), new(.17f, 2.2f), new(.23f, 2.28f), new(.24f, 2.34f), new(0, 2.34f)); } col.Make("Columns", l0);
                    var ent = new MeshKit(); ent.Box(new Vector3(pr.xMin, 2.72f, pr.yMin), new Vector3(pr.xMax, 3.12f, pr.yMax - T), S.Trim, S.Trim, S.Ceiling, S.Flags, S.Trim, S.Trim); ent.Box(new Vector3(pr.xMin - .15f, 3.12f, pr.yMin - .15f), new Vector3(pr.xMax + .15f, 3.24f, pr.yMax - T), S.Trim); for (float x = pr.xMin + .1f; x < pr.xMax; x += .29f) ent.Lathe(new Vector3(x, 3.24f, pr.yMin + .08f), S.Trim, 8, new(.05f, 0), new(.035f, .08f), new(.075f, .22f), new(.04f, .42f), new(.05f, .48f)); ent.Box(new Vector3(pr.xMin, 3.72f, pr.yMin), new Vector3(pr.xMax, 3.8f, pr.yMin + .18f), S.Trim); ent.Make("Portico", roof); break;
                }
                default: Gable(roof, "Roof", hx, hx + w, hz, hz + d0, top, 2.9f, .55f, S.Roof, S.Siding, S.Trim, true); Attic(roof, hx, hx + w, hz, hz + d0, top); Gable(garageRoof, "Workshop roof", g.xMin, g.xMax, g.yMin, g.yMax, .05f + H, 1.7f, .35f, S.Tin, S.BarnWood, S.DarkTrim, true); break;
            }
            for (int i = Key is "Quarry" or "Transmitter" or "Motel" or "Estate" ? 0 : 1; i < Layout.Site.Sheds.Length; i++) ShedRoof(Layout.Site.Sheds[i]);
            if (Key is "Motel" or "Estate") return;   // these carry their own
            // porch roof: one shallow plane running up to the wall
            var p = Layout.Porch; var k = new MeshKit(); Vector3 a = new(p.xMin - .25f, 2.5f, p.yMin - .3f), b = new(p.xMax + .25f, 2.5f, p.yMin - .3f), c = new(p.xMax + .25f, 3.2f, p.yMax - T), d = new(p.xMin - .25f, 3.2f, p.yMax - T); Slope(k, a, d, c, b, S.Tiles); var dn = Vector3.down * .09f; k.Quad(b + dn, c + dn, d + dn, a + dn, S.Boards); k.Quad(a + dn, a, b, b + dn, S.Trim); k.Quad(d + dn, d, a, a + dn, S.Trim); k.Quad(b + dn, b, c, c + dn, S.Trim); k.Make("Porch roof", roof);
            // chimney
            if (Key != "Farmhouse") return; var ch = new MeshKit(); ch.Box(new Vector3(Layout.HX + 3.2f, 6, Layout.HZ + 5.6f), new Vector3(Layout.HX + 4.1f, 10.1f, Layout.HZ + 6.3f), S.Brick); ch.Box(new Vector3(Layout.HX + 3.12f, 9.85f, Layout.HZ + 5.52f), new Vector3(Layout.HX + 4.18f, 10, Layout.HZ + 6.38f), S.Concrete); ch.Make("Chimney", roof);
        }
        void ShedRoof(Layout.ShedSpec s)
        {
            var g = s.At; float y = .05f + H + Layout.Rise(g.xMin, g.yMin); if (Key == "Estate" && s.Room == 'Q') { Glasshouse(g, y, s.Pitch); return; } if (!s.Flat) { Gable(garageRoof, Layout.Site.Names[s.Room] + " roof", g.xMin, g.xMax, g.yMin, g.yMax, y, s.Pitch, .35f, S.ShedTiles(s.Room), S.ShedWall(s.Room), S.DarkTrim, s.AlongX); return; }
            var k = new MeshKit(); k.Box(new Vector3(g.xMin - .25f, y, g.yMin - .25f), new Vector3(g.xMax + .25f, y + .2f, g.yMax + .25f), S.Concrete); k.Box(new Vector3(g.xMin - .1f, y + .2f, g.yMin - .1f), new Vector3(g.xMax + .1f, y + .24f, g.yMax + .1f), S.Tar); k.Make(Layout.Site.Names[s.Room] + " roof", garageRoof);
        }
        /// <summary>A glass roof on white bars, ridge along z.</summary>
        void Glasshouse(RectInt g, float y, float rise)
        {
            var k = new MeshKit(); float xm = g.center.x; foreach (int s in new[] { -1, 1 }) { float xe = s < 0 ? g.xMin - .15f : g.xMax + .15f; Vector3 a = new(xe, y, g.yMin), b = new(xm, y + rise, g.yMin), c = new(xm, y + rise, g.yMax), d = new(xe, y, g.yMax); Face(k, a, b, c, d, S.Window); for (int i = 0; i <= g.height * 2; i++) { float z = g.yMin + i * .5f; k.Rod(new Vector3(xe, y, z), new Vector3(xm, y + rise, z), .022f, S.Trim, 5); } foreach (float t in new[] { 0f, .5f }) k.Rod(Vector3.Lerp(a, b, t), Vector3.Lerp(d, c, t), .03f, S.Trim, 5); }
            k.Box(new Vector3(xm - .06f, y + rise - .04f, g.yMin - .1f), new Vector3(xm + .06f, y + rise + .08f, g.yMax + .1f), S.Trim); foreach (float z in new[] { g.yMin, (float)g.yMax }) { Face(k, new Vector3(g.xMin, y, z), new Vector3(xm, y + rise, z), new Vector3(xm, y + rise, z), new Vector3(g.xMax, y, z), S.Window); for (int i = 1; i < g.width; i++) { float x = g.xMin + i, t = 1 - Mathf.Abs(x - xm) / (g.width / 2f); k.Rod(new Vector3(x, y, z), new Vector3(x, y + rise * t, z), .02f, S.Trim, 5); } } k.Make("Orangery roof", garageRoof);
        }
        static void Slope(MeshKit k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material m) { float w = (d - a).magnitude, h = (b - a).magnitude; k.Quad(a, b, c, d, m, new[] { new Vector2(0, 0), new Vector2(0, h), new Vector2(w, h), new Vector2(w, 0) }); }

        static void Gable(Transform parent, string name, float x0, float x1, float z0, float z1, float y, float rise, float eave, Material tiles, Material gable, Material trim, bool alongX)
        {
            var k = new MeshKit(); if (!alongX) { k.M = Matrix4x4.TRS(new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2), Quaternion.Euler(0, 90, 0), Vector3.one); float hx = (x1 - x0) / 2, hz = (z1 - z0) / 2; (x0, x1, z0, z1) = (-hz, hz, -hx, hx); }   // the ridge runs along the local x
            float zm = (z0 + z1) / 2, halfD = (z1 - z0) / 2, slope = rise / halfD, drop = eave * slope, th = .12f; float xa = x0 - eave, xb = x1 + eave;
            foreach (int s in new[] { -1, 1 })
            {
                float ze = zm + s * (halfD + eave); Vector3 el = new(xa, y - drop, ze), er = new(xb, y - drop, ze), rl = new(xa, y + rise, zm), rr = new(xb, y + rise, zm), up = Vector3.up * th;
                if (s < 0) { Slope(k, el + up, rl + up, rr + up, er + up, tiles); k.Quad(er, rr, rl, el, S.Boards); k.Quad(el, el + up, er + up, er, trim); } else { Slope(k, er + up, rr + up, rl + up, el + up, tiles); k.Quad(el, rl, rr, er, S.Boards); k.Quad(er, er + up, el + up, el, trim); }
                // barge boards along the gable edge
                foreach (float x in new[] { xa, xb }) { float o = x == xa ? -.03f : .03f; var a = new Vector3(x, y - drop - .1f, ze); var b = new Vector3(x, y + rise - .1f, zm); var h = Vector3.up * .26f; var w = new Vector3(o, 0, 0); Face(k, a + w, a + w + h, b + w + h, b + w, trim); Face(k, a - w, b - w, b - w + h, a - w + h, trim); }
            }
            foreach (float x in new[] { x0 - T, x1 + T }) { Vector3 a = new(x, y, z0 - T), b = new(x, y + rise, zm), c = new(x, y, z1 + T); if (x < x0) k.Tri(c, b, a, gable); else k.Tri(a, b, c, gable); }
            k.Box(new Vector3(xa, y + rise + .04f, zm - .09f), new Vector3(xb, y + rise + .17f, zm + .09f), tiles); k.Make(name, parent);
        }
        static void Face(MeshKit k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material m) { k.Quad(a, b, c, d, m); k.Quad(d, c, b, a, m); }

        void Doors(TacticalMap map)
        {
            foreach (var d in map.Doors)
            {
                var spec = Layout.Doors[d.Id]; char ra = Layout.RoomAt(d.A.X, d.A.Z, d.A.L), rb = Layout.RoomAt(d.B.X, d.B.Z, d.B.L); float y = d.A.L == 0 && Shed(ra, rb) ? .05f + Layout.Rise(Layout.IsShed(ra) ? d.A.X : d.B.X, Layout.IsShed(ra) ? d.A.Z : d.B.Z) : .3f + Layout.Height(d.A.L) * H; var mid = new Vector3((d.A.X + d.B.X) / 2f + .5f, y, (d.A.Z + d.B.Z) / 2f + .5f);
                var parent = d.A.L == 0 && Shed(ra, rb) ? garage : Storey(d.A.L); var frame = new GameObject("Door " + d.Name).transform; frame.SetParent(parent, false); frame.localPosition = mid; frame.localRotation = Quaternion.Euler(0, spec.Dx != 0 ? 90 : 0, 0); bool ext = Layout.IsOutdoors(ra) || Layout.IsOutdoors(rb); var k = new MeshKit(); GameObject leaf;
                if (d.Garage)
                {
                    for (int i = 0; i < 4; i++) k.Soft(new Vector3(0, .3f + i * .6f, 0), new Vector3(.995f, .585f, .045f), .012f, S.BarnWood, 1); k.BoxAt(new Vector3(0, .5f, -.04f), new Vector3(.2f, .03f, .03f), S.Iron); leaf = k.Make("Leaf", frame);
                }
                else
                {
                    var m = ext ? S.DarkTrim : S.Trim; float w = DoorW - .02f; k.Box(new Vector3(0, .015f, -.018f), new Vector3(w, DoorH - .01f, .018f), m);
                    foreach (int s in new[] { -1, 1 }) foreach (var (x0, x1, y0, y1) in new[] { (0f, .11f, .015f, 2.07f), (w - .11f, w, .015f, 2.07f), (.11f, w - .11f, .015f, .22f), (.11f, w - .11f, 1.95f, 2.07f), (.11f, w - .11f, .95f, 1.08f), (w / 2 - .045f, w / 2 + .045f, .22f, 1.95f) }) k.Box(new Vector3(x0, y0, s < 0 ? -.026f : .018f), new Vector3(x1, y1, s < 0 ? -.018f : .026f), m);
                    foreach (int s in new[] { -1, 1 }) { k.Rod(new Vector3(w - .06f, 1.01f, 0), new Vector3(w - .06f, 1.01f, s * .055f), .011f, S.Brass); var old = k.M; k.M = Matrix4x4.TRS(new Vector3(w - .06f, 1.01f, s * .05f), Quaternion.Euler(s * 90, 0, 0), Vector3.one); k.Lathe(Vector3.zero, S.Brass, 14, new(.012f, 0), new(.024f, .012f), new(.028f, .024f), new(.02f, .036f), new(0, .04f)); k.M = old; }
                    leaf = k.Make("Leaf", frame, new Vector3(-w / 2, 0, 0));
                }
                var v = leaf.AddComponent<DoorView>(); v.Id = d.Id; v.Overhead = d.Garage;
            }
        }
    }
}

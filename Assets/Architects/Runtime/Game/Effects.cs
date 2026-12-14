using System.Collections;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>Evidence, protection and ritual visuals. Each belongs to a storey so the cutaway can hide it.</summary>
    public sealed class Effects : MonoBehaviour
    {
        ViewAssets a; HouseView house; readonly List<(Transform t, int level, bool garage, bool outdoors)> placed = new(); readonly Dictionary<int, GameObject> clues = new(), wards = new(), lanterns = new(); readonly Dictionary<int, Transform> keeps = new(); GameObject circle; Light flash, riteLight; MeshRenderer uvCone; float uvTime; MaterialPropertyBlock block;
        static readonly Color Uv = new(.35f, .75f, 2.4f, 1);

        public static Effects Make(ViewAssets a, HouseView h, Transform parent)
        {
            var g = new GameObject("Effects"); g.transform.SetParent(parent, false); var e = g.AddComponent<Effects>(); e.a = a; e.house = h; e.block = new MaterialPropertyBlock(); e.flash = e.NewLight("Flash", new Color(.85f, .92f, 1), 18); e.riteLight = e.NewLight("Rite", new Color(1, .62f, .3f), 6); e.riteLight.shadows = LightShadows.Soft;
            e.uvCone = Shapes.Make("UV", Shapes.Cone, a.FxMat(null, new Color(.4f, .25f, 2.2f, .5f), true, cone: true), g.transform); e.uvCone.enabled = false; e.Mist(); return e;
        }
        Light NewLight(string n, Color c, float range) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 0; l.enabled = false; return l.LightAll(); }
        void Register(Transform t, Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); placed.Add((t, c.L, r == 'W', Layout.IsOutdoors(r))); Show(placed[^1]); }
        void Show((Transform t, int level, bool garage, bool outdoors) p) { if (p.t) { bool on = house.Visible(p.level, p.garage, p.outdoors); foreach (var r in p.t.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on; } }
        public void Cutaway() { placed.RemoveAll(p => !p.t); foreach (var p in placed) Show(p); }

        /// <summary>A flat mark on a floor or wall.</summary>
        readonly List<(Transform t, WallPiece w, Vector3 at, Vector3 n, float size)> fixedMarks = new(); int wallVersion = -1;
        /// <summary>Marks on a wall the cutaway has lowered are folded down onto the floor at its foot, so they stay readable.</summary>
        void LateUpdate()
        {
            if (wallVersion == house.WallVersion) return; wallVersion = house.WallVersion; fixedMarks.RemoveAll(m => !m.t);
            foreach (var m in fixedMarks) if (HouseView.Cut(m.w)) { float floor = m.at.y > 3.2f ? 3.3f : .3f; var foot = new Vector3(m.at.x, floor + .02f, m.at.z) + m.n * (m.size * .5f + .1f); m.t.SetPositionAndRotation(foot, Quaternion.LookRotation(-m.n, Vector3.up)); } else m.t.SetPositionAndRotation(m.at + m.n * .015f, Quaternion.LookRotation(Vector3.up, m.n));
        }
        /// <summary>Chalk on the floor, clipped at walls: only tiles the centre can see carry it.</summary>
        GameObject Chalk(string tex, Color c, bool additive, Cell cell, float size, float yaw, float lift)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var col = new List<Color>(); int r = Mathf.CeilToInt(size / 2); bool inside = !Layout.IsOutdoors(Layout.RoomAt(cell.X, cell.Z, cell.L)); var q = Quaternion.Euler(0, -yaw, 0);
            for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++) { var at = new Cell(cell.X + x, cell.Z + z, cell.L); if (!TacticalMap.In(at)) continue; char room = Layout.RoomAt(at.X, at.Z, at.L); if (room is ' ' or 'v' or 's' || inside == Layout.IsOutdoors(room) || !Map.Sight(cell, at)) continue; int i = v.Count; for (int k = 0; k < 4; k++) { var p = new Vector3(x + (k is 1 or 2 ? .5f : -.5f), 0, z + (k > 1 ? .5f : -.5f)); p.x = Mathf.Clamp(p.x, -size / 2, size / 2); p.z = Mathf.Clamp(p.z, -size / 2, size / 2); v.Add(p); var l = q * p / size; uv.Add(new Vector2(l.x + .5f, l.z + .5f)); col.Add(Color.white); } t.AddRange(new[] { i, i + 3, i + 1, i + 1, i + 3, i + 2 }); }
            var m = new Mesh { name = tex }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0); m.RecalculateNormals(); var o = Shapes.Make(tex, m, a.FxMat(tex, c, additive), transform); o.transform.position = Layout.World(cell) + Vector3.up * (.015f + lift); return o.gameObject;
        }
        public TacticalMap Map;
        GameObject Mark(string tex, Color c, bool additive, Vector3 at, Vector3 normal, float yaw, float size)
        {
            var r = Shapes.Make(tex, Shapes.Ground, a.FxMat(tex, c, additive), transform); r.transform.position = at + normal * .015f; r.transform.rotation = normal.y > .5f ? Quaternion.Euler(0, yaw, 0) : Quaternion.LookRotation(Vector3.up, normal); r.transform.localScale = Vector3.one * size; if (normal.y < .5f && house.WallAt(at, normal) is { } w) { fixedMarks.Add((r.transform, w, at, normal, size)); wallVersion = -1; } return r.gameObject;
        }
        public void ShowClue(Clue c, bool ultraviolet)
        {
            if (clues.TryGetValue(c.Id, out var old)) { if (c.Kind != ClueKind.Sigil) return; Destroy(old); } GameObject g = null;
            switch (c.Kind)
            {
                case ClueKind.Print: g = c.Variant == 3 ? Mark("footprint", Uv, true, c.At, c.Normal, c.Yaw, .42f) : Mark($"handprint_{c.Variant}", Uv, true, c.At, c.Normal, 0, .34f); break;
                case ClueKind.Sigil: g = Mark($"sigil_{c.Variant}", ultraviolet ? Uv * 1.2f : new Color(.22f, .02f, .015f, .95f), ultraviolet, c.At, c.Normal, 0, 1.15f); break;
                case ClueKind.Orbs: g = Orbs(c.At, c.Variant == 1); break;
                case ClueKind.Trace: g = Trace(c); break;
            }
            if (g) { clues[c.Id] = g; Register(g.transform, c.Cell); }
        }
        GameObject Trace(Clue c)
        {
            var g = new GameObject(c.Title); g.transform.SetParent(transform, false); bool holds = c.Refuses; GameObject M(string t, Color col, Vector3 off, float yaw, float s, bool add = false) { var m = Mark(t, col, add, c.At + off, Vector3.up, yaw, s); m.transform.SetParent(g.transform, true); return m; }
            switch (c.Element)
            {
                case Element.Salt: M(holds ? "salt_line" : "salt_broken", new Color(.9f, .9f, .86f, .95f), Vector3.zero, c.Yaw, 1.25f); break;
                case Element.Iron:
                    var nail = a.FxMat(null, new Color(.05f, .048f, .05f, 1), false); for (int i = 0; i < 13; i++) { float an = i * Mathf.PI * 2 / 13; var n = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(n.GetComponent<Collider>()); n.transform.SetParent(g.transform, false); n.transform.localScale = new Vector3(.009f, .032f, .009f); n.transform.position = holds ? c.At + new Vector3(Mathf.Cos(an) * .24f, .03f, Mathf.Sin(an) * .15f) : c.At + new Vector3(-.3f + i * .05f, .008f, 0); if (!holds) n.transform.rotation = Quaternion.Euler(90, 0, 0); n.GetComponent<Renderer>().sharedMaterial = nail; } break;
                case Element.Flame: for (int i = 0; i < 5; i++) { var p = a.Prop("wooden_candlestick", g.transform); p.transform.position = c.At + new Vector3(-.6f + i * .3f, 0, .28f + (i % 2) * .05f); } M("stain", new Color(.02f, .018f, .015f, holds ? .9f : 0), new Vector3(-1.5f, -.885f, 0), 0, 1.1f); break;
            }
            return g;
        }
        GameObject Orbs(Vector3 at, bool circling)
        {
            var g = new GameObject("Orbs"); g.transform.SetParent(transform, false); g.transform.position = at; var ps = g.AddComponent<ParticleSystem>(); ps.Stop(); var m = ps.main; m.startLifetime = 7; m.startSpeed = .04f; m.startSize = new ParticleSystem.MinMaxCurve(.06f, .2f); m.maxParticles = 22; m.startColor = new ParticleSystem.MinMaxGradient(new Color(.7f, .9f, 1, .5f), new Color(1, .95f, .8f, .22f)); m.prewarm = true; m.loop = true; var e = ps.emission; e.rateOverTime = 2.6f; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = .85f; var v = ps.velocityOverLifetime; v.enabled = true; v.orbitalY = circling ? .35f : .04f; v.y = .04f; Fade(ps); ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = a.FxMat("orb", new Color(1.4f, 1.5f, 1.7f, 1), true); ps.Play(); return g;
        }
        static void Fade(ParticleSystem ps) { var c = ps.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) }); c.color = gr; }
        public static ParticleSystem Smoke(ViewAssets a, Transform parent, Color col, float rate, float size)
        {
            var g = new GameObject("Smoke"); g.transform.SetParent(parent, false); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(); var m = ps.main; m.startLifetime = 2.4f; m.startSpeed = .12f; m.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); m.startColor = col; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.maxParticles = 80; m.simulationSpace = ParticleSystemSimulationSpace.World; var e = ps.emission; e.rateOverTime = rate; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(.4f, 1.7f, .4f); s.position = Vector3.up; Fade(ps); ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = a.FxMat("smoke", Color.white, false); return ps;
        }
        void Mist()
        {   // low ground fog drifting through the yard and the woods
            var g = new GameObject("Mist"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(22, .7f, 20); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(); var m = ps.main; m.startLifetime = 26; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(6, 13); m.startColor = new Color(.42f, .5f, .62f, .055f); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.maxParticles = 130; m.prewarm = true; m.loop = true; var e = ps.emission; e.rateOverTime = 5; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(72, .8f, 64); var v = ps.velocityOverLifetime; v.enabled = true; v.x = .22f; v.z = .07f; Fade(ps); var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = a.FxMat("smoke", Color.white, false); r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; ps.Play();
        }

        // ---- keepsakes -------------------------------------------------------------------------------------------

        public void Keep(Keepsake k)
        {
            if (!keeps.TryGetValue(k.Id, out var t)) { t = a.Prop(k.Model, transform).transform; float big = 0; foreach (var r in t.GetComponentsInChildren<Renderer>()) big = Mathf.Max(big, r.bounds.size.magnitude); if (big > .8f) t.localScale = Vector3.one * .62f; keeps[k.Id] = t; }
            bool show = k.Seen || k.InCircle; t.gameObject.SetActive(show && k.Holder == null); t.SetPositionAndRotation(k.At, Quaternion.Euler(0, k.Slot.Yaw, 0)); placed.RemoveAll(p => p.t == t); Register(t, k.Cell);
        }
        public Vector3 KeepPosition(Keepsake k) => k.At;

        // ---- wards, lanterns, the circle ---------------------------------------------------------------------------

        public void Ward(int id, Cell c) { var g = Chalk("ward_circle", new Color(.62f, .64f, .66f, .7f), false, c, 2.9f, 0, 0); var glow = Chalk("ward_circle", new Color(.35f, .6f, .85f, .35f), true, c, 2.9f, 0, .01f); glow.transform.SetParent(g.transform, true); wards[id] = g; Register(g.transform, c); }
        public void WardHit(int id, float left) { if (wards.TryGetValue(id, out var g) && g) StartCoroutine(Pulse(g.transform.GetChild(0).GetComponent<Renderer>(), new Color(1.2f, 2.2f, 3.4f, 1), new Color(.35f, .6f, .85f, left > 0 ? .16f : 0), 1.2f)); }
        public void WardBreak(int id) { if (wards.Remove(id, out var g) && g) StartCoroutine(FadeOut(g, 1.2f)); }
        public void Lantern(int id, Cell c, bool lit)
        {
            if (!lanterns.TryGetValue(id, out var g))
            {
                g = a.Prop("wooden_lantern_01", transform); g.transform.localScale = Vector3.one * .75f; g.transform.position = Layout.World(c) + new Vector3(.28f, 0, .28f); var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * .5f; l.type = LightType.Point; l.range = 7; l.intensity = 9; l.color = new Color(1, .68f, .36f); l.shadows = LightShadows.Soft; l.shadowNearPlane = .22f; l.LightAll(); var gl = Shapes.Make("Glow", Shapes.Ground, a.FxMat("glow", new Color(2.4f, 1.3f, .5f, .5f), true), g.transform); gl.gameObject.AddComponent<Billboard>().Size = .55f; gl.transform.localPosition = Vector3.up * .3f; lanterns[id] = g; Register(g.transform, c);
            }
            g.GetComponentInChildren<Light>(true).enabled = lit; g.transform.Find("Glow").gameObject.SetActive(lit);
        }
        public void Circle(Cell c) { if (circle) Destroy(circle); circle = Chalk("rite_circle", new Color(.66f, .65f, .6f, .8f), false, c, 2.7f, 12, 0); for (int i = 0; i < 5; i++) { var p = a.Prop("wooden_candlestick", circle.transform); float an = (i * 72 + 12) * Mathf.Deg2Rad; p.transform.SetPositionAndRotation(Layout.World(c) + new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)) * 1.12f, Quaternion.identity); p.transform.localScale = Vector3.one * .9f; } Register(circle.transform, c); riteLight.transform.position = Layout.World(c) + Vector3.up * .8f; riteLight.enabled = false; }
        public void Verses(int n)
        {
            if (!circle) return; riteLight.enabled = n > 0; riteLight.intensity = 1.2f + n * 1.6f; int i = 0;
            foreach (Transform c in circle.transform) { if (!c.name.StartsWith("wooden_candle")) continue; var f = c.Find("Flame"); if (!f) { var r = Shapes.Make("Flame", Shapes.Ground, a.FxMat("glow", new Color(4, 2, .7f, .9f), true), c); r.transform.localPosition = Vector3.up * .26f; r.gameObject.AddComponent<Billboard>().Size = .3f; f = r.transform; } f.gameObject.SetActive(i++ < Mathf.CeilToInt(n * 1.25f)); }
        }
        public void CircleDead() { riteLight.enabled = false; if (circle) { StartCoroutine(FadeOut(circle, 1.5f)); circle = null; } }
        public IEnumerator BanishLight() { riteLight.enabled = true; for (float t = 0; t < 1; t += Time.deltaTime / 2.2f) { riteLight.range = 6 + t * 26; riteLight.intensity = 8 + Mathf.Sin(t * Mathf.PI) * 190; yield return null; } riteLight.intensity = 5; riteLight.range = 8; }

        // ---- moments -----------------------------------------------------------------------------------------------

        public void Flash(Vector3 at, Vector3 dir) { flash.transform.position = at + dir * .5f; StartCoroutine(FlashRoutine()); }
        IEnumerator FlashRoutine() { flash.enabled = true; for (float t = 0; t < 1; t += Time.deltaTime / .5f) { flash.intensity = 260 * Mathf.Pow(1 - t, 3); yield return null; } flash.enabled = false; }
        public void UvSweep(Vector3 at, float yaw, float seconds) { uvCone.transform.SetPositionAndRotation(at, Quaternion.Euler(9, yaw, 0)); uvCone.transform.localScale = new Vector3(10.5f, 4, 7); uvTime = seconds; uvCone.enabled = true; StartCoroutine(Sweep(yaw)); }
        IEnumerator Sweep(float yaw) { float total = uvTime; while (uvTime > 0) { uvTime -= Time.deltaTime; float k = 1 - uvTime / total; uvCone.transform.rotation = Quaternion.Euler(9, yaw + Mathf.Sin(k * Mathf.PI * 2) * 22, 0); uvCone.Tint(block, new Color(.4f, .25f, 2.2f, .55f * Mathf.Sin(k * Mathf.PI))); yield return null; } uvCone.enabled = false; }
        public void Burst(Vector3 at, Color c, int n) { var ps = Smoke(a, transform, c, 0, 1.3f); ps.transform.position = at; ps.Play(); ps.Emit(n); Destroy(ps.gameObject, 3); }
        IEnumerator Pulse(Renderer r, Color from, Color to, float s) { var b = new MaterialPropertyBlock(); for (float t = 0; t < 1 && r; t += Time.deltaTime / s) { r.Tint(b, Color.Lerp(from, to, t)); yield return null; } }
        IEnumerator FadeOut(GameObject g, float s) { var rs = g.GetComponentsInChildren<Renderer>(); var b = new MaterialPropertyBlock(); for (float t = 0; t < 1; t += Time.deltaTime / s) { foreach (var r in rs) if (r && r.sharedMaterial && r.sharedMaterial.HasProperty("_Src")) { var c = r.sharedMaterial.GetColor("_Color"); c.a *= 1 - t; r.Tint(b, c); } yield return null; } Destroy(g); }
    }
}

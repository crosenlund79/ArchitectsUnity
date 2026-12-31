using System.Collections;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>Evidence, keepsakes, caches and the moments of confrontation. Each belongs to a storey so the cutaway can hide it.</summary>
    public sealed class Effects : MonoBehaviour
    {
        ViewAssets a; HouseView house; readonly List<(Transform t, int level, bool garage, bool outdoors)> placed = new(); readonly Dictionary<int, GameObject> marks = new(); readonly Dictionary<int, Transform> keeps = new(), caches = new(); readonly List<GameObject> scans = new(); readonly Dictionary<int, GameObject> piles = new(); GameObject line;
        Light flash, glow; MeshRenderer uvCone; float uvTime; MaterialPropertyBlock block; GameObject coffin;
        static readonly Color Uv = new(.35f, .75f, 2.4f, 1);
        public TacticalMap Map;

        public static Effects Make(ViewAssets a, HouseView h, Transform parent)
        {
            var g = new GameObject("Effects"); g.transform.SetParent(parent, false); var e = g.AddComponent<Effects>(); e.a = a; e.house = h; e.block = new MaterialPropertyBlock(); e.flash = e.NewLight("Flash", new Color(.85f, .92f, 1), 18); e.glow = e.NewLight("Glow", new Color(1, .62f, .3f), 6); e.glow.shadows = LightShadows.Soft;
            e.uvCone = Shapes.Make("UV", Shapes.Cone, a.FxMat(null, new Color(.4f, .25f, 2.2f, .5f), true, cone: true), g.transform); e.uvCone.enabled = false; e.Mist(); return e;
        }
        Light NewLight(string n, Color c, float range) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 0; l.enabled = false; return l.LightAll(); }
        void Register(Transform t, Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); placed.Add((t, c.L, Layout.IsShed(r), Layout.IsOutdoors(r))); Show(placed[^1]); }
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
        GameObject Mark(string tex, Color c, bool additive, Vector3 at, Vector3 normal, float yaw, float size)
        {
            var r = Shapes.Make(tex, Shapes.Ground, a.FxMat(tex, c, additive), transform); r.transform.position = at + normal * .015f; r.transform.rotation = normal.y > .5f ? Quaternion.Euler(0, yaw, 0) : Quaternion.LookRotation(Vector3.up, normal); r.transform.localScale = Vector3.one * size; if (normal.y < .5f && house.WallAt(at, normal) is { } w) { fixedMarks.Add((r.transform, w, at, normal, size)); wallVersion = -1; } return r.gameObject;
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

        // ---- evidence: physically there from the start; reading it is what takes expertise ---------------------------

        /// <summary>Places a piece of evidence. Traces only ultraviolet shows appear once someone with the lamp has found them.</summary>
        public void Evidence(Evidence e)
        {
            if (marks.ContainsKey(e.Id) || e.OnOccupant) return; GameObject g = null;
            switch (e.Kind)
            {
                case EvidenceKind.Fur: g = Mark("fur", new Color(.36f, .33f, .3f, .95f), false, e.At, Vector3.up, e.Yaw, .75f); break;
                case EvidenceKind.ClawMarks: g = Mark("scratches", new Color(.1f, .085f, .07f, .95f), false, e.At, e.Normal, 0, 1.0f); break;
                case EvidenceKind.Carcass: g = Mark("remains", new Color(.2f, .05f, .035f, .92f), false, e.At, Vector3.up, e.Yaw, 1.9f); var fur = Mark("fur", new Color(.72f, .7f, .64f, .9f), false, e.At + Vector3.up * .004f, Vector3.up, e.Yaw + 40, 1.2f); fur.transform.SetParent(g.transform, true); break;
                case EvidenceKind.GraveSoil: g = Mark("soil", new Color(.19f, .14f, .09f, .96f), false, e.At, Vector3.up, e.Yaw, .9f); for (int i = 0; i < 2; i++) { var f = Mark("footprint", new Color(.17f, .12f, .08f, .9f), false, e.At + Quaternion.Euler(0, e.Yaw, 0) * new Vector3(i == 0 ? -.14f : .14f, .003f, i == 0 ? -.45f : .3f), Vector3.up, e.Yaw, .38f); f.transform.SetParent(g.transform, true); } break;
                case EvidenceKind.Writing: g = Mark($"sigil_{e.Variant % 3}", new Color(.24f, .04f, .03f, .95f), false, e.At, e.Normal, 0, 1.1f); break;
                case EvidenceKind.ShedSkin: g = Mark("shed_skin", new Color(.86f, .74f, .62f, .97f), false, e.At, Vector3.up, e.Yaw, .72f); break;
                case EvidenceKind.Likeness: g = Mark("photos", new Color(.92f, .88f, .8f, 1), false, e.At, Vector3.up, e.Yaw, .8f); break;
                case EvidenceKind.OddTracks: for (int i = 0; i < 4; i++) { var f = Mark("footprint", new Color(.12f, .1f, .08f, .85f), false, e.At + Quaternion.Euler(0, e.Yaw, 0) * new Vector3(i % 2 == 0 ? -.13f : .13f, .001f * i, -.75f + i * .5f), Vector3.up, e.Yaw + (i % 2 == 0 ? -6 : 6), .24f + i * .09f); if (g) f.transform.SetParent(g.transform, true); else g = f; } break;
                case EvidenceKind.Tremor: g = Mark("tremor", new Color(.55f, .72f, .8f, .85f), false, e.At, Vector3.up, 0, 1.1f); break;
                case EvidenceKind.ShiveredGlass: g = Mark("glass_star", new Color(.72f, .84f, .88f, .9f), false, e.At, Vector3.up, e.Yaw, 1.15f); break;
                case EvidenceKind.FallenBirds: g = Mark("birds", new Color(.13f, .12f, .14f, .97f), false, e.At, Vector3.up, e.Yaw, 1.3f); break;
                case EvidenceKind.LooseShadow: g = Mark("loose_shadow", new Color(0, 0, 0, .82f), false, e.At, e.Normal, e.Yaw, 1.9f); break;
                case EvidenceKind.DrainedLamp: g = Mark("dead_bulb", new Color(.6f, .62f, .66f, .95f), false, e.At, Vector3.up, e.Yaw, .6f); break;
                case EvidenceKind.WireTag: g = Mark("wire_tag", new Color(.92f, .74f, .42f, 1), false, e.At, Vector3.up, e.Yaw, .5f); break;
                case EvidenceKind.Suture: g = Mark("suture", new Color(.86f, .88f, .92f, 1), false, e.At, Vector3.up, e.Yaw, .5f); break;
                case EvidenceKind.Coffin: g = a.Prop("coffin", transform); g.transform.SetPositionAndRotation(e.At, Quaternion.Euler(0, e.Yaw, 0)); coffin = g; break;
                case EvidenceKind.BloodVials: g = a.Prop("milk_bottles", transform); g.transform.SetPositionAndRotation(e.At, Quaternion.Euler(0, 20, 0)); break;
                case EvidenceKind.BloodTrace: if (e.Found) g = Mark("blood", Uv * 1.1f, true, e.At, Vector3.up, e.Yaw, 1.3f); break;
            }
            if (g) { marks[e.Id] = g; Register(g.transform, e.Cell); }
        }
        public void Seal(Cell c)
        {
            if (!coffin) return; var s = Mark("salt_line", new Color(.9f, .9f, .86f, .95f), false, coffin.transform.position + coffin.transform.right * .45f, Vector3.up, coffin.transform.eulerAngles.y + 90, 2.3f); s.transform.SetParent(coffin.transform, true);
            var s2 = Mark("salt_line", new Color(.9f, .9f, .86f, .95f), false, coffin.transform.position - coffin.transform.right * .45f, Vector3.up, coffin.transform.eulerAngles.y + 90, 2.3f); s2.transform.SetParent(coffin.transform, true); Register(coffin.transform, c);
        }

        // ---- keepsakes and caches ------------------------------------------------------------------------------

        public void Keep(Keepsake k)
        {
            if (!keeps.TryGetValue(k.Id, out var t)) { t = a.Prop(k.Model, transform).transform; float big = 0; foreach (var r in t.GetComponentsInChildren<Renderer>()) big = Mathf.Max(big, r.bounds.size.magnitude); if (big > .8f) t.localScale = Vector3.one * .62f; keeps[k.Id] = t; t.SetPositionAndRotation(k.At, Quaternion.Euler(0, k.Slot.Yaw, 0)); Register(t, k.Cell); }
            if (k.Destroyed && t.gameObject.activeSelf) { Burst(k.At + Vector3.up * .2f, new Color(.25f, .22f, .2f, .7f), 18); t.gameObject.SetActive(false); }
        }
        /// <summary>The recovered object: where it lies, or nowhere while somebody carries it.</summary>
        public void Relic(Relic r)
        {
            if (!relic) { relic = a.Prop(r.Model, transform).transform; float big = 0; foreach (var x in relic.GetComponentsInChildren<Renderer>()) big = Mathf.Max(big, x.bounds.size.magnitude); if (big > .8f) relic.localScale = Vector3.one * (.6f / big); Register(relic, r.Cell); }
            relic.gameObject.SetActive(r.By < 0 && !r.Safe); relic.position = r.At; int i = placed.FindIndex(p => p.t == relic); if (i >= 0) { placed.RemoveAt(i); Register(relic, r.Cell); }
        }
        Transform relic; readonly Dictionary<int, GameObject> boards = new();
        /// <summary>Planks across a door that has been nailed shut.</summary>
        public void Boards(Door d, Transform frame, Material wood)
        {
            if (!d.Nailed) { if (boards.TryGetValue(d.Id, out var old) && old.activeSelf) { Burst(frame.position + Vector3.up, new Color(.3f, .24f, .17f, .7f), 16); old.SetActive(false); } return; } if (boards.ContainsKey(d.Id)) return;
            var g = new GameObject("Boards"); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(frame.position, frame.rotation); boards[d.Id] = g;
            foreach (float side in new[] { -.1f, .1f }) for (int i = 0; i < 3; i++) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(b.GetComponent<Collider>()); b.transform.SetParent(g.transform, false); b.transform.localPosition = new Vector3(0, .5f + i * .55f, side); b.transform.localRotation = Quaternion.Euler(0, 0, (i * 7 % 3 - 1) * 9 + side * 30); b.transform.localScale = new Vector3(1.16f, .15f, .028f); if (wood) b.GetComponent<Renderer>().sharedMaterial = wood; }
            Register(g.transform, d.A);
        }
        public void Cache(Tactics.Cache c, bool opened)
        {
            if (!caches.TryGetValue(c.Id, out var t)) { t = a.Prop(c.Model, transform).transform; float big = 0; foreach (var r in t.GetComponentsInChildren<Renderer>()) big = Mathf.Max(big, r.bounds.size.magnitude); if (big > 1.4f) t.localScale = Vector3.one * (1.1f / big); caches[c.Id] = t; t.SetPositionAndRotation(c.At, Quaternion.Euler(0, c.Yaw, 0)); Register(t, c.Cell); }
            if (opened) { StartCoroutine(Glint(c.At + Vector3.up * .5f)); t.localRotation = Quaternion.Euler(0, c.Yaw, 0); }
        }
        IEnumerator Glint(Vector3 at) { glow.transform.position = at; glow.color = new Color(1, .8f, .5f); glow.range = 3; glow.enabled = true; for (float t = 0; t < 1; t += Time.deltaTime / 1.2f) { glow.intensity = Mathf.Sin(t * Mathf.PI) * 6; yield return null; } glow.enabled = false; }

        /// <summary>The anchor scanner's reading: a ring on the floor where the anchor lies, smaller with better scanners.</summary>
        public void Scan(Cell centre, float radius)
        {
            var at = Layout.World(centre) + Vector3.up * .03f; var g = Mark("ward_circle", new Color(.45f, 1.6f, .7f, .55f), true, at, Vector3.up, 0, radius * 2.1f); var inner = Mark("glow", new Color(.2f, .9f, .4f, .18f), true, at + Vector3.up * .005f, Vector3.up, 0, radius * 2f); inner.transform.SetParent(g.transform, true);
            scans.Add(g); Register(g.transform, centre); while (scans.Count > 3) { Destroy(scans[0]); scans.RemoveAt(0); }
        }

        // ---- confrontation --------------------------------------------------------------------------------------

        public void Flash(Vector3 at, Vector3 dir, float power = 260, Color? c = null) { flash.color = c ?? new Color(.85f, .92f, 1); flash.transform.position = at + dir * .5f; StartCoroutine(FlashRoutine(power)); }
        IEnumerator FlashRoutine(float power) { flash.enabled = true; for (float t = 0; t < 1; t += Time.deltaTime / .45f) { flash.intensity = power * Mathf.Pow(1 - t, 3); yield return null; } flash.enabled = false; }
        /// <summary>A shot: muzzle flash and a faint tracer. Misses and dodges carry on past the target.</summary>
        public IEnumerator Shot(Vector3 from, Vector3 to, bool hit)
        {
            Flash(from, (to - from).normalized, 140, new Color(1, .8f, .55f)); var end = hit ? to : to + (to - from).normalized * 3 + Random.insideUnitSphere * .6f;
            var r = Shapes.Make("Tracer", Shapes.Ground, a.FxMat("glow", new Color(3, 2.4f, 1.6f, .9f), true), transform); r.gameObject.AddComponent<Billboard>().Size = .12f;
            for (float t = 0; t < 1; t += Time.deltaTime / .12f) { r.transform.position = Vector3.Lerp(from, end, t); yield return null; } Destroy(r.gameObject);
            if (hit) Burst(to, new Color(.15f, .12f, .1f, .6f), 10);
        }
        /// <summary>An ash stake in flight, slow enough to watch.</summary>
        public IEnumerator Stake(Vector3 from, Vector3 to, bool hit, bool deflected)
        {
            var s = a.Prop("stake", transform); var end = hit || deflected ? to : to + (to - from).normalized * 2.5f; var dir = (end - from).normalized;
            for (float t = 0; t < 1; t += Time.deltaTime / .32f) { s.transform.SetPositionAndRotation(Vector3.Lerp(from, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .15f, Quaternion.LookRotation(dir)); yield return null; }
            if (deflected) { var side = Vector3.Cross(Vector3.up, dir).normalized * (Random.value < .5f ? 1 : -1); var p = s.transform.position; for (float t = 0; t < 1; t += Time.deltaTime / .35f) { s.transform.SetPositionAndRotation(p + side * t * 2 + Vector3.down * t * t * 1.4f, Quaternion.LookRotation(side + Vector3.down * t) * Quaternion.Euler(0, 0, t * 600)); yield return null; } }
            Destroy(s, hit ? .1f : 6);
        }
        /// <summary>Something heavy thrown across the room.</summary>
        public IEnumerator Throw(Vector3 from, Vector3 to, bool hit)
        {
            var o = a.Prop("jug_01", transform); var end = hit ? to : to + new Vector3(Random.Range(-1.2f, 1.2f), -.8f, Random.Range(-1.2f, 1.2f));
            for (float t = 0; t < 1; t += Time.deltaTime / .45f) { o.transform.position = Vector3.Lerp(from, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .7f; o.transform.rotation = Quaternion.Euler(t * 540, t * 300, 0); yield return null; }
            Burst(o.transform.position, new Color(.3f, .28f, .26f, .6f), 12); Destroy(o);
        }
        // ---- field tools ------------------------------------------------------------------------------------------

        /// <summary>The resonance projector: rings of sound widening from the horn to the target.</summary>
        public IEnumerator Resonate(Vector3 from, Vector3 to, bool hit)
        {
            const int n = 5; var rings = new Transform[n]; var dir = (to - from).normalized; var end = hit ? to : to + dir * 3 + Vector3.Cross(Vector3.up, dir) * 1.2f; var turn = Quaternion.FromToRotation(Vector3.up, dir);
            for (int i = 0; i < n; i++) { rings[i] = Shapes.Make("Tone", Shapes.Hoop, a.FxMat(null, new Color(.35f, 1.3f, 1.4f, .7f), true), transform).transform; rings[i].rotation = turn; rings[i].localScale = Vector3.zero; }
            for (float t = 0; t < 1.6f; t += Time.deltaTime / .55f) { for (int i = 0; i < n; i++) { float k = Mathf.Clamp01(t - i * .14f); rings[i].position = Vector3.Lerp(from, end, k); rings[i].localScale = Vector3.one * (k is > 0 and < 1 ? .25f + k * 1.5f : 0); } yield return null; }
            foreach (var r in rings) Destroy(r.gameObject);
        }
        /// <summary>The binding line: a weighted cable thrown at it. On target it stays, wound round its feet, until <see cref="Unbind"/>.</summary>
        public IEnumerator Bind(Vector3 from, Vector3 to, bool hit)
        {
            Unbind(); var l = new GameObject("Binding line").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = a.FxMat(null, new Color(.3f, .29f, .27f, .95f), false); l.widthMultiplier = .035f; l.positionCount = 14; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var end = hit ? to : to + (to - from).normalized * 2 + Vector3.Cross(Vector3.up, to - from).normalized; end.y = to.y - 1.05f;
            for (float t = 0; t < 1; t += Time.deltaTime / .3f) { for (int i = 0; i < 14; i++) { float k = i / 13f * t; l.SetPosition(i, Vector3.Lerp(from, end, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .5f + Mathf.Sin(k * 26 + t * 14) * .06f * (1 - t))); } yield return null; }
            if (!hit) { Destroy(l.gameObject, .8f); yield break; }
            line = l.gameObject; l.positionCount = 64; for (int i = 0; i < 64; i++) { float k = i / 63f, w = k * Mathf.PI * 8; l.SetPosition(i, end + new Vector3(Mathf.Cos(w) * (.42f - k * .1f), .06f + k * .75f, Mathf.Sin(w) * (.42f - k * .1f))); }
        }
        public void Unbind() { if (line) Destroy(line); line = null; }
        /// <summary>The disruption charge: a small tin lobbed over, then a hard blue snap.</summary>
        public IEnumerator Charge(Vector3 from, Vector3 to)
        {
            var o = Shapes.Make("Charge", Shapes.Ground, a.FxMat("glow", new Color(.5f, 1.2f, 2.4f, .9f), true), transform); o.gameObject.AddComponent<Billboard>().Size = .22f;
            for (float t = 0; t < 1; t += Time.deltaTime / .38f) { o.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .8f; yield return null; } Destroy(o.gameObject);
            Flash(to, Vector3.up, 420, new Color(.5f, .75f, 1)); Burst(to, new Color(.35f, .55f, .8f, .5f), 14); var ring = Shapes.Make("Snap", Shapes.Hoop, a.FxMat(null, new Color(.6f, 1.3f, 2.4f, .8f), true), transform).transform; ring.position = to;
            for (float t = 0; t < 1; t += Time.deltaTime / .35f) { ring.localScale = Vector3.one * Mathf.Lerp(.3f, 3.6f, Mathf.Sqrt(t)); yield return null; } Destroy(ring.gameObject);
        }
        /// <summary>A flashbang: a lobbed tin, a bounce, white light, and smoke that hangs for a moment.</summary>
        public IEnumerator Bang(Vector3 from, Vector3 to)
        {
            var o = Shapes.Make("Flashbang", Shapes.Ground, a.FxMat("glow", new Color(1.6f, 1.1f, .5f, .9f), true), transform); o.gameObject.AddComponent<Billboard>().Size = .16f; var short_ = Vector3.Lerp(from, to, .86f); short_.y = to.y;
            for (float t = 0; t < 1; t += Time.deltaTime / .4f) { o.transform.position = Vector3.Lerp(from, short_, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.1f; yield return null; } for (float t = 0; t < 1; t += Time.deltaTime / .22f) { o.transform.position = Vector3.Lerp(short_, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .22f; yield return null; } Destroy(o.gameObject);
            Flash(to + Vector3.up * .5f, Vector3.up, 1500, new Color(1, .96f, .86f)); Burst(to + Vector3.up * .3f, new Color(.8f, .78f, .74f, .5f), 34); var ring = Shapes.Make("Blast", Shapes.Hoop, a.FxMat(null, new Color(2.6f, 2.3f, 1.7f, .9f), true), transform).transform; ring.position = to + Vector3.up * .1f; ring.rotation = Quaternion.Euler(90, 0, 0);
            for (float t = 0; t < 1; t += Time.deltaTime / .3f) { ring.localScale = Vector3.one * Mathf.Lerp(.4f, 5.2f, Mathf.Sqrt(t)); yield return null; } Destroy(ring.gameObject);
        }
        /// <summary>Equipment lying about: a satchel wherever something was dropped or put down. The van keeps its own.</summary>
        public void Piles(List<Pile> all)
        {
            foreach (var p in all) if (!p.Van && !piles.ContainsKey(p.Id))
            {
                var t = a.Prop("vintage_suitcase", transform).transform; float big = 0; foreach (var r in t.GetComponentsInChildren<Renderer>()) big = Mathf.Max(big, r.bounds.size.magnitude); if (big > .01f) t.localScale = Vector3.one * (.75f / big);
                t.SetPositionAndRotation(Layout.World(p.Cell) + new Vector3(.24f, 0, -.2f), Quaternion.Euler(0, p.Id * 67 % 360, 0)); piles[p.Id] = t.gameObject; Register(t, p.Cell);
            }
            foreach (var id in new List<int>(piles.Keys)) if (!all.Exists(p => p.Id == id && !p.Van)) { Destroy(piles[id]); piles.Remove(id); }
        }

        /// <summary>A cry: rings along the floor as far as it reaches.</summary>
        public IEnumerator Cry(Vector3 at, float reach)
        {
            const int n = 4; var rings = new Transform[n]; for (int i = 0; i < n; i++) { rings[i] = Shapes.Make("Cry", Shapes.Hoop, a.FxMat(null, new Color(.75f, .95f, 1.25f, .55f), true), transform).transform; rings[i].position = at + Vector3.up * (.25f + i * .45f); rings[i].localScale = Vector3.zero; }
            for (float t = 0; t < 1.5f; t += Time.deltaTime / .8f) { for (int i = 0; i < n; i++) { float k = Mathf.Clamp01(t - i * .16f); rings[i].localScale = Vector3.one * (k is > 0 and < 1 ? .4f + Mathf.Sqrt(k) * reach * 2 : 0); } yield return null; } foreach (var r in rings) Destroy(r.gameObject);
        }
        /// <summary>A breath being drawn, or played back: rings closing on one point.</summary>
        public IEnumerator Inhale(Vector3 at, Color c, float seconds = 1)
        {
            var r = Shapes.Make("Breath", Shapes.Hoop, a.FxMat(null, c, true), transform).transform; r.position = at; for (float t = 0; t < 3; t += Time.deltaTime * 3 / seconds) { r.localScale = Vector3.one * Mathf.Lerp(3.4f, .2f, t % 1); yield return null; } Destroy(r.gameObject);
        }
        /// <summary>The form stabiliser: hoops standing round it from floor to head, drawing tight.</summary>
        public IEnumerator Set(Vector3 at, bool hit)
        {
            const int n = 5; var rings = new Transform[n]; at.y -= 1.2f; for (int i = 0; i < n; i++) { rings[i] = Shapes.Make("Field", Shapes.Hoop, a.FxMat(null, new Color(1.7f, 1.15f, .35f, .75f), true), transform).transform; rings[i].position = at + Vector3.up * (.15f + i * .42f); }
            for (float t = 0; t < 1; t += Time.deltaTime / .75f) { for (int i = 0; i < n; i++) rings[i].localScale = Vector3.one * (hit ? Mathf.Lerp(2.6f, .75f, t * t) : 2.6f + Mathf.Sin(t * 30 + i) * .2f + t * 1.4f); yield return null; } foreach (var r in rings) Destroy(r.gameObject);
        }
        /// <summary>The arc: a held white light that leaves nothing in shade.</summary>
        public IEnumerator Arc(Vector3 at, Vector3 target)
        {
            flash.color = new Color(.9f, .95f, 1); flash.transform.position = Vector3.Lerp(at, target, .35f) + Vector3.up * .6f; flash.enabled = true; for (float t = 0; t < 1; t += Time.deltaTime / 1.1f) { flash.intensity = 900 * Mathf.Min(1, t * 12) * (1 - t * t) * (.86f + .14f * Mathf.PerlinNoise(t * 40, 1)); yield return null; } flash.enabled = false;
        }

        /// <summary>A verse being read: warm light at the reader and a pulse at the host.</summary>
        public IEnumerator Chant(Vector3 reader, Vector3 host, bool took)
        {
            glow.transform.position = host + Vector3.up * 1.2f; glow.color = took ? new Color(1, .78f, .45f) : new Color(.6f, .55f, .9f); glow.range = 5; glow.enabled = true;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.6f) { glow.intensity = (took ? 9 : 5) * Mathf.Sin(t * Mathf.PI) * (.8f + .2f * Mathf.Sin(t * 40)); yield return null; } glow.enabled = false;
        }
        public IEnumerator Release(Vector3 at, Color c)
        {
            glow.transform.position = at + Vector3.up; glow.color = c; glow.enabled = true; for (float t = 0; t < 1; t += Time.deltaTime / 2.2f) { glow.range = 4 + t * 20; glow.intensity = 6 + Mathf.Sin(t * Mathf.PI) * 120; yield return null; } glow.enabled = false;
        }

        public void UvSweep(Vector3 at, float yaw, float seconds) { uvCone.transform.SetPositionAndRotation(at, Quaternion.Euler(9, yaw, 0)); uvCone.transform.localScale = new Vector3(10.5f, 4, 7); uvTime = seconds; uvCone.enabled = true; StartCoroutine(Sweep(yaw)); }
        IEnumerator Sweep(float yaw) { float total = uvTime; while (uvTime > 0) { uvTime -= Time.deltaTime; float k = 1 - uvTime / total; uvCone.transform.rotation = Quaternion.Euler(9, yaw + Mathf.Sin(k * Mathf.PI * 2) * 22, 0); uvCone.Tint(block, new Color(.4f, .25f, 2.2f, .55f * Mathf.Sin(k * Mathf.PI))); yield return null; } uvCone.enabled = false; }
        public void Burst(Vector3 at, Color c, int n) { var ps = Smoke(a, transform, c, 0, 1.3f); ps.transform.position = at; ps.Play(); ps.Emit(n); Destroy(ps.gameObject, 3); }
    }
}

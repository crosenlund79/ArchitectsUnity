using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Architects.Game
{
    /// <summary>
    /// A die-cut cardboard token on a small wooden base, moved as one stiff object: it slides, leans, rocks on the rim of its base, is knocked back and tips over.
    /// The card keeps its print towards the camera, the front when the figure faces it and the back when it walks away; the ring on the floor shows the true direction.
    /// </summary>
    public sealed class Standee : MonoBehaviour
    {
        public float Heading; public float? Along; public Vector3 Offset; public Action Landed; public bool Fallen => fallGoal > 0; public float Height => height * grow; public string Current { get; private set; }
        ViewAssets a; Transform turn, body, card; MeshFilter filter; MeshRenderer cardR, baseR, shadow; MaterialPropertyBlock block; float height = 1.7f, rimX = .25f, rimZ = .13f;
        float shown, shownVel, spin, fall, fallVel, fallGoal, tremble, sway, stride, presence = 1, flash, glow, fill = .05f, grow = 1, selected, selectGoal, lunge = 1, lungeReach; bool front = true, hidden; Vector2 tilt, vel, lean; Vector3 lungeDir;
        static readonly int Pres = Shader.PropertyToID("_Presence"), Flash = Shader.PropertyToID("_Flash"), Glow = Shader.PropertyToID("_Glow"), Fill = Shader.PropertyToID("_Fill"), Sel = Shader.PropertyToID("_Select"), EdgeId = Shader.PropertyToID("_Edge"), Map = Shader.PropertyToID("_BaseMap");
        static readonly Dictionary<string, Material[]> prints = new(); static Mesh disc;

        public static Standee Make(ViewAssets a, string token, Transform parent)
        {
            var g = new GameObject("Token"); g.transform.SetParent(parent, false); var s = g.AddComponent<Standee>(); s.a = a; s.block = new MaterialPropertyBlock(); s.turn = Child("Turn", g.transform); s.body = Child("Body", s.turn); s.card = Child("Card", s.body); s.card.localPosition = Vector3.up * .028f;
            s.filter = s.card.gameObject.AddComponent<MeshFilter>(); s.cardR = s.card.gameObject.AddComponent<MeshRenderer>(); s.cardR.shadowCastingMode = ShadowCastingMode.TwoSided; s.baseR = Shapes.Make("Base", Disc, a.TokenBase, s.body); s.baseR.shadowCastingMode = ShadowCastingMode.On; s.baseR.receiveShadows = true;
            s.shadow = Shapes.Make("Contact shadow", Shapes.Blob, a.FxMat(null, new Color(0, 0, 0, .8f), false, offset: -1), g.transform); s.shadow.transform.localPosition = Vector3.up * .012f; s.Show(token); s.shown = s.CardYaw(); s.turn.rotation = Quaternion.Euler(0, s.shown, 0); return s;
        }
        static Transform Child(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }

        /// <summary>Puts another figure's card in the base. A missing one leaves a plain card, so play goes on.</summary>
        public void Show(string token)
        {
            if (Current == token) return; Current = token; bool ok = a.Token(token, out var t); if (!ok) Debug.LogWarning($"Missing token art for {token}; using a blank card.");
            filter.sharedMesh = ok ? t.Mesh : Blank; height = ok ? t.Height : 1.7f; float w = ok ? t.Foot : .4f; rimX = Mathf.Clamp(w * .5f + .05f, .2f, .42f); rimZ = Mathf.Lerp(.15f, .19f, Mathf.InverseLerp(.2f, .42f, rimX));
            if (!prints.TryGetValue(token, out var m) || !m[0])
            {
                Material M(Texture tex, float edge) { var k = new Material(a.Card) { name = token, hideFlags = HideFlags.DontSave }; if (tex) k.SetTexture(Map, tex); k.SetFloat(EdgeId, edge); if (token is "Werewolf" or "Vampire" or "Revenant" or "Shapeshifter" or "Shadow" or "Clerk" or "GraftedWolf") k.SetColor("_Tint", new Color(1.45f, 1.42f, 1.4f)); return k; }
                prints[token] = m = new[] { M(ok ? t.Front : null, 0), M(ok ? t.Back : null, 0), M(null, 1) };
            }
            cardR.sharedMaterials = m; baseR.transform.localScale = new Vector3(rimX * 2, 1, rimZ * 2); shadow.transform.localScale = new Vector3(rimX * 3.6f, 1, rimZ * 4.6f);
        }
        public void Layer(int hunter) { LightLayers.Body(cardR, hunter); LightLayers.Body(baseR, hunter); }

        // ---- what can happen to it --------------------------------------------------------------------------------

        public void Select(bool on) => selectGoal = on ? 1 : 0;
        public void Presence(float p, float light) { presence = p; glow = light; }
        public void FillLight(float f) => fill = f;
        /// <summary>A knock from a direction: rocks on its base and settles. 60 is a nudge, 200 is a blow.</summary>
        public void Push(Vector3 dir, float strength) { var l = Local(dir); vel += new Vector2(l.z, l.x) * strength; }
        /// <summary>Holds a lean, in degrees, towards a world direction. Zero stands straight.</summary>
        public void Lean(Vector3 dir, float degrees) { var l = Local(dir); lean = new Vector2(l.z, l.x) * degrees; }
        public void Hit(Vector3 from) { flash = 1; Push(transform.position - from, 190); }
        public void Tremble(float amount) => tremble = Mathf.Max(tremble, amount);
        /// <summary>Draws back, drives forward and returns.</summary>
        public void Strike(Vector3 target, float reach) { lungeDir = target - transform.position; lungeDir.y = 0; lungeReach = Mathf.Min(reach, lungeDir.magnitude * .75f); lungeDir.Normalize(); lunge = 0; }
        public void Fall(bool on, float angle = 81) { if (on && fallGoal <= 0) { fallVel = 30; spin = 0; } fallGoal = on ? angle : 0; }
        public void Step(float metres, float weight) { stride += metres; sway = Mathf.Max(sway, weight); }
        public void Visible(bool on) { hidden = !on; cardR.forceRenderingOff = baseR.forceRenderingOff = shadow.forceRenderingOff = hidden; }
        public void Snap() { shown = CardYaw(); shownVel = 0; turn.rotation = Quaternion.Euler(0, shown, 0); }

        /// <summary>The card shudders, turns on edge, and another figure comes round where the first one stood.</summary>
        public IEnumerator Transform(string token, Func<float> speed, Action atSwap)
        {
            for (float t = 0; t < 1.15f; t += Time.deltaTime * speed()) { Tremble(.25f + t * 1.1f); lean = new Vector2(-9 * t, Mathf.Sin(t * 19) * 3 * t); grow = 1 + .03f * Mathf.Sin(t * 31) * t; yield return null; }
            for (float t = 0; t < 1; t += Time.deltaTime * speed() / .16f) { spin = 90 * t * t; yield return null; }
            Show(token); atSwap?.Invoke(); lean = default; tremble = .5f; for (float t = 0; t < 1; t += Time.deltaTime * speed() / .3f) { float k = 1 - (1 - t) * (1 - t); spin = -90 * (1 - k); grow = Mathf.Lerp(.82f, 1.035f, k); yield return null; }
            spin = 0; for (float t = 0; t < 1; t += Time.deltaTime * speed() / .25f) { grow = Mathf.Lerp(1.035f, 1, t); yield return null; } grow = 1;
        }

        // ---- motion ------------------------------------------------------------------------------------------------

        static float CamYaw => Camera.main ? Camera.main.transform.eulerAngles.y : 0;
        Vector3 Local(Vector3 dir) { dir.y = 0; return dir.sqrMagnitude < 1e-4f ? Vector3.zero : Quaternion.Inverse(Quaternion.Euler(0, shown, 0)) * dir.normalized; }
        float CardYaw()
        {
            float cam = CamYaw, to = cam + 180; if (fallGoal > 40) { front = true; return Along ?? to + 62; }   // lies face up, along the drag or across the view
            float d = Mathf.DeltaAngle(to, Heading); if (Mathf.Abs(d) < (front ? 100 : 80)) front = true; else front = false;
            return front ? to + Mathf.Clamp(d * .42f, -34, 34) : cam + Mathf.Clamp(Mathf.DeltaAngle(cam, Heading) * .42f, -34, 34);
        }
        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); shown = Mathf.SmoothDampAngle(shown, CardYaw(), ref shownVel, .13f); turn.rotation = Quaternion.Euler(0, shown + spin, 0);
            for (int i = 0; i < 3; i++) { float h = dt / 3; vel += ((lean - tilt) * 130 - vel * 11) * h; tilt += vel * h; }
            if (fallGoal > 0) { if (fall < fallGoal) { fallVel += (90 + fall * 9) * dt; fall += fallVel * dt; if (fall >= fallGoal) { fall = fallGoal; if (fallVel > 60) { fallVel *= -.16f; fall -= .1f; Landed?.Invoke(); } else fallVel = 0; } } }
            else { fallVel = 0; fall = Mathf.MoveTowards(fall, 0, dt * 190); }
            var l = Vector3.zero; if (lunge < 1) { lunge += dt / .62f; float k = lunge < .34f ? -.22f * Mathf.Sin(lunge / .34f * Mathf.PI * .5f) : lunge < .52f ? Mathf.Lerp(-.22f, 1, (lunge - .34f) / .18f) : Mathf.SmoothStep(1, 0, (lunge - .52f) / .48f); l = lungeDir * (k * lungeReach); if (lunge is > .34f and < .5f) Push(lungeDir, 900 * dt); }
            tremble = Mathf.MoveTowards(tremble, 0, dt * .9f); sway = Mathf.MoveTowards(sway, 0, dt * 2.2f); float s = stride * Mathf.PI * 1.35f, now = Time.time; var shake = tremble > 0 ? new Vector2(Mathf.PerlinNoise(now * 23, 3) - .5f, Mathf.PerlinNoise(7, now * 27) - .5f) * tremble * 9 : Vector2.zero;
            float pitch = tilt.x + shake.x - fall, roll = tilt.y + shake.y + Mathf.Sin(s) * 1.9f * sway; var r = Quaternion.Euler(pitch, 0, -roll); var rim = new Vector3(Mathf.Clamp(roll * .6f, -1, 1) * rimX, 0, Mathf.Clamp(pitch * .6f, -1, 1) * rimZ);
            body.localRotation = r; body.localPosition = rim - r * rim + Vector3.up * (Mathf.Abs(Mathf.Sin(s)) * .014f * sway); turn.localPosition = Quaternion.Inverse(transform.rotation) * (l + Offset); card.localScale = Vector3.one * grow;
            card.localRotation = Quaternion.Euler(front ? -6 * (1 - fall / 90) : 6, 0, 0);   // seated a little back, towards the eye
            shadow.transform.rotation = Quaternion.Euler(0, shown, 0); shadow.transform.position = turn.position + Vector3.up * .012f + (fall > 1 ? Quaternion.Euler(0, shown, 0) * Vector3.back * (height * .45f * Mathf.Sin(fall * Mathf.Deg2Rad)) : Vector3.zero); shadow.transform.localScale = new Vector3(rimX * 3.6f, 1, rimZ * 4.6f + height * 1.1f * Mathf.Sin(fall * Mathf.Deg2Rad));
            flash = Mathf.MoveTowards(flash, 0, dt * 3.2f); selected = Mathf.MoveTowards(selected, selectGoal, dt * 5); block.SetFloat(Pres, presence); block.SetColor(Flash, new Color(1, .28f, .18f, flash * flash * .7f)); block.SetFloat(Glow, glow); block.SetFloat(Fill, fill); block.SetFloat(Sel, selected); cardR.SetPropertyBlock(block);
            bool solid = presence > .02f && !hidden; if (cardR.enabled != solid) cardR.enabled = baseR.enabled = shadow.enabled = solid;
        }

        static Mesh blank; static Mesh Blank { get { if (blank) return blank; blank = new Mesh { name = "BlankCard" }; var v = new Vector3[] { new(-.22f, 0, .013f), new(-.22f, 1.7f, .013f), new(.22f, 1.7f, .013f), new(.22f, 0, .013f), new(-.22f, 0, -.013f), new(-.22f, 1.7f, -.013f), new(.22f, 1.7f, -.013f), new(.22f, 0, -.013f) }; blank.vertices = v; blank.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.back, Vector3.back, Vector3.back, Vector3.back }; blank.uv = new Vector2[8]; blank.subMeshCount = 3; blank.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); blank.SetTriangles(new[] { 4, 5, 6, 4, 6, 7 }, 1); blank.SetTriangles(new[] { 0, 1, 4, 1, 5, 4, 2, 3, 6, 3, 7, 6, 1, 2, 5, 2, 6, 5 }, 2); return blank; } }
        /// <summary>The base: a turned disc of unit diameter with a chamfer.</summary>
        static Mesh Disc
        {
            get
            {
                if (disc) return disc; const int n = 40; var v = new List<Vector3>(); var nn = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
                void Band(float r0, float y0, float r1, float y1) { int b = v.Count; var d = new Vector2(r1 - r0, y1 - y0).normalized; for (int i = 0; i <= n; i++) { float q = i * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Sin(q), 0, Mathf.Cos(q)); var nm = (o * d.y + Vector3.up * -d.x).normalized; foreach (var (r, y) in new[] { (r0, y0), (r1, y1) }) { var p = o * r + Vector3.up * y; v.Add(p); nn.Add(nm); u.Add(new Vector2(p.x * .5f + y, p.z * .5f)); } if (i == n) break; int k = b + i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); } }
                Band(.5f, 0, .5f, .026f); Band(.5f, .026f, .475f, .04f); Band(.475f, .04f, .44f, .04f); Band(.44f, .04f, .43f, .036f); Band(.43f, .036f, 0, .036f); disc = new Mesh { name = "TokenBase" }; disc.SetVertices(v); disc.SetNormals(nn); disc.SetUVs(0, u); disc.SetTriangles(t, 0); disc.RecalculateTangents(); return disc;
            }
        }
    }
}

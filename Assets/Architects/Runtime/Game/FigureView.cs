using System;
using System.Collections;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>
    /// Anyone on the property who is not an investigator: the occupant, and the entity in whatever body it shows.
    /// One motion-captured person whose look can change: living, pale, possessed, changed into something larger, dead, or barely there.
    /// </summary>
    public sealed class FigureView : MonoBehaviour
    {
        public enum Look { Living, Pale, Possessed, Beast, Dead, Ghost }
        public Cell At { get; private set; } public bool Shown => gameObject.activeSelf && target > 0; public Look Current { get; private set; } public Vector3 Head => transform.position + Vector3.up * (fallen ? .5f : 2f * scale);
        Animator anim; Renderer[] rs; Material[][] living, ghostly; MaterialPropertyBlock block; Transform head, body; ParticleSystem smoke; SoundStage sound; ViewAssets a;
        float presence = 1, target = 1, rate = 3, unrest, tilt, act, yaw, scale = 1, jitter; bool moving, fallen, hidden; string state;
        static readonly int P = Shader.PropertyToID("_Presence"), U = Shader.PropertyToID("_Unrest");

        public static FigureView Make(string name, GameObject prefab, bool female, ViewAssets a, Transform parent, SoundStage sound)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); var v = g.AddComponent<FigureView>(); v.a = a; v.sound = sound; v.block = new MaterialPropertyBlock();
            var b = prefab ? Instantiate(prefab, g.transform) : GameObject.CreatePrimitive(PrimitiveType.Capsule); if (!prefab) { Debug.LogWarning($"Missing figure for {name}; using a stand-in."); b.transform.SetParent(g.transform, false); b.transform.localPosition = Vector3.up; }
            v.body = b.transform; v.anim = b.GetComponent<Animator>(); if (v.anim) { v.anim.runtimeAnimatorController = female ? a.FemaleMoves : a.MaleMoves; v.anim.applyRootMotion = false; v.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; v.head = v.anim.GetBoneTransform(HumanBodyBones.Head); }
            v.rs = b.GetComponentsInChildren<Renderer>(); v.living = new Material[v.rs.Length][];
            for (int i = 0; i < v.rs.Length; i++) { v.living[i] = v.rs[i].sharedMaterials; if (v.rs[i] is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
            v.smoke = Effects.Smoke(a, g.transform, new Color(.01f, .01f, .014f, .5f), 10, 1.1f); v.Pose("Idle", 0); return v;
        }

        /// <summary>Changes what the figure looks like. Everything but Living uses the figure shader, built once from the body's own textures.</summary>
        public void Become(Look l)
        {
            Current = l; scale = l == Look.Beast ? 1.16f : 1; body.localScale = l == Look.Beast ? new Vector3(1.2f, 1.16f, 1.25f) : Vector3.one; unrest = l switch { Look.Beast => .3f, Look.Possessed => .45f, Look.Ghost => .2f, _ => .04f };
            if (l == Look.Living) { for (int i = 0; i < rs.Length; i++) rs[i].sharedMaterials = living[i]; smoke.Stop(); return; }
            if (ghostly == null)
            {
                ghostly = new Material[rs.Length][];
                for (int i = 0; i < rs.Length; i++) { ghostly[i] = new Material[living[i].Length]; for (int k = 0; k < living[i].Length; k++) { var m = new Material(a.Figure) { hideFlags = HideFlags.DontSave }; var src = living[i][k]; if (src && src.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", src.GetTexture("_BaseMap")); else if (src) m.SetTexture("_BaseMap", src.mainTexture); ghostly[i][k] = m; } }
            }
            var (tint, keep, blur, face, glow) = l switch
            {
                Look.Pale => (new Color(.92f, .9f, .98f), .8f, 0f, 0f, 0f),
                Look.Possessed => (new Color(.66f, .63f, .66f), .55f, 1f, .25f, 0f),
                Look.Beast => (new Color(.17f, .145f, .12f), .08f, 6f, .92f, 0f),
                Look.Dead => (new Color(.5f, .48f, .4f), .25f, 2.2f, .45f, 0f),
                _ => (new Color(.52f, .66f, .86f), .12f, 3f, .2f, 1.25f),
            };
            for (int i = 0; i < rs.Length; i++) { foreach (var m in ghostly[i]) { m.SetColor("_Tint", tint); m.SetFloat("_Keep", keep); m.SetFloat("_Blur", blur); m.SetFloat("_Face", face); m.SetFloat("_Glow", glow); } rs[i].sharedMaterials = ghostly[i]; }
            if (l is Look.Beast or Look.Dead) smoke.Play(); else smoke.Stop();
        }

        public void Pose(string s, float seconds = 0, float fade = .22f) { if (!anim || fallen) return; act = seconds; if (state == s) return; state = s; anim.CrossFadeInFixedTime(s, fade); }
        public void Place(Cell c) { At = c; transform.position = Layout.World(c); }
        public void Face(Vector3 p) { var d = p - transform.position; if (d.x * d.x + d.z * d.z > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        public void FaceYaw(float y) => yaw = y;
        public void Appear(float amount = 1, float speed = 3) { gameObject.SetActive(true); target = amount; rate = speed; if (Current == Look.Living) presence = 1; }
        public void Vanish(float speed = 2.4f) { target = 0; rate = speed; if (Current == Look.Living) gameObject.SetActive(false); smoke.Stop(); }
        public void Unrest(float u) => unrest = u;
        public void Jitter(float s) => jitter = s;
        public void Fall() { Pose("Still", 0, .3f); fallen = true; smoke.Stop(); }
        public void Visible(bool on) { hidden = !on; foreach (var r in rs) r.forceRenderingOff = !on; }
        public void Snap() { transform.rotation = Quaternion.Euler(0, yaw, 0); }

        /// <summary>Walks (or runs) along a path. Footsteps follow the floor beneath.</summary>
        public IEnumerator Walk(List<Cell> path, Func<float> speed, float pace = 1.9f, bool run = false)
        {
            moving = true; Pose(run ? "Run" : "Walk", .12f); float foot = 0;
            foreach (var c in path)
            {
                Vector3 from = transform.position, to = Layout.World(c); var d = to - from; if (Mathf.Abs(d.x) + Mathf.Abs(d.z) > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; float len = new Vector2(d.x, d.z).magnitude, t = 0;
                while (t < 1) { float s = speed(); t += Time.deltaTime * pace * s / Mathf.Max(len, .01f); transform.position = Vector3.Lerp(from, to, t); foot += Time.deltaTime * s * (run ? 1.6f : 1); if (foot > .46f && !hidden) { foot = 0; sound.Step(c, transform.position); } yield return null; }
                At = c;
            }
            moving = false; state = null; Pose("Idle", .25f);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (act > 0 && (act -= dt) <= 0 && !moving && !fallen) { state = null; Pose("Idle", .35f); }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 9));
            presence = Mathf.MoveTowards(presence, target, dt * rate); if (presence <= 0 && target <= 0) { gameObject.SetActive(false); return; }
            if (Current != Look.Living) { block.SetFloat(P, presence); block.SetFloat(U, unrest + Mathf.Max(0, 1 - presence) * .4f); foreach (var r in rs) r.SetPropertyBlock(block); }
            if (fallen) { var flat = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-88, 0, 0); transform.rotation = flat; transform.position = Layout.World(At) + Vector3.up * .16f - flat * Vector3.up * .9f; }
        }
        void LateUpdate()
        {
            if (!head || fallen) return; jitter = Mathf.MoveTowards(jitter, 0, Time.deltaTime * .25f);
            if (Current == Look.Possessed || jitter > 0) { tilt = Mathf.Lerp(tilt, (Mathf.PerlinNoise(Time.time * 3.1f, 4) - .5f) * 70 * Mathf.Max(jitter, Current == Look.Possessed ? .6f : 0), .2f); head.rotation = Quaternion.AngleAxis(tilt, transform.forward) * head.rotation; }
            if (Current == Look.Beast) head.localScale = new Vector3(1.15f, .9f, 1.3f);
        }
    }
}

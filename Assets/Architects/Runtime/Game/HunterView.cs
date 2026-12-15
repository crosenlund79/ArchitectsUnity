using System.Collections;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>One investigator on screen: motion-captured body, hand-held flashlight, selection ring.</summary>
    public sealed class HunterView : MonoBehaviour
    {
        public Hunter H { get; private set; } public Vector3 Head => transform.position + Vector3.up * (lying ? .6f : 1.95f); public Cell Shown { get; private set; }
        Animator anim; Renderer[] body; Light torch, fill; Transform torchProp; MeshRenderer cone, ring; float yaw, flicker, torchLevel, act, actHold; bool torchOn, lying, hidden, moving; string state; HunterView carriedBy; MaterialPropertyBlock block; SoundStage sound; Material ringOn, ringOff; Vector3 aim;

        public static HunterView Make(Hunter h, ViewAssets a, Transform parent, SoundStage sound)
        {
            var g = new GameObject(h.Name); g.transform.SetParent(parent, false); var v = g.AddComponent<HunterView>(); v.H = h; v.sound = sound; v.block = new MaterialPropertyBlock(); var b = Instantiate(a.Investigators[h.Who.Id], g.transform); b.name = "Body"; v.anim = b.GetComponent<Animator>(); v.anim.runtimeAnimatorController = h.Who.Female ? a.FemaleMoves : a.MaleMoves; v.anim.applyRootMotion = false; v.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; b.AddComponent<TorchHand>().Owner = v; v.body = b.GetComponentsInChildren<Renderer>();
            foreach (var r in v.body) if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            v.torchProp = a.Prop("flashlight", g.transform).transform; var lg = new GameObject("Beam"); lg.transform.SetParent(v.torchProp, false); lg.transform.localPosition = new Vector3(0, .01f, .02f);
            v.torch = lg.AddComponent<Light>(); v.torch.type = LightType.Spot; v.torch.spotAngle = 60; v.torch.innerSpotAngle = 14; v.torch.range = 15.5f; v.torch.color = new Color(1, .94f, .82f); v.torch.shadows = LightShadows.Soft; v.torch.shadowNearPlane = .12f; v.torch.shadowBias = .03f; v.torch.cookie = a.Texture("flashlight_cookie");
            v.cone = Shapes.Make("Cone", Shapes.Cone, a.FxMat(null, new Color(1, .93f, .78f, .16f), true, cone: true), lg.transform); v.cone.transform.localPosition = new Vector3(0, -.01f, .1f); v.cone.transform.localScale = new Vector3(6.2f, 6.2f, 6.2f);
            LightLayers.Torch(v.torch, h.Id); foreach (var r in v.body) LightLayers.Body(r, h.Id); foreach (var r in v.torchProp.GetComponentsInChildren<MeshRenderer>()) LightLayers.Body(r, h.Id);
            var fl = new GameObject("Fill").AddComponent<Light>(); fl.transform.SetParent(g.transform, false); fl.transform.localPosition = new Vector3(0, 2.1f, .55f); fl.type = LightType.Point; fl.range = 2.3f; fl.intensity = 1.1f; fl.color = new Color(.78f, .84f, 1); fl.shadows = LightShadows.None; v.fill = fl.LightAll();   // readability: bounce light the beam would give
            v.ringOn = a.FxMat(null, new Color(1.25f, .85f, .4f, .9f), false, offset: -2); v.ringOff = a.FxMat(null, new Color(.55f, .62f, .66f, .3f), false, offset: -2); v.ring = Shapes.Make("Ring", Shapes.Ring, v.ringOff, g.transform); v.ring.transform.localScale = Vector3.one * .82f; v.ring.transform.localPosition = Vector3.up * .025f;
            v.Place(h.Cell); v.yaw = h.Facing; g.transform.rotation = Quaternion.Euler(0, v.yaw, 0); v.torchOn = h.Torch; v.Play("Idle", 0); v.anim.Update(h.Id * 1.7f); return v;
        }
        void Play(string s, float fade = .22f) { if (state == s) return; state = s; anim.CrossFadeInFixedTime(s, fade); }
        public void Place(Cell c) { Shown = c; transform.position = Layout.World(c); }
        public string State => state; public bool Walking => moving;
        public void Select(bool on) => ring.sharedMaterial = on ? ringOn : ringOff;
        public void Face(float y) => yaw = y;
        public void Torch(bool on) { torchOn = on; }
        public void TorchFail() { flicker = 1.1f; torchOn = false; }
        public void Flicker(float s) => flicker = Mathf.Max(flicker, s);
        public void Act(string s, float seconds) { if (lying || hidden) return; act = seconds; actHold = seconds; Play(s); }
        public void Hide(bool on) { hidden = on; }
        /// <summary>Hand to the earpiece while a radio line plays. Never interrupts a walk.</summary>
        public void Radio(float seconds) { if (!moving && act <= 0) Act("Radio", seconds); }
        public void Hold(bool on) { if (on) Act("Aim", 9999); else if (state == "Aim") { act = 0; Play("Idle", .3f); } }
        public void Lie(bool on) { lying = on; state = null; Play(on ? "Still" : "Idle", .3f); torchOn = !on && H.Torch; }
        public void CarriedBy(HunterView v) { carriedBy = v; if (v == null) Place(H.Cell); }
        public void Gone() => gameObject.SetActive(false);
        public void Visible(bool on) { foreach (var r in body) r.forceRenderingOff = !on || hidden; ring.forceRenderingOff = !on || hidden || lying; foreach (var r in torchProp.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = !on || hidden || lying || carriedBy; }

        public IEnumerator Walk(List<Cell> path, System.Func<float> speed)
        {
            moving = true; act = 0; bool hurt = H.Hp <= 1, load = H.Carrying != null; Play(hurt ? "Hurt" : "Walk", .15f); float foot = 0; anim.speed = load ? .7f : 1;
            foreach (var c in path)
            {
                Vector3 a = transform.position, b = Layout.World(c); var d = b - a; if (Mathf.Abs(d.x) + Mathf.Abs(d.z) > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; float len = new Vector2(d.x, d.z).magnitude, t = 0, v = load ? 1.35f : hurt ? 1.5f : 2.35f;
                while (t < 1) { float s = speed(); anim.speed = (load ? .7f : 1) * Mathf.Min(s, 1.6f); t += Time.deltaTime * v * s / Mathf.Max(len, .01f); transform.position = Vector3.Lerp(a, b, t); foot += Time.deltaTime * s; if (foot > .46f) { foot = 0; sound.Step(Shown, transform.position); } yield return null; }
                Shown = c;
            }
            anim.speed = 1; moving = false; Play("Idle", .25f);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (act > 0 && (act -= dt) <= 0 && !moving) Play("Idle", .35f);
            if (carriedBy) { transform.position = carriedBy.transform.position + Vector3.up * 1.42f; transform.rotation = carriedBy.transform.rotation * Quaternion.Euler(0, 90, 0) * Quaternion.Euler(-86, 0, 0); transform.position -= transform.up * .95f; }
            else if (lying) { var flat = Quaternion.Euler(0, H.Id * 67 + 20, 0) * Quaternion.Euler(-88, 0, 0); transform.rotation = flat; transform.position = Layout.World(H.Cell) + Vector3.up * .16f - flat * Vector3.up * .9f; }
            else transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 11));
            flicker -= dt; torchLevel = Mathf.MoveTowards(torchLevel, torchOn && !hidden ? 1 : 0, dt * 8); float k = flicker > 0 ? (Mathf.PerlinNoise(Time.time * 26, H.Id * 9) > .5f ? 1 : .08f) * Mathf.Max(torchLevel, .7f) : torchLevel; if (carriedBy || lying) k = 0; fill.intensity = hidden || ring.forceRenderingOff && !lying ? 0 : .7f + .6f * k; torch.intensity = 70 * k; torch.enabled = k > .01f; cone.enabled = k > .05f && !ring.forceRenderingOff; cone.Tint(block, new Color(1, .93f, .78f, .13f * k));
        }
        void LateUpdate()
        {   // the beam leads slightly down; the hand follows the prop through IK
            var r = transform.rotation; aim = transform.position + r * new Vector3(.2f, 1.22f, .42f); var bone = anim.GetBoneTransform(HumanBodyBones.RightHand); bool hold = Holding; torchProp.SetPositionAndRotation(hold ? Vector3.Lerp(bone.position + r * new Vector3(0, .0f, .09f), aim, .5f) : bone.position, r * Quaternion.Euler(hold ? 7 : 60, 0, 0));
        }
        bool Holding => !lying && !carriedBy && act <= 0;

        /// <summary>Receives the animator's IK pass on the body object.</summary>
        sealed class TorchHand : MonoBehaviour
        {
            public HunterView Owner; Animator a; float w; void Awake() => a = GetComponent<Animator>();
            void OnAnimatorIK(int layer) { w = Mathf.MoveTowards(w, Owner.Holding && (Owner.torchOn || Owner.moving) ? .92f : 0, Time.deltaTime * 4); if (w <= 0) return; a.SetIKPositionWeight(AvatarIKGoal.RightHand, w); a.SetIKPosition(AvatarIKGoal.RightHand, Owner.aim); a.SetIKHintPositionWeight(AvatarIKHint.RightElbow, w * .7f); a.SetIKHintPosition(AvatarIKHint.RightElbow, Owner.transform.position + Owner.transform.rotation * new Vector3(.42f, 1.0f, -.1f)); a.SetLookAtWeight(.5f, .1f, .7f); a.SetLookAtPosition(Owner.transform.position + Owner.transform.forward * 5 + Vector3.up * 1.35f); }
        }
    }
}

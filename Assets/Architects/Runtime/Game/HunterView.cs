using System.Collections;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>One investigator on screen: an illustrated token, the flashlight beam it throws, and the selection ring that shows where it is facing.</summary>
    public sealed class HunterView : MonoBehaviour
    {
        public Hunter H { get; private set; } public Vector3 Head => transform.position + Vector3.up * (lying || heldBy ? .75f : token.Height + .16f); public Cell Shown { get; private set; } public string State { get; private set; } public bool Walking => moving; public Standee Token => token;
        Standee token; Light torch, fill; MeshRenderer cone, ring; float yaw, shownYaw, flicker, torchLevel, act; bool torchOn, lying, hidden, moving, unseen; HunterView carriedBy; FigureView heldBy; MaterialPropertyBlock block; SoundStage sound; Material ringOn, ringOff;

        public static HunterView Make(Hunter h, ViewAssets a, Transform parent, SoundStage sound)
        {
            var g = new GameObject(h.Name); g.transform.SetParent(parent, false); var v = g.AddComponent<HunterView>(); v.H = h; v.sound = sound; v.block = new MaterialPropertyBlock(); v.yaw = v.shownYaw = h.Facing; v.token = Standee.Make(a, h.Who.Avatar, g.transform); v.token.Heading = h.Facing; v.token.Snap(); v.token.Layer(h.Id); v.token.FillLight(.07f); v.token.Landed = () => sound.At("token/fall", v.transform.position, .9f);
            var lg = new GameObject("Beam"); lg.transform.SetParent(g.transform, false); v.torch = lg.AddComponent<Light>(); v.torch.type = LightType.Spot; v.torch.spotAngle = 60; v.torch.innerSpotAngle = 14; v.torch.range = 15.5f; v.torch.color = new Color(1, .94f, .82f); v.torch.shadows = LightShadows.Soft; v.torch.shadowNearPlane = .12f; v.torch.shadowBias = .03f; v.torch.cookie = a.Texture("flashlight_cookie"); LightLayers.Torch(v.torch, h.Id);
            v.cone = Shapes.Make("Cone", Shapes.Cone, a.FxMat(null, new Color(1, .93f, .78f, .16f), true, cone: true), lg.transform); v.cone.transform.localPosition = new Vector3(0, -.01f, .02f); v.cone.transform.localScale = new Vector3(6.2f, 6.2f, 6.2f);
            var fl = new GameObject("Fill").AddComponent<Light>(); fl.transform.SetParent(g.transform, false); fl.type = LightType.Point; fl.range = 2.6f; fl.intensity = 1.1f; fl.color = new Color(.86f, .86f, .92f); fl.shadows = LightShadows.None; v.fill = fl.LightAll();   // readability: the light the beam would bounce back
            v.ringOn = a.FxMat(null, new Color(1.5f, 1, .42f, 1), false, offset: -2); v.ringOff = a.FxMat(null, new Color(.55f, .62f, .66f, .3f), false, offset: -2); v.ring = Shapes.Make("Ring", Shapes.Ring, v.ringOff, g.transform); v.ring.transform.localScale = Vector3.one * .96f; v.ring.transform.localPosition = Vector3.up * .03f;
            v.Place(h.Cell); v.torchOn = h.Torch; return v;
        }
        public void Place(Cell c) { Shown = c; transform.position = Layout.World(c); }
        public void Select(bool on) { ring.sharedMaterial = on ? ringOn : ringOff; token.Select(on); }
        public void Face(float y) => yaw = y;
        Vector3 Ahead => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        public void Torch(bool on) { torchOn = on; }
        public void TorchFail() { flicker = 1.1f; torchOn = false; }
        public void Flicker(float s) => flicker = Mathf.Max(flicker, s);
        /// <summary>Small, stiff gestures: a card can only lean, rock and shudder.</summary>
        public void Act(string s, float seconds)
        {
            if (lying || hidden || heldBy) return; act = seconds; State = s;
            switch (s) { case "Aim": token.Lean(Ahead, 5); break; case "Work" or "Kneel": token.Lean(Ahead, 10); token.Push(Ahead, 70); break; case "Nervous": token.Tremble(.35f); token.Push(-Ahead, 70); break; case "Photo": token.Lean(Ahead, -4); break; case "Radio": token.Push(Vector3.Cross(Vector3.up, Ahead), 22); break; default: token.Push(Ahead, 48); break; }
        }
        public void Hide(bool on) { hidden = on; Visible(!unseen); }
        public void Radio(float seconds) { if (!moving && act <= 0) Act("Radio", seconds); }
        public void Hold(bool on) { if (on) Act("Aim", 9999); else if (State == "Aim") Rest(); }
        void Rest() { act = 0; State = null; token.Lean(default, 0); }
        public void Lie(bool on) { lying = on; Rest(); token.Fall(on); torchOn = !on && H.Torch; }
        public void CarriedBy(HunterView v) { carriedBy = v; token.Offset = default; if (v == null) { Place(H.Cell); token.Fall(lying); } else token.Fall(true, 24); }
        /// <summary>Overpowered: tipped back and hauled along behind the creature until it lets go.</summary>
        public void TakenBy(FigureView f) { heldBy = f; Rest(); torchOn = false; token.Fall(true, 76); }
        public void Freed(Cell to) { heldBy = null; token.Along = null; token.Offset = default; token.Fall(false); Place(to); token.Push(Ahead, 140); torchOn = H.Torch; }
        public void Hit(Vector3 from) => token.Hit(from);
        public bool Taken => heldBy; public void Gone() { heldBy = null; gameObject.SetActive(false); }
        /// <summary>The card goes dark and crumbles where it lies.</summary>
        public IEnumerator Perish(System.Func<float> speed) { heldBy = null; token.Offset = default; token.Fall(true); torchOn = false; for (float t = 0; t < 1; t += Time.deltaTime * speed() / 1.6f) { token.Presence(1 - t * t, 0); yield return null; } Gone(); }
        public void Visible(bool on) { unseen = !on; token.Visible(on && !hidden); ring.forceRenderingOff = !on || hidden || lying || heldBy || carriedBy; }

        public IEnumerator Walk(List<Cell> path, System.Func<float> speed)
        {
            moving = true; Rest(); State = "Walk"; bool hurt = H.Hp <= 1, load = H.Carrying != null; float foot = 0, v = load ? 1.6f : hurt ? 1.8f : 2.9f, pace = .4f;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 a = transform.position, b = Layout.World(path[i]); var d = b - a; if (Mathf.Abs(d.x) + Mathf.Abs(d.z) > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; float len = new Vector2(d.x, d.z).magnitude, t = 0; token.Lean(Ahead, hurt ? 6 : 3.5f);
                while (t < 1) { float s = speed(); pace = Mathf.MoveTowards(pace, i == path.Count - 1 && t > .45f ? .45f : 1, Time.deltaTime * 4 * s); float m = Time.deltaTime * v * pace * s; t += m / Mathf.Max(len, .01f); transform.position = Vector3.Lerp(a, b, t); token.Step(m, hurt ? 1.7f : 1); foot += m; if (foot > 1.05f) { foot = 0; sound.Step(path[i], transform.position); } yield return null; }
                Shown = path[i];
            }
            moving = false; Rest(); token.Push(Ahead, 55); sound.At("token/set", transform.position, .35f);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (act > 0 && (act -= dt) <= 0 && !moving) Rest(); token.Heading = yaw; shownYaw = Mathf.LerpAngle(shownYaw, yaw, 1 - Mathf.Exp(-dt * 11)); var face = Quaternion.Euler(0, shownYaw, 0); ring.transform.rotation = face; var cam = Camera.main ? Camera.main.transform : transform; var side = cam.right; side.y = 0;
            if (carriedBy) transform.position = carriedBy.transform.position + side.normalized * .34f + cam.forward * .12f - Vector3.up * (cam.forward.y * .12f);
            else if (heldBy) {   // trails behind while dragged; held still, it lies on the near side so it is never lost behind the creature or the furniture
                var near = -cam.forward; near.y = 0; float lie = cam.eulerAngles.y + 242; var rest = heldBy.transform.position + near.normalized * .62f + Quaternion.Euler(0, lie, 0) * Vector3.forward * (token.Height * .48f); transform.position = Vector3.Lerp(transform.position, heldBy.Moving ? heldBy.Haul : rest, 1 - Mathf.Exp(-dt * 9)); token.Along = heldBy.Moving ? heldBy.Trail : lie; Shown = heldBy.At; if (heldBy.Moving || Mathf.PerlinNoise(Time.time * .9f, H.Id * 5) > .62f) token.Tremble(.3f); }
            flicker -= dt; torchLevel = Mathf.MoveTowards(torchLevel, torchOn && !hidden ? 1 : 0, dt * 8); float k = flicker > 0 ? (Mathf.PerlinNoise(Time.time * 26, H.Id * 9) > .5f ? 1 : .08f) * Mathf.Max(torchLevel, .7f) : torchLevel; if (carriedBy || lying || heldBy) k = 0;
            fill.transform.position = transform.position + Vector3.up * 1.75f - cam.forward * .9f; fill.intensity = hidden || unseen ? 0 : heldBy ? 2.2f : .75f + .5f * k; torch.transform.SetPositionAndRotation(transform.position + face * new Vector3(.2f, 1.2f, .34f), face * Quaternion.Euler(7, 0, 0)); torch.intensity = 70 * k; torch.enabled = k > .01f; cone.enabled = k > .05f && !unseen && !hidden; cone.Tint(block, new Color(1, .93f, .78f, .13f * k));
        }
    }
}

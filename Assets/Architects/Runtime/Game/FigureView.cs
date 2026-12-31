using System;
using System.Collections;
using System.Collections.Generic;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>
    /// Anyone on the property who is not an investigator: the occupant, and the entity in whatever shape it shows. Each look is a different illustration,
    /// with its own outline and proportions; changing means one card turns on edge and another comes round.
    /// </summary>
    public sealed class FigureView : MonoBehaviour
    {
        public enum Look { Living, Vampire, Possessed, Beast, Dead, Ghost, Shapeless, Mourner, Shade }
        public Cell At { get; private set; } public bool Shown => gameObject.activeSelf && target > 0; public Look Current { get; private set; } public bool Moving { get; private set; } public Standee Token => token; public Vector3 Head => transform.position + Vector3.up * (fallen ? .5f : token.Height + .2f);
        /// <summary>Where a captive's feet are, trailing behind it, and which way the card lies so its head is by the creature's hand.</summary>
        public Vector3 Haul => transform.position - Quaternion.Euler(0, yaw + 14, 0) * Vector3.forward * 1.5f; public float Trail => yaw + 194;
        Standee token; string avatar; ParticleSystem smoke; SoundStage sound; float presence = 1, target = 1, rate = 3, unrest, act, yaw; bool fallen, hidden;

        public static FigureView Make(string name, string avatar, ViewAssets a, Transform parent, SoundStage sound)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); var v = g.AddComponent<FigureView>(); v.avatar = avatar; v.sound = sound; v.token = Standee.Make(a, avatar, g.transform); v.token.FillLight(.06f); v.token.Landed = () => sound.At("token/fall", v.transform.position, 1, .85f); v.smoke = Effects.Smoke(a, g.transform, new Color(.01f, .01f, .014f, .4f), 7, 1.1f); v.smoke.Stop(); return v;
        }
        /// <summary>The card of one particular creature, in place of the one for its kind.</summary>
        public string Particular;
        string TokenOf(Look l) => l is Look.Beast or Look.Dead && Particular != null ? Particular : l switch { Look.Beast => "Werewolf", Look.Vampire => "Vampire", Look.Possessed => "Possessed" + avatar, Look.Dead => "Revenant", Look.Ghost => "Ghost", Look.Shapeless => "Shapeshifter", Look.Mourner => "Banshee", Look.Shade => "Shadow", _ => avatar };
        /// <summary>Puts on somebody else's face: the living figure is another person from now on.</summary>
        public void Wear(string face) { avatar = face; Become(Look.Living); }
        public void Become(Look l) { token.Show(TokenOf(l)); Settle(l); }
        void Settle(Look l) { Current = l; unrest = l switch { Look.Possessed => .28f, Look.Ghost => .06f, Look.Beast => .05f, Look.Shapeless => .16f, Look.Mourner => .04f, Look.Shade => .09f, _ => 0 }; token.FillLight(l is Look.Beast or Look.Vampire or Look.Dead or Look.Possessed or Look.Shapeless ? .2f : l == Look.Mourner ? .3f : l == Look.Shade ? .12f : .07f); if (l is Look.Dead or Look.Beast or Look.Shade) smoke.Play(); else smoke.Stop(); }
        /// <summary>The change itself, in front of the player. The callback runs at the moment the new shape shows.</summary>
        public IEnumerator Change(Look l, Func<float> speed, Action atSwap) { yield return token.Transform(TokenOf(l), speed, atSwap); Settle(l); }

        public void Pose(string s, float seconds = 0)
        {
            if (fallen) return; act = seconds; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            switch (s) { case "Angry": token.Lean(f, 8); token.Tremble(.4f); break; case "Hurt": token.Push(-f, 170); token.Tremble(.6f); break; case "Talk" or "Wave": token.Push(f, 40); break; default: token.Lean(default, 0); break; }
        }
        public void Hit(Vector3 from) => token.Hit(from);
        public void Strike(Vector3 at, float reach) { Face(at); token.Strike(at, reach); }
        public void Place(Cell c) { At = c; transform.position = Layout.World(c); }
        public void Sidestep(Vector3 by) { StartCoroutine(Dodge(by)); }
        IEnumerator Dodge(Vector3 by) { token.Push(by, 120); for (float t = 0; t < 1; t += Time.deltaTime / .55f) { token.Offset = by * Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI); yield return null; } token.Offset = default; }
        public void Face(Vector3 p) { var d = p - transform.position; if (d.x * d.x + d.z * d.z > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        public void FaceYaw(float y) => yaw = y;
        public void Appear(float amount = 1, float speed = 3) { gameObject.SetActive(true); target = amount; rate = speed; if (!Airy) presence = amount; }
        bool Airy => Current is Look.Ghost or Look.Mourner or Look.Shade;
        public void Vanish(float speed = 2.4f) { target = 0; rate = speed; if (Current == Look.Living) gameObject.SetActive(false); smoke.Stop(); }
        public void Unrest(float u) => unrest = u * .5f;
        public void Jitter(float s) => token.Tremble(s);
        public void Fall() { fallen = true; token.Fall(true); smoke.Stop(); unrest = 0; }
        public void Visible(bool on) { hidden = !on; token.Visible(on); }
        public void Snap() { token.Heading = yaw; token.Snap(); }

        /// <summary>Walks, stalks or runs along a path. What it sounds like depends on what it is and on the floor.</summary>
        public IEnumerator Walk(List<Cell> path, Func<float> speed, float pace = 1.9f, bool run = false, bool hauling = false)
        {
            Moving = true; float foot = 0, scrape = 9, swing = run ? 1.5f : Current == Look.Dead ? 2.4f : 1;
            foreach (var c in path)
            {
                Vector3 from = transform.position, to = Layout.World(c); var d = to - from; if (Mathf.Abs(d.x) + Mathf.Abs(d.z) > .01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; float len = new Vector2(d.x, d.z).magnitude, t = 0; token.Lean(f, run ? 11 : hauling ? 7 : 3);
                while (t < 1)
                {
                    float s = speed(), tug = hauling ? .35f + 1.1f * Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) : 1, m = Time.deltaTime * pace * tug * s; t += m / Mathf.Max(len, .01f); transform.position = Vector3.Lerp(from, to, t); token.Step(m * (run ? .6f : 1), swing); foot += m; scrape += m;
                    if (!hidden && foot > (run ? 1.5f : .95f)) { foot = 0; string on = Current switch { Look.Beast => "wolf/step", Look.Vampire => "vampire/step", Look.Dead => "revenant/step", Look.Shapeless => "shifter/step", Look.Mourner => "banshee/hem", Look.Shade => "shadow/step", Look.Ghost => null, _ => "" }; if (on == "") sound.Step(c, transform.position); else if (on != null) sound.At(on, transform.position, .8f, 1, 24); }
                    if (hauling && scrape > 2.4f) { scrape = 0; sound.At("capture/drag", Haul, .9f, 1, 30); } yield return null;
                }
                At = c;
            }
            Moving = false; token.Lean(default, 0); token.Push(Quaternion.Euler(0, yaw, 0) * Vector3.forward, 50);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (act > 0 && (act -= dt) <= 0 && !Moving) token.Lean(default, 0); token.Heading = yaw; if (unrest > 0) token.Tremble(unrest * (Current == Look.Possessed ? .6f + .9f * Mathf.PerlinNoise(Time.time * 1.7f, 4) : 1));
            presence = Mathf.MoveTowards(presence, target, dt * rate); if (presence <= 0 && target <= 0) { gameObject.SetActive(false); return; } token.Presence(Airy ? Mathf.Lerp(.3f, .97f, presence) * Mathf.Min(1, presence * 4) : presence, Current == Look.Ghost ? .5f + .12f * Mathf.Sin(Time.time * 2.1f) : Current == Look.Mourner ? .26f + .1f * Mathf.Sin(Time.time * 1.3f) : 0);
        }
    }
}

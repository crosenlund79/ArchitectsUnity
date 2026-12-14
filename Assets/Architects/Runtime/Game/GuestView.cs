using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>The Guest is never seen walking. It is only ever somewhere, standing, and then somewhere else.</summary>
    public sealed class GuestView : MonoBehaviour
    {
        Animator anim; Renderer[] rs; MaterialPropertyBlock block; float presence, target, unrest, rate = 3, tilt; Transform head; ParticleSystem smoke; static readonly int P = Shader.PropertyToID("_Presence"), U = Shader.PropertyToID("_Unrest"); static readonly (string s, float t)[] Poses = { ("Still", .02f), ("Still", .31f), ("Still", .64f), ("Listen", .45f), ("Still", .85f) };
        public bool Shown => target > 0; public Cell At { get; private set; }
        public static GuestView Make(ViewAssets a, Transform parent)
        {
            var g = new GameObject("The Guest"); g.transform.SetParent(parent, false); var v = g.AddComponent<GuestView>(); var b = Instantiate(a.Guest, g.transform); v.anim = b.GetComponent<Animator>(); v.anim.runtimeAnimatorController = a.MaleMoves; v.anim.applyRootMotion = false; v.anim.speed = 0; v.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; b.transform.localScale = new Vector3(.9f, 1.3f, .9f);
            v.rs = b.GetComponentsInChildren<Renderer>(); foreach (var r in v.rs) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = m[i] && m[i].name.Contains("head") ? a.GuestHead : a.GuestBody; r.sharedMaterials = m; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; }
            v.head = v.anim.GetBoneTransform(HumanBodyBones.Head); v.block = new MaterialPropertyBlock(); v.smoke = Effects.Smoke(a, g.transform, new Color(.01f, .01f, .014f, .5f), 16, 1.1f); g.SetActive(false); return v;
        }
        public void Show(Cell c, Vector3 lookAt, float agitation)
        {
            At = c; gameObject.SetActive(true); transform.position = Layout.World(c); var d = lookAt - transform.position; d.y = 0; if (d.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(d); var p = Poses[Random.Range(0, Poses.Length)]; anim.Play(p.s, 0, p.t); anim.Update(0); tilt = Random.Range(-24f, 24f); target = 1; presence = Mathf.Max(presence, .45f); unrest = agitation; rate = 4; smoke.Play();
        }
        public void Calm(float u) => unrest = u;
        public void Leave(float speed = 2.4f) { target = 0; rate = speed; smoke.Stop(); }
        public void Dissolve() { target = 0; rate = .32f; unrest = 1; }
        public void Visible(bool on) { foreach (var r in rs) r.forceRenderingOff = !on; }
        void LateUpdate()
        {
            presence = Mathf.MoveTowards(presence, target, Time.deltaTime * rate); if (presence <= 0 && target <= 0) { gameObject.SetActive(false); return; }
            head.rotation = Quaternion.AngleAxis(tilt, transform.forward) * head.rotation; head.localScale = new Vector3(1, .88f, 1); block.SetFloat(P, presence); block.SetFloat(U, unrest + Mathf.Max(0, 1 - presence) * .5f); foreach (var r in rs) for (int i = 0; i < r.sharedMaterials.Length; i++) r.SetPropertyBlock(block);
        }
    }
}

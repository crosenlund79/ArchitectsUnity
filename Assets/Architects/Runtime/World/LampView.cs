using UnityEngine;

namespace Architects.World
{
    /// <summary>A lamp fixture matched to the rules by id. Flicker is presentation only.</summary>
    public sealed class LampView : MonoBehaviour
    {
        public int Id; public Light[] Lights; public Renderer[] Glow; public Color Emission = Color.white; float[] full; float flicker, level; bool on; MaterialPropertyBlock block; static readonly int Em = Shader.PropertyToID("_EmissionColor");
        void Awake() { full = new float[Lights.Length]; for (int i = 0; i < full.Length; i++) full[i] = Lights[i].intensity; block = new MaterialPropertyBlock(); Apply(0); }
        public void Set(bool lit, bool instant) { on = lit; if (instant) { level = on ? 1 : 0; Apply(level); } }
        public void Flicker(float seconds) => flicker = Mathf.Max(flicker, seconds);
        public bool Lit => on; /// <summary>Where the light comes from.</summary>
        public Vector3 Centre => Glow.Length > 0 && Glow[0] ? Glow[0].bounds.center : Lights.Length > 0 && Lights[0] ? Lights[0].transform.position : transform.position;
        void Update()
        {
            if (flicker <= 0 && Mathf.Approximately(level, on ? 1 : 0)) return;
            flicker -= Time.deltaTime; level = Mathf.MoveTowards(level, on ? 1 : 0, Time.deltaTime * 9);
            Apply(flicker > 0 && on ? level * (Mathf.PerlinNoise(Time.time * 23, Id * 7.1f) > .45f ? 1 : .12f) : level);
        }
        void Apply(float k)
        {
            for (int i = 0; i < Lights.Length; i++) { Lights[i].intensity = full[i] * k; Lights[i].enabled = k > .01f; }
            block.SetColor(Em, Emission * k); foreach (var r in Glow) if (r) r.SetPropertyBlock(block);
        }
    }
}

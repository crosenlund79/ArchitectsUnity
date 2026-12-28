using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.Networking;

namespace Architects.Game
{
    /// <summary>
    /// One entry point for sound, keyed by logical name ("door/open"). Numbered clips are variants. custom/audio/&lt;name&gt;.ogg|.wav beside the
    /// executable overrides a packaged clip. Anything missing is silent and logged once; nothing waits for audio.
    /// </summary>
    public sealed class SoundStage : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> clips = new(); readonly Dictionary<string, List<string>> variants = new(); readonly Dictionary<string, string> last = new(); readonly HashSet<string> warned = new();
        readonly List<(AudioSource s, AudioLowPassFilter f)> pool = new(); readonly Dictionary<string, Bed> beds = new(); Transform ear; AudioReverbZone room; Func<TacticalMap> map; float hush, next = 6; public float Tension; public float Master { get => AudioListener.volume; set => AudioListener.volume = value; }
        sealed class Bed { public AudioSource S; public AudioLowPassFilter F; public float Target, Cut = 22000; }

        public static SoundStage Make(ViewAssets a, Transform parent)
        {
            var g = new GameObject("Sound"); g.transform.SetParent(parent, false); var s = g.AddComponent<SoundStage>(); foreach (var c in a.Sounds) if (c.Clip) s.clips[c.Name] = c.Clip; s.Synthesise();
            foreach (var n in s.clips.Keys.ToList()) s.Index(n); var e = new GameObject("Ear"); e.transform.SetParent(g.transform, false); e.AddComponent<AudioListener>(); s.ear = e.transform; s.room = e.AddComponent<AudioReverbZone>(); s.room.minDistance = 60; s.room.maxDistance = 80; s.room.reverbPreset = AudioReverbPreset.Forest; s.StartCoroutine(s.Custom()); return s;
        }
        void Index(string n) { int u = n.LastIndexOf('_'); string k = u > 0 && int.TryParse(n[(u + 1)..], out _) ? n[..u] : n; if (!variants.TryGetValue(k, out var l)) variants[k] = l = new(); if (!l.Contains(n)) l.Add(n); }

        IEnumerator Custom()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "custom", "audio"); if (!Directory.Exists(dir)) yield break;
            foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant(); if (ext != ".ogg" && ext != ".wav") continue; string n = Path.ChangeExtension(Path.GetRelativePath(dir, f), null).Replace('\\', '/');
                using var r = UnityWebRequestMultimedia.GetAudioClip(new Uri(f).AbsoluteUri, ext == ".ogg" ? AudioType.OGGVORBIS : AudioType.WAV); yield return r.SendWebRequest(); AudioClip c = null; if (r.result == UnityWebRequest.Result.Success) try { c = DownloadHandlerAudioClip.GetContent(r); } catch (Exception) { }
                if (c && c.length > 0) { clips[n] = c; Index(n); Debug.Log("Custom sound " + n); } else Debug.LogWarning("Custom sound could not be read, using the packaged clip: " + n);
            }
        }

        AudioClip Find(string key)
        {
            if (!variants.TryGetValue(key, out var l)) { if (warned.Add(key)) Debug.LogWarning("No sound for " + key); return null; } string pick = l[UnityEngine.Random.Range(0, l.Count)]; if (l.Count > 1 && last.TryGetValue(key, out var p) && p == pick) pick = l[(l.IndexOf(pick) + 1) % l.Count]; last[key] = pick; return clips[pick];
        }

        public void Attach(Func<TacticalMap> m) => map = m;
        public void Listen(Vector3 at, float yaw) => ear.SetPositionAndRotation(at + Vector3.up * 1.6f, Quaternion.Euler(0, yaw, 0));
        static Cell CellAt(Vector3 p) => new(Mathf.Clamp(Mathf.FloorToInt(p.x), 0, Layout.W - 1), Mathf.Clamp(Mathf.FloorToInt(p.z), 0, Layout.H - 1), p.y > 3.2f ? 1 : 0);

        (AudioSource, AudioLowPassFilter) Voice()
        {
            foreach (var v in pool) if (!v.s.isPlaying) return v; if (pool.Count > 22) return pool[0]; var g = new GameObject("Voice"); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; var f = g.AddComponent<AudioLowPassFilter>(); pool.Add((s, f)); return (s, f);
        }
        public void Ui(string key, float vol = .5f, float pitch = 1) { var c = Find(key); if (!c) return; var (s, f) = Voice(); f.enabled = false; s.spatialBlend = 0; s.reverbZoneMix = 0; s.pitch = pitch; s.PlayOneShot(c, vol); }

        /// <summary>The tail of something already heard, such as the radio closing.</summary>
        public void Later(string key, float seconds, float vol) { if (later <= 0) { later = seconds; laterKey = key; laterVol = vol; } }
        float later, laterVol; string laterKey;

        /// <summary>Plays in the world. Walls, closed doors and floors between it and the listener dull it.</summary>
        public void At(string key, Vector3 p, float vol = 1, float pitch = 1, float reach = 22)
        {
            var c = Find(key); if (!c) return; var (s, f) = Voice(); s.transform.position = p; s.spatialBlend = .92f; s.reverbZoneMix = 1; s.minDistance = 2.2f; s.maxDistance = reach; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0; s.pitch = pitch * UnityEngine.Random.Range(.95f, 1.05f); float m = Muffle(p); f.enabled = m > 0; f.cutoffFrequency = Mathf.Lerp(6500, 480, m); s.clip = c; s.volume = vol * (1 - m * .45f); s.Play();
        }
        float Muffle(Vector3 p)
        {
            var m = map?.Invoke(); if (m == null) return 0; Cell a = CellAt(ear.position - Vector3.up * 1.6f), b = CellAt(p); if (a.L != b.L) return .85f; if (m.RoomOf(a) == m.RoomOf(b) || m.Sight(a, b)) return 0; return m.Outdoors(a) != m.Outdoors(b) ? .75f : .5f;
        }
        public void Step(Cell c, Vector3 p)
        {
            char r = Layout.RoomAt(c.X, c.Z, c.L); string on = r == 'P' ? "step/wood" : Layout.IsOutdoors(r) ? Layout.NameOf(c) is "driveway" or "road" ? "step/gravel" : "step/outdoor" : Layout.Site.HardFloors.IndexOf(r) >= 0 ? "step/tile" : "step/wood"; At(on, p, .34f, 1, 14);
        }

        public void Loop(string key, float vol, Vector3? at = null, float reach = 12)
        {
            if (!beds.TryGetValue(key, out var b)) { if (vol <= 0) return; var c = Find(key); if (!c) return; var g = new GameObject("Bed " + key); g.transform.SetParent(transform, false); b = new Bed { S = g.AddComponent<AudioSource>(), F = g.AddComponent<AudioLowPassFilter>() }; b.S.clip = c; b.S.loop = true; b.S.volume = 0; b.S.dopplerLevel = 0; b.S.time = UnityEngine.Random.Range(0, c.length * .9f); b.S.Play(); beds[key] = b; }
            b.Target = vol; if (at is { } p) { b.S.transform.position = p; b.S.spatialBlend = 1; b.S.minDistance = 1.5f; b.S.maxDistance = reach; b.S.rolloffMode = AudioRolloffMode.Linear; b.Cut = Mathf.Lerp(22000, 500, Muffle(p)); }
        }
        /// <summary>Lets every bed fade; whoever comes next starts the ones they need.</summary>
        public void Quiet() { foreach (var b in beds.Values) b.Target = 0; }
        /// <summary>Deliberate silence: every bed drops away for a while.</summary>
        public void Hush(float seconds) => hush = seconds;

        public void Night(bool outdoors, bool calm)
        {
            var acoustics = outdoors ? AudioReverbPreset.Forest : AudioReverbPreset.Livingroom; if (room.reverbPreset != acoustics) room.reverbPreset = acoustics;
            float d = calm ? 0 : Tension; Loop("ambient/wind", outdoors ? .34f : .12f); Loop("ambient/forest_bed", outdoors ? .34f * (1 - d * .5f) : .05f); Loop("town/crickets", outdoors ? .2f * Mathf.Clamp01(1 - d * 2.2f) : .03f * Mathf.Clamp01(1 - d * 2.2f)); Loop("bed/house", outdoors ? 0 : .3f); Loop("bed/woods", outdoors ? .3f : 0); Loop("ambient/tension", calm ? 0 : Mathf.Clamp01((d - .22f) * 1.1f) * .5f); Loop("synth/sub", Mathf.Clamp01((d - .45f) * 1.5f) * .4f);
            foreach (var k in new[] { "ambient/wind", "ambient/forest_bed", "town/crickets" }) if (beds.TryGetValue(k, out var b)) b.Cut = outdoors ? 22000 : 900;
            if ((next -= Time.deltaTime) > 0 || hush > 0) return; next = UnityEngine.Random.Range(9f, 24f); var off = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0) * Vector3.forward;
            float roll = UnityEngine.Random.value; if (outdoors) { if (d < .35f && roll < .5f) At(roll < .3f ? "ambient/owl" : "ambient/wildlife", ear.position + off * 11, .4f); else At(roll < .7f ? "night/branch" : roll < .88f ? "night/brush" : "night/shed", ear.position + off * 11, .35f + d * .4f, 1, 26); return; }
            // an occupied house is only old; one that is being listened to does more than creak
            if (calm || d < .3f) At(roll < .6f ? "ambient/creak" : roll < .85f ? "house/pipes" : "house/groan", ear.position + off * 5, .3f); else if (roll < .24f) At("house/footsteps_above", ear.position + Vector3.up * 3 + off * 2, .35f + d * .4f); else At(roll < .42f ? "house/scratch" : roll < .58f ? "house/knock" : roll < .72f ? "house/rattle" : "house/groan", ear.position + off * 6, .3f + d * .4f);
        }
        void Update()
        {
            hush -= Time.deltaTime; if (later > 0 && (later -= Time.deltaTime) <= 0) Ui(laterKey, laterVol); foreach (var b in beds.Values) { float t = hush > 0 ? 0 : b.Target; b.S.volume = Mathf.MoveTowards(b.S.volume, t, Time.deltaTime * (hush > 0 ? .9f : .16f)); b.F.cutoffFrequency = Mathf.MoveTowards(b.F.cutoffFrequency, b.Cut, Time.deltaTime * 14000); }
        }

        // ---- instrument tones are generated, so they need no files ------------------------------------------------

        void Synthesise()
        {
            const int R = 44100; AudioClip Make(string n, float len, Func<float, float> f) { var d = new float[(int)(len * R)]; for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)R); var c = AudioClip.Create(n, d.Length, 1, R, false); c.SetData(d, 0); if (!clips.ContainsKey(n)) clips[n] = c; return c; }
            float S(float hz, float t) => Mathf.Sin(t * hz * 6.2831853f); var r = new System.Random(5); float brown = 0;
            for (int n = 1; n <= 4; n++)
            {   // surfaces without a recording yet
                float heel = 150 + n * 14, toe = .07f + n * .006f, low = 0, gate = 0, held = 0; Make("step/tile_" + n, .3f, t => { float w = (float)r.NextDouble() * 2 - 1; low += (w - low) * .35f; float u = Mathf.Max(0, t - toe); return low * (Mathf.Exp(-t * 120) + (t > toe ? Mathf.Exp(-u * 95) * .55f : 0)) * .9f + S(heel, t) * Mathf.Exp(-t * 55) * .5f + S(1150, t) * Mathf.Exp(-t * 170) * .12f; });
                Make("step/gravel_" + n, .42f, t => { if (t >= gate) { gate = t + .004f + (float)r.NextDouble() * .016f; held = (float)r.NextDouble(); } float w = (float)r.NextDouble() * 2 - 1; low += (w - low) * .5f; float e = Mathf.Sin(Mathf.Clamp01(t / .42f) * Mathf.PI); return low * held * held * e * .75f + S(85, t) * Mathf.Exp(-t * 40) * .35f; });
            }
            for (int k = 0; k <= 5; k++) { int kk = k; float gap = Mathf.Lerp(.5f, .062f, k / 5f), hz = 620 + k * 150; Make("synth/emf" + (char)('a' + k), 1.5f, t => { float p = t % gap; return kk == 0 ? S(70, t) * .06f * (1 - t / 1.5f) : S(hz, t) * Mathf.Sign(S(hz * .5f, t)) * Mathf.Exp(-p * 46) * .3f * Mathf.Clamp01((1.5f - t) * 8); }); }
            Make("synth/uv", 1.5f, t => (S(119, t) * .5f + Mathf.Sign(S(238, t)) * .12f + S(4800, t) * .03f) * Mathf.Sin(t / 1.5f * Mathf.PI) * .3f);
            Make("synth/flash", .9f, t => ((float)r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 38) * .8f + S(3200 + t * 5200, t) * .05f * Mathf.Clamp01(t * 5) * (.9f - t)); Make("synth/fail", .5f, t => ((float)r.NextDouble() * 2 - 1) * (S(17, t) > .2f ? 1 : 0) * Mathf.Exp(-t * 7) * .3f + S(90, t) * Mathf.Exp(-t * 9) * .3f);
            Make("synth/verse", 4, t => { float e = Mathf.Min(t * 1.6f, 1) * Mathf.Exp(-Mathf.Max(0, t - .6f) * .9f); return (S(73.4f, t) * .5f + S(110, t) * .28f + S(146.8f, t + .0007f * S(5, t)) * .2f + S(220.6f, t) * .08f) * e * .62f; }); Make("synth/reverse", 1.6f, t => (S(58, t) * .6f + ((float)r.NextDouble() * 2 - 1) * .18f) * Mathf.Pow(t / 1.6f, 3) * .8f * Mathf.Clamp01((1.6f - t) * 40));
            Make("synth/sub", 12, t => { brown = brown * .995f + ((float)r.NextDouble() * 2 - 1) * .02f; float edge = Mathf.Clamp01(Mathf.Min(t, 12 - t) * 1.5f); return (S(36, t) * .5f * (.7f + .3f * S(.25f, t)) + S(41.5f, t) * .28f + brown) * edge * .6f; }); Make("synth/banish", 6, t => (S(55 - t * 3.4f, t) * .5f + S(220 + S(.7f, t) * 2, t) * .16f + S(330, t) * .12f + ((float)r.NextDouble() * 2 - 1) * .2f * Mathf.Exp(-t * 2)) * Mathf.Min(1, t * 3) * Mathf.Exp(-t * .55f) * .85f);
        }
    }
}

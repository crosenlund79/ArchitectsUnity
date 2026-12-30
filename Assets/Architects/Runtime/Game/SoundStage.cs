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
    /// What tells the player something (<see cref="Telling"/>) is never cut off by lesser sounds, and the beds make room for it. Beds come and go: silence is part of the night.
    /// </summary>
    public sealed class SoundStage : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> clips = new(); readonly Dictionary<string, List<string>> variants = new(); readonly Dictionary<string, string> last = new(); readonly HashSet<string> warned = new();
        readonly List<Voice> pool = new(); readonly Dictionary<string, Bed> beds = new(); readonly SoundPaths paths = new(); readonly int[] sizes = new int[128 * Layout.Levels]; Transform ear; AudioReverbZone room; Func<TacticalMap> map; Site sized;
        float hush, next = 6, duck, look, breath = 40; bool lull; public float Tension; public float Master { get => AudioListener.volume; set => AudioListener.volume = value; } /// <summary>The player's own level for rooms, weather and distant noises.</summary>
        public float Atmosphere = 1;
        sealed class Bed { public AudioSource S; public AudioLowPassFilter F; public float Target, Cut = 22000; public bool Placed; }
        /// <summary>One sounding source. The place is where it really is; the source itself stands where it is heard from.</summary>
        sealed class Voice { public AudioSource S; public AudioLowPassFilter F; public Vector3 At; public float Volume, Reach, Began; public bool World, Tells; public string Key; }
        const int Voices = 28; static readonly string[] Tells = { "wolf/", "vampire/", "possessed/", "revenant/", "ghost/", "capture/", "counter/", "field/", "hunter/", "impact/", "door/slam", "door/burst", "radio/urgent" };
        /// <summary>Sounds the player has to hear: what the entity and the team do to one another.</summary>
        static bool Telling(string key) { foreach (var t in Tells) if (key.StartsWith(t, StringComparison.Ordinal)) return true; return false; }

        public static SoundStage Make(ViewAssets a, Transform parent)
        {
            var g = new GameObject("Sound"); g.transform.SetParent(parent, false); var s = g.AddComponent<SoundStage>(); foreach (var c in a.Sounds) if (c.Clip) s.clips[c.Name] = c.Clip; s.Synthesise();
            foreach (var n in s.clips.Keys.ToList()) s.Index(n); var e = new GameObject("Ear"); e.transform.SetParent(g.transform, false); e.AddComponent<AudioListener>(); s.ear = e.transform; s.room = e.AddComponent<AudioReverbZone>(); s.room.minDistance = 60; s.room.maxDistance = 80; s.room.reverbPreset = AudioReverbPreset.User; s.StartCoroutine(s.Custom()); return s;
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
        Cell EarCell => CellAt(ear.position - Vector3.up * 1.6f);

        // ---- single sounds -------------------------------------------------------------------------------------------

        /// <summary>A free source; when every one is busy the oldest that tells nothing gives way, and a sound that tells nothing itself is dropped rather than cut one that does.</summary>
        Voice Free(string key)
        {
            bool tells = Telling(key); Voice old = null, any = null; int same = 0; foreach (var v in pool) { if (!v.S.isPlaying) { any ??= v; continue; } if (v.Key == key && Time.unscaledTime - v.Began < .07f) same++; if (!v.Tells && (old == null || v.Began < old.Began)) old = v; } if (same >= 2) return null;
            if (any == null && pool.Count < Voices) { var g = new GameObject("Voice"); g.transform.SetParent(transform, false); any = new Voice { S = g.AddComponent<AudioSource>(), F = g.AddComponent<AudioLowPassFilter>() }; any.S.playOnAwake = false; any.S.dopplerLevel = 0; any.S.rolloffMode = AudioRolloffMode.Custom; any.S.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Fall); pool.Add(any); }
            any ??= old; if (any == null) return null; any.S.Stop(); any.Key = key; any.Tells = tells; any.Began = Time.unscaledTime; return any;
        }
        /// <summary>Quick to fall at first and then slowly to nothing at the reach: near and far are told apart, and far is still there.</summary>
        static readonly AnimationCurve Fall = new(new Keyframe(0, 1), new Keyframe(.09f, 1, 0, -5.5f), new Keyframe(.25f, .5f, -1.9f, -1.9f), new Keyframe(.55f, .2f, -.65f, -.65f), new Keyframe(1, 0, -.2f, 0));

        void Flat(string key, float vol, float pitch, float pan, float cut) { var c = Find(key); if (!c || Free(key) is not { } v) return; v.World = false; v.F.enabled = cut > 0; v.F.cutoffFrequency = cut > 0 ? cut : 22000; v.S.spatialBlend = 0; v.S.panStereo = pan; v.S.reverbZoneMix = 0; v.S.pitch = pitch; v.S.volume = vol; v.S.clip = c; v.S.Play(); if (v.Tells) Duck(c.length); }
        public void Ui(string key, float vol = .5f, float pitch = 1) => Flat(key, vol, pitch, 0, 0);
        /// <summary>From somewhere else in the building: to one side, and dulled by the walls between.</summary>
        public void Aside(string key, float vol, float cut = 1100) => Flat(key, vol * Atmosphere, UnityEngine.Random.Range(.96f, 1.04f), UnityEngine.Random.Range(-.75f, .75f), cut);
        void Duck(float seconds) => duck = Mathf.Max(duck, Mathf.Clamp(seconds, .6f, 2.8f));

        /// <summary>The tail of something already heard, such as the radio closing.</summary>
        public void Later(string key, float seconds, float vol) { if (later <= 0) { later = seconds; laterKey = key; laterVol = vol; } }
        float later, laterVol; string laterKey;

        /// <summary>Plays in the world. Walls, closed doors and floors between it and the listener dull it, for as long as it lasts.</summary>
        public void At(string key, Vector3 p, float vol = 1, float pitch = 1, float reach = 22)
        {
            var c = Find(key); if (!c || Free(key) is not { } v) return; v.At = p; v.World = true; v.Volume = vol * UnityEngine.Random.Range(.9f, 1); v.Reach = reach; v.S.spatialBlend = .94f; v.S.spread = 24; v.S.panStereo = 0; v.S.minDistance = 1; v.S.maxDistance = reach; v.S.pitch = pitch * UnityEngine.Random.Range(.95f, 1.05f); v.S.clip = c; v.F.enabled = true; Place(v, true); v.S.Play(); if (v.Tells) Duck(c.length);
        }
        /// <summary>Puts a source where it is heard from: at the opening the sound comes through, as far off as it has travelled.</summary>
        void Place(Voice v, bool now)
        {
            var (cut, gain, at, far) = Heard(v.At); float k = now ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 9); v.S.transform.position = Vector3.Lerp(v.S.transform.position, at, k); v.F.cutoffFrequency = Mathf.Lerp(v.F.cutoffFrequency, cut, k); v.S.volume = Mathf.Lerp(v.S.volume, v.Volume * gain, k); v.S.reverbZoneMix = Mathf.Lerp(.55f, 1.08f, far / v.Reach);
        }
        (float cut, float gain, Vector3 at, float far) Heard(Vector3 p)
        {
            var e = ear.position; float straight = Vector3.Distance(e, p); var m = map?.Invoke(); if (m == null) return (22000, 1, p, straight); paths.Update(m, EarCell); var (loss, metres, through) = paths.From(CellAt(p)); if (through is not { } t) return (loss > 0 ? Cut(loss) : 22000, Mathf.Exp(-loss / 95), p, straight);
            var way = Layout.World(t) + Vector3.up * 1.2f - e; var line = p - e; float far = Mathf.Max(straight, metres); var d = way.sqrMagnitude < .3f ? line.normalized : Vector3.Slerp(line.normalized, way.normalized, loss > 100 ? .35f : .8f); return (loss > 0 ? Cut(loss) : 7500, Mathf.Exp(-loss / 95) * .92f, e + d * far, far);
        }
        static float Cut(float loss) => Mathf.Max(420, 14000 * Mathf.Exp(-loss / 25));

        public void Step(Cell c, Vector3 p)
        {
            char r = Layout.RoomAt(c.X, c.Z, c.L); string on = r == 'P' ? "step/wood" : Layout.IsOutdoors(r) ? Layout.NameOf(c) is "driveway" or "road" ? "step/gravel" : "step/outdoor" : Layout.Site.HardFloors.IndexOf(r) >= 0 ? Layout.Site.Key is "Chapel" or "Mill" ? "step/stone" : "step/tile" : "step/wood"; At(on, p, .62f, 1, 16);
        }

        // ---- beds ----------------------------------------------------------------------------------------------------

        public void Loop(string key, float vol, Vector3? at = null, float reach = 12)
        {
            if (!beds.TryGetValue(key, out var b)) { if (vol <= 0) return; var c = Find(key); if (!c) return; var g = new GameObject("Bed " + key); g.transform.SetParent(transform, false); b = new Bed { S = g.AddComponent<AudioSource>(), F = g.AddComponent<AudioLowPassFilter>() }; b.S.clip = c; b.S.loop = true; b.S.volume = 0; b.S.dopplerLevel = 0; b.S.reverbZoneMix = 0; b.S.time = UnityEngine.Random.Range(0, c.length * .9f); b.S.Play(); beds[key] = b; }
            b.Target = vol; if (at is { } p) { b.Placed = true; var (cut, gain, from, _) = Heard(p); b.S.transform.position = from; b.S.spatialBlend = 1; b.S.minDistance = 1.5f; b.S.maxDistance = reach; b.S.rolloffMode = AudioRolloffMode.Linear; b.Cut = cut; b.Target *= gain; }
        }
        /// <summary>Lets every bed fade; whoever comes next starts the ones they need.</summary>
        public void Quiet() { foreach (var b in beds.Values) b.Target = 0; }
        /// <summary>Deliberate silence: every bed drops away for a while.</summary>
        public void Hush(float seconds) => hush = Mathf.Max(hush, seconds);
        /// <summary>The beds come and go by themselves: a stretch of weather, then almost nothing for a while. 1 or a trace.</summary>
        float Breath(float d) { if ((breath -= Time.deltaTime) <= 0) { lull = !lull; breath = lull ? UnityEngine.Random.Range(16f, 34f) : UnityEngine.Random.Range(24f, 48f) * (1 - d * .4f); } return lull ? .22f : 1; }

        public void Night(bool outdoors, bool calm)
        {
            float d = calm ? 0 : Tension, b = Breath(d); Acoustics(outdoors); Loop("ambient/wind", (outdoors ? .34f : .10f) * b); Loop("bed/house", outdoors ? 0 : .30f * b); Loop("bed/woods", outdoors ? .42f * b : 0); if (beds.TryGetValue("ambient/wind", out var w)) w.Cut = outdoors ? 22000 : 800;
            // fear is not a drone: it swells and lets go, and is only constant once something is loose
            float swell = d > .9f ? 1 : Mathf.Clamp01(Mathf.Sin(Time.time * .21f) + .25f); Loop("ambient/tension", Mathf.Clamp01((d - .3f) * 1.2f) * .4f * swell); Loop("synth/sub", Mathf.Clamp01((d - .55f) * 1.8f) * .3f * swell);
            if ((next -= Time.deltaTime) > 0 || hush > 0) return; next = UnityEngine.Random.Range(13f, 34f) * (1 - d * .35f); var off = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0) * Vector3.forward; float roll = UnityEngine.Random.value, vol = Atmosphere;
            if (outdoors) { if (d < .35f && roll < .45f) At("night/owl", ear.position + off * 14, .7f * vol, 1, 34); else At(roll < .72f ? "night/branch" : roll < .9f ? "night/brush" : "night/shed", ear.position + off * 11, (.45f + d * .4f) * vol, 1, 28); return; }
            // an occupied house is only old; one that is being listened to does more than creak
            if (calm || d < .3f) At(roll < .3f ? "house/pipes" : "house/groan", ear.position + off * 6, .5f * vol); else if (roll < .24f) At("house/footsteps_above", ear.position + Vector3.up * 3 + off * 2, (.6f + d * .4f) * vol); else At(roll < .42f ? "house/scratch" : roll < .58f ? "house/knock" : roll < .72f ? "house/rattle" : "house/groan", ear.position + off * 6, (.45f + d * .4f) * vol);
        }

        /// <summary>The room answers by its size and what it is made of; out of doors hardly anything does.</summary>
        void Acoustics(bool outdoors)
        {
            var site = Layout.Site; if (sized != site) { sized = site; Array.Clear(sizes, 0, sizes.Length); for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { char q = Layout.RoomAt(x, z, l); if (q < 128) sizes[q + l * 128]++; } }
            var c = EarCell; char r = Layout.RoomAt(c.X, c.Z, c.L); int cells = r < 128 ? sizes[r + c.L * 128] : 30; bool hard = site.HardFloors.IndexOf(r) >= 0; float big = Mathf.InverseLerp(8, 90, cells), k = 1 - Mathf.Exp(-Time.deltaTime * 2.5f);
            float decay = outdoors ? 1.1f : Mathf.Lerp(.35f, 1.5f, big) * (hard ? 1.45f : 1), level = outdoors ? -2600 : Mathf.Lerp(-1500, -900, big) + (hard ? 350 : 0), bright = outdoors ? .4f : hard ? .85f : .5f, early = outdoors ? -4000 : hard ? -900 : -1600;
            room.decayTime = Mathf.Lerp(room.decayTime, decay, k); room.room = (int)Mathf.Lerp(room.room, level, k); room.roomHF = (int)Mathf.Lerp(room.roomHF, hard ? -700 : -1500, k); room.decayHFRatio = Mathf.Lerp(room.decayHFRatio, bright, k); room.reflections = (int)Mathf.Lerp(room.reflections, early, k); room.reflectionsDelay = Mathf.Lerp(.004f, .028f, big); room.reverb = (int)Mathf.Lerp(room.reverb, outdoors ? -1200 : -200, k); room.reverbDelay = Mathf.Lerp(.008f, .035f, big); room.diffusion = 100; room.density = 100; room.HFReference = 5000; room.LFReference = 250;
        }

        void Update()
        {
            float dt = Time.deltaTime; hush -= dt; duck -= dt; if (later > 0 && (later -= dt) <= 0) Ui(laterKey, laterVol); foreach (var v in pool) if (v.World && v.S.isPlaying) Place(v, false);
            foreach (var b in beds.Values) { float t = hush > 0 ? 0 : b.Target * Atmosphere * (duck > 0 && !b.Placed ? .4f : 1); b.S.volume = Mathf.MoveTowards(b.S.volume, t, dt * (hush > 0 ? .9f : duck > 0 ? .5f : .12f)); b.F.cutoffFrequency = Mathf.MoveTowards(b.F.cutoffFrequency, b.Cut, dt * 14000); if (t <= 0 && b.S.volume <= 0) { if (b.S.isPlaying) b.S.Pause(); } else if (!b.S.isPlaying) b.S.UnPause(); }
        }
        /// <summary>For checks: how many sources sound right now, and where the loudest world sound is heard from.</summary>
        public string Describe() => $"{pool.Count(v => v.S.isPlaying)} of {pool.Count} voices, beds " + string.Join(", ", beds.Where(b => b.Value.S.volume > .001f).Select(b => $"{b.Key} {b.Value.S.volume:0.00}")) + "; " + string.Join(", ", pool.Where(v => v.World && v.S.isPlaying).Select(v => $"{v.Key} at {v.At} heard from {v.S.transform.position} cut {v.F.cutoffFrequency:0} vol {v.S.volume:0.00}"));

        // ---- instrument tones are generated, so they need no files ------------------------------------------------

        void Synthesise()
        {
            const int R = 44100; AudioClip Make(string n, float len, Func<float, float> f) { var d = new float[(int)(len * R)]; for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)R); var c = AudioClip.Create(n, d.Length, 1, R, false); c.SetData(d, 0); if (!clips.ContainsKey(n)) clips[n] = c; return c; }
            float S(float hz, float t) => Mathf.Sin(t * hz * 6.2831853f); var r = new System.Random(5); float brown = 0;
            for (int k = 0; k <= 5; k++) { int kk = k; float gap = Mathf.Lerp(.5f, .062f, k / 5f), hz = 620 + k * 150; Make("synth/emf" + (char)('a' + k), 1.5f, t => { float p = t % gap; return kk == 0 ? S(70, t) * .06f * (1 - t / 1.5f) : S(hz, t) * Mathf.Sign(S(hz * .5f, t)) * Mathf.Exp(-p * 46) * .3f * Mathf.Clamp01((1.5f - t) * 8); }); }
            Make("synth/uv", 1.5f, t => (S(119, t) * .5f + Mathf.Sign(S(238, t)) * .12f + S(4800, t) * .03f) * Mathf.Sin(t / 1.5f * Mathf.PI) * .3f);
            Make("synth/flash", .9f, t => ((float)r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 38) * .8f + S(3200 + t * 5200, t) * .05f * Mathf.Clamp01(t * 5) * (.9f - t)); Make("synth/fail", .5f, t => ((float)r.NextDouble() * 2 - 1) * (S(17, t) > .2f ? 1 : 0) * Mathf.Exp(-t * 7) * .3f + S(90, t) * Mathf.Exp(-t * 9) * .3f);
            Make("synth/verse", 4, t => { float e = Mathf.Min(t * 1.6f, 1) * Mathf.Exp(-Mathf.Max(0, t - .6f) * .9f); return (S(73.4f, t) * .5f + S(110, t) * .28f + S(146.8f, t + .0007f * S(5, t)) * .2f + S(220.6f, t) * .08f) * e * .62f; }); Make("synth/reverse", 1.6f, t => (S(58, t) * .6f + ((float)r.NextDouble() * 2 - 1) * .18f) * Mathf.Pow(t / 1.6f, 3) * .8f * Mathf.Clamp01((1.6f - t) * 40));
            Make("synth/sub", 12, t => { brown = brown * .995f + ((float)r.NextDouble() * 2 - 1) * .02f; float edge = Mathf.Clamp01(Mathf.Min(t, 12 - t) * 1.5f); return (S(36, t) * .5f * (.7f + .3f * S(.25f, t)) + S(41.5f, t) * .28f + brown) * edge * .6f; }); Make("synth/banish", 6, t => (S(55 - t * 3.4f, t) * .5f + S(220 + S(.7f, t) * 2, t) * .16f + S(330, t) * .12f + ((float)r.NextDouble() * 2 - 1) * .2f * Mathf.Exp(-t * 2)) * Mathf.Min(1, t * 3) * Mathf.Exp(-t * .55f) * .85f);
        }
    }
}

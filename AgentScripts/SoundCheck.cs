// In Play Mode: records what the game really plays into Temp/sound/<name>.wav, one scene after another, and lists what was sounding. Look at it with a spectrogram: nobody hears it here.
using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text; using Architects.Game; using Architects.Strategy; using Architects.Tactics; using Architects.World; using Unity.Collections; using UnityEngine;
var app = Object.FindAnyObjectByType<App>(); var f = BindingFlags.NonPublic | BindingFlags.Instance; Directory.CreateDirectory("Temp/sound"); var o = new StringBuilder(); var snd = app.Sound; snd.Master = 1; snd.Atmosphere = 1; QualitySettings.vSyncCount = 0; int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
async System.Threading.Tasks.Task Record(string name, float seconds, System.Action<int> each)
{
    var all = new List<float>(); Time.captureFramerate = 30; AudioRenderer.Start(); int frames = (int)(seconds * 30);
    for (int i = 0; i < frames; i++) { each?.Invoke(i); int at = Time.frameCount; await Wait.Until(() => Time.frameCount > at); int n = AudioRenderer.GetSampleCountForCaptureFrame(); if (n <= 0) continue; using var b = new NativeArray<float>(n * ch, Allocator.Temp); AudioRenderer.Render(b); all.AddRange(b.ToArray()); if (i == frames / 2) o.AppendLine($"{name}: {snd.Describe()}"); }
    AudioRenderer.Stop(); Time.captureFramerate = 0; using var w = new BinaryWriter(File.Create($"Temp/sound/{name}.wav")); int hz = AudioSettings.outputSampleRate, bytes = all.Count * 2; w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(hz); w.Write(hz * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes); float top = 0; foreach (var x in all) { top = Mathf.Max(top, Mathf.Abs(x)); w.Write((short)(Mathf.Clamp(x, -1, 1) * 32767)); } o.AppendLine($"{name}: peak {top:0.00}, {all.Count / ch / (float)hz:0.0} s");
}
if (app.State == AppState.Mission)
{
    var v = app.View; var m = v.M; if (!m.Arrived) { m.Arrive(); } var ear = new Cell(-1, -1); var door = m.Map.Doors.First(d => d.A.L == 0 && !Layout.IsOutdoors(Layout.RoomAt(d.A.X, d.A.Z, 0)) && !Layout.IsOutdoors(Layout.RoomAt(d.B.X, d.B.Z, 0))); var far = new Cell(door.B.X * 2 - door.A.X, door.B.Z * 2 - door.A.Z, 0); Vector3 P(Cell c) => Layout.World(c) + Vector3.up;
    v.enabled = false; void Listen(Cell c, bool night) { snd.Listen(Layout.World(c), 0); if (night) snd.Night(Layout.IsOutdoors(Layout.RoomAt(c.X, c.Z, c.L)), true); }
    door.Open = true; await Record("door_open", 4, i => { Listen(door.A, false); if (i == 10) snd.At("wolf/growl", P(far), 1, 1, 30); if (i == 70) snd.At("field/revolver", P(far), 1, 1, 50); }); door.Open = false; await Record("door_shut", 4, i => { Listen(door.A, false); if (i == 10) snd.At("wolf/growl", P(far), 1, 1, 30); if (i == 70) snd.At("field/revolver", P(far), 1, 1, 50); });
    var yard = new Cell(Layout.Extraction.x, Layout.Extraction.y); await Record("yard", 16, i => Listen(yard, true)); await Record("indoors", 16, i => Listen(door.A, true));
    await Record("fight", 9, i => { Listen(door.A, true); if (i % 14 == 0 && i < 150) snd.Step(door.A.Step(0, 0), P(door.A)); if (i == 30) snd.At("wolf/roar", P(door.A) + Vector3.right * 4, 1, 1, 60); if (i == 75) snd.At("wolf/attack", P(door.A) + Vector3.right * 3, 1, 1, 40); if (i == 95) snd.At("hunter/hurt_woman", P(door.A) + Vector3.right, .75f, 1, 30); if (i == 130) snd.At("field/flash", P(door.A), 1, 1, 38); if (i == 160) snd.At("counter/revolver", P(door.A), 1, 1, 60); if (i == 200) snd.At("wolf/death", P(door.A) + Vector3.right * 3, 1, 1, 60); }); v.enabled = true;
}
else
{
    typeof(App).GetField("volatileRun", f).SetValue(app, true); if (app.State != AppState.Station) { app.NewCampaign(4242); await Wait.Until(() => app.State == AppState.Station); }
    foreach (var (room, s) in new[] { ("overview", 30f), ("listening", 16f), ("archive", 16f), ("workshop", 14f) }) { app.Station.Open(room); await Record("hq_" + room, s, null); }
}
QualitySettings.vSyncCount = 1; return o.ToString();

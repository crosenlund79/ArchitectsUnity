// Drives the running game for checks. Temp/play.txt holds one verb: brief | start [seed] | do <key> | goto x z l | end | state | level n | look x z dist yaw | sel n | journal
using System.IO; using System.Linq; using Architects.Game; using Architects.Tactics; using Architects.World; using UnityEngine; using System.Reflection;
float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
var app = Object.FindAnyObjectByType<App>(); var v = app.View; var a = File.ReadAllText("Temp/play.txt").Trim().Split(' '); object Call(object o, string n, params object[] p) => o.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, p); object Get(object o, string n) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
switch (a[0])
{
    case "brief": Call(app, "Brief"); break;
    case "start": if (a.Length > 1) app.GetType().GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, int.Parse(a[1])); Call(app, "StartMission"); break;
    case "do": v.Do(v.Options.Find(o => o.Key == a[1])); break;
    case "goto": var c = new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3])); v.M.Move(v.Selected, c); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
    case "face": v.M.Face(v.Selected, F(a[1])); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
    case "put": v.M.Hunters[int.Parse(a[1])].Cell = new Cell(int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4])); ((System.Collections.Generic.List<HunterView>)Get(v, "views"))[int.Parse(a[1])].Place(new Cell(int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]))); v.M.RelightTorches(); v.Select(v.M.Hunters[int.Parse(a[1])]); break;
    case "ap": foreach (var h in v.M.Hunters) h.Ap = 3; v.Refresh(); break;
    case "guest": v.M.Guest.Cell = new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3])); break;
    case "end": v.EndTurn(); break;
    case "level": v.SetLevel(int.Parse(a[1])); break;
    case "sel": v.Select(v.M.Hunters[int.Parse(a[1])]); break;
    case "look": v.Rig.Jump(new Vector3(F(a[1]), v.House.Level == 1 ? 3.3f : .3f, F(a[2])), F(a[4]), F(a[3])); break;
    case "show": { var g = (GuestView)Get(v, "guest"); var gc = new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3])); g.Show(gc, v.Rig.Cam.transform.position, a.Length > 4 ? F(a[4]) : .3f); Call(v, "Visibility"); break; }
    case "clues": foreach (var cl in v.M.Clues) { cl.Revealed = true; ((Effects)Get(v, "fx")).ShowClue(cl, cl.Kind != ClueKind.Sigil); } ((Effects)Get(v, "fx")).Cutaway(); return string.Join("; ", v.M.Clues.Select(x => $"{x.Kind} {x.Cell} {x.Title}"));
    case "journal": ((Hud)Get(app, "hud")).ToggleJournal(); break;
    case "menu": Call(app, "Pause"); break;
}
var m = v.M; if (m == null) return app.State.ToString(); return $"{app.State} busy {v.Busy} turn {m.Turn} D{m.Disturbance:0} guest {m.Guest.Cell} {m.Guest.Mode} | " + string.Join(" ", m.Hunters.Select(h => $"{h.Name}{h.Cell}ap{h.Ap}hp{h.Hp}{h.State}")) + " | " + string.Join(", ", v.Options.Select(o => o.Key + (o.Ok ? "" : "x"))) + $" | anchor {m.Anchor.Name} {m.Anchor.Cell} {m.Refuses}";

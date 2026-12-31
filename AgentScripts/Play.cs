// Drives the running game for checks. Temp/play.txt holds one verb:
// menu | case [seed] [Entity] | lesson <Aim> <Entity> <Site> <team> <seed> [plain] | test <Entity|Any> [seed] | team | go | arrive | do <key> | goto x z l | face yaw | put i x z l | ap | end | sel n | level n | look x z dist yaw | journal [tab] | pause | evidence | grapple i | hostile | hover <key> | tool i Kind | status Name | gear <n> (opens the menu of an item) | aim x z l | label x z l | lamp <n> | finding | esc | options | state
using System.IO; using System.Linq; using Architects.Game; using Architects.Tactics; using Architects.World; using UnityEngine; using UnityEngine.UIElements; using System.Reflection;
float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
var app = Object.FindAnyObjectByType<App>(); var v = app.View; var a = File.ReadAllText("Temp/play.txt").Trim().Split(' '); object Call(object o, string n, params object[] p) => o.GetType().GetMethod(n, B).Invoke(o, p); object Get(object o, string n) => o.GetType().GetField(n, B).GetValue(o);
EntityKind? Kind(string s) => System.Enum.TryParse<EntityKind>(s, out var k) ? k : null; var ui = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
switch (a[0])
{
    case "menu": app.BackToMenu(); break;
    case "read": if (a.Length > 1 && a[1] == "off") app.Reader.Close(); else if (a.Length > 1 && a[1] == "find") { app.Read(); ((TextField)Get(app.Reader, "find")).value = string.Join(" ", a.Skip(2)); } else app.Read(a.Length > 1 ? a[1] : null); break;
    case "fresh": foreach (var n in new[] { "brief", "pause", "results" }) ((VisualElement)Get(app, n)).style.display = DisplayStyle.None; app.StartCoroutine((System.Collections.IEnumerator)Call(app, "Load", new object[] { null })); break;
    case "case": app.OpenCase(app.Campaign.Live.ElementAt(a.Length > 1 ? int.Parse(a[1]) : 0)); break;
    case "team": Call(Get(app, "prep"), "Team"); break;
    case "go": Call(Get(app, "prep"), "Go"); break;
    case "test": Call(app, "Test", Kind(a[1]), a.Length > 2 ? int.Parse(a[2]) : 11); break;
    case "lesson": { void Put(string f, object x) => typeof(App).GetField(f, B).SetValue(app, x); var k = System.Enum.Parse<EntityKind>(a[2]); Put("testAim", System.Enum.Parse<Aim>(a[1])); Put("testSite", Sites.Get(a[3])); Put("testTeam", int.Parse(a[4])); Put("teaching", a.Length <= 6); Put("lesson", k); app.StopAllCoroutines(); Call(app, "Drive", (EntityKind?)k, int.Parse(a[5])); break; }
    case "whose": { void Put(string f, object x) => typeof(App).GetField(f, B).SetValue(app, x); Put("belongs", a[1] == "bound"); Put("meeting", a[1] == "meeting"); break; }   // before lesson: bound, meeting or nobody
    case "arrive": ui.Q(className: "arrive").style.display = DisplayStyle.None; Call(v, "Arrive"); break;
    case "do": v.Do(v.Options.Find(o => o.Key == a[1])); break;
    case "goto": v.M.Move(v.Selected, new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3]))); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
    case "face": v.M.Face(v.Selected, F(a[1])); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
    case "put": { int i = int.Parse(a[1]); var c = new Cell(int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4])); v.M.Hunters[i].Cell = c; ((System.Collections.Generic.List<HunterView>)Get(v, "views"))[i].Place(c); v.M.RelightTorches(); v.Select(v.M.Hunters[i]); break; }
    case "ap": foreach (var h in v.M.Hunters) h.Ap = 3; v.Refresh(); break;
    case "end": v.EndTurn(); break;
    case "level": v.SetLevel(int.Parse(a[1])); break;
    case "sel": v.Select(v.M.Hunters[int.Parse(a[1])]); break;
    case "look": v.Rig.Jump(new Vector3(F(a[1]), v.House.Level == 1 ? 3.3f : .3f, F(a[2])), F(a[4]), F(a[3])); break;
    case "journal": { var hud = (Hud)Get(app, "hud"); if (a.Length > 1) Call(hud, "Open", string.Join(" ", a.Skip(1))); else hud.ToggleJournal(); break; }
    case "pause": Call(app, "Pause"); break;
    case "evidence": { var fx = (Effects)Get(v, "fx"); foreach (var e in v.M.Evidence) { e.Found = true; fx.Evidence(e); } fx.Cutaway(); return string.Join("; ", v.M.Evidence.Select(x => $"{x.Kind} {x.Cell} {x.Title}")); }
    case "seize": typeof(Mission).GetMethod("Seize", B).Invoke(v.M, new object[] { v.M.Hunters[int.Parse(a[1])] }); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
    case "grapple": typeof(Mission).GetMethod("Grapple", B).Invoke(v.M, new object[] { v.M.Hunters[int.Parse(a[1])] }); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
    case "entity": { v.M.Entity.Cell = new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3])); ((FigureView)Get(v, "entity")).Place(v.M.Entity.Cell); v.Refresh(); break; }
    case "tool": { var h = v.M.Hunters[int.Parse(a[1])]; var k = System.Enum.Parse<ItemKind>(a[2]); if (h.Find(k) == null) h.Gear.Add(new Gear { Item = new Item { Id = -500 - (int)k - h.Id * 20, Kind = k }, Charges = 5 }); v.Refresh(); break; }
    case "status": v.M.Entity.Put(System.Enum.Parse<Status>(a[1])); v.Refresh(); break;
    case "hover": { var hud = (Hud)Get(app, "hud"); var o = v.Options.Find(x => x.Key == a[1]); hud.Tip(o.Why ?? o.Help); Call(hud, "Odds", o); return o.Preview; }
    case "gear": { var hud = (Hud)Get(app, "hud"); Call(hud, "Toggle", "gear" + v.Selected.Gear.OrderBy(g => g.Field).ElementAt(int.Parse(a[1])).Item.Id); break; }
    case "aim": { v.Do(v.Options.First(o => o.Aimed && o.Ok)); var b = v.M.BlastAt(v.Selected, new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3]))); ((Overlay)Get(v, "overlay")).Blast(b); ((Hud)Get(app, "hud")).Tip(b.Why ?? b.Text); if (a.Length > 4) { v.M.ThrowBang(v.Selected, b.At); v.CancelAim(); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); } break; }
    case "label": { var l = (RoomLabel)Get(v, "label"); l.Hover(new Cell(int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3])), v.Rig.Yaw); typeof(RoomLabel).GetField("since", B).SetValue(l, -60f); typeof(RoomLabel).GetField("since", B).SetValue(l, .8f); l.enabled = false; Call(l, "Update"); break; }
    case "lamp": v.Highlight(int.Parse(a[1]), Layout.World(v.M.Map.Lamps[int.Parse(a[1])].Switch) + Vector3.up * 1.2f); break;
    case "finding": { var hud = (Hud)Get(app, "hud"); foreach (var f in v.M.Findings) hud.Found(f, f.Title); break; }
    case "esc": ((Hud)Get(app, "hud")).Escape(); break;
    case "options": return string.Join("\n", v.Options.Select(o => $"{o.Key} [{o.Label}] {(o.Ok ? "ok" : o.Why)}"));
    case "slow": Time.timeScale = F(a[1]); break;
    case "hostile": v.M.Aggression = 99; typeof(Mission).GetMethod("Raise", B).Invoke(v.M, new object[] { 5f, "testing", false }); v.StartCoroutine((System.Collections.IEnumerator)Call(v, "Playback")); break;
}
var m = v ? v.M : null; if (m == null) return app.State.ToString();
return $"{app.State} busy {v.Busy} turn {m.Turn} presence {m.Aggression:0} {m.Entity.Kind} at {m.Entity.Cell} hostile {m.Entity.Hostile} id {m.Identified} | " + string.Join(" ", m.Hunters.Select(h => $"{h.Name}{h.Cell}ap{h.Ap}hp{h.Hp}{h.State}")) + " | " + string.Join(", ", v.Options.Select(o => o.Key + (o.Ok ? "" : "x")));

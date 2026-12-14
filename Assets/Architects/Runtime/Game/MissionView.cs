using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Architects.Game
{
    /// <summary>Runs one night: turns orders into rules, and the rules' events into pictures and sound. The rules never wait for it and it never decides anything.</summary>
    public sealed class MissionView : MonoBehaviour
    {
        public Mission M { get; private set; } public Hunter Selected { get; private set; } public bool Busy { get; private set; } public CameraRig Rig; public HouseView House; public bool Night { get; private set; }
        public sealed class Poi { public string Label; public Vector3 At; public Cell Cell; public bool Suspect; } public readonly List<Poi> Pois = new(); public List<Interaction> Options = new(); public string HoverText;
        App app; ViewAssets a; SoundStage sound; Hud hud; Effects fx; Overlay overlay; readonly List<HunterView> views = new(); GuestView guest; DoorView[] doors; LampView[] lamps; TacticalMap.Field reach; Cell? hover; float fast = 1; bool facing; readonly HashSet<int> pendingDoors = new(); readonly HashSet<int> noticed = new(); Vector2 pressed;

        public void Init(App app, HouseView house, CameraRig rig)
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include)) l.LightAll(); this.app = app; a = app.Assets; sound = app.Sound; House = house; Rig = rig; doors = house.GetComponentsInChildren<DoorView>(true).OrderBy(d => d.Id).ToArray(); lamps = house.GetComponentsInChildren<LampView>(true).OrderBy(d => d.Id).ToArray(); fx = Effects.Make(a, house, transform); overlay = Overlay.Make(a, transform); House.Set(2, false); foreach (var l in lamps) l.Set(Layout.Lamps[l.Id].On, true);
        }
        public void Begin(Tool[][] loadout, int seed, Hud hud)
        {
            this.hud = hud; M = new Mission(a.Config, a.Map, seed, loadout); Night = true; sound.Attach(() => M.Map); fx.Map = M.Map; foreach (var h in M.Hunters) views.Add(HunterView.Make(h, a, transform, sound)); guest = GuestView.Make(a, transform);
            foreach (var d in M.Map.Doors) doors[d.Id].Set(d.Open, true); foreach (var l in M.Map.Lamps) lamps[l.Id].Set(l.Shines, true); foreach (var k in M.Keepsakes) fx.Keep(k); M.Drain(); Rig.Drift(0); Select(M.Hunters[0], true); Rig.Jump(Layout.World(new Cell(22, 11)), 22, 25);
            hud.Caption("02:40. The van is the way out. Nobody has to stay.", 8);
        }

        // ---- selection and storeys ---------------------------------------------------------------------------------

        public void Select(Hunter h, bool look = true)
        {
            if (h == null || !h.Present) return; Selected = h; foreach (var v in views) v.Select(v.H == h); ShowStorey(h.Cell); if (look) Rig.Look(Layout.World(h.Cell), true); sound.Ui("ui/click", .18f, 1.3f); Refresh();
        }
        public void Next(int dir = 1) { for (int i = 1; i <= 4; i++) { var h = M.Hunters[((Selected?.Id ?? 0) + dir * i + 8) % 4]; if (h.Active && (h.Ap > 0 || i == 4)) { Select(h); return; } } }
        public void ShowStorey(Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); bool outside = r != 'P' && Layout.IsOutdoors(r) || r == 'W'; SetLevel(outside ? BehindHouse(Layout.World(c)) ? 0 : 2 : c.L); shownYaw = Rig.Yaw; }
        static readonly Bounds HouseBox = new(new Vector3(Layout.HX + 6.5f, 4, Layout.HZ + 5), new Vector3(14, 8.6f, 11));
        /// <summary>Would the roof hide this spot from the current camera angle?</summary>
        bool BehindHouse(Vector3 p) => HouseBox.IntersectRay(new Ray(p + Vector3.up, -(Quaternion.Euler(50, Rig.Yaw, 0) * Vector3.forward)));
        float shownYaw;
        public void SetLevel(int l) { l = Mathf.Clamp(l, 0, 2); bool gar = M.Hunters.Any(h => h.Present && Layout.RoomAt(h.Cell.X, h.Cell.Z, h.Cell.L) == 'W'); if (House.Level != l || House.GarageOpen != gar) { House.Set(l, gar); fx.Cutaway(); } Visibility(); if (!Busy) DrawRange(); }
        void Visibility()
        {
            foreach (var v in views) { char r = Layout.RoomAt(v.Shown.X, v.Shown.Z, v.Shown.L); v.Visible(House.Visible(v.Shown.L, r == 'W', Layout.IsOutdoors(r)) && !(House.Level == 2 && (!Layout.IsOutdoors(r) || r == 'P') && r != 'W')); }
            char g = Layout.RoomAt(guest.At.X, guest.At.Z, guest.At.L); guest.Visible(House.Visible(guest.At.L, g == 'W', Layout.IsOutdoors(g)));
        }
        public bool OnScreen(Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); return House.Visible(c.L, r == 'W', Layout.IsOutdoors(r)); }

        /// <summary>On the storey being looked at, not merely visible beneath it.</summary>
        public bool OnStorey(Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); return OnScreen(c) && (Layout.IsOutdoors(r) && r != 'P' || r == 'W' || c.L == House.Level); }

        public void Refresh()
        {
            if (M == null) return; Options = Busy || M.Over ? new() : M.Options(Selected); Visibility(); DrawRange(); Pois.Clear();
            foreach (var k in M.Keepsakes) if (k.Seen && k.Holder == null && !k.InCircle && !k.RuledOut && (!k.Inspected || !k.Confirmed || k.Confirmed)) Pois.Add(new Poi { Label = k.Confirmed ? k.Name + ", what it brought" : k.Inspected ? k.Name + ", handled by it" : k.Name, At = k.At + Vector3.up * .35f, Cell = k.Cell, Suspect = k.Inspected });
            foreach (var c in M.Clues) if (c.Revealed && !c.Logged && noticed.Contains(c.Id)) Pois.Add(new Poi { Label = c.Title, At = c.At + Vector3.up * .25f, Cell = c.Cell });
            hud?.Refresh();
        }
        void DrawRange() { overlay.Path(default, null, 0); reach = Busy || M.Over || Selected is not { Active: true, Hidden: false } ? null : M.ReachOf(Selected); overlay.Range(M, Selected, reach, House); }

        // ---- orders ------------------------------------------------------------------------------------------------

        public void Do(Interaction i)
        {
            if (Busy || i == null) return; if (!i.Ok) { hud.Tip(i.Why); sound.Ui("switch/toggle", .25f, .7f); return; }
            string k = i.Key.Split(':')[0]; var v = views[Selected.Id]; string pose = k switch { "emf" => "Note", "photo" => "Photo", "ward" or "circle" or "lantern" or "seat" => "Kneel", "look" or "inspect" => "Work", "heal" or "steady" => "Kneel", "verse" => "Note", "take" => "Work", _ => null }; if (pose != null) v.Act(pose, k is "verse" ? 3.2f : 1.7f); i.Do(); StartCoroutine(Playback());
        }
        public void GoTo(Poi p)
        {
            if (Busy || reach == null) return; Cell? best = null; float bd = 1e9f; var here = Selected.Cell; foreach (var (c, cost) in reach.Cost) { if (c.L != p.Cell.L || c.Flat(p.Cell) > 2.4f || M.Occupied(c, Selected)) continue; Selected.Cell = c; bool ok = M.Near(Selected, p.Cell); Selected.Cell = here; if (ok && cost < bd) { bd = cost; best = c; } }
            if (best == null) { hud.Tip("Too far for this turn."); Rig.Look(p.At, true); return; } if (best == here) { Rig.Look(p.At, true); FaceTo(p.At); return; } if (M.Move(Selected, best.Value)) { M.Face(Selected, Bearing(Layout.World(best.Value), p.At)); StartCoroutine(Playback()); }
        }
        static float Bearing(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        void FaceTo(Vector3 p) { M.Face(Selected, Bearing(Layout.World(Selected.Cell), p)); StartCoroutine(Playback()); }
        public void EndTurn() { if (Busy || M.Over) return; sound.Ui("ui/turn", .4f); M.EndTurn(); StartCoroutine(Playback()); }

        // ---- input -------------------------------------------------------------------------------------------------

        void Update()
        {
            House.UpdateFor(Rig.Cam, Rig.Focus); if (M == null) { sound.Listen(Rig.Focus, Rig.Yaw); sound.Night(true, true); return; }
            var ear = House.Level < 2 || Selected == null ? Rig.Focus : Rig.Focus; sound.Listen(ear + Vector3.up * (House.Level == 1 ? 3.3f : 0), Rig.Yaw); char here = Layout.RoomAt(Mathf.Clamp((int)ear.x, 0, 45), Mathf.Clamp((int)ear.z, 0, 41), House.Level == 1 ? 1 : 0); sound.Tension = Mathf.MoveTowards(sound.Tension, M.Disturbance / 100, Time.deltaTime * .08f); sound.Night(here == ' ' || Layout.IsOutdoors(here) || House.Level == 2 && here != 'W', M.Guest.Banished);
            if (app.State != AppState.Mission) return; var m = Mouse.current; var kb = Keyboard.current; bool ui = hud.PointerOver; Rig.Steer(ui); if (m == null || kb == null) return;
            if (Busy) { if (m.leftButton.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) fast = 4; return; }
            if (M.Over) return; if (House.Level != 1 && Selected is { Present: true } && Mathf.Abs(Mathf.DeltaAngle(Rig.Yaw, shownYaw)) > 35) ShowStorey(Selected.Cell); for (int i = 0; i < 4; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Select(M.Hunters[i]);
            if (kb.tabKey.wasPressedThisFrame) Next(kb.shiftKey.isPressed ? -1 : 1); if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) { hud.AskEndTurn(); return; } if (kb.tKey.wasPressedThisFrame) Do(Options.Find(o => o.Key == "torch")); if (kb.rKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) SetLevel(House.Level + 1); if (kb.fKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) SetLevel(House.Level - 1);
            Pointer(m, ui);
        }
        void Pointer(Mouse m, bool ui)
        {
            var ray = Rig.Cam.ScreenPointToRay(m.position.ReadValue()); Cell? c = ui ? null : Pick(ray, out _); if (c != hover) { hover = c; HoverText = null; if (c is { } q && reach != null && reach.Cost.TryGetValue(q, out float cost) && q != Selected.Cell && !M.Occupied(q, Selected)) { int ap = M.MoveCost(Selected, cost); overlay.Path(Selected.Cell, reach.PathTo(q), ap); HoverText = ap == 0 ? "Free, from the last stride" : $"{ap} AP"; } else { overlay.Path(default, null, 0); if (c is { } w && M.Map.Walkable(w) && Selected is { Active: true } && w != Selected.Cell && !M.Occupied(w)) HoverText = "Out of reach this turn"; } if (c is { } l && HoverText != null) HoverText += "  " + (M.LightAt(l) switch { Light3.Lit => "lit", Light3.Dim => "moonlight", _ => "dark" }); }
            if (m.rightButton.wasPressedThisFrame && !ui) { facing = true; } if (facing && Selected is { Active: true }) { Pick(ray, out var at); float yaw = Bearing(Layout.World(Selected.Cell), at); overlay.Facing(Layout.World(Selected.Cell), yaw, M.Cfg.TorchHalfAngle + 4, M.Cfg.TorchRange, true); if (!m.rightButton.isPressed) { facing = false; overlay.Facing(default, 0, 0, 0, false); if (!Selected.Hidden) { M.Face(Selected, yaw); StartCoroutine(Playback()); } } return; }
            if (!m.leftButton.wasPressedThisFrame || ui || c is not { } to) return; var who = M.Hunters.Find(h => h.Present && h.CarriedBy == null && h.Cell == to); if (who != null) { if (who != Selected) Select(who, false); return; } if (Selected is { Active: true } && reach != null && reach.Cost.ContainsKey(to) && M.Move(Selected, to)) StartCoroutine(Playback()); else if (M.Map.Walkable(to)) sound.Ui("switch/toggle", .15f, .7f);
        }
        Cell? Pick(Ray r, out Vector3 at)
        {
            at = default; Vector3 Hit(float y) => r.origin + r.direction * ((y - r.origin.y) / r.direction.y); if (House.Level == 1) { at = Hit(3.3f); var c = new Cell(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z), 1); if (Layout.RoomAt(c.X, c.Z, 1) is not ' ' and not 'v') return c; }
            foreach (float y in new[] { .3f, .18f, .05f, 0 }) { at = Hit(y); var c = new Cell(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z)); if (!TacticalMap.In(c)) continue; char q = Layout.RoomAt(c.X, c.Z, 0); if (q != ' ' && Mathf.Abs(Layout.FloorY(c) - y) < .02f || q == 's' && y > .2f) return q is not '.' and not 'P' and not 'R' and not 'W' && House.Level != 0 ? null : c; } return null;
        }

        // ---- playing events ----------------------------------------------------------------------------------------

        float Speed() => fast; WaitForSeconds Wait(float s) => new(s / fast);
        IEnumerator Playback()
        {
            if (Busy) yield break; Busy = true; fast = 1; overlay.Clear(); Options = new(); hud.Refresh(); bool world = false; var ev = M.Drain();
            for (int i = 0; i < ev.Count; i++)
            {
                var e = ev[i]; var at = e.To != default ? Layout.World(e.To) : Layout.World(e.From); var hv = e.Id >= 0 && e.Id < 4 ? views[e.Id] : null;
                switch (e.Type)
                {
                    case Ev.Step:
                    {   // a run of steps is one walk; doors on the way open as it reaches them
                        var path = new List<Cell> { e.To }; while (i + 1 < ev.Count && ev[i + 1].Type == Ev.Step && ev[i + 1].Id == e.Id) path.Add(ev[++i].To); var end = path[^1]; if (path.Count > 4) Rig.Look(Layout.World(end)); bool stairs = path.Any(c => c.L != hv.Shown.L); if (stairs) ShowStorey(end);
                        yield return hv.Walk(path, Speed); if (Layout.RoomAt(end.X, end.Z, end.L) != Layout.RoomAt(e.From.X, e.From.Z, e.From.L)) ShowStorey(end); Look(); break;
                    }
                    case Ev.Face: hv.Face(e.Value); Look(); yield return Wait(.12f); break;
                    case Ev.Torch: hv.Torch(e.Value > 0); sound.At("switch/toggle", at == default ? hv.transform.position : hv.transform.position, .5f, 1.2f); break;
                    case Ev.TorchFail: hv.TorchFail(); sound.At("synth/fail", hv.transform.position, .8f); hud.Caption($"{hv.H.Name}'s flashlight dies."); yield return Wait(.55f); break;
                    case Ev.Door: if (e.Other >= 0) { doors[e.Id].Set(e.Value > 0, false); sound.At(e.Value > 0 ? "door/open" : "door/close", (at + Layout.World(e.From)) / 2, .7f); yield return Wait(.16f); } else { pendingDoors.Add(e.Id); sound.At(e.Value > 0 ? "door/open" : "door/close", at, .8f, .86f); if (M.Noticed(e.From) || M.Noticed(e.To)) { Rig.Look(at); Doors(); hud.Caption(Cap(Layout.Doors[e.Id].Name) + (e.Value > 0 ? " opens by itself." : " closes by itself.")); yield return Wait(.8f); } } break;
                    case Ev.Lamp: lamps[e.Id].Set(e.Value > 0, false); sound.At("switch/toggle", at, .6f); break;
                    case Ev.LampBlow: lamps[e.Id].Flicker(.5f); yield return Wait(.45f); lamps[e.Id].Set(false, true); sound.At(e.Value > 0 ? "synth/flash" : "synth/fail", at, .8f); hud.Caption(Cap(Layout.Lamps[e.Id].Name) + (e.Value > 0 ? " bursts." : " goes out.")); yield return Wait(.35f); break;
                    case Ev.Flicker: foreach (var l in lamps) if (l.Lit && (e.Id == l.Id || e.Id < 0 && e.Value > .5f || e.Id < 0 && (l.transform.position - at).magnitude < 9)) l.Flicker(.4f + e.Value); foreach (var v in views) if (v.H.Torch && (v.transform.position - at).magnitude < 8) v.Flicker(.5f * e.Value); sound.At("ambient/disturbance", at, .35f * e.Value); yield return Wait(.35f); break;
                    case Ev.Uv: hv.Face(e.Value); fx.UvSweep(hv.transform.position + Vector3.up * 1.25f, e.Value, 1.5f); sound.At("synth/uv", hv.transform.position, .6f); yield return Wait(.8f); break;
                    case Ev.Emf: sound.At("synth/emf" + (char)('a' + (int)e.Value), hv.transform.position, .8f, 1, 30); hud.Emf(hv.H, (int)e.Value, e.Text); yield return Wait(1.1f); break;
                    case Ev.EmfPassive: sound.At("synth/emf" + (char)('a' + (int)e.Value), hv.transform.position, .5f, 1, 26); hud.Caption($"{hv.H.Name}'s detector stirs: {(int)e.Value}."); break;
                    case Ev.Photo: hv.Face(e.Value); yield return Wait(.55f); fx.Flash(hv.transform.position + Vector3.up * 1.5f, Quaternion.Euler(0, e.Value, 0) * Vector3.forward); sound.At("synth/flash", hv.transform.position, .9f); if (e.Other == 1) { guest.Show(M.Guest.Cell, hv.transform.position, .25f); Visibility(); Rig.Shake(.25f); sound.At("stinger/reveal", at, .6f); } yield return Wait(.9f); break;
                    case Ev.Clue: if (e.Id >= 0) { var c = M.Clues.Find(x => x.Id == e.Id); fx.ShowClue(c, c.Logged); if (e.Text != null) { hud.Found(c.Title, c.Text); yield return Wait(.5f); } } else { var k = M.Keepsakes.Find(x => x.Name == e.Text); hud.Found(k.Name, M.Journal.Last(j => j.Title == k.Name).Text); yield return Wait(.5f); } break;
                    case Ev.Journal: if (e.Id == (int)ClueKind.Behaviour || e.Id == (int)ClueKind.Rite) hud.Found(M.Journal.Last(j => j.Title == e.Text).Title, M.Journal.Last(j => j.Title == e.Text).Text); break;
                    case Ev.Hide: hv.Hide(e.Value > 0); sound.At("door/close", at, .35f, 1.2f); Visibility(); yield return Wait(.3f); break;
                    case Ev.Heal: sound.At("switch/toggle", at, .5f); hud.Caption($"{hv.H.Name} is patched up."); hud.Refresh(); yield return Wait(.5f); break;
                    case Ev.Up: hv.Lie(false); hud.Caption($"{hv.H.Name} is back up."); hud.Refresh(); yield return Wait(.6f); break;
                    case Ev.Steady: hud.Caption($"{hv.H.Name} is steady."); yield return Wait(.4f); break;
                    case Ev.Carry: views[e.Other].CarriedBy(hv); yield return Wait(.4f); break;
                    case Ev.Drop: views[e.Other].CarriedBy(null); yield return Wait(.3f); break;
                    case Ev.HandOver: sound.At("switch/toggle", views[e.Other].transform.position, .5f); hud.Caption($"{views[e.Other].H.Name} has the {e.Text}."); break;
                    case Ev.Away: hv.Gone(); sound.At("door/close", at, .8f, .7f); hud.Caption($"{hv.H.Name} is in the van."); yield return Wait(.4f); break;
                    case Ev.WardPlace: fx.Ward(e.Id, e.To); sound.At("impact/ground", at, .4f, 1.4f); yield return Wait(.8f); break;
                    case Ev.WardHit: Rig.Look(at); fx.WardHit(e.Id, e.Value); sound.At("synth/reverse", at, .8f, 1.4f); Rig.Shake(.3f); hud.Caption(e.Value > 0 ? "The ring holds. The chalk is thinner." : "The ring holds, and burns out."); yield return Wait(1.1f); break;
                    case Ev.WardBreak: fx.WardBreak(e.Id); sound.At("impact/wood", at, .7f, .7f); yield return Wait(.3f); break;
                    case Ev.LanternPlace: fx.Lantern(e.Id, e.To, true); sound.At("switch/toggle", at, .5f); yield return Wait(.5f); break;
                    case Ev.LanternOut: fx.Lantern(e.Id, e.To, false); sound.At("synth/fail", at, .6f); hud.Caption("A lantern goes out."); yield return Wait(.4f); break;
                    case Ev.CirclePlace: fx.Circle(e.To); sound.At("impact/ground", at, .4f, 1.2f); yield return Wait(1.1f); break;
                    case Ev.CircleDead: fx.CircleDead(); break;
                    case Ev.KeepTake: case Ev.KeepPlace: var keep = M.Keepsakes[e.Id]; fx.Keep(keep); sound.At("impact/wood", keep.At, .3f, 1.5f); yield return Wait(.3f); break;
                    case Ev.Verse: yield return Verse(e, at); break;
                    case Ev.VerseBroken: Rig.Look(at); fx.Verses((int)e.Value); sound.At("synth/reverse", at, .9f); Rig.Shake(.4f); hud.Caption("It takes a refusal back. The candles gutter."); yield return Wait(1.2f); break;
                    case Ev.Bell: sound.At("town/bell", at, .9f, 1.9f, 40); yield return Wait(1.6f); sound.At("creature/knock", Layout.World(M.Guest.Cell), .7f, .8f, 40); hud.Caption("Something, somewhere, knocks back."); yield return Wait(.9f); break;
                    case Ev.WorldTurn: world = true; hud.Banner(true); yield return Wait(.35f); break;
                    case Ev.GuestStep: if (e.Seen) { guest.Show(e.To, Nearest(e.To), .35f + M.Disturbance / 200); Visibility(); if (!OnScreen(e.To)) ShowStorey(e.To); Rig.Look(at); sound.At("step/creature", at, .45f, .8f); yield return Wait(.3f); } break;
                    case Ev.GuestSeen: guest.Show(e.To, Nearest(e.To), .3f); if (!OnScreen(e.To)) ShowStorey(e.To); Visibility(); Rig.Look(at); sound.At("stinger/reveal", at, .5f, .9f); Rig.Shake(.15f); yield return Wait(1.2f); break;
                    case Ev.GuestGone: if (guest.Shown) { guest.Leave(); yield return Wait(.3f); } if (e.Value > 0 && e.Text != null) { hud.Caption(e.Text); sound.Hush(1.5f); yield return Wait(.4f); } break;
                    case Ev.GuestHeld: if (guest.Shown) { guest.Calm(.05f); hud.Caption(e.Value > 0 ? "The flash has it pinned." : "It is standing in the light. It does not move."); yield return Wait(.6f); } break;
                    case Ev.GuestLoose: hud.Caption(e.Text); guest.Calm(.8f); sound.At("creature/vocal", at, .6f, .7f); yield return Wait(.5f); break;
                    case Ev.GuestOmen: hud.Omen(e.Text, (int)e.Value); if (e.Value == 0) sound.Hush(5); else if (e.Value > 1) { sound.Ui("creature/vocal", .5f, .55f); foreach (var l in lamps) if (l.Lit) l.Flicker(1); Rig.Shake(.25f); } else foreach (var v in views) if (v.H.Torch) v.Flicker(.5f); yield return Wait(1.1f); break;
                    case Ev.GuestAttack: ShowStorey(e.To); guest.Show(e.From, at, 1); Visibility(); Rig.Look(at, true); Rig.Zoom(15); yield return Wait(.5f); sound.At("creature/attack", at, .9f, .75f, 40); fx.Burst(at + Vector3.up, new Color(.01f, .01f, .014f, .8f), 26); Rig.Shake(.8f); sound.At("impact/flesh", at, .5f, .8f); hud.Hurt(); yield return Wait(.8f); break;
                    case Ev.Damage: hud.Caption($"{hv.H.Name} is wounded."); hud.Refresh(); hv.Act("Nervous", 2); yield return Wait(.5f); break;
                    case Ev.Down: hv.Lie(true); sound.At("impact/ground", at, .8f); hud.Omen(e.Text, 2); hud.Refresh(); yield return Wait(1.2f); break;
                    case Ev.Lost: fx.Burst(hv.transform.position + Vector3.up * .5f, new Color(.01f, .01f, .014f, .9f), 40); hv.Gone(); sound.Ui("ambient/disturbance", .6f, .7f); hud.Omen(e.Text, 2); yield return Wait(1.4f); break;
                    case Ev.Heard: sound.At(e.Value > 0 ? "door/open" : "step/creature", at, .6f, .75f, 26); if (e.Value == 0) { yield return Wait(.28f); sound.At("step/creature", at, .5f, .75f, 26); } hud.Caption(e.Text); yield return Wait(.5f); break;
                    case Ev.Meddle: sound.At(e.Id == 0 ? "creature/knock" : e.Id == 1 ? "impact/wood" : "hq/signal", at, .7f, e.Id == 1 ? .5f : .9f, 32); hud.Caption(e.Text); yield return Wait(.8f); break;
                    case Ev.Message: if (e.Text != null) hud.Caption(e.Text); break;
                    case Ev.GuestBanished: yield return Banish(e); break;
                    case Ev.End: yield return Wait(1.2f); Busy = false; hud.Banner(false); Refresh(); app.Finish(this); yield break;
                }
            }
            Look(); if (!M.GuestVisible && guest.Shown) guest.Leave(); if (world) { hud.Banner(false); if (Selected is not { Active: true }) Selected = M.Active.FirstOrDefault() ?? Selected; foreach (var v in views) v.Select(v.H == Selected); ShowStorey(Selected.Cell); Rig.Look(Layout.World(Selected.Cell)); }
            if (Selected is not { Active: true } && M.Active.Any()) Select(M.Active.First()); Busy = false; hover = null; Refresh();
        }
        static string Cap(string s) => "The " + s;
        Vector3 Nearest(Cell c) { var h = M.Active.OrderBy(x => x.Cell.Dist(c)).FirstOrDefault(); return h != null ? Layout.World(h.Cell) : Vector3.zero; }
        IEnumerator Verse(GameEvent e, Vector3 at)
        {
            Rig.Look(at, true); Rig.Zoom(16); views[e.Other].Face(Bearing(views[e.Other].transform.position, at)); if (e.Value < 0) { sound.At("synth/reverse", at, 1); yield return Wait(1.4f); sound.At(e.Value < -1 ? "creature/vocal" : "ambient/creak", at, .8f, .7f, 40); if (e.Value < -1) Rig.Shake(.9f); foreach (var l in lamps) if (l.Lit) l.Flicker(1.2f); yield return Wait(1); yield break; }
            sound.At("synth/verse", at, 1, 1 + (e.Value - 1) * .12f, 40); for (int i = 0; i < 3; i++) { if (i == 1) fx.Verses((int)e.Value); yield return Wait(.6f); } foreach (var l in lamps) if (l.Lit) l.Flicker(.5f); hud.Caption($"Refused, {e.Value} of {M.Cfg.Verses}.");
        }
        IEnumerator Banish(GameEvent e)
        {
            var g = Layout.World(e.To); guest.Show(e.To, Layout.World(M.Circle.Cell), .6f); ShowStorey(e.To); Visibility(); Rig.Look((g + Layout.World(M.Circle.Cell)) / 2, true); Rig.Zoom(14); sound.Hush(9); yield return new WaitForSeconds(1.5f); sound.Ui("synth/banish", .9f); StartCoroutine(fx.BanishLight()); Rig.Shake(.7f); guest.Dissolve(); yield return new WaitForSeconds(3.4f); hud.Omen("The house is quiet.", 0); foreach (var l in M.Map.Lamps) if (!l.Blown) lamps[l.Id].Set(true, false); yield return new WaitForSeconds(2.4f);
        }
        /// <summary>Updates what the hunters can now see: physical clues, keepsakes, doors that moved while nobody watched.</summary>
        void Look()
        {
            foreach (var c in M.Clues) if (c.Revealed && !noticed.Contains(c.Id) && (c.Logged || M.Noticed(c.Cell))) { noticed.Add(c.Id); if (c.Kind != ClueKind.Note) fx.ShowClue(c, false); if (c.Kind == ClueKind.Trace) hud.Caption(c.Title + "."); } foreach (var k in M.Keepsakes) fx.Keep(k); Doors();
        }
        void Doors() { pendingDoors.RemoveWhere(i => { var d = M.Map.Doors[i]; if (!M.Noticed(d.A) && !M.Noticed(d.B)) return false; doors[i].Set(d.Open, false); return true; }); }
        public Vector3 HeadOf(Hunter h) => views[h.Id].Head;
    }
}

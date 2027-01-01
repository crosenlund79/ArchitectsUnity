using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Architects.Game
{
    /// <summary>Runs one case: turns orders into rules, and the rules' events into pictures and sound. The rules never wait for it and it never decides anything.</summary>
    public sealed class MissionView : MonoBehaviour
    {
        public Mission M { get; private set; } public Hunter Selected { get; private set; } public bool Busy { get; private set; } public CameraRig Rig; public HouseView House;
        public sealed class Poi { public string Label; public Vector3 At; public Cell Cell; public string Icon = "evidence"; public bool Suspect, Gear, Fuse; } public readonly List<Poi> Pois = new(); public List<Interaction> Options = new(); public string HoverText;
        App app; ViewAssets a; SoundStage sound; Hud hud; Effects fx; Overlay overlay; readonly List<HunterView> views = new(); FigureView occupant, entity, guest, reader; Light lit; DoorView[] doors; LampView[] lamps; TacticalMap.Field reach; RoomLabel label; Cell? hover; float fast = 1; bool facing;
        /// <summary>A thrown tool waiting for its spot, or null.</summary>
        public Interaction Aiming { get; private set; }

        public void Init(App app, HouseView house, CameraRig rig)
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include)) l.LightAll(); this.app = app; a = app.Assets; sound = app.Sound; House = house; Rig = rig; doors = house.GetComponentsInChildren<DoorView>(true).OrderBy(d => d.Id).ToArray(); lamps = house.GetComponentsInChildren<LampView>(true).OrderBy(d => d.Id).ToArray(); fx = Effects.Make(a, house, transform); overlay = Overlay.Make(a, transform); label = RoomLabel.Make(a, transform); House.Set(2, false); foreach (var l in lamps) l.Set(Layout.Lamps[l.Id].On, true);
        }
        public void Begin(Setup setup, Hud hud)
        {
            this.hud = hud; M = new Mission(a.Config, a.Map(setup.Case.Site), setup); sound.Attach(() => M.Map); fx.Map = M.Map; foreach (var h in M.Hunters) views.Add(HunterView.Make(h, a, transform, sound));
            var e = M.Entity; var o = M.Occupant;
            if (o != null) { occupant = FigureView.Make(o.Name, o.Def.Avatar, a, transform, sound); occupant.Place(o.Cell); occupant.FaceYaw(180); occupant.Snap(); if (!o.Inside) occupant.Pose("Wave", 2.5f); }
            if (M.Guest is { } g) { guest = FigureView.Make(g.Name, g.Avatar, a, transform, sound); guest.Place(g.Cell); guest.FaceYaw(200); guest.Snap(); guest.Pose("Still"); } if (M.Relic is { } relic) fx.Relic(relic); wood = lamps.Length > 0 ? a.Prop("stake", transform) : null; if (wood) wood.SetActive(false); Boards();
            entity = e.Kind switch
            {
                EntityKind.Revenant => Figure("The dead", "Farmer", FigureView.Look.Dead),
                EntityKind.Ghost => Figure("The girl", "Ghost", FigureView.Look.Ghost), EntityKind.Banshee => Figure("The mourner", "Banshee", FigureView.Look.Mourner), EntityKind.Shadow => Figure("The dark", "Shadow", FigureView.Look.Shade),
                _ => o != null && o.Def.Role != OccupantRole.Innocent ? occupant : Figure("It", "Guest", FigureView.Look.Living),
            };
            if (M.Variant is { } made) { entity.Particular = made.Token; entity.Become(entity.Current); }
            if (M.Principal is { } p) { reader = FigureView.Make("The reader", Patrons.Token(p.Who), a, transform, sound); reader.Place(p.Cell); reader.FaceYaw(180); reader.Snap(); reader.Pose("Still"); lit = new GameObject("Reading light").AddComponent<Light>(); lit.transform.SetParent(transform, false); lit.transform.position = Vector3.Lerp(M.Relic != null ? M.Relic.At : Layout.World(p.Cell), Layout.World(p.Cell) + Vector3.up * .8f, .45f) + new Vector3(0, .5f, -.6f); lit.type = LightType.Point; lit.range = 5.2f; lit.intensity = 2.8f; lit.color = new Color(1, .74f, .42f); lit.shadows = LightShadows.Soft; lit.LightAll(); }
            if (e.Kind == EntityKind.Revenant) { entity.Place(e.Cell); entity.FaceYaw(200); entity.Snap(); entity.Pose("Still"); }
            if (e.Kind is EntityKind.Ghost or EntityKind.Banshee or EntityKind.Shadow) entity.Vanish(99);
            foreach (var d in M.Map.Doors) doors[d.Id].Set(d.Open, true); foreach (var l in M.Map.Lamps) lamps[l.Id].Set(l.Shines, true);
            foreach (var ev in M.Evidence) fx.Evidence(ev); foreach (var k in M.Keepsakes) fx.Keep(k); foreach (var c in M.Caches) fx.Cache(c, false);
            M.Drain(); Rig.Drift(0); Select(M.Hunters[0], false); if (M.WayIn != null || M.Primary == Tactics.Aim.Survive) { Rig.Jump(Layout.World(M.Hunters[0].Cell), 20, 17, 34); ShowStorey(M.Hunters[0].Cell); } else { Rig.Jump(Layout.World(Layout.Doorstep) + new Vector3(0, 0, -3), 20, 16, 30); ShowStorey(Layout.Doorstep); }
            hud.Arrival(M, Arrive, () => app.Abandon(this));
        }
        GameObject wood; void Boards() { var m = wood ? wood.GetComponentInChildren<Renderer>(true)?.sharedMaterial : null; foreach (var d in M.Map.Doors) fx.Boards(d, doors[d.Id].transform.parent, m); }
        FigureView Figure(string name, string avatar, FigureView.Look look) { var f = FigureView.Make(name, avatar, a, transform, sound); f.Become(look); return f; }
        void Arrive() { if (Busy) return; M.Arrive(); sound.Ui("ui/turn", .35f); StartCoroutine(Playback()); }

        // ---- selection and storeys ---------------------------------------------------------------------------------

        public void Select(Hunter h, bool look = true)
        {
            if (h == null || !h.Present) return; if (Aiming != null) { Aiming = null; overlay.Blast(null); } Selected = h; foreach (var v in views) v.Select(v.H == h); ShowStorey(h.Cell); if (look) Rig.Look(Layout.World(h.Cell), true); sound.Ui("ui/click", .18f, 1.3f); Refresh();
        }
        public void Next(int dir = 1) { int n = M.Hunters.Count; for (int i = 1; i <= n; i++) { var h = M.Hunters[((Selected?.Id ?? 0) + dir * i + n * 2) % n]; if (h.Active && (h.Ap > 0 || i == n)) { Select(h); return; } } }
        /// <summary>Opens the storey somebody is on. Outdoors that is the ground floor, with everything above it out of the way.</summary>
        public void ShowStorey(Cell c) => SetLevel(HouseView.ViewOf(c.L));
        public void SetLevel(int l) { l = Mathf.Clamp(l, House.Lowest, 2); bool gar = l < 2; if (House.Level != l || House.GarageOpen != gar) { House.Set(l, gar); fx.Cutaway(); } Visibility(); if (!Busy) DrawRange(); hud?.Storey(); }
        bool Seen(Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); return House.Visible(c.L, Layout.IsShed(r), Layout.IsOutdoors(r)) && !(House.Level == 2 && (!Layout.IsOutdoors(r) || r == 'P') && !Layout.IsShed(r)); }
        void Visibility()
        {
            foreach (var v in views) v.Visible(Seen(v.Shown));
            if (occupant) occupant.Visible(Seen(occupant.At) && (M == null || Known(M.Occupant))); if (guest) guest.Visible(M.Guest.Here && M.Guest.Met && Seen(guest.At)); if (reader) reader.Visible(M.Principal.Here && M.Principal.Met && Seen(reader.At)); if (entity && entity != occupant) entity.Visible(Seen(entity.At));
        }
        /// <summary>A team that came in unseen only sees who is home once somebody has them in view.</summary>
        bool Known(Occupant o) => !M.Covert || o == null || M.Active.Any(h => M.Map.Sight(h.Cell, occupant.At) && h.Cell.Flat(occupant.At) < 14);
        public bool OnScreen(Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); return House.Visible(c.L, Layout.IsShed(r), Layout.IsOutdoors(r)); }
        public bool OnStorey(Cell c) { char r = Layout.RoomAt(c.X, c.Z, c.L); return OnScreen(c) && (c.L == 0 && House.Level >= 0 && (Layout.IsOutdoors(r) && r != 'P' || Layout.IsShed(r)) || Layout.Height(c.L) == House.Level); }

        public void Refresh()
        {
            if (M == null) return; Options = Busy || M.Over ? new() : M.Options(Selected); Visibility(); DrawRange(); Pois.Clear();
            foreach (var e in M.Evidence) if (e.Found && !e.OnOccupant && e.Kind is not (EvidenceKind.Emf or EvidenceKind.Photograph or EvidenceKind.Keepsake)) Pois.Add(new Poi { Label = e.Title, At = (e.Kind == EvidenceKind.Coffin ? e.At + Vector3.up * .6f : e.At + Vector3.up * .25f), Cell = e.Cell, Suspect = e.Kind == EvidenceKind.Coffin, Icon = e.Kind == EvidenceKind.Coffin ? "coffin" : "evidence" });
            bool anchors = (M.Candidates & Catalog.Bit(EntityKind.Revenant)) != 0 && M.Entity.Kind == EntityKind.Revenant || M.Scans.Count > 0;
            foreach (var k in M.Keepsakes) if (k.Seen && !k.Destroyed && (anchors || k.Known && (k.Anchor || k.Charged))) Pois.Add(new Poi { Label = k.Known && (k.Anchor || k.Charged) ? k.Name + ", charged" : k.Known ? k.Name + ", ordinary" : k.Name, At = k.At + Vector3.up * .35f, Cell = k.Cell, Suspect = k.Known && (k.Anchor || k.Charged), Icon = "artifact" });
            foreach (var c in M.Caches) if (c.Seen && !c.Opened) Pois.Add(new Poi { Label = c.Name, At = c.At + Vector3.up * .7f, Cell = c.Cell, Icon = "search" });
            foreach (var p in M.Piles) if (p.Gear.Count > 0) Pois.Add(new Poi { Label = (p.Van ? "In the van: " : "") + string.Join(", ", p.Gear.Select(g => g.Spec.Name.ToLowerInvariant())), At = Layout.World(p.Cell) + Vector3.up * .5f, Cell = p.Cell, Gear = true, Icon = p.Gear.Count == 1 ? Icons.Of(p.Gear[0].Kind) : "take" });
            if (M.Principal is { Here: true, Met: true } sits) Pois.Add(new Poi { Label = $"{(sits.Asked.Count > 0 ? "It reads and answers" : "Somebody reading")}: {sits.Left} {(sits.Left == 1 ? "turn" : "turns")} left", At = Layout.World(sits.Cell) + Vector3.up * 2.1f, Cell = sits.Cell, Icon = "listening", Suspect = sits.Named >= 0 });
            if (M.Guest is { Here: true, Met: true, With: < 0 } g) Pois.Add(new Poi { Label = g.Name, At = Layout.World(g.Cell) + Vector3.up * 2.1f, Cell = g.Cell, Icon = "witness", Suspect = g.Peril }); if (M.Relic is { Seen: true, Safe: false, By: < 0 } r) Pois.Add(new Poi { Label = r.Name, At = r.At + Vector3.up * .4f, Cell = r.Cell, Icon = "artifact" });
            if (M.Arrived && !M.Over) { Poi Out(string label, Cell c) => new() { Label = label, At = Layout.World(c) + Vector3.up * .4f, Cell = c, Icon = "exit_sign" }; var road = Layout.Extraction; Cell gate = new(road.x + road.width / 2, road.y + road.height / 2); foreach (var p in road.allPositionsWithin) { var c = new Cell(p.x, p.y); if (M.Map.Walkable(c) && (!M.Map.Walkable(gate) || c.Flat(Layout.Doorstep) < gate.Flat(Layout.Doorstep))) gate = c; } Pois.Add(Out("The van: leave by the road", gate)); if (M.WayIn != null) Pois.Add(Out("The way you came in", M.WayIn[0])); }
            if (!M.Over && !M.Entity.Neutralized) { if (M.Haunt is { } haunt) Pois.Add(new Poi { Label = haunt.State == Haunting.Confirmed ? $"Haunting room: the {haunt.Room}" : $"Suspected haunting room: the {haunt.Room}", At = Layout.World(haunt.Cell) + Vector3.up * .15f, Cell = haunt.Cell, Icon = haunt.State == Haunting.Confirmed ? "haunt_confirmed" : "haunt_suspected" }); if (M.LastSeen is { } last && last.Cell != M.Haunt?.Cell) Pois.Add(new Poi { Label = $"Last seen here, turn {last.Turn}", At = Layout.World(last.Cell) + Vector3.up * .15f, Cell = last.Cell, Icon = "last_seen" }); if (M.HeardAt is { } spot && M.Haunt == null) Pois.Add(new Poi { Label = "Heard from the station", At = Layout.World(spot) + Vector3.up * .15f, Cell = spot, Icon = "listening" }); }
            if (M.Arrived && !M.Over && Layout.Site.Fuse is { } box) Pois.Add(new Poi { Label = M.MainsOut ? "Fuse box: the mains are out" : "Fuse box: the mains are on", At = box.At, Cell = box.Cell, Icon = "fuse_box", Fuse = true });
            Pois.RemoveAll(p => p.Icon == "exit_sign" && M.Hunters.Any(h => h.Present && h.Cell.Flat(p.Cell) < 1.5f)); fx.Piles(M.Piles); hud?.Refresh();
        }
        /// <summary>Rings on the floor: broken for a room under suspicion, closed for one that is certain, a cross where it was last seen; and which way the needle pulls.</summary>
        void DrawSigns()
        {
            bool on = !M.Over && !M.Entity.Neutralized; var h = on ? M.Haunt : null; var l = on ? M.LastSeen : null; Cell? heard = on && h == null ? M.HeardAt : null; if (h != null && !OnStorey(h.Cell)) h = null; if (l != null && !OnStorey(l.Cell)) l = null; if (heard is { } q && !OnStorey(q)) heard = null; overlay.Signs(h, l, heard);
            bool may = !Busy && !M.Over && M.Arrived && Selected is { Active: true } && OnStorey(Selected.Cell); overlay.Pull(may ? Layout.World(Selected.Cell) : default, may ? M.NeedleOf(Selected) : null);
        }
        void DrawRange() { DrawSigns(); overlay.Path(default, null, 0); reach = Busy || M.Over || !M.Arrived || Selected is not { Active: true, Hidden: false } ? null : M.ReachOf(Selected); overlay.Range(M, Selected, reach, House); }

        // ---- orders ------------------------------------------------------------------------------------------------

        public void Do(Interaction i)
        {
            if (Busy || i == null) return; if (!i.Ok) { hud.Tip(i.Why); sound.Ui("switch/toggle", .25f, .7f); return; } if (i.Aimed) { Aiming = i; hover = null; overlay.Path(default, null, 0); overlay.Range(M, Selected, null, House); sound.Ui("ui/click", .3f); hud.Refresh(); return; }
            string k = i.Key.Split(':')[0]; var v = views[Selected.Id];
            string pose = k switch { "cache" or "destroy" or "pick" or "drop" => "Work", "seal" or "heal" or "steady" => "Kneel", "scan" or "fuse" => "Check", "pry" or "relic" or "pull" => "Work", "lead" or "confront" or "provoke" => "Talk", _ => null }; if (pose != null) v.Act(pose, 1.8f);
            if (i.At != Selected.Cell && i.Marker) v.Face(Bearing(v.transform.position, i.World));
            i.Do(); StartCoroutine(Playback());
        }
        public void GoTo(Poi p)
        {
            if (Busy || reach == null) return; Cell? best = null; float bd = 1e9f; var here = Selected.Cell; foreach (var (c, cost) in reach.Cost) { if (c.L != p.Cell.L || c.Flat(p.Cell) > 2.4f || M.Occupied(c, Selected)) continue; Selected.Cell = c; bool ok = M.Near(Selected, p.Cell); Selected.Cell = here; if (ok && cost < bd) { bd = cost; best = c; } }
            if (best == null) { hud.Tip("Too far for this turn."); Rig.Look(p.At, true); return; } if (best == here) { Rig.Look(p.At, true); FaceTo(p.At); return; } if (M.Move(Selected, best.Value)) { M.Face(Selected, Bearing(Layout.World(best.Value), p.At)); StartCoroutine(Playback()); }
        }
        static float Bearing(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        void FaceTo(Vector3 p) { M.Face(Selected, Bearing(Layout.World(Selected.Cell), p)); StartCoroutine(Playback()); }
        public void EndTurn() { if (Busy || M.Over || !M.Arrived) return; sound.Ui("ui/turn", .4f); M.EndTurn(); StartCoroutine(Playback()); }

        // ---- input -------------------------------------------------------------------------------------------------

        void Update()
        {
            House.UpdateFor(Rig.Cam, Rig.Focus); if (M == null) { sound.Listen(Rig.Focus, Rig.Yaw); sound.Night(true, true); return; }
            var ear = Rig.Focus; sound.Listen(ear + Vector3.up * (House.Level == 1 ? 3.3f : House.Level < 0 ? -2.7f : 0), Rig.Yaw); char here = Layout.RoomAt(Mathf.Clamp((int)ear.x, 0, 45), Mathf.Clamp((int)ear.z, 0, 41), House.Level == 1 ? 1 : House.Level < 0 ? Layout.Below : 0);
            sound.Tension = Mathf.MoveTowards(sound.Tension, M.Entity.Neutralized ? 0 : M.Entity.Hostile ? 1 : M.Aggression / 100, Time.deltaTime * .08f); sound.Loop("bed/pulse", Held != null ? .55f : 0); sound.Night(here == ' ' && House.Level >= 0 || Layout.IsOutdoors(here) || House.Level == 2, M.Entity.Neutralized);
            if (app.State != AppState.Mission || app.Reader.IsOpen) return; var m = Mouse.current; var kb = Keyboard.current; bool ui = hud.PointerOver; Rig.Steer(ui); if (m == null || kb == null) return;
            if (Busy) { if (m.leftButton.wasPressedThisFrame && !ui || kb.spaceKey.wasPressedThisFrame) fast = 4; return; }
            if (M.Over || !M.Arrived) return; for (int i = 0; i < M.Hunters.Count; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Select(M.Hunters[i]);
            if (kb.tabKey.wasPressedThisFrame) Next(kb.shiftKey.isPressed ? -1 : 1); if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) { hud.AskEndTurn(); return; } if (kb.tKey.wasPressedThisFrame) Do(Options.Find(o => o.Key == "torch")); if (kb.rKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) SetLevel(House.Level + 1); if (kb.fKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) SetLevel(House.Level - 1);
            Pointer(m, ui);
        }
        void Pointer(Mouse m, bool ui)
        {
            var ray = Rig.Cam.ScreenPointToRay(m.position.ReadValue()); Cell? c = ui ? null : Pick(ray, out _); if (label) label.Hover(Busy ? null : c, Rig.Yaw); if (Aiming != null) { Aim(m, ui, c); return; } if (c != hover) { hover = c; HoverText = null; if (c is { } q && reach != null && reach.Cost.TryGetValue(q, out float cost) && q != Selected.Cell && !M.Occupied(q, Selected)) { int ap = M.MoveCost(Selected, cost); overlay.Path(Selected.Cell, reach.PathTo(q), ap); HoverText = ap == 0 ? "Free" : $"{ap} AP"; } else { overlay.Path(default, null, 0); if (c is { } w && M.Map.Walkable(w) && Selected is { Active: true } && w != Selected.Cell && !M.Occupied(w)) HoverText = "Out of reach this turn"; } if (c is { } l && HoverText != null) HoverText += M.LightAt(l) switch { Light3.Lit => ", in light", Light3.Dim => ", in moonlight", _ => ", in the dark" }; }
            if (m.rightButton.wasPressedThisFrame && !ui) { facing = true; } if (facing && Selected is { Active: true }) { Pick(ray, out var at); float yaw = Bearing(Layout.World(Selected.Cell), at); overlay.Facing(Layout.World(Selected.Cell), yaw, M.Cfg.TorchHalfAngle + 4, M.Cfg.TorchRange, true); if (!m.rightButton.isPressed) { facing = false; overlay.Facing(default, 0, 0, 0, false); if (!Selected.Hidden) { M.Face(Selected, yaw); StartCoroutine(Playback()); } } return; }
            if (!m.leftButton.wasPressedThisFrame || ui || c is not { } to) return; var who = M.Hunters.Find(h => h.Present && h.CarriedBy == null && h.Cell == to); if (who != null) { if (who != Selected) Select(who, false); return; } if (Selected is { Active: true } && reach != null && reach.Cost.ContainsKey(to) && M.Move(Selected, to)) StartCoroutine(Playback()); else if (M.Map.Walkable(to)) sound.Ui("switch/toggle", .15f, .7f);
        }
        /// <summary>The spot a flashbang would land on: what it reaches is marked, and whom it would catch is named, before anything is thrown.</summary>
        void Aim(Mouse m, bool ui, Cell? c)
        {
            if (m.rightButton.wasPressedThisFrame) { CancelAim(); return; } if (c == null) { overlay.Blast(null); HoverText = null; hover = null; return; } if (c != hover) { hover = c; var b = M.BlastAt(Selected, c.Value); overlay.Blast(b); HoverText = b.Why ?? b.Text; }
            if (!m.leftButton.wasPressedThisFrame || ui) return; if (!M.ThrowBang(Selected, c.Value)) { sound.Ui("switch/toggle", .25f, .7f); return; } Aiming = null; HoverText = null; StartCoroutine(Playback());
        }
        public void CancelAim() { if (Aiming == null) return; Aiming = null; HoverText = null; hover = null; overlay.Blast(null); Refresh(); }
        /// <summary>Points out the lamp a switch belongs to; -1 for none.</summary>
        public void Highlight(int lamp, Vector3 from = default) => overlay.Lamp(lamp >= 0 && lamp < lamps.Length ? lamps[lamp].Centre : null, from);

        /// <summary>Every height anybody can stand at on the ground floor and outside, highest first, so the pointer meets the nearest surface.</summary>
        float[] Heights()
        {
            if (heightsOf == Layout.Site) return heights; heightsOf = Layout.Site; var set = new HashSet<int> { 300, 180, 50, 0 }; for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) if (Layout.RoomAt(x, z, 0) is not ' ' and not 's') set.Add(Mathf.RoundToInt(Layout.FloorY(new Cell(x, z)) * 1000)); heights = set.OrderByDescending(v => v).Select(v => v / 1000f).ToArray(); return heights;
        }
        float[] heights; Site heightsOf;

        Cell? Pick(Ray r, out Vector3 at)
        {
            at = default; Vector3 Hit(float y) => r.origin + r.direction * ((y - r.origin.y) / r.direction.y); if (House.Level == 1) { at = Hit(3.3f); var c = new Cell(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z), 1); if (Layout.RoomAt(c.X, c.Z, 1) is not ' ' and not 'v') return c; }
            if (House.Level < 0) { at = Hit(-2.7f); var c = new Cell(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z), Layout.Below); return Layout.RoomAt(c.X, c.Z, Layout.Below) != ' ' ? c : null; }
            foreach (float y in Heights()) { at = Hit(y); var c = new Cell(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z)); if (!TacticalMap.In(c)) continue; char q = Layout.RoomAt(c.X, c.Z, 0); if (q != ' ' && Mathf.Abs(Layout.FloorY(c) - y) < .02f || q == 's' && y > .2f) return q is not '.' and not 'P' and not 'R' and not '~' && !Layout.IsShed(q) && House.Level != 0 ? null : c; } return null;
        }

        // ---- playing events ----------------------------------------------------------------------------------------

        float Speed() => fast; WaitForSeconds Wait(float s) => new(s / fast);
        static readonly string[] Results = { "Miss", "Evaded", "Brushed aside", "Neutralised", "Staggered", "No effect", "Captured", "Underexposed", "Blurred", "Wounded", "Disoriented", "Restrained", "Disrupted" };
        IEnumerator Playback()
        {
            if (Busy) yield break; Busy = true; fast = 1; overlay.Clear(); Aiming = null; HoverText = null; if (label) label.Hover(null, 0); Options = new(); hud.Refresh(); bool world = false; var ev = M.Drain();
            for (int i = 0; i < ev.Count; i++)
            {
                var e = ev[i]; var at = e.To != default ? Layout.World(e.To) : Layout.World(e.From); var hv = e.Id >= 0 && e.Id < views.Count ? views[e.Id] : null;
                switch (e.Type)
                {
                    case Ev.Step:
                    {   // a run of steps is one walk
                        var path = new List<Cell> { e.To }; while (i + 1 < ev.Count && ev[i + 1].Type == Ev.Step && ev[i + 1].Id == e.Id) path.Add(ev[++i].To); var end = path[^1]; if (path.Count > 4) Rig.Look(Layout.World(end)); if (path.Any(c => c.L != hv.Shown.L)) ShowStorey(end);
                        yield return hv.Walk(path, Speed); if (Layout.RoomAt(end.X, end.Z, end.L) != Layout.RoomAt(e.From.X, e.From.Z, e.From.L)) ShowStorey(end); break;
                    }
                    case Ev.Face: hv.Face(e.Value); yield return Wait(.12f); break;
                    case Ev.Torch: hv.Torch(e.Value > 0); sound.At("switch/toggle", hv.transform.position, .5f, 1.2f); break;
                    case Ev.TorchFail: hv.TorchFail(); sound.At("synth/fail", hv.transform.position, .8f); yield return Wait(.3f); break;
                    case Ev.Door: doors[e.Id].Set(e.Value > 0, false); sound.At(e.Value > 0 ? "door/open" : "door/close", (at + Layout.World(e.From)) / 2, .7f, e.Other < 0 ? .86f : 1); yield return Wait(.12f); break;
                    case Ev.Lamp: lamps[e.Id].Set(e.Value > 0, false); sound.At("switch/toggle", at, .6f); break;
                    case Ev.Flicker: if (e.Id >= 0 && e.Id < lamps.Length) lamps[e.Id].Flicker(.9f); sound.At("house/bulb", at, .5f); yield return Wait(.3f); break;
                    case Ev.Evidence: yield return Evidence(e, hv); break;
                    case Ev.Hint: hud.Caption(e.Text, 8); break;
                    case Ev.Comms: if (e.Id >= 0 && e.Id < views.Count) views[e.Id].Radio(2.2f); sound.Ui(e.Value > 0 ? "radio/urgent" : "radio/open", e.Value > 0 ? .4f : .24f); sound.Later("radio/close", 1.1f, .18f); hud.Refresh(); yield return Wait(e.Value > 0 ? .6f : .2f); break;
                    case Ev.Finding: hud.Found(M.Findings[e.Id], e.Text); break;
                    case Ev.Journal: break;
                    case Ev.Haunt: hud.Found(e.Text, e.Text2, e.Id == (int)Haunting.Confirmed ? "haunt_confirmed" : "haunt_suspected"); sound.Ui("ui/pin", .5f); ShowStorey(e.To); Rig.Look(at); break;
                    case Ev.Aggression: if (e.Value >= 8) { sound.At("house/groan", entity ? entity.transform.position : at, .6f, 1, 30); hud.Caption($"It does not like that: {e.Text?.ToLowerInvariant()}.", 5); } hud.Refresh(); break;
                    case Ev.Enter: yield return Enter(e); break;
                    case Ev.OccupantStep:
                    {
                        var path = new List<Cell> { e.To }; while (i + 1 < ev.Count && ev[i + 1].Type == Ev.OccupantStep) path.Add(ev[++i].To);
                        if (occupant && occupant.Shown) { if (path.Any(c => Seen(c)) && path.Count > 1) yield return occupant.Walk(path, () => Speed() * 1.4f); else occupant.Place(path[^1]); }
                        Visibility(); break;
                    }
                    case Ev.Say: { var f = e.Id == 1 || e.Id == 0 ? occupant : null; if (f && f.Shown && e.Id == 1) { f.Pose("Talk", 2.4f); f.Face(Nearest(f.At)); } hud.Caption(e.Text, 7); yield return Wait(.25f); break; }
                    case Ev.Hostile: yield return Hostile(e); break;
                    case Ev.EntityStep:
                    {
                        var path = new List<Cell> { e.To }; bool seen = e.Seen; while (i + 1 < ev.Count && ev[i + 1].Type == Ev.EntityStep) { seen |= ev[i + 1].Seen; path.Add(ev[++i].To); }
                        if (!entity) break; if (seen) { if (!entity.Shown) entity.Appear(); if (!OnScreen(path[^1])) ShowStorey(path[^1]); Rig.Look(Layout.World(path[^1])); bool hauls = Held != null; if (hauls && OnScreen(path[^1])) sound.At("capture/struggle", entity.Haul, .8f, 1, 34); float pace = hauls ? 2.3f : M.Entity.Kind switch { EntityKind.Werewolf => 6.5f, EntityKind.Revenant => 1.5f, EntityKind.Shapeshifter => M.Entity.Masked ? 2.2f : 4.2f, EntityKind.Shadow => 5, EntityKind.Banshee => 1.6f, _ => 2.4f }; yield return entity.Walk(path, Speed, pace, !hauls && (M.Entity.Kind is EntityKind.Werewolf or EntityKind.Shapeshifter && !M.Entity.Masked), hauls); }
                        else entity.Place(path[^1]); Visibility(); break;
                    }
                    case Ev.EntityBlink: fx.Burst(Layout.World(e.From) + Vector3.up, new Color(.02f, .02f, .03f, .8f), 22); entity.Place(e.To); entity.Face(Nearest(e.To)); entity.Snap(); fx.Burst(at + Vector3.up, new Color(.02f, .02f, .03f, .8f), 22); sound.At("vampire/blink", at, .9f, 1, 30); Visibility(); Rig.Look(at); yield return Wait(.45f); break;
                    case Ev.EntitySeen: if (entity && M.EntityBody) { if (!entity.Shown) entity.Appear(M.Entity.Kind == EntityKind.Ghost ? .4f + M.Entity.Strength * .3f : 1); entity.Place(e.To); Visibility(); if (M.Entity.Kind == EntityKind.Revenant && !M.Entity.Hostile) { sound.At("revenant/moan", at, .6f, 1, 40); hud.Caption("Someone is standing by the fence in the dark, watching the house."); } } break;
                    case Ev.EntityGone: if (entity && M.Entity.Kind == EntityKind.Ghost) entity.Vanish(); break;
                    case Ev.EntityAttack: { ShowStorey(e.To); entity.Face(Layout.World(e.To)); Rig.Look(at, true); Rig.Zoom(15); sound.At(Cry("attack"), at, 1, 1, 40); entity.Strike(at, .95f); yield return Wait(.32f); bool parried = i + 1 < ev.Count && (ev[i + 1].Type == Ev.Struggle || ev[i + 1].Type == Ev.Guard && ev[i + 1].Value > 1); if (e.Other >= 0 && e.Other < views.Count) views[e.Other].Hit(entity.transform.position); Rig.Shake(.8f); sound.At("impact/flesh", at, .6f, .9f); if (parried) { sound.At("impact/wood", at, .7f, .7f); yield return Wait(.4f); break; } if (e.Other >= 0 && e.Other < views.Count) Pain(views[e.Other]); hud.Hurt(); yield return Wait(.6f); break; }
                    case Ev.Keen: sound.At("banshee/keen", at, .9f, 1, 60); hud.Caption(e.Text, 6); yield return Wait(.9f); break;
                    case Ev.Voice: hv.Act("Check", 1.4f); sound.At("counter/tape", hv.transform.position, .8f); yield return Wait(.4f); break;
                    case Ev.Breath: if (e.Text != null) hud.Caption(e.Text, 6); ShowStorey(e.To); if (e.Id > 0) { Rig.Look(at, true); Rig.Zoom(15); entity.Pose("Angry", 9999); sound.At("banshee/breath", at, 1, 1, 50); hud.Omen("She is drawing breath", 2); StartCoroutine(fx.Inhale(at + Vector3.up * 1.4f, new Color(.6f, .9f, 1.3f, .5f), 1.3f)); yield return Wait(1.1f); } else { entity.Pose("Still"); sound.At("banshee/spent", at, .8f, 1, 36); hud.Omen("Out of breath", 1); yield return Wait(.6f); } hud.Refresh(); break;
                    case Ev.Cry: ShowStorey(e.To); Rig.Look(at, true); Rig.Zoom(17); entity.Unrest(1); sound.At("banshee/cry", at, 1, 1, 70); Rig.Shake(1); foreach (var l in lamps) if (l.Lit) l.Flicker(1.5f); yield return fx.Cry(at, e.Value); foreach (var v in views) if (v.H.Active && v.H.Dazed > 0) v.Hit(at); entity.Unrest(.08f); yield return Wait(.3f); break;
                    case Ev.Mask:
                        if (e.Id > 0) { entity.Wear(e.Text); entity.Place(e.To); Visibility(); sound.At("shifter/change", at, .6f, 1.15f, 30); hud.Omen($"It has {e.Text2}'s face", 2); yield return Wait(.6f); }
                        else { ShowStorey(e.To); Rig.Look(at, true); Rig.Zoom(12); sound.Hush(2); entity.Pose("Hurt", 2); sound.At("shifter/change", at, 1, 1, 50); yield return entity.Change(FigureView.Look.Shapeless, Speed, () => { fx.Burst(at + Vector3.up, new Color(.62f, .52f, .42f, .5f), 20); sound.At("shifter/cry", at, 1, 1, 56); Rig.Shake(.7f); }); hud.Omen("Its own shape", 0); yield return Wait(.7f); }
                        break;
                    case Ev.Manifest: if (e.Seen) { ShowStorey(e.To); entity.Place(e.To); entity.Face(Nearest(e.To)); entity.Snap(); entity.Pose("Still"); entity.Appear(.35f + e.Id * .32f, 1.6f); entity.Unrest(M.Entity.Hostile ? .7f : .15f); Visibility(); Rig.Look(at); sound.At("ghost/manifest", at, .55f + e.Id * .15f, 1, 34); hud.Caption($"A {e.Text} manifestation in the {Layout.NameOf(e.To)}.", 6); yield return Wait(1); } else entity.Place(e.To); break;
                    case Ev.ManifestEnd: if (entity && M.Entity.Kind == EntityKind.Ghost) { entity.Vanish(1.2f); sound.At("ghost/pass", at, .6f); } break;
                    case Ev.Throw: { var from = entity ? entity.transform.position + Vector3.up * 1.4f : Layout.World(e.From); var to = views[e.Other].transform.position + Vector3.up * 1.3f; Rig.Look(at); sound.At("impact/wood", from, .6f, .7f); yield return fx.Throw(from, to, e.Value > 0); sound.At("impact/smash", to, .9f, 1, 34); if (e.Value > 0) { Pain(views[e.Other]); Rig.Shake(.4f); hud.Hurt(); } hud.Caption(e.Text + (e.Value > 0 ? "." : ", and misses."), 5); break; }
                    case Ev.Entrance: hv.Act("Nervous", 2); sound.At("vampire/hiss", hv.transform.position, .7f); break;
                    case Ev.Dazed: hv.Act("Nervous", 1.6f); hud.Caption(e.Text, 5); yield return Wait(.2f); break;
                    case Ev.Ready: hv.Hold(true); sound.At("counter/cock", hv.transform.position, .7f); hud.Caption($"{hv.H.Name} holds the {Catalog.Spec((ItemKind)(int)e.Value).Short.ToLowerInvariant()} ready.", 5); break;
                    case Ev.Use: yield return Use(e, hv); break;
                    case Ev.Chant: yield return Chant(e, hv); break;
                    case Ev.Scan: hv.Act("Check", 1.6f); sound.At("field/scanner", hv.transform.position, .9f); yield return Wait(.7f); if (e.Value > 0) { fx.Scan(e.To, e.Value); ShowStorey(e.To); Rig.Look(at); } yield return Wait(.5f); break;
                    case Ev.Destroy: { hv.Act("Work", 1.6f); yield return Wait(.5f); var k = M.Keepsakes.Find(x => x.Id == e.Other); sound.At(k is { Anchor: true } ? "counter/anchor" : "impact/smash", e.At, 1, 1, 34); fx.Keep(k); Rig.Shake(.2f); yield return Wait(.5f); break; }
                    case Ev.Seal: fx.Seal(e.To); hv?.Act("Work", 1.6f); sound.At("counter/nails", at, .9f, 1, 34); yield return Wait(1.1f); break;
                    case Ev.Cache: { var c = M.Caches.Find(x => x.Cell == e.To); if (c != null) fx.Cache(c, true); sound.At("gear/open", e.At, .9f); hud.Found("Found", char.ToUpper(e.Text[0]) + e.Text[1..] + "."); yield return Wait(.6f); break; }
                    case Ev.Neutralized: yield return Neutralized(e); break;
                    case Ev.Meddle: sound.At(Meddling(e.Text), at, .85f, 1, 32); if (e.Text != null && e.Text.Contains("scream")) Rig.Shake(.5f); hud.Caption(e.Text, 6); yield return Wait(.5f); break;
                    case Ev.Guard: if (e.Text != null) { hv.Hold(false); hv.Act("Work", e.Value == 1 ? .9f : 1.4f); if (e.Value == 1) sound.At("counter/brace", hv.transform.position, .5f, 1.15f); else sound.At("impact/wood", hv.transform.position, .6f, .8f); hud.Caption(e.Text, 6); if (e.Value == 2) hud.Omen("Held", 0); hud.Refresh(); yield return Wait(.45f); } break;
                    case Ev.Struggle:
                    {
                        ShowStorey(e.To); if (e.Value > 0) { Rig.Look(at, true); Rig.Zoom(12); entity.Strike(at, .7f); sound.At("capture/struggle", at, 1, 1, 40); hv.Act("Nervous", 9999); Rig.Shake(.5f); hud.Omen($"{hv.H.Name} is holding it off", 2); hud.Found($"{hv.H.Name} is struggling with it", $"{e.Text} You have this turn to break it up: pull {hv.H.Name} clear from beside them, or shake it, hold it or wound it from where you stand. If nobody does, it finishes what it began.", "struggling", true); yield return Wait(1.1f); }
                        else { hud.Settled("struggling"); hv.Act("Work", .6f); if (e.Other >= 0 && e.Other < views.Count) { views[e.Other].Face(Bearing(views[e.Other].transform.position, at)); views[e.Other].Act("Work", 1.2f); } if (e.Other >= 0 || e.Text != null && !world) { sound.At("capture/freed", at, .9f, 1, 40); entity.Hit(at); hud.Omen($"{hv.H.Name} is clear", 0); } hud.Caption(e.Text, 6); yield return Wait(.7f); }
                        break;
                    }
                    case Ev.Mains: sound.At("switch/toggle", at, 1, .6f); foreach (var l in M.Map.Lamps) lamps[l.Id].Set(l.Shines, false); hud.Found(e.Value > 0 ? "The mains are on" : "The mains are off", e.Text, e.Value > 0 ? "lamp_on" : "lamp_dead"); yield return Wait(.5f); break;
                    case Ev.GuestMet: hv.Face(Bearing(hv.transform.position, at)); ShowStorey(e.To); if (guest) { guest.Visible(true); guest.Face(hv.transform.position); guest.Pose("Wave", 1.5f); } Rig.Look(at); hud.Found($"Found {M.Guest.Name}", $"{M.Guest.Name}, {M.Guest.Role}. Somebody has to walk up to {(M.Guest.Female ? "her" : "him")} and bring {(M.Guest.Female ? "her" : "him")} along.", "witness"); yield return Wait(.5f); break;
                    case Ev.GuestStep: { var path = new List<Cell> { e.To }; if (guest) { if (Seen(e.To)) yield return guest.Walk(path, Speed, 3.2f); else guest.Place(e.To); } break; }
                    case Ev.GuestAway: if (guest) guest.Vanish(); hud.Caption(e.Text, 7); break;
                    case Ev.GuestLost: ShowStorey(e.To); Rig.Look(at, true); if (entity) entity.Strike(at, .8f); sound.At("capture/seize", at, 1, 1, 46); Rig.Shake(.6f); if (guest) { guest.Fall(); guest.Vanish(.5f); } hud.Omen(e.Text, 2); hud.Found($"{M.Guest.Name} is lost", "Nobody was close enough.", "memorial", true); yield return Wait(1.2f); break;
                    case Ev.Bound: yield return Belongs(e, at); break;
                    case Ev.Audience: yield return Audience(e, hv, at); break;
                    case Ev.Relic: fx.Relic(M.Relic); if (e.Value < 1) { ShowStorey(e.To); Rig.Look(e.At); hud.Found($"Found: {M.Relic.Name.ToLowerInvariant()}", M.Relic.Text, "artifact"); } else { sound.At(e.Value > 1 ? "token/fall" : "gear/take", e.At, .9f); hud.Caption(e.Text, 6); } yield return Wait(.3f); break;
                    case Ev.Hide: hv.Hide(e.Value > 0); sound.At("door/close", at, .35f, 1.2f); Visibility(); yield return Wait(.3f); break;
                    case Ev.Heal: sound.At("field/bag", at, .9f); hud.Caption($"{hv.H.Name} is patched up."); yield return Wait(.4f); break;
                    case Ev.Up: sound.At("field/bag", at, .9f); hv.Lie(false); hud.Caption($"{hv.H.Name} is back up."); yield return Wait(.6f); break;
                    case Ev.Steady: hud.Caption($"{hv.H.Name} is steady."); yield return Wait(.4f); break;
                    case Ev.Carry: views[e.Other].CarriedBy(hv); yield return Wait(.4f); break;
                    case Ev.Drop: views[e.Other].CarriedBy(null); yield return Wait(.3f); break;
                    case Ev.HandOver: sound.At("gear/take", views[e.Other].transform.position, .8f); hud.Caption($"{views[e.Other].H.Name} has the {e.Text}."); break;
                    case Ev.Away: hv.Gone(); sound.At("door/close", at, .8f, .7f); hud.Caption($"{hv.H.Name} is in the van."); yield return Wait(.4f); break;
                    case Ev.Damage: hud.Caption(e.Text, 6); hv.Hold(false); hv.Act("Nervous", 2); yield return Wait(.5f); break;
                    case Ev.Down: hv.Lie(true); Pain(hv); sound.At("hunter/fall", at, .9f, 1, 30); hud.Omen($"{hv.H.Name} is down.", 2); hud.Found($"{hv.H.Name} is down", $"{hv.H.Fade} turns before it is too late. Steady them, treat them with a medical bag, or carry them out.", "down", true); React(hv, "down"); yield return Wait(1.1f); break;
                    case Ev.Seize: yield return Seize(e, hv); React(hv, "taken"); break;
                    case Ev.Freed: yield return Freed(e, hv); React(hv, "freed"); break;
                    case Ev.Lost: yield return Lost(e, hv); React(hv, "lost"); break;
                    case Ev.WorldTurn: world = true; hud.Banner(true); yield return Wait(.3f); break;
                    case Ev.PlayerTurn: break;
                    case Ev.Plan: if (M.Hunts && (e.Id is (int)Plan.Attack or (int)Plan.Stalk)) { bool wolf = M.Entity.Kind == EntityKind.Werewolf, attack = e.Id == (int)Plan.Attack; sound.At(wolf ? attack ? "wolf/growl" : "wolf/sniff" : "vampire/hiss", entity ? entity.transform.position : at, attack ? .8f : .45f, 1, 36); } else if (M.Entity.Kind == EntityKind.Shadow) sound.At("shadow/whisper", entity ? entity.transform.position : at, .6f, 1, 32); else if (M.Entity.Kind == EntityKind.Shapeshifter && !M.Entity.Masked) sound.At("shifter/hurt", entity ? entity.transform.position : at, .35f, .8f, 28); hud.Refresh(); yield return Wait(.15f); break;
                    case Ev.Status:
                    {
                        var s = (Status)e.Id; if (e.Value <= 0) { if (s == Status.Restrained) { fx.Unbind(); sound.At("impact/ground", at, .5f, 1.4f); } if (!M.Entity.Neutralized) hud.Caption($"It is no longer {s.ToString().ToLowerInvariant()}.", 4); }
                        hud.Refresh(); yield return Wait(.12f); break;
                    }
                    case Ev.Spill: fx.Piles(M.Piles); if (e.Text != null) { sound.At("token/fall", at, .6f, 1.3f); hud.Caption(e.Text, 7); yield return Wait(.25f); } break;
                    case Ev.Recover: fx.Piles(M.Piles); sound.At("gear/take", at, .9f); hud.Caption($"{views[e.Other].H.Name} has the {e.Text}."); break;
                    case Ev.Blind: hv.Face(Bearing(hv.transform.position, at)); hv.Act("Check", 1.2f); sound.At("counter/lightbeam", hv.transform.position, .8f); if (entity) { Rig.Look((hv.transform.position + at) / 2); entity.Face(hv.transform.position); entity.Pose("Hurt", 1.4f); sound.At(Cry("hurt"), entity.transform.position, .45f, 1.1f, 34); } hud.Caption(e.Text, 5); yield return Wait(.6f); break;
                    case Ev.Draw: hv.Face(Bearing(hv.transform.position, at)); hv.Act("Talk", 1.4f); sound.At("house/knock", hv.transform.position, 1, 1.15f, 30); hud.Caption(e.Text, 5); yield return Wait(.5f); break;
                    case Ev.Brace: hv.Face(Bearing(hv.transform.position, at)); hv.Act("Work", 1.2f); sound.At("counter/brace", hv.transform.position, .8f); hud.Caption(e.Text, 5); yield return Wait(.4f); break;
                    case Ev.DoorBreak: { var door = (Layout.World(e.From) + at) / 2; if (OnScreen(e.From)) Rig.Look(door); if (e.Value > 0) sound.At("door/slam", door, 1, .9f, 40); else sound.At("door/burst", door, 1, 1, 44); if (e.Other >= 0 && e.Other < views.Count) views[e.Other].Hit(door); Rig.Shake(e.Value > 0 ? .5f : .3f); hud.Caption(e.Text, 6); yield return Wait(.5f); break; }
                    case Ev.Message: if (e.Text != null) { hud.Caption(e.Text); if (e.Text.Contains("boards off")) { sound.At("door/burst", at, .8f, 1.1f, 36); Boards(); } } break;
                    case Ev.End: yield return Wait(1.4f); Busy = false; hud.Banner(false); Refresh(); app.Finish(this); yield break;
                }
            }
            foreach (var v in views) { if (v.H.Ready == null && v.State == "Aim") v.Hold(false); if (!v.H.Struggling && v.State == "Nervous") v.Act("Work", .1f); }
            if (world) { hud.Banner(false); if (Selected is not { Active: true }) Selected = M.Active.FirstOrDefault() ?? Selected; foreach (var v in views) v.Select(v.H == Selected); if (Held == null) { ShowStorey(Selected.Cell); Rig.Look(Layout.World(Selected.Cell)); } }
            if (Selected is not { Active: true } && M.Active.Any()) Select(M.Active.First(), Held == null); Busy = false; hover = null; if (Held is { } held && !M.Over) { ShowStorey(held.Shown); Rig.Look(held.transform.position, true); Rig.Zoom(17); } else if (Selected is { Present: true } && !M.Over) Rig.Reveal(Layout.World(Selected.Cell) + Vector3.up); Refresh();
        }
        Vector3 Nearest(Cell c) { var h = M.Active.OrderBy(x => x.Cell.Dist(c)).FirstOrDefault(); return h != null ? Layout.World(h.Cell) : Layout.World(c) + Vector3.back; }

        IEnumerator Enter(GameEvent e)
        {
            if (occupant && e.Id >= 0) { occupant.Pose("Talk", 1.5f); yield return Wait(.6f); occupant.Place(e.To); occupant.Face(Layout.World(Layout.Doorstep)); occupant.Snap(); if (M.Entity.Kind is EntityKind.Werewolf or EntityKind.Vampire or EntityKind.Possession && entity == occupant) { } }
            Rig.Look(Layout.World(M.Hunters[0].Cell) + new Vector3(0, 0, 5)); Visibility(); yield return Wait(.4f);
        }
        IEnumerator Evidence(GameEvent e, HunterView hv)
        {
            var ev = M.Evidence.Find(x => x.Id == e.Id); if (ev == null) yield break; var by = e.Other >= 0 && e.Other < views.Count ? views[e.Other] : null; fx.Evidence(ev);
            if (by)
            {
                switch (ev.Tool)
                {
                    case ItemKind.UvLamp: fx.UvSweep(by.transform.position + Vector3.up * 1.25f, Bearing(by.transform.position, ev.At), 1.3f); sound.At("synth/uv", by.transform.position, .6f); break;
                    case ItemKind.EmfMeter: sound.At("synth/emfd", by.transform.position, .7f, 1, 30); break;
                    case ItemKind.CaptureCamera: by.Act("Photo", 1.4f); yield return Wait(.4f); fx.Flash(by.transform.position + Vector3.up * 1.5f, (ev.At - by.transform.position).normalized); sound.At("counter/shutter", by.transform.position, .8f); break;
                    case null when TraceSound(ev.Kind) is { } heard: if (!by.Walking) by.Act("Check", 1.4f); sound.At(heard, ev.At, .7f, 1, 26); break;
                    default: if (!by.Walking) by.Act(ev.OnOccupant ? "Talk" : "Check", 1.4f); sound.At("ui/click", by.transform.position, .3f, .8f); break;
                }
            }
            yield return Wait(.35f);
        }
        /// <summary>Some traces are heard as well as seen.</summary>
        static string TraceSound(EvidenceKind k) => k switch { EvidenceKind.ShedSkin => "trace/skin", EvidenceKind.Tremor => "trace/tone", EvidenceKind.ShiveredGlass => "trace/glass", EvidenceKind.LooseShadow => "shadow/whisper", EvidenceKind.DrainedLamp => "house/bulb", EvidenceKind.WireTag => "clerk/tag", EvidenceKind.Suture => "graft/thread", _ => null };
        IEnumerator Hostile(GameEvent e)
        {
            var k = (EntityKind)e.Id; var at = Layout.World(e.To); ShowStorey(e.To); Rig.Look(at, true); Rig.Zoom(14); sound.Hush(2.5f); if (!occupant || entity != occupant) entity.Place(e.To); entity.Face(Nearest(e.To)); yield return Wait(.5f);
            switch (k)
            {
                case EntityKind.Werewolf: entity.Pose("Angry", 2); sound.At("wolf/change", at, 1, 1, 50); yield return entity.Change(FigureView.Look.Beast, Speed, () => { fx.Burst(at + Vector3.up, new Color(.04f, .035f, .03f, .5f), 18); sound.At("wolf/roar", at, 1, 1, 60); Rig.Shake(.9f); }); break;
                case EntityKind.Vampire: entity.Pose("Angry", 1.5f); sound.At("vampire/change", at, 1, 1, 50); yield return entity.Change(FigureView.Look.Vampire, Speed, () => { fx.Burst(at + Vector3.up, new Color(.02f, .02f, .03f, .5f), 16); sound.At("vampire/hiss", at, 1, .9f, 50); Rig.Shake(.4f); }); break;
                case EntityKind.Possession: sound.At("possessed/change", at, 1, 1, 46); yield return entity.Change(FigureView.Look.Possessed, Speed, () => entity.Jitter(1)); foreach (var l in lamps) if (l.Lit) l.Flicker(1.2f); Rig.Shake(.5f); break;
                case EntityKind.Revenant: entity.Jitter(.8f); sound.At("revenant/rise", at, 1, 1, 50); break;
                case EntityKind.Shapeshifter: entity.Pose("Angry", 2); entity.Jitter(.9f); sound.At("shifter/slip", at, 1, 1, 46); Rig.Shake(.3f); yield return Wait(.6f); break;
                case EntityKind.Banshee: entity.Appear(1, 1.4f); entity.Face(Nearest(e.To)); sound.At("banshee/keen", at, 1, .92f, 60); foreach (var l in lamps) if (l.Lit) l.Flicker(1.2f); yield return Wait(.7f); break;
                case EntityKind.Shadow: entity.Appear(1, 1.1f); sound.At("shadow/rise", at, 1, 1, 50); fx.Burst(at + Vector3.up * .5f, new Color(0, 0, 0, .75f), 34); foreach (var l in lamps) if (l.Lit) l.Flicker(1.6f); yield return Wait(.7f); break;
                default: entity.Appear(1, 3); entity.Unrest(.75f); sound.At("ghost/manifest", at, 1, 1, 44); foreach (var l in lamps) if (l.Lit) l.Flicker(1.4f); Rig.Shake(.6f); break;
            }
            hud.Omen(e.Value > 0 ? "It will not wait any longer." : "It shows itself.", 2); if (M.Level != Difficulty.Expert) hud.Found(e.Value > 0 ? "It will not wait any longer" : "It shows itself", M.Objective, "suspicion", true); Visibility(); yield return Wait(1.1f);
        }
        IEnumerator Use(GameEvent e, HunterView hv)
        {
            var kind = (ItemKind)e.Other; var res = (UseResult)(int)e.Value; if (kind == ItemKind.Flashbang) { yield return Bang(e, hv, res); yield break; } var target = entity ? entity.transform.position + Vector3.up * 1.2f : Layout.World(e.To) + Vector3.up; var from = hv.transform.position + Vector3.up * 1.4f + hv.transform.forward * .4f;
            ShowStorey(e.From); Rig.Frame(hv.transform.position, target); hv.Face(Bearing(hv.transform.position, target)); hv.Act(kind is ItemKind.CaptureCamera or ItemKind.FlashGun ? "Photo" : "Aim", 1.6f); yield return Wait(e.Text == "reaction" ? .15f : .45f);
            bool hit = res is UseResult.Neutralized or UseResult.Staggered or UseResult.NoEffect or UseResult.Wounded;
            switch (kind)
            {
                case ItemKind.SilverRevolver: sound.At("counter/revolver", hv.transform.position, 1, 1, 50); hv.Hit(target); if (res == UseResult.Evaded && entity) entity.Sidestep(Vector3.Cross(Vector3.up, (target - from).normalized) * .6f); yield return fx.Shot(from, target, hit); break;
                case ItemKind.StakeThrower: sound.At("counter/stake", hv.transform.position, .9f); yield return fx.Stake(from, target, hit, res == UseResult.Deflected); if (res == UseResult.Deflected) sound.At("impact/wood", target, .7f, 1.1f); else if (hit) sound.At("counter/stake_hit", target, .9f); if (res == UseResult.Evaded && entity) entity.Sidestep(Vector3.Cross(Vector3.up, (target - from).normalized) * .7f); break;
                case ItemKind.ServiceRevolver: sound.At("field/revolver", hv.transform.position, 1, 1, 50); hv.Hit(target); if (res == UseResult.Evaded && entity) entity.Sidestep(Vector3.Cross(Vector3.up, (target - from).normalized) * .6f); yield return fx.Shot(from, target, hit); break;
                case ItemKind.Resonator: sound.At("field/resonator", hv.transform.position, 1, 1, 38); yield return fx.Resonate(from, target, res == UseResult.Disrupted); break;
                case ItemKind.FlashGun: fx.Flash(hv.transform.position + Vector3.up * 1.5f, (target - from).normalized, 520); sound.At("field/flash", hv.transform.position, 1, 1, 38); break;
                case ItemKind.BindingLine: sound.At("field/line", hv.transform.position, 1, 1, 34); yield return fx.Bind(from, target, res == UseResult.Restrained); sound.At(res == UseResult.Restrained ? "field/line_hold" : "impact/wood", target, .9f, 1, 34); break;
                case ItemKind.DisruptionCharge: sound.At("switch/toggle", hv.transform.position, .9f); yield return fx.Charge(from, target); sound.At("field/charge", target, 1, 1, 42); Rig.Shake(.4f); break;
                case ItemKind.FormStabiliser: sound.At("counter/stabiliser", hv.transform.position, 1, 1, 42); if (res == UseResult.Evaded && entity) entity.Sidestep(Vector3.Cross(Vector3.up, (target - from).normalized) * .8f); yield return fx.Set(target, hit); break;
                case ItemKind.PhaseRecorder: sound.At("counter/playback", hv.transform.position, 1, 1, 46); yield return fx.Resonate(from, target, hit); if (hit) yield return fx.Inhale(target, new Color(1.2f, .8f, 1.5f, .6f), .7f); break;
                case ItemKind.ArcLantern: sound.At("counter/arc", hv.transform.position, 1, 1, 46); if (res == UseResult.Evaded && entity) entity.Sidestep(Vector3.Cross(Vector3.up, (target - from).normalized) * .9f); yield return fx.Arc(from, target); break;
                default: fx.Flash(hv.transform.position + Vector3.up * 1.5f, (target - from).normalized, 300); sound.At("counter/shutter", hv.transform.position, 1); if (res == UseResult.Captured) entity.Unrest(1); break;
            }
            if (res is UseResult.Staggered or UseResult.Wounded) { entity.Hit(hv.transform.position); sound.At(Cry("hurt"), target, .9f, 1, 40); Rig.Shake(.3f); }
            if (entity && (res is UseResult.Disoriented or UseResult.Disrupted)) { entity.Pose("Hurt", 1.2f); entity.Jitter(.8f); if (M.Entity.Kind is not (EntityKind.Ghost or EntityKind.Possession)) sound.At(Cry("hurt"), target, .5f, 1.1f, 36); }
            hud.Omen(Results[(int)res], res == UseResult.Neutralized || res == UseResult.Captured ? 0 : 1); yield return Wait(.7f);
        }
        IEnumerator Bang(GameEvent e, HunterView hv, UseResult res)
        {
            var at = Layout.World(e.To) + Vector3.up * .25f; ShowStorey(e.From); Rig.Frame(hv.transform.position, at); hv.Face(Bearing(hv.transform.position, at)); hv.Act("Aim", 1.2f); sound.At("counter/cock", hv.transform.position, .7f, 1.3f); yield return Wait(e.Text == "reaction" ? .1f : .35f);
            yield return fx.Bang(hv.transform.position + Vector3.up * 1.4f, at); sound.At("field/charge", at, 1, 1.25f, 46); sound.At("field/flash", at, 1, .8f, 46); Rig.Shake(.7f); if (entity && res == UseResult.Disoriented) { entity.Pose("Hurt", 1.6f); entity.Jitter(1); if (M.Entity.Kind is not (EntityKind.Ghost or EntityKind.Possession)) sound.At(Cry("hurt"), entity.transform.position, .8f, 1.1f, 40); }
            hud.Omen(res switch { UseResult.Disoriented => "Disoriented", UseResult.NoEffect => "No effect", _ => "Nothing caught" }, 1); yield return Wait(.7f);
        }
        IEnumerator Chant(GameEvent e, HunterView hv)
        {
            if (hv == null) { hud.Caption($"The entity tightens its grip: {e.Value}%.", 4); yield break; }
            var host = Layout.World(e.To); hv.Face(Bearing(hv.transform.position, host)); hv.Act("Note", 2.6f); Rig.Look((hv.transform.position + host) / 2, true);
            sound.At("counter/chant_page", hv.transform.position, .7f); sound.At("synth/verse", hv.transform.position, .9f, e.Value < 0 ? .8f : 1 + (100 - e.Value) / 200f, 40); if (e.Text != null) hud.Caption($"{hv.H.Name}: \"{e.Text}\"", 6);
            yield return fx.Chant(hv.transform.position, host, e.Other == 0 && e.Value >= 0);
            if (e.Value >= 0 && entity && M.Entity.Revealed) { entity.Jitter(1); if (e.Other == 1) sound.At("possessed/breath", host, .9f, 1, 40); }
        }
        IEnumerator Neutralized(GameEvent e)
        {
            var k = (EntityKind)e.Id; var at = entity ? entity.transform.position : Layout.World(e.To); fx.Unbind(); ShowStorey(e.To); Rig.Look(at, true); Rig.Zoom(14); sound.Hush(8); yield return new WaitForSeconds(.8f);
            sound.Ui("synth/banish", .9f); StartCoroutine(fx.Release(at, k == EntityKind.Ghost ? new Color(.6f, .75f, 1) : new Color(1, .75f, .45f))); Rig.Shake(.6f);
            switch (k)
            {
                case EntityKind.Ghost: sound.At("ghost/capture", at, 1, 1, 60); entity.Unrest(1); entity.Vanish(.35f); break;
                case EntityKind.Vampire: sound.At("vampire/death", at, 1, 1, 60); entity.Hit(at + Vector3.forward); entity.Fall(); yield return new WaitForSeconds(.8f); fx.Burst(at + Vector3.up * .4f, new Color(.25f, .23f, .2f, .6f), 40); entity.Vanish(.45f); break;
                case EntityKind.Possession: sound.At("possessed/release", at, 1, 1, 60); yield return entity.Change(FigureView.Look.Living, () => 1.4f, null); entity.Fall(); break;
                case EntityKind.Werewolf: sound.At("wolf/death", at, 1, 1, 60); yield return entity.Change(FigureView.Look.Living, () => 1.4f, null); entity.Fall(); break;
                case EntityKind.Shapeshifter: sound.At("shifter/set", at, 1, 1, 60); entity.Unrest(0); yield return new WaitForSeconds(1.2f); entity.Fall(); break;
                case EntityKind.Banshee: sound.At("banshee/silence", at, 1, 1, 60); entity.Vanish(.6f); break;
                case EntityKind.Shadow: sound.At("shadow/burn", at, 1, 1, 60); fx.Burst(at + Vector3.up, new Color(0, 0, 0, .8f), 46); entity.Vanish(.7f); break;
                default: sound.At("revenant/fall", at, 1, 1, 60); entity.Fall(); entity.Vanish(.25f); break;
            }
            hud.Omen(e.Text, 0); yield return new WaitForSeconds(3); foreach (var l in M.Map.Lamps) if (!l.Blown) lamps[l.Id].Set(l.Shines, false);
        }

        // ---- somebody behind it ------------------------------------------------------------------------------------

        IEnumerator Belongs(GameEvent e, Vector3 at)
        {
            if (e.Value > 0) { ShowStorey(e.To); sound.At("clerk/hum", entity ? entity.transform.position : at, 1, 1, 44); if (entity) { entity.Jitter(.5f); Rig.Look(entity.transform.position); } hud.Omen("The wire is humming", 1); hud.Caption(e.Text, 8); yield return Wait(.9f); yield break; }
            sound.At(e.Id == (int)Patron.Cataloguer ? "clerk/tag" : "graft/thread", at, .9f, 1, 40); hud.Found($"Not like the others: {e.Text.ToLowerInvariant()}", e.Text2, "bound"); hud.Refresh(); yield return Wait(.6f);
        }
        /// <summary>What it does is quiet: a voice, a page, and once a lamp that dips.</summary>
        IEnumerator Audience(GameEvent e, HunterView hv, Vector3 at)
        {
            var pages = reader ? reader.transform.position : at; ShowStorey(M.Principal.Cell); Visibility();
            switch (e.Value)
            {
                case 0: Rig.Look(at); Rig.Zoom(12); sound.Hush(4); if (hv) hv.Face(Bearing(hv.transform.position, at)); if (reader) reader.Visible(true); sound.At("reader/pages", at, .9f, 1, 40); hud.Omen("Somebody is reading", 1); yield return Wait(1.6f); sound.At("reader/voice", at, .8f, 1, 40); hud.Found("Somebody is reading", $"{e.Text} It is very old and has no strength at all. Speak to it, take the volume, or let it finish.", "listening", true); yield return Wait(.8f); break;
                case 1: sound.At("reader/voice", pages, .85f, 1, 44); if (reader) reader.Pose("Talk", 1.4f); hud.Omen(e.Text, 1); yield return Wait(.8f); break;
                case 2: hv.Face(Bearing(hv.transform.position, pages)); hv.Act("Talk", 1.6f); yield return Wait(.7f); if (reader) { reader.Face(hv.transform.position); reader.Pose("Talk", 1.4f); } sound.At("reader/answer", pages, .85f, 1, 40); hud.Found("It answers", e.Text, "listening"); yield return Wait(.7f); break;
                case 3: if (reader) reader.Face(hv.transform.position); sound.At("reader/pages", pages, 1, .8f, 40); hud.Omen("The volume is ours", 0); hud.Caption(e.Text, 9); yield return Wait(.9f); break;
                case 5: sound.At("reader/bell", pages, 1, 1, 60); hud.Omen("A bell, once", 1); hud.Caption(e.Text, 9); yield return Wait(1.1f); break;
                default: Rig.Look(pages); sound.At("reader/leave", pages, 1, 1, 46); yield return Wait(.6f); if (reader) reader.Vanish(1.2f); if (lit) lit.enabled = false; fx.Relic(M.Relic); hud.Omen("It has gone", 1); hud.Caption(e.Text, 9); yield return Wait(1); break;
            }
        }

        // ---- capture and rescue ------------------------------------------------------------------------------------

        HunterView Held => views.Find(v => v.Taken);
        string Cry(string what) => M.Entity.Kind switch { EntityKind.Werewolf => "wolf/" + what, EntityKind.Vampire => "vampire/" + what, EntityKind.Possession => "possessed/" + what, EntityKind.Revenant => "revenant/" + what, EntityKind.Shapeshifter => "shifter/" + what, EntityKind.Banshee => "banshee/hurt", EntityKind.Shadow => "shadow/" + what, _ => what == "attack" ? "ghost/attack" : "ghost/pass" };
        /// <summary>Whoever is there and cares most says so. Words on the screen, and nothing else: no roll and no rule knows about it.</summary>
        void React(HunterView to, string what)
        {
            if (app.InPlay is not { } c || c.Person(to.H.Who.Id) is not { } whom) return; Agent said = null; Bond best = null; foreach (var v in views) { if (v == to || !v.H.Active || c.Person(v.H.Who.Id) is not { } a || c.Between(a, whom) is not { Stage: >= BondStage.Friend, Strained: false } b) continue; if (best == null || b.Stage > best.Stage || b.Stage == best.Stage && b.Warmth > best.Warmth) { best = b; said = a; } }
            if (said != null) hud.Caption(PersonnelCatalog.InTheField(best.Stage, what, said, whom), 11);
        }
        void Pain(HunterView v) => sound.At(v.H.Who.Female ? "hunter/hurt_woman" : "hunter/hurt_man", v.transform.position, .75f, 1, 30);
        static string Meddling(string t) => t == null ? "ambient/disturbance" : t.Contains("slams") ? "door/slam" : t.Contains("flashlight dies") ? "synth/fail" : t.Contains("scream") ? "possessed/change" : t.Contains("flickers") ? "house/bulb" : "house/knock";
        IEnumerator Seize(GameEvent e, HunterView hv)
        {
            ShowStorey(e.From); var from = entity.transform.position; var at = hv.transform.position; Rig.Look((at + from) / 2, true); Rig.Zoom(12); sound.Hush(1.2f); if (!entity.Shown) entity.Appear(); entity.Strike(at, 1.1f); yield return Wait(.3f);
            sound.At("capture/seize", at, 1, 1, 46); hv.Hit(from); Rig.Shake(.9f); hud.Hurt(); yield return Wait(.45f); hv.TakenBy(entity); sound.At("capture/struggle", at, .9f, 1, 40); hud.Omen(e.Text, 2); hud.Found($"It has {hv.H.Name}", e.Text + " " + M.Objective, "taken", true); Visibility(); yield return Wait(1.3f);
        }
        IEnumerator Freed(GameEvent e, HunterView hv)
        {
            ShowStorey(e.To); Rig.Look(Layout.World(e.To), true); Rig.Zoom(13); var by = e.Other >= 0 && e.Other < views.Count ? views[e.Other] : null; if (by) { by.Face(Bearing(by.transform.position, entity.transform.position)); by.Act("Work", 1.2f); yield return Wait(.35f); }
            sound.At("capture/freed", entity.transform.position, 1, 1, 40); entity.Hit(by ? by.transform.position : Layout.World(e.To)); hv.Freed(e.To); Visibility(); hud.Omen(e.Text, 0); yield return Wait(1.1f);
        }
        IEnumerator Lost(GameEvent e, HunterView hv)
        {
            bool taken = hv.Taken; var at = hv.transform.position; if (taken) { ShowStorey(e.To); Rig.Look(at, true); Rig.Zoom(12); sound.Hush(5); entity.Face(at); entity.Strike(at, .4f); yield return Wait(.5f); }
            sound.At(e.Value switch { 1 => "wolf/feed", 2 => "vampire/turn", _ => hv.H.Who.Female ? "hunter/death_woman" : "hunter/death_man" }, at, 1, 1, 44); hud.Omen(e.Text, 2); hud.Found($"{hv.H.Name} is lost", e.Text, "memorial", true); if (taken) Rig.Shake(.5f); yield return hv.Perish(Speed); yield return Wait(taken ? 1.2f : .6f);
        }
        /// <summary>Where to pin what is on the entity, or null while it cannot be seen.</summary>
        public Vector3? EntityHead => entity && entity.Shown && M.EntityBody && !M.Entity.Neutralized && OnScreen(entity.At) ? entity.Head : null;
        public Vector3 HeadOf(Hunter h) => views[h.Id].Head;
    }
}

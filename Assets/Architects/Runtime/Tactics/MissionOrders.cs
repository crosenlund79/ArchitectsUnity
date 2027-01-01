using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>What the player may order. Anything refused says why; anything risky shows its odds before it is chosen.</summary>
    public sealed partial class Mission
    {
        // ---- movement ----------------------------------------------------------------------------------------

        public float StrideOf(Hunter h) => h.Carrying != null ? Cfg.StrideCarrying : Guest is { Here: true } g && g.With == h.Id ? Cfg.StrideLeading * (h.Quiet && Covert ? Cfg.SneakStride : 1) : (h.Quiet && Covert ? Cfg.SneakStride : 1) * (h.Hp == 1 ? Cfg.StrideHurt : Cfg.StridePerAp) + (h.Who.Rank >= 2 ? Cfg.VeteranStride : 0);
        public TacticalMap.Field ReachOf(Hunter h) => Map.Reach(h.Cell, h.Stride + h.Ap * StrideOf(h), c => Blocked(c) ? float.PositiveInfinity : 0);
        bool Blocked(Cell c) => (EntityBody && !Entity.Neutralized && Entity.Cell == c) || (Occupant is { Present: true } o && o.Cell == c && Arrived) || Guest is { Here: true, With: < 0 } g && g.Cell == c;
        public int MoveCost(Hunter h, float metres) => Mathf.Max(0, Mathf.CeilToInt((metres - h.Stride - .01f) / StrideOf(h)));
        public bool Occupied(Cell c, Hunter except = null) => Hunters.Any(o => o != except && o.Present && o.CarriedBy == null && o.Cell == c) || Blocked(c) || Guest is { Here: true, With: >= 0 } g && g.Cell == c && g.With != except?.Id;

        /// <summary>Walks as far as the order allows. Stops early when something hostile comes into view; unused stride is kept.</summary>
        public bool Move(Hunter h, Cell to) { bool ok = Walk(h, to); ResolvePending(); return ok; }
        bool Walk(Hunter h, Cell to)
        {
            if (Over || !Arrived || !h.Active || h.Struggling || to == h.Cell || Occupied(to, h)) return false;
            var f = ReachOf(h); var path = f.PathTo(to); if (path.Count == 0) return false;
            if (h.Hidden) { h.Hidden = false; Emit(Ev.Hide, h.Id, to: h.Cell, value: 0); }
            h.Ready = null; h.Braced = null; h.Guard = false; bool saw = Entity.Hostile && EntityVisible; float prev = 0;
            foreach (var c in path)
            {
                float step = f.Cost[c] - prev; prev = f.Cost[c];
                while (h.Stride + .001f < step) { if (h.Ap == 0) return true; h.Ap--; h.Stride += StrideOf(h); }
                h.Stride -= step; if (!(h.Quiet && Covert)) h.Noise += step;
                if (Map.DoorBetween(h.Cell, c) is { Open: false } d) SetDoor(d, true, h.Id);
                var from = h.Cell; h.Cell = c; if (from.L == c.L) h.Facing = Mathf.Repeat(Mathf.Atan2(c.X - from.X, c.Z - from.Z) * Mathf.Rad2Deg, 360);
                if (h.Carrying != null) h.Carrying.Cell = c;
                Emit(Ev.Step, h.Id, from, c); Follow(h, from); RelightTorches(); NoticeEntity(); Perceive(h);
                if (Entity.Hostile && !saw && EntityVisible && !Occupied(c, h)) { Emit(Ev.Message, h.Id, c, c, text: $"{h.Name} stops."); break; }
                saw = Entity.Hostile && EntityVisible;
            }
            return true;
        }

        void SetDoor(Door d, bool open, int by)
        {
            foreach (var g in Map.Doors) if (g == d || d.Garage && g.Garage && g.Name == d.Name) { g.Open = open; if (open) foreach (var h in Hunters) if (h.Braced == g) h.Braced = null; Emit(Ev.Door, g.Id, g.A, g.B, open ? 1 : 0, other: by); }
            Map.RelightLamps(); RelightTorches();
        }

        public void Face(Hunter h, float yaw)
        {
            if (Over || !h.Active || h.Hidden || h.Struggling) return;
            h.Facing = Mathf.Repeat(yaw, 360); Emit(Ev.Face, h.Id, value: h.Facing); RelightTorches(); NoticeEntity(); Perceive(h);
        }

        // ---- the list of things an investigator can do ----------------------------------------------------------

        delegate Interaction Adder(string key, string label, int ap, Action act, string why = null, string help = null, Cell? at = null, Vector3? world = null, int rank = 5);

        public List<Interaction> Options(Hunter h)
        {
            var list = new List<Interaction>(); if (Over || h == null || !h.Active || h.Struggling || !Arrived) return list;
            Interaction Add(string key, string label, int ap, Action act, string why = null, string help = null, Cell? at = null, Vector3? world = null, int rank = 5)
            {
                if (why == null && h.Ap < ap) why = $"Needs {ap} AP; {h.Name} has {h.Ap}.";
                if (why == null && h.Hidden && key != "hide") why = "Come out of hiding first.";
                var i = new Interaction { Key = key, Label = label, Ap = ap, Ok = why == null, Why = why, Help = help, At = at ?? h.Cell, World = world ?? Layout.World(at ?? h.Cell) + Vector3.up, Marker = at.HasValue, Rank = rank, Gear = GearOf(h, key) };
                i.Do = () => { if (!i.Ok || Over) return; i.Ok = false; h.Ap = Mathf.Max(0, h.Ap - ap); act(); RelightTorches(); NoticeEntity(); CheckOver(); ResolvePending(); };
                list.Add(i); return i;
            }
            EntityOptions(h, Add); HuntOptions(h, Add); GuardOptions(h, Add); AimOptions(h, Add); CircumstanceOptions(h, Add); MedicalOptions(h, Add); PlaceOptions(h, Add); PileOptions(h, Add); ItemOptions(h, Add);
            Add("torch", h.TorchOn ? "Flashlight off" : "Flashlight on", 0, () => { h.TorchOn = !h.TorchOn; Emit(Ev.Torch, h.Id, value: h.Torch ? 1 : 0); RelightTorches(); Perceive(h); },
                h.TorchDead > 0 ? $"The flashlight is dead for {h.TorchDead} more {(h.TorchDead == 1 ? "turn" : "turns")}." : null, "Light lets you see further and read evidence in dark rooms. It also shows you to anything watching.", rank: 7);
            return list.OrderBy(i => i.Rank).ToList();
        }

        static Gear GearOf(Hunter h, string key)
        {
            string k = key.Split(':')[0]; if (k == "heal") return h.Find(ItemKind.MedicalBag); if (k is not ("use" or "ready" or "chant" or "scan" or "drop" or "give")) return null; return int.TryParse(key[(key.LastIndexOf(':') + 1)..], out int id) ? h.Gear.Find(g => g.Item.Id == id) : null;
        }

        // ---- confronting and neutralising ---------------------------------------------------------------------

        /// <summary>The odds of one use of a countermeasure, computed the same way for the preview and the roll.</summary>
        public sealed class Odds { public float Hit, Evade, Deflect, Win; public UseResult OnHit = UseResult.Neutralized; public string Note; }
        public Odds OddsOf(Hunter h, Gear g, bool reaction = false)
        {
            if (g.Field) return FieldOdds(h, g, reaction);
            var o = new Odds(); var e = Entity; float d = h.Cell.Dist(e.Cell);
            if (g.Kind == ItemKind.CaptureCamera)
            {
                int n = OpeningCount(reaction, h) - (e.Strength == 2 ? 1 : 0); float k = Catalog.CameraBase(g.Rarity) + n * Cfg.PlateOpening + (e.Strength == 0 ? -.3f : e.Strength == 2 ? .15f : 0) - (e.Manifest == 1 ? .1f : 0) - Mathf.Max(0, d - 5) * .03f + (reaction ? .1f : 0);
                o.Hit = 1; o.Win = Mathf.Clamp(k, .05f, .95f); o.OnHit = UseResult.Captured;
                o.Note = $"{(e.Strength == 0 ? "Faint" : e.Strength == 1 ? "Clear" : "Full")} manifestation, {(e.Manifest == 1 ? "fading" : "holding")}{(n > 0 ? $", {n} opening{(n > 1 ? "s" : "")} from the others" : ". Anything the others do to it improves the plate")}"; return o;
            }
            o.Hit = Accuracy(h, reaction);
            bool wolf = e.Kind == EntityKind.Werewolf, vamp = e.Kind == EntityKind.Vampire;
            if (g.Kind == ItemKind.SilverRevolver && wolf)
            {
                int n = OpeningCount(reaction, h); o.Evade = n >= OpeningsNeeded ? 0 : Catalog.RevolverEvade(g.Rarity) * Mathf.Pow(Cfg.OpeningEvade, n); if (n >= OpeningsNeeded && d <= Cfg.SureRange) o.Hit = 1;
                if (n < OpeningsNeeded) o.OnHit = UseResult.Wounded; o.Note = OpeningNote(reaction, h);
            }
            else if (g.Kind == ItemKind.StakeThrower && vamp)
            {
                int n = OpeningCount(reaction, h); float k = n >= OpeningsNeeded ? 0 : Mathf.Pow(Cfg.OpeningEvade, n); if (n >= OpeningsNeeded && d <= Cfg.SureRange) o.Hit = 1; o.Evade = Catalog.StakeEvade(g.Rarity) * k; o.Deflect = Catalog.StakeDeflect(g.Rarity) * k;
                if (n < OpeningsNeeded) o.OnHit = UseResult.Wounded; o.Note = OpeningNote(reaction, h);
            }
            else if (e.Kind == EntityKind.Revenant || vamp && g.Kind == ItemKind.SilverRevolver) { bool on = Resists(Status.Staggered) != null; o.OnHit = on ? UseResult.NoEffect : UseResult.Staggered; o.Note = on ? "It is on its guard against that" : $"Cannot be put down this way: {Lower(Catalog.WhyNot(e.Kind)).TrimEnd('.')}. A hit only staggers it"; }
            else if (g.Kind == e.Def.Tool && Uncanny) ThingOdds(h, g, reaction, o);
            else if (e.Kind is EntityKind.Shapeshifter or EntityKind.Banshee && g.Kind is ItemKind.SilverRevolver or ItemKind.StakeThrower) { bool on = Resists(Status.Staggered) != null; o.OnHit = on ? UseResult.NoEffect : UseResult.Staggered; o.Note = on ? "It is on its guard against that" : $"Cannot be put down this way: {Lower(Catalog.WhyNot(e.Kind)).TrimEnd('.')}. A hit only staggers it"; }
            else if (g.Kind is ItemKind.FormStabiliser or ItemKind.PhaseRecorder or ItemKind.ArcLantern) { o.OnHit = UseResult.NoEffect; o.Note = Catalog.WorthAgainst(g.Kind, e.Kind).why.TrimEnd('.'); }
            else { o.OnHit = UseResult.NoEffect; o.Note = g.Kind == ItemKind.SilverRevolver ? "Silver does nothing to this" : "A stake does nothing to this"; }
            o.Win = o.Hit * (1 - o.Evade) * (1 - o.Deflect); return o;
        }
        static string Pct(float p) => $"{Mathf.RoundToInt(p * 100)}%";
        string Preview(Odds o, Interaction i)
        {
            i.Odds.Clear();
            if (o.Win > .995f && o.OnHit is UseResult.Disoriented or UseResult.Restrained or UseResult.Disrupted) i.Odds.Add((o.OnHit.ToString(), 1));
            else if (o.OnHit == UseResult.Captured) { i.Odds.Add(("Capture", o.Win)); i.Odds.Add(("Fail", 1 - o.Win)); }
            else
            {
                string win = o.OnHit switch { UseResult.Neutralized => "Neutralise", UseResult.Staggered => "Stagger", UseResult.Wounded => "Wound", UseResult.NoEffect => "Hit, no effect", _ => o.OnHit.ToString() };
                i.Odds.Add((win, o.Win)); if (o.Evade > 0) i.Odds.Add(("Evaded", o.Hit * o.Evade)); if (o.Deflect > 0) i.Odds.Add(("Brushed aside", o.Hit * (1 - o.Evade) * o.Deflect)); i.Odds.Add(("Miss", 1 - o.Hit)); i.Odds.RemoveAll(x => x.p < .005f);
            }
            return string.Join("  ·  ", i.Odds.Select(x => $"{x.what} {Pct(x.p)}")) + (string.IsNullOrEmpty(o.Note) ? "" : $"\n{o.Note}.");
        }

        /// <summary>Why this investigator cannot use this weapon or camera on the entity right now, or null.</summary>
        public string CannotTarget(Hunter h, Gear g)
        {
            var e = Entity; if (e.Neutralized) return "It is over.";
            if (g.Charges == 0) return $"{g.Name}: nothing left to fire.";
            if (g.Field && CannotAffect(g) is { } no) return no;
            if (!g.Field && ThingRefuses(g) is { } odd) return odd;
            if (g.Kind == ItemKind.CaptureCamera) { if (e.Kind != EntityKind.Ghost || e.Manifest == 0) return "Nothing is manifesting. Wait for it, or hold the camera ready."; }
            else if (!g.Field || e.Kind != EntityKind.Ghost)
            {
                if (!g.Field && e.Kind == EntityKind.Possession && e.Revealed) return $"Not at the host. {Occupant?.First ?? "They"} is innocent; only an exorcism helps.";
                if (e.Kind == EntityKind.Ghost) return e.Manifest > 0 ? "It goes straight through. Only the capture camera holds a ghost." : "Nothing to aim at.";
                if (!e.Hostile) return Occupant is { Present: true } o ? $"Not at {o.First}, not yet. Confront it first, so it shows what it is." : "Nothing has shown itself. Provoke it, or keep looking.";
            }
            bool sees = SeesIt(h) || Map.Touching(h.Cell, e.Cell);
            if (!sees && EntityVisible && Map.Sight(h.Cell, e.Cell) && h.Cell.Flat(e.Cell) <= (LightAt(e.Cell) switch { Light3.Lit => Cfg.SightLit, Light3.Dim => Cfg.SightDim, _ => Cfg.SightDark })) return $"{h.Name} is facing away from it. Turning is free: use the right mouse button.";
            if (!sees) return "Nobody can aim at what they cannot see. Get a light on it, or get closer.";
            float reach = Catalog.Reach(g.Kind, g.Rarity); if (h.Cell.Dist(e.Cell) > reach) return $"Out of range: {h.Cell.Dist(e.Cell):0} m, the {g.Spec.Name.ToLowerInvariant()} reaches {reach:0}.";
            if (g.Field && !(g.Kind == ItemKind.DisruptionCharge && Captive != null)) return Resists(Catalog.Gives(g.Kind));
            return null;
        }

        void EntityOptions(Hunter h, Adder add)
        {
            var e = Entity;
            if (e.Neutralized) { add("close", "Close the case", 0, CloseCase, help: "It is finished. Everyone, including the wounded, goes back to the van.", rank: 0); return; }
            foreach (var g in h.Gear)
            {
                if (g.Kind == ItemKind.Flashbang) { BangOptions(h, g, add); continue; } var gg = g; string n = g.Charges >= 0 ? $" ({g.Charges})" : "";
                switch (g.Kind)
                {
                    case ItemKind.SilverRevolver: case ItemKind.StakeThrower: case ItemKind.CaptureCamera: case ItemKind.FormStabiliser: case ItemKind.PhaseRecorder: case ItemKind.ArcLantern:
                    {
                        string verb = g.Kind switch { ItemKind.SilverRevolver => "Fire silver round", ItemKind.StakeThrower => "Launch stake", ItemKind.FormStabiliser => "Set its shape", ItemKind.PhaseRecorder => "Play her voice back", ItemKind.ArcLantern => "Strike the arc", _ => "Expose a plate" };
                        string why = CannotTarget(h, g); var i = add("use:" + g.Item.Id, verb + n, g.Spec.Ap, () => Use(h, gg, false), why, $"{g.Name}. {Catalog.Effect(g.Kind, g.Rarity)}.", rank: 0);
                        if (why == null) i.Preview = Preview(OddsOf(h, g), i);
                        add("ready:" + g.Item.Id, $"Hold the {g.Spec.Short.ToLowerInvariant()} ready", Mathf.Max(1, h.Ap), () => { h.Ready = gg.Kind; h.Braced = null; h.Guard = false; Emit(Ev.Ready, h.Id, to: h.Cell, value: (int)gg.Kind); },
                            g.Charges == 0 ? $"{g.Name}: nothing left." : h.Ready == g.Kind ? "Already holding it ready." : null,
                            g.Kind == ItemKind.CaptureCamera ? $"Uses the rest of this turn. The camera fires by itself the moment something manifests in view, 10% surer than by hand. {PlateOdds(g, true)}." : "Uses the rest of this turn. Fires by itself when the entity comes into view within range; catching it as it attacks is an opening.", rank: 1);
                        break;
                    }
                    case ItemKind.ServiceRevolver: case ItemKind.Resonator: case ItemKind.FlashGun: case ItemKind.BindingLine: case ItemKind.DisruptionCharge:
                    {
                        string why = CannotTarget(h, g), what = Identified is { } known ? Catalog.Against(g.Kind, known) ?? $"No use against a {Catalog.Def(known).Name.ToLowerInvariant()}." : Catalog.StatusHelp(Catalog.Gives(g.Kind));
                        var i = add("use:" + g.Item.Id, g.Kind switch { ItemKind.ServiceRevolver => "Fire .38", ItemKind.Resonator => "Resonator", ItemKind.FlashGun => "Flash gun", ItemKind.BindingLine => "Binding line", _ => "Disruption charge" } + n, g.Spec.Ap, () => Use(h, gg, false), why, why == null ? g.Spec.Help : $"{g.Spec.Help} {what}", rank: 0);
                        if (why == null) { i.Preview = Preview(OddsOf(h, g), i) + "\n" + FieldPreview(h, g); }
                        if (Identified is { } foe && Catalog.Against(g.Kind, foe) == null) break;
                        add("ready:" + g.Item.Id, $"Hold {g.Spec.Short.ToLowerInvariant()} ready", Mathf.Max(1, h.Ap), () => { h.Ready = gg.Kind; h.Braced = null; h.Guard = false; Emit(Ev.Ready, h.Id, to: h.Cell, value: (int)gg.Kind); }, g.Charges == 0 ? $"{g.Name}: nothing left." : h.Ready == g.Kind ? "Already holding it ready." : null,
                            $"Uses the rest of this turn. Goes off by itself when it comes within {g.Spec.Range:0} m in view, and spoils that very attack: held ready, {(g.Kind == ItemKind.FlashGun ? "it gives the others an opening on their next turn" : "it also stops anyone being taken")}.", rank: 4);
                        break;
                    }
                    case ItemKind.RiteBook:
                    {
                        var o = Occupant; string why = o is not { Present: true } && !(e.Kind == EntityKind.Possession && e.Revealed) ? "There is nobody here to read the verses at." : null;
                        var target = e.Kind == EntityKind.Possession && e.Revealed ? e.Cell : o?.Cell ?? h.Cell;
                        if (why == null && !(Sees(h, target) || Map.Touching(h.Cell, target))) why = "The host must be in sight. Get a light on them.";
                        if (why == null && h.Cell.Dist(target) > g.Spec.Range) why = $"Too far to be heard: {h.Cell.Dist(target):0} m. Within {g.Spec.Range:0} m.";
                        var verse = BestVerse(); int power = VersePower(h, g, Chorus(h));
                        var i = add("chant:" + g.Item.Id, $"Chant: {verse?.Name ?? "the opening verse"}", g.Spec.Ap, () => Chant(h, gg), why,
                            $"{g.Name}. Each verse loosens a possessing entity's grip by {power}. Others chanting in the same turn add their voices, and every opening makes it harder to resist.", rank: 0);
                        if (why == null) { float resist = Resist(h); i.Odds.Add(("Takes hold", 1 - resist)); i.Odds.Add(("Resisted", resist)); i.Preview = e.Kind == EntityKind.Possession && e.Revealed ? $"Grip {e.Attachment}% → about {Mathf.Max(0, e.Attachment - power)}%  ·  Resisted {Pct(resist)}" : $"If something is riding {o?.First}, this forces it out into the open. If not, nothing answers."; }
                        break;
                    }
                    case ItemKind.AnchorScanner:
                        add("scan:" + g.Item.Id, "Take an anchor reading", g.Spec.Ap, () => ScanFor(h, gg), help: $"{g.Name}. {Catalog.Effect(g.Kind, g.Rarity)}. Shows whether anything here is anchored, and roughly where.", rank: 0); break;
                }
            }
            if (!e.Hostile)
            {
                var o = Occupant; bool facing = o is { Present: true } && o.Cell.Dist(h.Cell) <= 6 && (Sees(h, o.Cell) || Map.Touching(h.Cell, o.Cell));
                if (o is { Present: true } && o.Def.Role != OccupantRole.Innocent || o is { Present: true, Freed: false })
                    add("confront", $"Confront {o.First}", Cfg.ConfrontAp, () => Confront(h), facing ? null : $"{o.First} must be close, within 6 m, and in sight.",
                        $"Say it to {Pron(o.Def, true)} face. If something is hiding in {o.First}, it shows itself now, on your terms: have your countermeasures ready. If not, you have frightened an innocent person.", rank: 2);
                add("provoke", "Provoke it", 1, () => Provoke(h), Map.Outdoors(h.Cell) && e.Kind != EntityKind.Revenant ? "From inside the house." : null,
                    Haunt != null && Calls(h) ? $"This is where it keeps itself. Called here it shows itself at once, and you have the first move." : Haunt != null && Uncanny ? $"Called in the {Haunt.Room}, it would show itself at once, on your terms. From here it only grows restless." : "Call it out. Raises aggression sharply; a ghost will show itself soon after. Useful when you are ready and it is not.", rank: Calls(h) && Identified != null ? 1 : 6);
            }
            if (e.Coffin is { Found: true } c && !e.CoffinSealed && Near(h, c.Cell))
                add("seal", "Seal the coffin", Cfg.SealAp, () => { e.CoffinSealed = true; Emit(Ev.Seal, h.Id, to: c.Cell); Provoked(Cfg.Seal, $"{h.Name} sealed the coffin"); Radio(h.Id, "Long box is shut. Nailed.", "The coffin is sealed. A vampire cut off from its earth is slower: it can no longer flit or turn to mist, and that is one opening for good."); },
                    help: "Nails and salt. A vampire kept from its earth cannot flit or turn to mist, and it is one opening closer to the end. It will know.", at: c.Cell, world: c.At + Vector3.up * .5f, rank: 1);
            foreach (var k in Keepsakes)
            {
                if (k.Destroyed || !k.Seen || !Near(h, k.Cell)) continue; var kk = k;
                add("destroy:" + k.Id, $"Destroy the {k.Name.ToLowerInvariant()}", Cfg.DestroyAp, () => Destroy(h, kk),
                    k.Known && !k.Anchor && !k.Charged ? "An occultist has already said this is only an object." : null,
                    "If this anchors a revenant, it falls. If not, whatever lives here will know you tried.", at: k.Cell, world: k.At + Vector3.up * .3f, rank: 1);
            }
            foreach (var c2 in Caches)
            {
                if (c2.Opened || !Near(h, c2.Cell)) continue; var cc = c2;
                add("cache:" + c2.Id, $"Search the {c2.Name.ToLowerInvariant()}", Cfg.CacheAp, () => Open(h, cc), help: "People hide things worth having. Rummaging through their belongings is noticed.", at: c2.Cell, world: c2.At + Vector3.up * .6f, rank: 3);
            }
        }

        Catalog.Verse BestVerse() => Verses.Select(v => Catalog.Verses[v]).OrderByDescending(v => v.Power).FirstOrDefault();
        bool Chorus(Hunter h) => Hunters.Any(o => o != h && o.ChantTurn == Turn);
        int VersePower(Hunter h, Gear g, bool chorus) => Catalog.VersePower(g.Rarity) + (BestVerse()?.Power ?? 0) + (h.Has(Expertise.Occultist) ? (int)Cfg.OccultistVerse : 0) + (chorus ? (int)Cfg.ChorusBonus : 0) + (Entity.Revealed && OpeningCount(false, h) >= OpeningsNeeded ? Cfg.VerseExposed : 0);
        float Resist(Hunter h) { int n = Entity.Revealed ? OpeningCount(false, h) : 0; return n >= OpeningsNeeded ? 0 : Mathf.Max(.05f, Cfg.ChantResist - n * Cfg.VerseOpening - (Chorus(h) ? Cfg.ChorusResist : 0)); }

        /// <summary>Fires, launches or exposes. Reaction shots are taken in the entity's turn by whoever held the item ready.</summary>
        void Use(Hunter h, Gear g, bool reaction)
        {
            var e = Entity; if (CannotTarget(h, g) != null) return; h.Facing = Mathf.Repeat(Mathf.Atan2(e.Cell.X - h.Cell.X, e.Cell.Z - h.Cell.Z) * Mathf.Rad2Deg, 360); if (g.Field) { UseField(h, g, reaction); return; } g.Charges--;
            var o = OddsOf(h, g, reaction); double r = rng.NextDouble(); UseResult res;
            if (g.Kind == ItemKind.CaptureCamera) res = r < o.Win ? UseResult.Captured : e.Strength == 0 || e.Manifest == 1 ? UseResult.Underexposed : UseResult.Blurred;
            else if (r >= o.Hit) res = UseResult.Miss;
            else if (rng.NextDouble() < o.Evade) res = UseResult.Evaded;
            else if (rng.NextDouble() < o.Deflect) res = UseResult.Deflected;
            else res = o.OnHit;
            Emit(Ev.Use, h.Id, h.Cell, e.Cell, (int)res, other: (int)g.Kind, text: reaction ? "reaction" : null);
            string name = e.Def.Name.ToLowerInvariant(), what = g.Kind == ItemKind.SilverRevolver ? "the shot" : g.Kind == ItemKind.StakeThrower ? "the stake" : g.Kind == ItemKind.FormStabiliser ? "the field" : g.Kind == ItemKind.ArcLantern ? "the arc" : "the plate"; if (Uncanny && g.Kind == e.Def.Tool && ThingUsed(h, res)) return;
            switch (res)
            {
                case UseResult.Miss: Radio(h.Id, "Missed. Missed!", $"{h.Name} misses."); break;
                case UseResult.Evaded: Radio(h.Id, "It moved. Too fast.", $"The {name} sidesteps {what}. Supernatural reflexes; " + (g.Kind == ItemKind.SilverRevolver ? "every opening leaves it less room: stagger it, blind it, bind it, or catch it attacking." : "every opening leaves it less room: lamplight, a sealed coffin, a field tool.")); break;
                case UseResult.Deflected: Radio(h.Id, "It swatted it away.", $"The {name} brushes the stake aside. A better thrower, or a sealed coffin, makes that harder."); break;
                case UseResult.Wounded:
                    e.Marked = true; Radio(h.Id, "Hit it. It's still moving.", g.Kind == ItemKind.SilverRevolver ? $"Silver burns in it. That is one opening, as long as you keep after it. Finishing it takes {OpeningsNeeded} at once." : $"The stake went in, not home. That is one opening, until it feeds. Finishing it takes {OpeningsNeeded} at once.", true);
                    BreakAway(); break;
                case UseResult.Staggered: Put(Status.Staggered, h); Radio(h.Id, "Hit. It's down. No, it's getting up.", $"{Catalog.Against(ItemKind.ServiceRevolver, e.Kind)} {Catalog.WhyNot(e.Kind)}"); break;
                case UseResult.NoEffect: Radio(h.Id, "Hit it. Nothing.", $"A clean hit, and the {name} does not care. Wrong countermeasure."); break;
                case UseResult.Underexposed: Radio(h.Id, "Plate's blank. Too faint.", "Underexposed: the manifestation was too faint or too brief for this camera. Stronger manifestations and better cameras capture more."); break;
                case UseResult.Blurred: Radio(h.Id, "Blurred it.", "The plate shows a smear: it moved as the shutter fell. Try again while it holds."); break;
                default: Neutralize(h, g.Kind == ItemKind.CaptureCamera ? $"{h.Name} captures it on the plate. The {Noun} exhales." : g.Kind == ItemKind.StakeThrower ? $"{h.Name}'s stake goes home. The vampire is dust and an old coat." : $"{h.Name}'s silver finds the heart. The werewolf falls, and is a {(Occupant?.Def.Female == true ? "woman" : "man")} again."); break;
            }
        }

        void Chant(Hunter h, Gear g)
        {
            var e = Entity; var o = Occupant; h.ChantTurn = Turn;
            if (e.Kind != EntityKind.Possession)
            {
                Emit(Ev.Chant, h.Id, h.Cell, o?.Cell ?? h.Cell, -1); Provoked(Cfg.FailedConfront, $"{h.Name} chanted at {o?.First}");
                int before = Candidates; Tested("Verses unanswered", h, Catalog.AllEntities & ~Catalog.Bit(EntityKind.Possession), $"The verses force a possessing entity into the open. {o?.First} only stared.", false);
                Radio(h.Id, "Read the verses. Nothing home.", $"Nothing answers the verses. Whatever this is, it is not riding {o?.First}. Not a possession."); if (before != Candidates) Assess(); return;
            }
            if (!e.Hostile) BecomeHostile(false);
            bool chorus = Hunters.Any(x => x != h && x.ChantTurn == Turn && x != h); float resist = Resist(h); int power = VersePower(h, g, chorus);
            if (rng.NextDouble() < resist) { Emit(Ev.Chant, h.Id, h.Cell, e.Cell, e.Attachment, other: 1); Radio(h.Id, "It's shouting me down.", $"Resisted. The entity drowns out the verse. Its grip holds at {e.Attachment}%. More voices make that harder."); return; }
            e.Attachment = Mathf.Max(0, e.Attachment - power); Emit(Ev.Chant, h.Id, h.Cell, e.Cell, e.Attachment, other: 0, text: BestVerse()?.Line);
            if (e.Attachment <= 0) { Neutralize(h, $"The last verse lands. Something leaves {o?.First} like breath on a cold morning, and {Pron(o?.Def ?? Case.Occupant)} is only {(o?.Def.Female == true ? "a frightened woman" : "a frightened man")} on the floor."); if (o != null) { o.Freed = true; o.Present = true; o.Cell = e.Cell; } }
            else Radio(h.Id, "Verse is in. It's slipping.", $"The verse takes hold. Its grip on {o?.First}: {e.Attachment}%.");
        }

        void ScanFor(Hunter h, Gear g)
        {
            Provoked(Cfg.Instrument, null); int before = Candidates;
            if (Entity.Kind != EntityKind.Revenant)
            {
                Emit(Ev.Scan, h.Id, h.Cell, h.Cell, 0); Tested("No anchor signal", h, Catalog.AllEntities & ~Catalog.Bit(EntityKind.Revenant), "A revenant is always tied to an anchor, and the scanner finds none on the property.", false);
                Radio(h.Id, "Scanner's flat. No anchor.", "No anchor signal anywhere on the property. Not a revenant."); if (before != Candidates) Assess(); return;
            }
            var a = Entity.Anchor.Cell; float r = Mathf.Max(1.5f, Catalog.ScanRadius(g.Rarity) - (h.Has(Expertise.Technician) ? 1 : 0)); var c = Mark(h, r); Tested("Anchor signal", h, Catalog.Bit(EntityKind.Revenant), "Only a revenant is tied to an anchor, and there is one here.", true); bool woke = !Entity.Hostile;
            Radio(h.Id, $"Signal. Anchor's {(a.L != h.Cell.L ? Layout.Height(a.L) > Layout.Height(h.Cell.L) ? "above us" : "below us" : "on this floor")}.", $"Anchor signal: somewhere within {r:0.#} m of the marked spot, in the {Layout.NameOf(c)}. Destroy the right object and the revenant falls.");
            if (before != Candidates) Assess();
            if (woke) { Radio(-1, null, "The scanner's carrier has woken it. The revenant knows you are after the anchor, and it is coming.", true); BecomeHostile(false, h); }
        }

        /// <summary>Marks an area of this radius with the anchor somewhere inside it.</summary>
        Cell Mark(Hunter h, float r)
        {
            var a = Entity.Anchor.Cell; float ang = (float)rng.NextDouble() * Mathf.PI * 2, off = (float)rng.NextDouble() * r * .55f; var c = new Cell(Mathf.RoundToInt(a.X + Mathf.Cos(ang) * off), Mathf.RoundToInt(a.Z + Mathf.Sin(ang) * off), a.L);
            Scans.Add(new Scan { Centre = c, Radius = r, By = h.Id }); Emit(Ev.Scan, h.Id, h.Cell, c, r); return c;
        }

        void Destroy(Hunter h, Keepsake k)
        {
            k.Destroyed = true; Emit(Ev.Destroy, h.Id, h.Cell, k.Cell, k.Anchor ? 1 : 0, other: k.Id, at: k.At);
            if (k.Anchor) { Neutralize(h, $"{h.Name} smashes the {k.Name.ToLowerInvariant()}. Out in the dark something drops, and does not get up."); return; }
            Provoked(Cfg.WrongAnchor, $"{h.Name} destroyed the {k.Name.ToLowerInvariant()}");
            Radio(h.Id, "Wrong one.", $"The {k.Name.ToLowerInvariant()} was only an object. It felt that, all the same.");
        }

        void Confront(Hunter h)
        {
            var o = Occupant; Emit(Ev.Say, o == null ? -1 : 1, to: o?.Cell ?? h.Cell, text: $"{h.Name}: \"We know what you are.\"");
            if (o == null || o.Def.Role == OccupantRole.Innocent)
            {
                Provoked(Cfg.FailedConfront, $"{h.Name} accused {o?.First}"); var inn = Evidence.FirstOrDefault(x => x.Kind == EvidenceKind.Innocent && !x.Found);
                Emit(Ev.Say, 0, to: o?.Cell ?? h.Cell, text: $"{o?.First}: \"What? What are you talking about?\""); Radio(h.Id, "Subject's clean.", $"{o?.First} is only frightened. Not the entity. That narrows it.");
                if (inn != null) Found(inn, h); else { int b = Candidates; Tested($"{o?.First} is not hiding anything", h, Catalog.Unhoused, Catalog.Why(EvidenceKind.Innocent, 0), true); if (b != Candidates) Assess(); }
                return;
            }
            BecomeHostile(false, h);
        }
        void Provoke(Hunter h)
        {
            Emit(Ev.Say, -1, to: h.Cell, text: $"{h.Name}: \"Show yourself.\""); Provoked(Cfg.Provoke, $"{h.Name} provoked it");
            if (Entity.Kind == EntityKind.Ghost && !Entity.Hostile && !Entity.Neutralized) forceManifest = h.Id + 1;
            if (Calls(h) && !Entity.Hostile && !Entity.Neutralized) BecomeHostile(false, h); else if (Entity.Kind == EntityKind.Banshee && !Entity.Hostile) Keen();
        }
        int forceManifest;

        void Open(Hunter h, Cache c)
        {
            c.Opened = true; Provoked(Cfg.CacheOpen, $"{h.Name} searched the {c.Name.ToLowerInvariant()}"); string got;
            if (c.Item != null)
            {
                Haul.Add(c.Item); got = c.Item.Name;
                if (h.Load < h.Who.Capacity) { h.Gear.Add(new Gear { Item = c.Item, Charges = Catalog.Charges(c.Item.Kind, c.Item.Rarity) }); got += $", and {h.Name} takes it"; }
                else got += $"; {h.Name}'s hands are full, so it goes in the van";
            }
            else if (c.Verse >= 0) { var v = Catalog.Verses[c.Verse]; if (!Verses.Contains(v.Id)) { Verses.Add(v.Id); NewVerses.Add(v.Id); } got = $"a handwritten page: the verse called {v.Name} (+{v.Power} to every chant)"; }
            else { Cash += c.Cash; got = $"${c.Cash} in an envelope, marked for the county fund"; }
            Emit(Ev.Cache, h.Id, h.Cell, c.Cell, text: got, at: c.At); Log($"In the {c.Name.ToLowerInvariant()}", Char.ToUpper(got[0]) + got[1..] + ".", c.Cell);
            Radio(h.Id, "Found something.", $"{c.Name} {c.Where}: {got}.");
        }

        void CloseCase() { foreach (var h in Hunters.Where(h => h.Present)) { h.State = Condition.Away; Emit(Ev.Away, h.Id, to: h.Cell); } CheckOver(); }

        // ---- places, people, equipment ----------------------------------------------------------------------------

        void PlaceOptions(Hunter h, Adder add)
        {
            foreach (var d in Map.Doors)
            {
                if (d.Nailed || d.A != h.Cell && d.B != h.Cell) continue; var dd = d; var mid = (Layout.World(d.A) + Layout.World(d.B)) / 2 + Vector3.up;
                add("door:" + d.Id, (d.Open ? "Close " : "Open ") + d.Name, 0, () => SetDoor(dd, !dd.Open, h.Id), d.Open && (Blocked(d.A) || Blocked(d.B)) ? "Someone is standing in the way." : null, at: d.A == h.Cell ? d.B : d.A, world: mid, rank: 6);
            }
            foreach (var p in Map.Lamps)
            {
                if (p.Switch.Flat(h.Cell) >= 1.6f || !Map.Touching(h.Cell, p.Switch)) continue; var pp = p;
                add("lamp:" + p.Id, (p.On ? "Switch off " : "Switch on ") + p.Name, 0, () => { pp.On = !pp.On; Map.RelightLamps(); Emit(Ev.Lamp, pp.Id, to: pp.Cell, value: pp.Shines ? 1 : 0, other: h.Id); PerceiveAll(); }, p.Blown ? "The bulb is gone." : p.Dead ? $"The mains are out. The fuse box is in the {Layout.NameOf(Site.Fuse.Cell)}." : null, at: p.Switch, world: Layout.World(p.Switch) + Vector3.up * 1.2f, rank: 6);
            }
            foreach (var s in Layout.Hides)
            {
                if (Nearest(s.Cell, _ => true) != h.Cell) continue; bool prep = s.Name.StartsWith("under") || s.Name.StartsWith("behind");
                if (h.Hidden) add("hide", "Come out of hiding", 0, () => { h.Hidden = false; Emit(Ev.Hide, h.Id, to: h.Cell, value: 0); }, rank: 2);
                else add("hide", prep ? $"Hide {s.Name}" : $"Hide in the {s.Name}", Cfg.HideAp, () => { h.Hidden = true; h.Ready = null; Emit(Ev.Hide, h.Id, to: h.Cell, value: 1); }, h.Carrying != null ? "Not while carrying someone." : null, "A hostile entity loses track of a hidden investigator. From inside they cannot see or act.", rank: 2);
            }
            if (CanLeaveAt(h.Cell))
                add("leave", h.Carrying != null ? $"Leave with {h.Carrying.Name}" : Guest is { Here: true } g && g.With == h.Id ? $"Leave with {g.First}" : Layout.Extraction.Contains(new Vector2Int(h.Cell.X, h.Cell.Z)) ? "Leave in the van" : "Slip away the way you came", 0, () => Leave(h), help: "Takes this investigator off the property. Withdrawing is a legitimate result. What they carry stays in the van, where the others can fetch it.", rank: 8);
        }
        void Leave(Hunter h)
        {
            Depart(h); Spill(h, h.Cell, true, true); h.State = Condition.Away; h.Ready = null; Emit(Ev.Away, h.Id, to: h.Cell);
            if (h.Carrying is { } o) { Did(DeedKind.Carried, h, o); Spill(o, h.Cell, true, true); o.State = Condition.Away; o.CarriedBy = null; h.Carrying = null; Emit(Ev.Away, o.Id, to: h.Cell); }
        }

        /// <summary>Within arm's reach, allowing for the furniture the thing is standing on.</summary>
        public bool Near(Hunter h, Cell c) => h.Cell.L == c.L && h.Cell.Flat(c) < (Map.Walkable(c) ? 1.6f : 2.3f) && Map.Sight(h.Cell, c);

        void MedicalOptions(Hunter h, Adder add)
        {
            var kit = h.Find(ItemKind.MedicalBag); int n = kit?.Charges ?? 0; string empty = n == 0 ? "The medical bag is empty." : null;
            if (kit != null && h.Hp < Cfg.Health) add("heal:" + h.Id, $"Treat own wounds ({n})", Cfg.TreatAp, () => Heal(h, h, kit), empty, rank: 2);
            if (h.Carrying != null) add("putdown", $"Put {h.Carrying.Name} down", 0, () => PutDown(h), rank: 1);
            foreach (var other in Hunters)
            {
                var o = other; if (o == h || !o.Present || o.CarriedBy != null || !Map.Touching(h.Cell, o.Cell)) continue;
                if (o.State == Condition.Down)
                {
                    if (kit != null) add("heal:" + o.Id, $"Revive {o.Name} ({n})", Cfg.TreatAp, () => Heal(h, o, kit), empty, at: o.Cell, rank: 1);
                    if (!o.Steadied) add("steady:" + o.Id, $"Steady {o.Name}", Cfg.SteadyAp, () => { o.Steadied = true; Emit(Ev.Steady, o.Id, to: o.Cell, other: h.Id); }, help: "Stops them fading. They still need a medical bag or a way out.", at: o.Cell, rank: 1);
                    add("carry:" + o.Id, $"Carry {o.Name}", Cfg.CarryAp, () => { h.Carrying = o; o.CarriedBy = h; o.Cell = h.Cell; h.Stride = 0; Emit(Ev.Carry, h.Id, to: h.Cell, other: o.Id); }, h.Carrying != null ? "Already carrying someone." : null, "Slow going, but they do not fade while carried.", at: o.Cell, rank: 2);
                }
                else if (kit != null && o.Hp < Cfg.Health) add("heal:" + o.Id, $"Treat {o.Name} ({n})", Cfg.TreatAp, () => Heal(h, o, kit), empty, at: o.Cell, rank: 2);
            }
        }
        void PutDown(Hunter h)
        {
            var o = h.Carrying; h.Carrying = null; o.CarriedBy = null;
            var spot = h.Cell; foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1) }) { var c = h.Cell.Step(dx, dz); if (Map.Walkable(c) && Map.Touching(h.Cell, c) && !Occupied(c, o)) { spot = c; break; } }
            o.Cell = spot; Emit(Ev.Drop, h.Id, to: spot, other: o.Id);
        }
        void Heal(Hunter by, Hunter h, Gear kit)
        {
            kit.Charges--; bool up = h.State == Condition.Down; int extra = by.Has(Expertise.Physician) ? Cfg.PhysicianHeal : 0;
            if (up) Did(DeedKind.Revived, by, h); if (up) { h.State = Condition.Active; h.Hp = 1 + extra; h.Ap = 1; h.Stride = 0; h.Steadied = false; } else h.Hp = Mathf.Min(Cfg.Health, h.Hp + 1 + extra);
            Emit(up ? Ev.Up : Ev.Heal, h.Id, to: h.Cell, value: h.Hp, other: by.Id);
        }

        void ItemOptions(Hunter h, Adder add)
        {
            foreach (var other in Hunters)
            {
                var o = other; if (o == h || !o.Present || o.CarriedBy != null || !Map.Touching(h.Cell, o.Cell)) continue;
                if (o.Active) foreach (var g in h.Gear) { var gg = g; add($"give:{o.Id}:{g.Item.Id}", $"Give {g.Spec.Name.ToLowerInvariant()} to {o.Name}", Cfg.HandOverAp, () => Hand(h, o, gg), o.NoRoomFor(g), Catalog.Effect(g.Kind, g.Rarity) + ".", rank: 9); }
                foreach (var g in o.Gear) { var gg = g; add($"take:{o.Id}:{g.Item.Id}", $"Take {g.Spec.Name.ToLowerInvariant()} from {o.Name}", Cfg.HandOverAp, () => Hand(o, h, gg), h.NoRoomFor(g), Catalog.Effect(g.Kind, g.Rarity) + ".", rank: !o.Active && g.Kind == Entity.Def.Tool && Identified == Entity.Kind ? 1 : 9); }
            }
        }
        void Hand(Hunter from, Hunter to, Gear g) { from.Gear.Remove(g); to.Gear.Add(g); if (from.Ready == g.Kind) from.Ready = null; Emit(Ev.HandOver, from.Id, other: to.Id, text: g.Spec.Name.ToLowerInvariant()); }

        // ---- what the team is after -----------------------------------------------------------------------------

        /// <summary>One line saying what to do next, from what the team knows.</summary>
        public string Objective
        {
            get
            {
                var e = Entity; var d = e.Def;
                if (Arrived && !e.Neutralized && Captive == null && Struggler == null && AimLine is { } aim || !Arrived && (aim = AimLine) != null) return aim;
                if (!Arrived) return Occupant != null ? $"{Occupant.Name} is waiting at the door." : "Nobody is waiting. Go in.";
                if (e.Neutralized) return "Neutralised. Get everyone back to the van, or close the case.";
                if (Struggler is { } s) return $"{s.Name} is holding it off. Break it up this turn.";
                if (Captive is { } c) return $"Get {c.Name} back. {(CaptiveTurns == 1 ? "This turn, or never." : $"{CaptiveTurns} turns left.")}";
                if (e.Hostile) return e.Kind switch
                {
                    EntityKind.Werewolf => Exposed ? "It is exposed. Fire silver now." : $"The werewolf is loose. Get {OpeningsNeeded} openings at once, then fire silver.",
                    EntityKind.Vampire => Exposed ? "It is exposed. Use a stake now." : $"The vampire is loose. Get {OpeningsNeeded} openings at once, then use a stake. Nobody alone.",
                    EntityKind.Possession => $"Exorcise: hold the host off and chant together. Its grip: {e.Attachment}%.",
                    EntityKind.Revenant => "The revenant is coming. Hold it off, and find and destroy its anchor.",
                    EntityKind.Shapeshifter => e.Masked ? $"It wears {e.FaceName}'s face. {OpeningsNeeded} openings at once and the face comes off." : Exposed ? "Its own shape, and it cannot hold it. Set it with the stabiliser now." : $"It shows its own shape. Keep it in sight, get {OpeningsNeeded} openings at once, and set it.",
                    EntityKind.Banshee when !Voice => e.Breath == Breath.Drawing ? "She is drawing breath. The tape needs this cry: let it come, out of her sight or braced." : $"Her cry has to be on the tape first. Keep the recorder within {Cfg.VoiceRange:0} m and everybody behind a wall.",
                    EntityKind.Banshee => Exposed ? "She is exposed. Play her voice back now." : e.Breath == Breath.Drawing ? "She is drawing breath. Break it with a resonance projector or a disruption charge, get out of her sight, or brace." : $"{(e.Breath == Breath.Spent ? "She is out of breath. " : "")}Get {OpeningsNeeded} openings at once, then use the phase recorder.",
                    EntityKind.Shadow => Exposed ? "It is exposed. Strike the arc now." : $"The shadow is loose. Stay in the light, put beams on it, and get {OpeningsNeeded} openings at once.",
                    _ => "The ghost is raging. Photograph it while it manifests, or get out until it calms.",
                };
                if (Identified is { } k) return $"Identified: {Catalog.Def(k).Name.ToLowerInvariant()}. {Catalog.Def(k).Counter} Get into position, then {(k is EntityKind.Banshee or EntityKind.Shadow ? Haunt is { } at ? $"call it out in the {at.Room}" : "find the room it keeps to and call it out there" : "confront it")}.";
                return $"Investigate. Suspects: {string.Join(", ", Catalog.In(Candidates).Select(x => Catalog.Def(x).Name.ToLowerInvariant()))}.";
            }
        }
    }
}

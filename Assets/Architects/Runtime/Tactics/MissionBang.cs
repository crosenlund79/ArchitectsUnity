using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// The flashbang: the one tool thrown at a spot instead of at a target. It never misses and it cannot tell friend from foe. Whatever it catches is
    /// blinded like by the flash gun, a werewolf breaks off its attack, and investigators caught in it start their next turn with less to give.
    /// </summary>
    public sealed partial class Mission
    {
        /// <summary>What a flashbang on this spot would reach. Why is set when it cannot be thrown there.</summary>
        public sealed class Blast { public Cell At; public string Why; public readonly List<Cell> Cells = new(); public readonly List<Hunter> Caught = new(); public bool Entity; public string Text; }

        public Blast BlastAt(Hunter h, Cell at)
        {
            var b = new Blast { At = at }; var e = Entity; var spec = Catalog.Spec(ItemKind.Flashbang); int r = Mathf.CeilToInt(Cfg.BangRadius); if (!TacticalMap.In(at) || Map.RoomOf(at) == ' ') { b.Why = "Not there."; return b; }
            for (int x = at.X - r; x <= at.X + r; x++) for (int z = at.Z - r; z <= at.Z + r; z++) { var c = new Cell(x, z, at.L); if (TacticalMap.In(c) && c.Flat(at) <= Cfg.BangRadius && Map.RoomOf(c) != ' ' && Map.Sight(at, c)) b.Cells.Add(c); }
            foreach (var o in Hunters) if (o.Active && !o.Hidden && b.Cells.Contains(o.Cell)) b.Caught.Add(o); b.Entity = b.Cells.Contains(e.Cell) && EntityVisible;   // only what the team can see is promised
            if (h.Cell.Dist(at) > spec.Range) b.Why = $"Too far: {h.Cell.Dist(at):0} m. It can be thrown {spec.Range:0}."; else if (!Map.Sight(h.Cell, at)) b.Why = "There has to be a clear line to the spot.";
            string it = b.Entity ? Catalog.Against(ItemKind.Flashbang, e.Kind) == null ? "It does nothing to this." : Resists(Status.Disoriented) is { } no ? no : Catalog.Against(ItemKind.Flashbang, e.Kind) + " " + OpensFor(h, 1) : "Nothing in sight would be caught in it.";
            b.Text = $"{it}{(b.Caught.Count > 0 ? $" Also catches {Names(b.Caught)}: {Cfg.DazedAp} AP less next turn." : " None of your own are in reach of it.")}"; return b;
        }
        static string Names(List<Hunter> l) => l.Count == 1 ? l[0].Name : string.Join(", ", l.Take(l.Count - 1).Select(h => h.Name)) + " and " + l[^1].Name;

        /// <summary>The order: throw it there. Charged and resolved like any other.</summary>
        public bool ThrowBang(Hunter h, Cell at)
        {
            var g = h.Find(ItemKind.Flashbang); if (Over || !Arrived || !h.Active || h.Hidden || g is not { Charges: > 0 } || h.Ap < g.Spec.Ap || !Entity.Hostile || BlastAt(h, at).Why != null) return false;
            h.Ap -= g.Spec.Ap; Bang(h, g, at, false); RelightTorches(); NoticeEntity(); CheckOver(); ResolvePending(); return true;
        }
        void Bang(Hunter h, Gear g, Cell at, bool reaction)
        {
            var e = Entity; var b = BlastAt(h, at); g.Charges--; if (at != h.Cell) h.Facing = Mathf.Repeat(Mathf.Atan2(at.X - h.Cell.X, at.Z - h.Cell.Z) * Mathf.Rad2Deg, 360);
            bool caught = b.Cells.Contains(e.Cell) && EntityBody && !e.Neutralized, takes = caught && Catalog.Against(ItemKind.Flashbang, e.Kind) != null && (Resists(Status.Disoriented) == null || Captive != null && !e.Is(Status.Disoriented));
            Emit(Ev.Use, h.Id, h.Cell, at, (int)(takes ? UseResult.Disoriented : caught ? UseResult.NoEffect : UseResult.Miss), other: (int)ItemKind.Flashbang, text: reaction ? "reaction" : null);
            foreach (var o in b.Caught) { o.Dazed = Cfg.DazedAp; o.Ready = null; Emit(Ev.Dazed, o.Id, to: o.Cell, text: $"{o.Name} is caught in it."); }
            if (!takes) { Radio(h.Id, "Bang's out.", caught ? $"The {e.Def.Name.ToLowerInvariant()} does not take any notice of it." : "It goes off, and catches nothing you were after."); return; }
            Put(Status.Disoriented, h); bool off = false; if (e.Kind == EntityKind.Werewolf && Captive == null && e.Plan == Plan.Attack && !Cornered) { e.Plan = Plan.Stalk; off = true; }
            int n = OpeningCount(); Radio(h.Id, "Bang's out. It's reeling.", $"{Catalog.Against(ItemKind.Flashbang, e.Kind)}{(Captive is { } c ? $" Its hold is loose: pull {c.Name} free." : "")}{(n >= OpeningsNeeded ? $" It is exposed. {Catalog.ExposedGives(e.Kind)}" : "")}", n >= OpeningsNeeded); if (off || PlanLine != null) Announce();
        }
        void BangOptions(Hunter h, Gear g, Adder add)
        {
            var e = Entity; var gg = g; string why = e.Neutralized ? "It is over." : g.Charges == 0 ? "None left." : !e.Hostile ? "Nothing has shown itself. Keep it for when something does." : null;
            Cell at = e.Cell; if (why == null && CannotTarget(h, g) != null) at = h.Cell.Dist(e.Cell) <= g.Spec.Range && EntityVisible && Map.Sight(h.Cell, e.Cell) ? e.Cell : h.Cell;
            var i = add("use:" + g.Item.Id, $"Throw a flashbang ({g.Charges})", g.Spec.Ap, () => Bang(h, gg, at, false), why, $"{g.Spec.Help} Pick the spot: everything it would catch is marked first.", rank: 0); i.Aimed = true;
            if (Identified is { } foe && Catalog.Against(g.Kind, foe) == null) return;
            add("ready:" + g.Item.Id, "Hold a flashbang ready", Mathf.Max(1, h.Ap), () => { h.Ready = gg.Kind; h.Braced = null; Emit(Ev.Ready, h.Id, to: h.Cell, value: (int)gg.Kind); }, g.Charges == 0 ? "None left." : h.Ready == g.Kind ? "Already holding it ready." : null,
                $"Uses the rest of this turn. Thrown by itself at whatever comes within {g.Spec.Range:0} m in view, and it does not wait for your own people to step away.", rank: 4);
        }
    }
}

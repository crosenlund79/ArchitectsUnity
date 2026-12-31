using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// Creatures that belong to somebody (M010). Everything true of their kind stays true, above all what ends them. They are not tougher; they have one habit that was put there,
    /// it is announced a turn ahead, and it can be used against them.
    /// </summary>
    public sealed partial class Mission
    {
        public readonly Patron Bound; public Variant Variant => Bound == Patron.None ? null : Patrons.Of(Bound, Entity.Kind);
        /// <summary>The team knows that this one is not like the others: from a mark, or from seeing it.</summary>
        public bool BoundKnown { get; private set; }
        /// <summary>What to call it: by its kind, until somebody has noticed the difference.</summary>
        public string ItsName => BoundKnown && Variant is { } v ? v.Name : Entity.Def.Name;
        bool Clerk => Bound == Patron.Cataloguer && Entity.Kind == EntityKind.Revenant; bool Grafted => Bound == Patron.Grafter && Entity.Kind == EntityKind.Werewolf;
        /// <summary>The wire is humming: on its next turn it stands beside its anchor.</summary>
        public bool Called { get; private set; }
        int nextCall, calledTo = -1, lastHand = -1; readonly int[] stitched = new int[5];

        void PlaceMark()
        {
            if (Variant is not { } v) return;
            if (v.Mark == EvidenceKind.WireTag) { var a = Floor(Pick(Site.TrailTo), 0); Add(v.Mark, a.cell, a.at, Vector3.up, "Brass tag on copper wire", $"A brass disc, stamped {1100 + Seed % 800}, on a turn of copper wire. The wire has been cut to the size of a wrist. The number has been polished lately; the dead do not polish.", rng.Next(360)); }
            else { var (room, lvl) = Pick(Site.Nests); var a = Floor(room, lvl); Add(v.Mark, a.cell, a.at, Vector3.up, "Silver suture", "A curl of silver thread with a knot in it that a surgeon would be proud of, and grey hair under the knot. Whoever tied it has never been in a hurry.", rng.Next(360)); }
        }
        /// <summary>Said once, whatever it was that gave it away.</summary>
        void KnowBound(Hunter by)
        {
            if (BoundKnown || Variant is not { } v) return; BoundKnown = true;
            Log($"It belongs to somebody: {v.Name.ToLowerInvariant()}", $"{v.Lore} {v.Habit} {string.Format(v.Second, Cfg.CallNear)} {v.Counter}", Entity.Cell, true); Emit(Ev.Bound, (int)Bound, to: Entity.Cell, text: v.Name, text2: $"{v.Habit} {v.Counter}");
            Radio(by?.Id ?? -1, "This one's been tampered with.", $"It is a {Entity.Def.Name.ToLowerInvariant()}, and somebody has been at it. {v.Habit} What ends it is the same as ever.", true);
        }
        void LookBound() { if (Bound != Patron.None && !BoundKnown && Entity.Hostile && EntityVisible) KnowBound(Hunters.FirstOrDefault(SeesIt)); }

        // ---- the clerk ------------------------------------------------------------------------------------------------------

        /// <summary>Whoever stands nearest to what holds it here, unless a name has just been read out.</summary>
        Hunter ClerkPrey()
        {
            if (ReadOut() is { } named) { if (!Called && Turn >= nextCall && Entity.Cell.Dist(named.Cell) > Cfg.CallFar) { calledTo = named.Id; Called = true; Emit(Ev.Bound, 0, to: Entity.Cell, value: 1, text: $"The wire round its wrists begins to hum. It has been called to {named.Name}."); } return named; }
            if (Principal != null && Relic is { By: >= 0 } vol && Hunters[vol.By] is { Active: true } bearer) return bearer; var a = Entity.Anchor; return Active.Where(h => !h.Hidden).OrderBy(h => h.Cell.Dist(a is { Destroyed: false } ? a.Cell : Entity.Cell)).FirstOrDefault();
        }
        void HearCall()
        {
            var e = Entity; calledTo = -1; Called = Clerk && e.Hostile && e.Anchor is { Destroyed: false } a && Turn >= nextCall && e.Cell.Dist(a.Cell) > Cfg.CallFar && Active.Any(h => !h.Hidden && h.Cell.Dist(a.Cell) <= Cfg.CallNear);
            if (Called) Emit(Ev.Bound, 0, to: e.Cell, value: 1, text: "The wire round its wrists begins to hum.");
        }
        /// <summary>Who it has been called to, or null when it is called back to its anchor.</summary>
        public Hunter CalledTo => Called && calledTo >= 0 ? Hunters[calledTo] : null;
        /// <summary>Its turn, and it has been called. True when that was its turn.</summary>
        bool AnswerCall()
        {
            if (!Called) return false; Called = false; nextCall = Turn + Cfg.CallRest; var e = Entity;
            if (CannotAct || e.Is(Status.Restrained)) { Emit(Ev.Message, -1, to: e.Cell, text: "The wire sings, and goes slack. The call found nobody to answer it."); return false; }
            bool named = calledTo >= 0 && Hunters[calledTo].Active; var to = named ? Nearest(Hunters[calledTo].Cell, c => !Occupied(c) && c.Flat(Hunters[calledTo].Cell) > 2) : Nearest(e.Anchor.Cell, c => !Occupied(c)); Blink(to); Radio(-1, null, named ? $"It has been called. It is in the {Layout.NameOf(to)}, a few steps from {Hunters[calledTo].Name}." : $"It has been called back. It is in the {Layout.NameOf(to)}, beside what holds it.", true); return true;
        }

        // ---- the grafted wolf -------------------------------------------------------------------------------------------------

        /// <summary>Whoever last did something to it, if they are still there to be gone for.</summary>
        Hunter Grudge() { var h = lastHand >= 0 ? Hunters[lastHand] : null; lastHand = -1; return h is { Active: true, Hidden: false } ? h : null; }
        /// <summary>The stitches remember: what has just worked is guarded against for one turn more.</summary>
        bool StillStitched(Status s) => Grafted && stitched[(int)s] > 0 && --stitched[(int)s] > 0;
        public bool Stitched(Status s) => Grafted && stitched[(int)s] > 1;

        // ---- what somebody saw ------------------------------------------------------------------------------------------------

        /// <summary>What happened tonight in front of something that can tell. The campaign keeps it; nothing here reads it.</summary>
        public readonly System.Collections.Generic.List<(Tie what, int who)> Witness = new();
        void Noted(Tie t, Hunter by) { if (by != null && Bound != Patron.None && (Entity.Hostile || Entity.Neutralized || Principal is { Met: true }) && !Witness.Contains((t, by.Id))) Witness.Add((t, by.Id)); }
    }
}

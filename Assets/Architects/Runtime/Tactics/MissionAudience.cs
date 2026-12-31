using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>An Architect sitting in one of the rooms. It has no strength and needs none: it reads names out of a book, and what it owns goes to whoever is named.</summary>
    public sealed class Principal
    {
        public Patron Who; public Cell Cell; public bool Met, Gone, Hushed, BookTaken; /// <summary>Turns until it has finished and goes, counted from when it was found.</summary>
        public int Left; /// <summary>The turn on which it looks up again. Until then it reads, and is not to be interrupted.</summary>
        public int Listens; /// <summary>Who has been read out, or -1.</summary>
        public int Named = -1; public readonly HashSet<int> Asked = new(); public bool Here => !Gone; public int By = -1;
    }

    /// <summary>
    /// The first meeting (M010). It is found reading, and it does not get up. It can be spoken to, interrupted, robbed or left alone; nobody can fight it and nobody needs to.
    /// It goes when its book is taken, when its creature is ended, or when it has finished the page.
    /// </summary>
    public sealed partial class Mission
    {
        public Principal Principal { get; private set; } int lastNamed = -1;

        /// <summary>The questions somebody can put to it, and what it says.</summary>
        public static readonly (string ask, string says, string plain)[] Questions =
        {
            ("Ask who the list is for", "\"For whoever comes after. Somebody ought to know who was here. You throw yours away.\"", "It has kept a list of people for longer than there has been paper. It does not think that it is doing them any harm."),
            ("Ask what becomes of the names", "\"They are kept. I have not lost one. Can you say as much?\" It turns back eleven pages and reads, quite kindly, somebody you buried.", "A name in the book is somebody it can call. That is what the wire is for. It calls that keeping."),
            ("Ask who else there is", "\"One who mends things. We do not speak. It cannot leave anything as it was, and I cannot bear to see it changed.\"", "There is another of them, and they have no love for each other. Neither knows what the other is doing, or says that it does not."),
        };

        void Seat(Setup s)
        {
            if (!s.Audience || Bound == Patron.None) return; var desk = Layout.KeepsakeSlots.FirstOrDefault(x => x.Where.Contains("library")) ?? Layout.KeepsakeSlots[0];
            var cell = Nearest(desk.Cell, c => !Occupied(c) && c.Flat(desk.Cell) >= 1 && !Keepsakes.Any(k => k.Cell == c)); Map.Block(cell); Map.Seal(Hunters[0].Cell); Principal = new Principal { Who = Bound, Cell = cell, Left = Cfg.AudienceTurns };
            if (Relic != null) { Relic.Cell = desk.Cell; Relic.At = desk.At + (Keepsakes.Any(k => k.Cell == desk.Cell) ? new Vector3(-.45f, 0, .1f) : Vector3.zero); Where.Clear(); if (Guest != null) Where.Add(Layout.NameOf(Guest.Cell)); }
            if (Guest != null && Map.RoomOf(Guest.Cell) == Map.RoomOf(cell)) Guest.Cell = Nearest(Layout.HauntRooms.First(c => Map.RoomOf(c) != Map.RoomOf(cell)), c => Map.Walkable(c));
            Circumstances.Add($"There is a light in the {Layout.NameOf(cell)}, and somebody is reading aloud.");
        }

        void Meet(Hunter h)
        {
            if (Principal is not { Met: false, Gone: false } p || h.Cell.L != p.Cell.L || h.Cell.Flat(p.Cell) > 9 || !Map.Sight(h.Cell, p.Cell)) return; p.Met = true; string room = Layout.NameOf(p.Cell);
            Emit(Ev.Audience, h.Id, h.Cell, p.Cell, 0, text: "It does not look up. \"You are a little early,\" it says. \"Do sit. Do not touch the volume.\""); Log("Somebody is reading", $"In the {room}: a very old man, or something that has decided to look like one. The coat is sewn all over with written slips. Paper runs through its hands and it reads what is on it. Its wrists are thinner than the lamp stem.", p.Cell, true);
            Radio(h.Id, "There's somebody here. It's... reading.", $"This is whoever keeps the list. It is frail, it is not armed, and nobody should mistake that for harmless. It will finish its page in {p.Left} turns and leave. Speak to it, take the volume, or let it read. It leaves the moment the volume is gone.", true);
        }
        /// <summary>The next name, if it is there to read one. Everybody gets their turn; whoever interrupts it spares the next.</summary>
        Hunter ReadOut()
        {
            if (Principal is not { Met: true, Gone: false, BookTaken: false, Hushed: false } p) return null; var l = Active.Where(h => !h.Hidden).OrderBy(h => h.Id).ToList(); if (l.Count == 0) return null;
            var h = l.FirstOrDefault(x => x.Id > lastNamed) ?? l[0]; lastNamed = h.Id; p.Named = h.Id; Emit(Ev.Audience, h.Id, p.Cell, h.Cell, 1, text: $"It reads out a name: {h.Who.Name}."); return h;
        }
        void Hush(Hunter h)
        {
            var p = Principal; p.Hushed = true; if (p.Named < 0) return; var was = Hunters[p.Named]; p.Named = -1; if (CalledTo != null) { Called = false; calledTo = -1; } if (!Entity.Hostile) return;
            Entity.Prey = ClerkPrey()?.Id ?? -1; Emit(Ev.Message, h.Id, to: p.Cell, text: $"It loses its place. The {ItsName.ToLowerInvariant()} turns away from {was.Name}."); Announce();
        }

        void AudienceOptions(Hunter h, Adder add)
        {
            if (Principal is not { Met: true, Gone: false } p || h.Cell.L != p.Cell.L || h.Cell.Flat(p.Cell) > Cfg.AudienceNear || !Map.Sight(h.Cell, p.Cell)) return; string busy = Turn < p.Listens ? "It has answered, and is reading on. \"Do not interrupt a man who is reading.\" It looks up again next turn." : p.Hushed ? "It has been interrupted once this turn, and is finding its place." : p.By == h.Id && p.Asked.Count > 0 && Active.Count() > 1 ? $"It answered {h.Name} last. \"One at a time, and in turn.\" Somebody else has to ask." : null;
            for (int i = 0; i < Questions.Length; i++)
            {
                if (p.Asked.Contains(i)) continue; int q = i; add("ask:" + i, Questions[i].ask, 1, () =>
                {
                    p.Asked.Add(q); p.By = h.Id; p.Listens = Turn + 2; Noted(Tie.Spoke, h); Emit(Ev.Audience, h.Id, h.Cell, p.Cell, 2, text: Questions[q].says); Log(Questions[q].ask.Replace("Ask ", "It was asked "), $"{Questions[q].says} {Questions[q].plain}", p.Cell, true); Hush(h);
                }, busy, "It answers, and reads on for a turn before it looks up again. It never answers the same person twice running, and while it answers it reads nobody out. Three answers are worth the journey by themselves.", at: p.Cell, rank: 1); break;
            }
            if (p.Asked.Count >= Questions.Length && Entity.Hostile) add("ask:hush", "Interrupt the reading", 1, () => { Noted(Tie.Spoke, h); p.Listens = Turn + 2; Emit(Ev.Audience, h.Id, h.Cell, p.Cell, 2, text: "\"Presently,\" it says, and looks for its place."); Hush(h); }, busy, "While it looks for its place nobody is named.", at: p.Cell, rank: 1);
        }
        void VolumeTaken(Hunter h)
        {
            if (Principal is not { Gone: false } p) return; p.BookTaken = true; p.Named = -1; if (CalledTo != null) { Called = false; calledTo = -1; } p.By = h.Id; Noted(Tie.Took, h); Emit(Ev.Audience, h.Id, h.Cell, p.Cell, 3, text: $"It lets go of the paper. \"Then you will have to keep it up to date,\" it says to {h.Name}.");
            if (!Entity.Hostile) BecomeHostile(false); else { Entity.Prey = ClerkPrey()?.Id ?? -1; Announce(); }
        }

        void AudienceTurn()
        {
            if (Principal is not { Met: true, Gone: false } p || Over) return; if (Entity.Neutralized) { Goes("Its man is gone. It closes its hands, and gets up like somebody leaving a church."); return; }
            if (!Entity.Hostile) { Emit(Ev.Audience, -1, p.Cell, p.Cell, 5, text: "It turns the page, and somewhere in the house a small bell gives one note. What it keeps has got up."); BecomeHostile(false); return; }
            if (p.BookTaken) { Goes("It gets up without the volume, and has to hold on to the shelf to do it. Then the lamp dips, and there is only the chair."); return; }
            if (--p.Left <= 0) { if (Relic is { Safe: false, By: < 0 } r) r.Gone = true; Goes("It has come to the end of the page. It takes the volume under its arm, wishes you a good night, and the lamp dips."); return; }
            if (p.Left == 3) Radio(-1, null, "It is nearing the end of the page. Three turns, and it goes, and the volume with it.", true);
        }
        void Goes(string how)
        {
            var p = Principal; p.Gone = true; p.Named = -1; if (!p.BookTaken && Relic is not { By: >= 0 }) foreach (int i in p.Asked.Count > 0 ? Active.Where(h => h.Id == p.By).Select(h => h.Id) : Enumerable.Empty<int>()) Witness.Add((Tie.Spared, i));
            Emit(Ev.Audience, p.By, p.Cell, p.Cell, 4, text: how); Log("It has gone", how, p.Cell, true); Radio(-1, null, $"{how} {(Entity.Neutralized ? "" : $"What it brought with it is still in the {Noun}.")}", true);
        }
    }
}

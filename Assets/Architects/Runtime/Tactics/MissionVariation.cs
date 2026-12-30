using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// What is different about tonight: the way in, whether the mains are on, and which doors have been boarded up. Drawn from dice of its own,
    /// so the same case number gives the same night, and nothing here changes what haunts the place or where its traces are.
    /// </summary>
    public sealed partial class Mission
    {
        readonly System.Random fate; /// <summary>What the team notices on arriving, in plain words.</summary>
        public readonly List<string> Circumstances = new(); /// <summary>Where the team came in, when that was not the road.</summary>
        public Cell[] WayIn { get; private set; } public string WayInName { get; private set; } public bool MainsOut { get; private set; }

        Cell[] ChooseStarts(Setup s)
        {
            bool quiet = s.Aim == Aim.Recon; if (Site.Approaches.Length == 0 || s.Aim == Aim.Survive || !quiet && fate.NextDouble() >= Cfg.OtherWayIn * (s.Case.Occupant != null ? .35f : 1)) return Layout.Starts;
            var (how, cells) = Site.Approaches[fate.Next(Site.Approaches.Length)]; WayIn = cells; WayInName = how; Circumstances.Add($"You came in {how}."); return cells;
        }

        void Vary()
        {
            if (fate.NextDouble() < Cfg.MainsOut * (Primary == Aim.Survive ? 2 : 1)) { Circumstances.Add($"The mains are out. The fuse box is in the {Layout.NameOf(Site.Fuse.Cell)}{(Site.Fuse.Cell.L == Layout.Below ? ", below ground" : "")}."); Mains(false); }
            var shut = new List<string>(); int open = Map.Reach(Hunters[0].Cell, 9999).Cost.Count;
            foreach (var d in Map.Doors)
            {
                if (d.Id == 0 || d.Garage || !Site.MayBeShut.Contains(d.Name) || fate.NextDouble() >= Cfg.Boarded) continue; bool was = d.Open; d.Open = false; d.Nailed = true;
                if (Map.Reach(Hunters[0].Cell, 9999).Cost.Count == open) shut.Add(d.Name); else { d.Nailed = false; d.Open = was; }   // never a place nobody can get to
            }
            if (shut.Count > 0) { Circumstances.Add($"Boarded up: the {string.Join(", the ", shut)}."); Map.RelightLamps(); }
        }
        /// <summary>Lanterns and candles burn without the mains.</summary>
        static bool Wired(Lamp p) => !p.Name.Contains("lantern") && !p.Name.Contains("candle") && !p.Name.Contains("oil");
        void Mains(bool on) { MainsOut = !on; foreach (var p in Map.Lamps) if (Wired(p)) p.Dead = !on; Map.RelightLamps(); }

        void CircumstanceOptions(Hunter h, Adder add)
        {
            var f = Site.Fuse; if (f != null && h.Cell.L == f.Cell.L && Near(h, f.Cell))
                add("fuse", MainsOut ? "Put the mains back on" : "Pull the main fuse", Cfg.FuseAp, () =>
                {
                    Mains(MainsOut); Emit(Ev.Mains, h.Id, to: f.Cell, value: MainsOut ? 0 : 1, text: MainsOut ? "Every lamp in the place goes out." : "The mains come on. Every lamp that was switched on is burning."); Provoked(3, $"{h.Name} was at the fuse box"); PerceiveAll();
                }, null, MainsOut ? "Every lamp that is switched on lights up at once, wherever it is." : "Every lamp goes out at once. Good for not being seen, bad for seeing.", at: f.Cell, world: f.At, rank: 3);
            foreach (var d in Map.Doors)
            {
                if (!d.Nailed || d.A != h.Cell && d.B != h.Cell) continue; var dd = d;
                add("pry:" + d.Id, d.Id == 0 ? $"Break open the {d.Name}" : $"Pull the boards off the {d.Name}", Cfg.PryAp, () => { dd.Nailed = false; h.Noise += 12; Emit(Ev.Message, h.Id, to: h.Cell, text: $"{h.Name} pulls the boards off the {dd.Name}."); SetDoor(dd, true, h.Id); Provoked(2, $"{h.Name} broke open the {dd.Name}"); },
                    null, "Opens another way through, for everyone and everything. It is not quiet.", at: d.A == h.Cell ? d.B : d.A, world: (Layout.World(d.A) + Layout.World(d.B)) / 2 + Vector3.up, rank: 4);
            }
        }
    }
}

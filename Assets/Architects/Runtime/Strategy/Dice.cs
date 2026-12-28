using System;
using System.Collections.Generic;

namespace Architects.Strategy
{
    /// <summary>A small random generator whose whole state is one number, so a saved campaign continues exactly as it would have.</summary>
    [Serializable]
    public sealed class Dice
    {
        public uint State;
        public Dice() { } public Dice(int seed) { State = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (State == 0) State = 1; for (int i = 0; i < 4; i++) Next(2); }
        public int Next(int below) { State ^= State << 13; State ^= State >> 17; State ^= State << 5; return below <= 1 ? 0 : (int)(State % (uint)below); }
        /// <summary>Both ends included.</summary>
        public int Range(int lo, int hi) => lo + Next(hi - lo + 1);
        public bool Chance(float p) => Next(10000) < p * 10000;
        public T Pick<T>(IReadOnlyList<T> l) => l[Next(l.Count)];
    }
}

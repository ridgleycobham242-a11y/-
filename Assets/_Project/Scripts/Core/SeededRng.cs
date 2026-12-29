using System;

namespace StrikeZero.Core
{
    /// <summary>Deterministic mulberry32 PRNG for reproducible runs, drops, and replays.</summary>
    public sealed class SeededRng
    {
        private uint _state;

        public SeededRng(uint seed = 0x2026071u) => _state = seed;

        public uint State { get => _state; set => _state = value; }

        public double NextDouble()
        {
            uint t = (_state += 0x6D2B79F5u);
            t = unchecked((uint)((t ^ (t >> 15)) * (t | 1u)));
            t ^= t + unchecked((uint)((t ^ (t >> 7)) * (t | 61u)));
            return ((t ^ (t >> 14)) >> 0) / 4294967296.0;
        }

        public float Range(float min, float max) => min + (float)NextDouble() * (max - min);
        public int IntRange(int min, int maxInclusive) => min + (int)(NextDouble() * (maxInclusive - min + 1));
        public bool Chance(double probability) => NextDouble() < probability;
    }
}

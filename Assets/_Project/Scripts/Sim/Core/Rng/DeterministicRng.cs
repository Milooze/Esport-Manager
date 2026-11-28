using System;

namespace EM.Sim.Core.Rng
{
    /// <summary>
    /// Générateur déterministe (xoshiro128**, initialisé par SplitMix64) : même graine, même suite, sur toutes les
    /// plateformes. Une instance par sauvegarde ; la simulation n'utilise jamais System.Random ni l'horloge.
    /// </summary>
    public sealed class DeterministicRng
    {
        private uint _s0;
        private uint _s1;
        private uint _s2;
        private uint _s3;

        public DeterministicRng(ulong seed)
        {
            ulong state = seed;
            _s0 = (uint)SplitMix64(ref state);
            _s1 = (uint)SplitMix64(ref state);
            _s2 = (uint)SplitMix64(ref state);
            _s3 = (uint)SplitMix64(ref state);
            if ((_s0 | _s1 | _s2 | _s3) == 0) _s0 = 1;
        }

        public uint NextUInt()
        {
            uint result = RotateLeft(_s1 * 5, 7) * 9;
            uint t = _s1 << 9;
            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= t;
            _s3 = RotateLeft(_s3, 11);
            return result;
        }

        /// <summary>Réel dans [0, 1).</summary>
        public double NextDouble() => (NextUInt() >> 8) * (1.0 / (1u << 24));

        /// <summary>Entier dans [minInclusive, maxExclusive).</summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            ulong range = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)((NextUInt() * range) >> 32));
        }

        public bool Chance(double probability) => NextDouble() < probability;

        private static uint RotateLeft(uint value, int count) => (value << count) | (value >> (32 - count));

        private static ulong SplitMix64(ref ulong state)
        {
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}

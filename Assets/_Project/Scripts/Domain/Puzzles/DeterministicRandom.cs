#nullable enable
using System;
using System.Collections.Generic;

namespace Kelimeh.Domain.Puzzles
{
    /// <summary>
    /// xoshiro256** seeded through SplitMix64.
    ///
    /// The daily puzzle is derived from the date alone with no server, so every
    /// device must produce byte-identical results. Neither System.Random (whose
    /// algorithm changed in .NET Core) nor UnityEngine.Random guarantees that
    /// across runtimes or platforms, so the generator is implemented here with
    /// pure unsigned integer arithmetic and is covered by a golden-value test.
    /// </summary>
    public sealed class DeterministicRandom
    {
        private ulong _s0, _s1, _s2, _s3;

        public DeterministicRandom(ulong seed)
        {
            // SplitMix64 expands the seed so that adjacent seeds do not yield
            // correlated streams — daily seeds differ by small increments.
            _s0 = SplitMix64(ref seed);
            _s1 = SplitMix64(ref seed);
            _s2 = SplitMix64(ref seed);
            _s3 = SplitMix64(ref seed);
        }

        private static ulong SplitMix64(ref ulong state)
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private static ulong RotateLeft(ulong x, int k) => (x << k) | (x >> (64 - k));

        /// <summary>Next raw 64-bit value.</summary>
        public ulong NextUInt64()
        {
            ulong result = RotateLeft(_s1 * 5UL, 7) * 9UL;
            ulong t = _s1 << 17;

            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= t;
            _s3 = RotateLeft(_s3, 45);

            return result;
        }

        /// <summary>
        /// Uniform value in [0, exclusiveMax). Uses rejection sampling so the
        /// distribution stays flat rather than biased by a modulo fold.
        /// </summary>
        public int Next(int exclusiveMax)
        {
            if (exclusiveMax <= 0) throw new ArgumentOutOfRangeException(nameof(exclusiveMax));

            ulong bound = (ulong)exclusiveMax;
            ulong limit = ulong.MaxValue - (ulong.MaxValue % bound) - 1UL;

            ulong value;
            do
            {
                value = NextUInt64();
            } while (value > limit);

            return (int)(value % bound);
        }

        /// <summary>Uniform value in [inclusiveMin, exclusiveMax).</summary>
        public int Next(int inclusiveMin, int exclusiveMax)
        {
            if (exclusiveMax <= inclusiveMin) throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
            return inclusiveMin + Next(exclusiveMax - inclusiveMin);
        }

        /// <summary>Uniform double in [0, 1).</summary>
        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);

        /// <summary>In-place Fisher-Yates shuffle.</summary>
        public void Shuffle<T>(IList<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }

        /// <summary>Uniformly picks one element.</summary>
        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (items.Count == 0) throw new ArgumentException("Cannot pick from an empty list.", nameof(items));
            return items[Next(items.Count)];
        }
    }
}

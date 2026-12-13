#nullable enable
using System;

namespace Kelimeh.Domain.Puzzles
{
    /// <summary>
    /// Derives the deterministic seed for a daily puzzle. The suite ships no
    /// game server, so the seed must be a pure function of (date, game): two
    /// players on opposite sides of the country get the same puzzle because
    /// they compute it, not because they downloaded it.
    /// </summary>
    public static class PuzzleSeed
    {
        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        /// <summary>Separates the endless-mode stream from the daily stream.</summary>
        private const ulong InfiniteSalt = 0x9E3779B97F4A7C15UL;

        /// <summary>Seed for the daily puzzle of <paramref name="game"/> on <paramref name="date"/>.</summary>
        public static ulong ForDaily(JalaliDate date, GameType game)
        {
            ulong hash = FnvOffsetBasis;
            hash = Mix(hash, (ulong)date.Year);
            hash = Mix(hash, (ulong)date.Month);
            hash = Mix(hash, (ulong)date.Day);
            hash = Mix(hash, (ulong)game);
            return hash;
        }

        /// <summary>
        /// Seed for endless mode, where <paramref name="index"/> is the player's
        /// local run counter. Salted with the game so the five modes never walk
        /// the same word sequence in lockstep.
        /// </summary>
        public static ulong ForInfinite(GameType game, long index)
        {
            ulong hash = FnvOffsetBasis;
            hash = Mix(hash, InfiniteSalt);
            hash = Mix(hash, (ulong)game);
            hash = Mix(hash, unchecked((ulong)index));
            return hash;
        }

        private static ulong Mix(ulong hash, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                hash ^= (value >> (i * 8)) & 0xFFUL;
                hash *= FnvPrime;
            }
            return hash;
        }
    }
}

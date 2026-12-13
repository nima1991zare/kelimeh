#nullable enable
using System;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Scores how hard a word is to guess, in [0, 1]. Four signals are blended:
    /// how common the word is, how rare its letters are, how long it is, and
    /// how many letters repeat — a repeated letter is the single most common
    /// reason a Wordle player burns a guess.
    /// </summary>
    public sealed class DifficultyScorer
    {
        private const double FrequencyWeight = 0.45;
        private const double RarityWeight = 0.25;
        private const double LengthWeight = 0.15;
        private const double RepeatWeight = 0.15;

        // Words shorter than this are trivially easy, longer than this are
        // uniformly hard; length is scaled between the two.
        private const int EasiestLength = 3;
        private const int HardestLength = 8;

        private readonly LetterStatistics _statistics;

        public DifficultyScorer(LetterStatistics statistics)
        {
            _statistics = statistics ?? throw new ArgumentNullException(nameof(statistics));
        }

        /// <summary>Difficulty of <paramref name="entry"/> in [0, 1].</summary>
        public double Score(LexiconEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            // Tier 1 (everyday) -> 0, tier 5 (rare) -> 1.
            double frequency = (entry.FrequencyTier - 1) / 4.0;

            double rarity = _statistics.AverageRarity(entry.Normalized);

            double length = Clamp01(
                (entry.Length - EasiestLength) / (double)(HardestLength - EasiestLength));

            int distinct = PersianText.DistinctLetters(entry.Normalized).Count;
            double repeats = entry.Length == 0 ? 0.0 : 1.0 - (distinct / (double)entry.Length);

            double score = frequency * FrequencyWeight
                         + rarity * RarityWeight
                         + length * LengthWeight
                         + repeats * RepeatWeight;

            return Clamp01(score);
        }

        /// <summary>True when a word's difficulty falls inside a tier's band.</summary>
        public bool Matches(LexiconEntry entry, DifficultyTier tier)
        {
            double score = Score(entry);
            return score >= tier.Minimum && score <= tier.Maximum;
        }

        private static double Clamp01(double value) => value < 0.0 ? 0.0 : (value > 1.0 ? 1.0 : value);
    }
}

#nullable enable
using System;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// A named difficulty band. Every game exposes at least three, and the
    /// daily curve selects one from the weekday.
    /// </summary>
    public sealed class DifficultyTier
    {
        public DifficultyTier(string name, string persianName, double minimum, double maximum)
        {
            if (minimum < 0.0 || minimum > 1.0) throw new ArgumentOutOfRangeException(nameof(minimum));
            if (maximum < minimum || maximum > 1.0) throw new ArgumentOutOfRangeException(nameof(maximum));

            Name = name;
            PersianName = persianName;
            Minimum = minimum;
            Maximum = maximum;
        }

        public string Name { get; }
        public string PersianName { get; }
        public double Minimum { get; }
        public double Maximum { get; }

        /// <summary>Midpoint of the band, used when a single target is needed.</summary>
        public double Center => (Minimum + Maximum) / 2.0;

        public static DifficultyTier Easy { get; } = new DifficultyTier("Easy", "آسان", 0.00, 0.40);
        public static DifficultyTier Medium { get; } = new DifficultyTier("Medium", "متوسط", 0.30, 0.70);
        public static DifficultyTier Hard { get; } = new DifficultyTier("Hard", "دشوار", 0.60, 1.00);

        /// <summary>All tiers, easiest first.</summary>
        public static DifficultyTier[] All { get; } = { Easy, Medium, Hard };

        /// <summary>The tier whose band contains <paramref name="score"/>.</summary>
        public static DifficultyTier ForScore(double score)
        {
            if (score <= Easy.Maximum) return Easy;
            return score <= Medium.Maximum ? Medium : Hard;
        }

        public override string ToString() => Name;
    }
}

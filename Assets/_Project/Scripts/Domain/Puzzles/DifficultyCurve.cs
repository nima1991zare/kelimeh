#nullable enable
using System;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles
{
    /// <summary>
    /// Maps a weekday onto a difficulty target, so the daily puzzle ramps
    /// across the week the way players expect.
    ///
    /// The ramp runs over the *Persian* week — شنبه (Saturday) is the easy
    /// opener and جمعه (Friday) the hard finish — because that is the week the
    /// Jalali calendar and the Iranian weekend actually follow. A Monday-origin
    /// ramp would put the hardest puzzle on a workday.
    /// </summary>
    public static class DifficultyCurve
    {
        /// <summary>Difficulty on the easiest day (شنبه).</summary>
        public const double Floor = 0.20;

        /// <summary>Difficulty on the hardest day (جمعه).</summary>
        public const double Ceiling = 0.90;

        /// <summary>
        /// Target difficulty in [Floor, Ceiling] for a Persian weekday index
        /// (0 = شنبه … 6 = جمعه), shaped by a logistic curve so the mid-week
        /// jump is gentler than a straight line.
        /// </summary>
        public static double ForPersianDayOfWeek(int dayIndex)
        {
            if (dayIndex < 0 || dayIndex > 6) throw new ArgumentOutOfRangeException(nameof(dayIndex));

            // Map 0..6 onto -3..3 and pass through a logistic with slope 0.9.
            double x = dayIndex - 3.0;
            double logistic = 1.0 / (1.0 + Math.Exp(-0.9 * x));

            // Rescale so the endpoints land exactly on Floor and Ceiling.
            double min = 1.0 / (1.0 + Math.Exp(0.9 * 3.0));
            double max = 1.0 / (1.0 + Math.Exp(-0.9 * 3.0));
            double unit = (logistic - min) / (max - min);

            return Floor + unit * (Ceiling - Floor);
        }

        /// <summary>Target difficulty for a specific date.</summary>
        public static double ForDate(JalaliDate date) => ForPersianDayOfWeek(date.PersianDayOfWeek());

        /// <summary>The tier the daily puzzle should draw from on <paramref name="date"/>.</summary>
        public static DifficultyTier TierForDate(JalaliDate date) => DifficultyTier.ForScore(ForDate(date));
    }
}

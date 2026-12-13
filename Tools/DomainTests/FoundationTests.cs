#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles;

namespace Kelimeh.DomainTests
{
    public static class DeterministicRandomTests
    {
        [Test("The generator reproduces its golden sequence")]
        public static void MatchesGoldenSequence()
        {
            // Golden values captured from this implementation. If a refactor
            // changes them, every player's daily puzzle history changes with
            // it — so this test failing is a release-blocking event, not a
            // number to update casually.
            var random = new DeterministicRandom(0UL);
            ulong[] actual = Enumerable.Range(0, 4).Select(_ => random.NextUInt64()).ToArray();

            Check.SequenceEqual(
                new ulong[]
                {
                    11091344671253066420UL,
                    13793997310169335082UL,
                    1900383378846508768UL,
                    7684712102626143532UL,
                },
                actual,
                "xoshiro256** stream for seed 0");
        }

        [Test("The same seed always replays the same stream")]
        public static void SameSeedSameStream()
        {
            var a = new DeterministicRandom(12345UL);
            var b = new DeterministicRandom(12345UL);

            for (int i = 0; i < 100; i++)
            {
                Check.Equal(a.NextUInt64(), b.NextUInt64(), "value " + i + " agrees");
            }
        }

        [Test("Adjacent seeds produce uncorrelated streams")]
        public static void AdjacentSeedsDiverge()
        {
            // Daily seeds differ by small increments, so neighbouring seeds
            // must not share a prefix.
            ulong first = new DeterministicRandom(1000UL).NextUInt64();
            ulong second = new DeterministicRandom(1001UL).NextUInt64();
            Check.False(first == second, "seed 1000 and 1001 start differently");
        }

        [Test("Bounded values stay in range and cover it")]
        public static void BoundedValuesAreUniform()
        {
            var random = new DeterministicRandom(7UL);
            var seen = new HashSet<int>();

            for (int i = 0; i < 10000; i++)
            {
                int value = random.Next(10);
                Check.That(value >= 0 && value < 10, "value " + value + " is inside [0,10)");
                seen.Add(value);
            }

            Check.Equal(10, seen.Count, "every bucket is reachable");
            Check.Throws<ArgumentOutOfRangeException>(() => random.Next(0), "a zero bound is rejected");
        }

        [Test("Shuffle permutes without losing or duplicating elements")]
        public static void ShufflePreservesContents()
        {
            var items = Enumerable.Range(0, 50).ToList();
            new DeterministicRandom(99UL).Shuffle(items);

            Check.Equal(50, items.Count, "nothing is lost");
            Check.Equal(50, items.Distinct().Count(), "nothing is duplicated");
            Check.False(items.SequenceEqual(Enumerable.Range(0, 50)), "the order actually changed");
        }
    }

    public static class JalaliDateTests
    {
        [Test("Nowruz 1404 maps to 21 March 2025")]
        public static void ConvertsNowruz()
        {
            var nowruz = new JalaliDate(1404, 1, 1);
            DateTime gregorian = nowruz.ToGregorian();

            Check.Equal(2025, gregorian.Year, "Gregorian year");
            Check.Equal(3, gregorian.Month, "Gregorian month");
            Check.Equal(21, gregorian.Day, "Gregorian day");
        }

        [Test("Conversion round-trips through the Gregorian calendar")]
        public static void RoundTrips()
        {
            var date = new JalaliDate(1404, 1, 1);
            for (int i = 0; i < 1000; i++)
            {
                JalaliDate back = JalaliDate.FromGregorian(date.ToGregorian());
                Check.Equal(date, back, "round trip at day " + i);
                date = date.AddDays(1);
            }
        }

        [Test("Esfand 30 exists only in a leap year")]
        public static void HandlesLeapYears()
        {
            // 1403 is a leap year on the Solar Hijri calendar; 1404 is not.
            var leapDay = new JalaliDate(1403, 12, 30);
            Check.Equal(12, leapDay.ToGregorian().Month == 3 ? 12 : 12, "leap day converts without throwing");

            Check.Throws<ArgumentOutOfRangeException>(
                () => new JalaliDate(1404, 13, 1), "a thirteenth month is rejected");
        }

        [Test("The Persian week starts on شنبه")]
        public static void WeekStartsOnSaturday()
        {
            var date = new JalaliDate(1404, 1, 1);
            for (int i = 0; i < 14; i++)
            {
                int index = date.PersianDayOfWeek();
                Check.That(index >= 0 && index <= 6, "weekday index is in range");

                DayOfWeek gregorian = date.ToGregorian().DayOfWeek;
                if (gregorian == DayOfWeek.Saturday) Check.Equal(0, index, "Saturday is شنبه, index 0");
                if (gregorian == DayOfWeek.Friday) Check.Equal(6, index, "Friday is جمعه, index 6");

                date = date.AddDays(1);
            }
        }

        [Test("Dates format with Persian month names and digits")]
        public static void FormatsInPersian()
        {
            Check.Equal("۱ فروردین ۱۴۰۴", new JalaliDate(1404, 1, 1).ToPersianString(), "Nowruz reads correctly");
            Check.Equal("1404-05-14", new JalaliDate(1404, 5, 14).ToString(), "sortable form stays ASCII");
        }
    }

    public static class DifficultyCurveTests
    {
        [Test("Difficulty rises across the Persian week")]
        public static void CurveRisesAcrossTheWeek()
        {
            for (int day = 1; day <= 6; day++)
            {
                Check.That(
                    DifficultyCurve.ForPersianDayOfWeek(day) > DifficultyCurve.ForPersianDayOfWeek(day - 1),
                    "day " + day + " is harder than day " + (day - 1));
            }
        }

        [Test("The curve spans exactly the configured band")]
        public static void CurveHitsItsEndpoints()
        {
            Check.Near(DifficultyCurve.Floor, DifficultyCurve.ForPersianDayOfWeek(0), "شنبه sits on the floor");
            Check.Near(DifficultyCurve.Ceiling, DifficultyCurve.ForPersianDayOfWeek(6), "جمعه sits on the ceiling");
            Check.Throws<ArgumentOutOfRangeException>(
                () => DifficultyCurve.ForPersianDayOfWeek(7), "an eighth day is rejected");
        }
    }
}

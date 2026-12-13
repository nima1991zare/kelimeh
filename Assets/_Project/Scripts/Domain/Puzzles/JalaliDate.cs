#nullable enable
using System;
using System.Globalization;

namespace Kelimeh.Domain.Puzzles
{
    /// <summary>
    /// A date on the Solar Hijri (Jalali) calendar. Backed by the BCL's
    /// <see cref="PersianCalendar"/> so leap-year rules stay correct without a
    /// third-party dependency, per the project's hard constraints.
    /// </summary>
    public readonly struct JalaliDate : IEquatable<JalaliDate>
    {
        private static readonly PersianCalendar Calendar = new PersianCalendar();

        /// <summary>Persian month names, indexed 1..12.</summary>
        public static readonly string[] MonthNames =
        {
            string.Empty,
            "فروردین", "اردیبهشت", "خرداد",
            "تیر", "مرداد", "شهریور",
            "مهر", "آبان", "آذر",
            "دی", "بهمن", "اسفند",
        };

        public int Year { get; }
        public int Month { get; }
        public int Day { get; }

        public JalaliDate(int year, int month, int day)
        {
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month));
            if (day < 1 || day > 31) throw new ArgumentOutOfRangeException(nameof(day));
            Year = year;
            Month = month;
            Day = day;
        }

        /// <summary>Converts a Gregorian date (time component ignored).</summary>
        public static JalaliDate FromGregorian(DateTime date) => new JalaliDate(
            Calendar.GetYear(date), Calendar.GetMonth(date), Calendar.GetDayOfMonth(date));

        /// <summary>Today in the device's local time zone.</summary>
        public static JalaliDate Today() => FromGregorian(DateTime.Now);

        /// <summary>The Gregorian midnight this Jalali date begins at.</summary>
        public DateTime ToGregorian() => Calendar.ToDateTime(Year, Month, Day, 0, 0, 0, 0);

        /// <summary>
        /// Day of week with the Persian week's Saturday origin:
        /// 0 = شنبه … 6 = جمعه.
        /// </summary>
        public int PersianDayOfWeek() => ((int)ToGregorian().DayOfWeek + 1) % 7;

        /// <summary>The Persian weekday name.</summary>
        public string DayName()
        {
            string[] names = { "شنبه", "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه" };
            return names[PersianDayOfWeek()];
        }

        public JalaliDate AddDays(int days) => FromGregorian(ToGregorian().AddDays(days));

        /// <summary>Formatted as «۱۴ مرداد ۱۴۰۴» with Persian digits.</summary>
        public string ToPersianString() =>
            Language.PersianText.ToPersianDigits(Day) + " " + MonthNames[Month] + " " +
            Language.PersianText.ToPersianDigits(Year);

        public override string ToString() =>
            Year.ToString("0000", CultureInfo.InvariantCulture) + "-" +
            Month.ToString("00", CultureInfo.InvariantCulture) + "-" +
            Day.ToString("00", CultureInfo.InvariantCulture);

        public bool Equals(JalaliDate other) => Year == other.Year && Month == other.Month && Day == other.Day;
        public override bool Equals(object? obj) => obj is JalaliDate other && Equals(other);
        public override int GetHashCode() => (Year * 397 ^ Month) * 397 ^ Day;
    }
}

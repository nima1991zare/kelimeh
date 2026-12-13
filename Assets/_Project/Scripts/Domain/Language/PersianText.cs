#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Pure text operations over Persian script. Nothing here allocates Unity
    /// types or touches I/O, so the whole class is exercised by the desktop
    /// test harness.
    /// </summary>
    public static class PersianText
    {
        /// <summary>
        /// Folds <paramref name="input"/> according to <paramref name="options"/>.
        /// Returns <see cref="string.Empty"/> for null or blank input.
        /// </summary>
        public static string Normalize(string? input, NormalizationOptions? options = null)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            NormalizationOptions o = options ?? NormalizationOptions.Puzzle;

            var sb = new StringBuilder(input!.Length);
            foreach (char raw in input)
            {
                char c = raw;

                if (c == PersianAlphabet.Tatweel)
                {
                    if (o.StripTatweel) continue;
                }

                if (PersianAlphabet.IsDiacritic(c))
                {
                    if (o.StripDiacritics) continue;
                    sb.Append(c);
                    continue;
                }

                if (c == PersianAlphabet.Zwnj)
                {
                    if (o.RemoveZwnj) continue;
                    sb.Append(c);
                    continue;
                }

                if (o.NormalizeDigits)
                {
                    char digit = PersianAlphabet.FoldDigit(c);
                    if (digit != '\0')
                    {
                        if (!o.LettersOnly) sb.Append(digit);
                        continue;
                    }
                }

                if (o.FoldArabicVariants)
                {
                    char folded = PersianAlphabet.FoldVariant(c);
                    if (folded == '\0') continue; // bare hamza and friends
                    c = folded;
                }

                if (c == PersianAlphabet.AlefMadda && o.FoldAlefMadda)
                {
                    c = PersianAlphabet.Alef;
                }

                if (o.LettersOnly && !PersianAlphabet.IsLetter(c)) continue;

                sb.Append(c);
            }

            return sb.ToString();
        }

        /// <summary>Strict folding used for lexicon keys and answer comparison.</summary>
        public static string NormalizeForPuzzle(string? input) =>
            Normalize(input, NormalizationOptions.Puzzle);

        /// <summary>
        /// True when both inputs denote the same word once typist variance is
        /// folded away — «كتاب» typed with an Arabic kaf equals «کتاب».
        /// </summary>
        public static bool AreEquivalent(string? a, string? b) =>
            string.Equals(NormalizeForPuzzle(a), NormalizeForPuzzle(b), StringComparison.Ordinal);

        /// <summary>
        /// Splits on ZWNJ, returning the orthographic parts of a compound such
        /// as «می‌رود». Text with no ZWNJ yields a single part.
        /// </summary>
        public static IReadOnlyList<string> SplitZwnj(string? input)
        {
            if (string.IsNullOrEmpty(input)) return Array.Empty<string>();
            return input!.Split(new[] { PersianAlphabet.Zwnj }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>The distinct canonical letters of a word, order-independent.</summary>
        public static IReadOnlyCollection<char> DistinctLetters(string? input)
        {
            var set = new HashSet<char>();
            foreach (char c in NormalizeForPuzzle(input)) set.Add(c);
            return set;
        }

        /// <summary>
        /// Letter -> occurrence count, used by anagram and Spelling Bee checks.
        /// </summary>
        public static IReadOnlyDictionary<char, int> LetterCounts(string? input)
        {
            var counts = new Dictionary<char, int>();
            foreach (char c in NormalizeForPuzzle(input))
            {
                counts.TryGetValue(c, out int n);
                counts[c] = n + 1;
            }
            return counts;
        }

        /// <summary>
        /// True when every letter of <paramref name="word"/> appears in
        /// <paramref name="allowed"/>. Letters may repeat freely, matching
        /// Spelling Bee rules.
        /// </summary>
        public static bool UsesOnly(string? word, IReadOnlyCollection<char> allowed)
        {
            string normalized = NormalizeForPuzzle(word);
            if (normalized.Length == 0) return false;

            // Accepts any collection but probes through a set, so callers may
            // hand over a HashSet without paying for a defensive copy.
            ISet<char> lookup = allowed as ISet<char> ?? new HashSet<char>(allowed);

            foreach (char c in normalized)
            {
                if (!lookup.Contains(c)) return false;
            }
            return true;
        }

        /// <summary>
        /// Renders <paramref name="value"/> with Persian digits, for scores and
        /// dates shown in the Persian UI.
        /// </summary>
        public static string ToPersianDigits(long value)
        {
            string ascii = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var sb = new StringBuilder(ascii.Length);
            foreach (char c in ascii)
            {
                sb.Append(c >= '0' && c <= '9' ? (char)('۰' + (c - '0')) : c);
            }
            return sb.ToString();
        }
    }
}

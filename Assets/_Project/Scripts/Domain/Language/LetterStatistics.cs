#nullable enable
using System;
using System.Collections.Generic;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Letter frequencies measured from the loaded corpus rather than hardcoded
    /// from a published table — swap the word list and the rarity scores follow.
    /// </summary>
    public sealed class LetterStatistics
    {
        private readonly Dictionary<char, double> _share;
        private readonly double _maxShare;

        private LetterStatistics(Dictionary<char, double> share, long totalLetters)
        {
            _share = share;
            TotalLetters = totalLetters;

            // Cached because RarityOf runs per letter inside generation loops.
            double max = 0.0;
            foreach (KeyValuePair<char, double> pair in share)
            {
                if (pair.Value > max) max = pair.Value;
            }
            _maxShare = max;
        }

        /// <summary>Total letter occurrences counted.</summary>
        public long TotalLetters { get; }

        /// <summary>Measures letter share across every entry's normalized form.</summary>
        public static LetterStatistics FromLexicon(IEnumerable<LexiconEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var counts = new Dictionary<char, long>();
            long total = 0;

            foreach (LexiconEntry entry in entries)
            {
                foreach (char c in entry.Normalized)
                {
                    counts.TryGetValue(c, out long n);
                    counts[c] = n + 1;
                    total++;
                }
            }

            var share = new Dictionary<char, double>(counts.Count);
            foreach (KeyValuePair<char, long> pair in counts)
            {
                share[pair.Key] = total == 0 ? 0.0 : (double)pair.Value / total;
            }

            return new LetterStatistics(share, total);
        }

        /// <summary>Corpus share of <paramref name="letter"/>, in [0, 1].</summary>
        public double ShareOf(char letter) => _share.TryGetValue(letter, out double s) ? s : 0.0;

        /// <summary>
        /// Rarity of <paramref name="letter"/> in [0, 1], where 1 means the
        /// letter never appears in the corpus. Scaled against the most common
        /// letter so the measure stays stable as the corpus grows.
        /// </summary>
        public double RarityOf(char letter)
        {
            if (_maxShare <= 0.0) return 1.0;
            return 1.0 - (ShareOf(letter) / _maxShare);
        }

        /// <summary>Mean rarity across the distinct letters of a word.</summary>
        public double AverageRarity(string normalizedWord)
        {
            if (string.IsNullOrEmpty(normalizedWord)) return 1.0;

            var seen = new HashSet<char>();
            double sum = 0.0;
            foreach (char c in normalizedWord)
            {
                if (seen.Add(c)) sum += RarityOf(c);
            }
            return seen.Count == 0 ? 1.0 : sum / seen.Count;
        }
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Crossword
{
    /// <summary>Supplies the Persian clue for an answer.</summary>
    public interface IClueProvider
    {
        /// <summary>A clue for <paramref name="entry"/>. Never returns blank.</summary>
        string ClueFor(LexiconEntry entry);
    }

    /// <summary>
    /// Clues from an authored table, falling back to the word's category.
    ///
    /// A category clue ("از شهرهای ایران") is a weak clue but a *fair* one, so
    /// the grid is always playable while the authored clue file fills in. Grids
    /// that lean on the fallback are flagged by the level validator rather than
    /// shipped silently.
    /// </summary>
    public sealed class ClueProvider : IClueProvider
    {
        private static readonly Dictionary<string, string> CategoryClues =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "CITY", "از شهرهای ایران" },
                { "POET", "از شاعران پارسی‌گو" },
                { "MONTH", "از ماه‌های سال خورشیدی" },
                { "ANIMAL", "جانوری است" },
                { "BIRD", "پرنده‌ای است" },
                { "FOOD", "خوردنی است" },
                { "FRUIT", "میوه‌ای است" },
                { "DRINK", "نوشیدنی است" },
                { "COLOR", "رنگی است" },
                { "BODY", "از اندام‌های بدن" },
                { "NATURE", "از پدیده‌های طبیعت" },
                { "SEASON", "از فصل‌های سال" },
                { "SCIENCE", "از دانش‌ها" },
                { "OBJECT", "وسیله‌ای است" },
                { "CLOTHING", "از پوشاک" },
                { "PLACE", "جایی است" },
                { "TIME", "به زمان مربوط است" },
                { "EMOTION", "حسی درونی" },
                { "MUSIC", "به موسیقی مربوط است" },
                { "SPORT", "ورزشی است" },
                { "FAMILY", "از خویشاوندان" },
                { "JOB", "پیشه‌ای است" },
            };

        private readonly Dictionary<string, string> _authored;

        /// <summary>
        /// <paramref name="authoredClues"/> maps a normalized word to its
        /// hand-written clue, and always wins over the category fallback.
        /// </summary>
        public ClueProvider(IReadOnlyDictionary<string, string>? authoredClues = null)
        {
            _authored = new Dictionary<string, string>(StringComparer.Ordinal);
            if (authoredClues == null) return;

            foreach (KeyValuePair<string, string> pair in authoredClues)
            {
                string key = PersianText.NormalizeForPuzzle(pair.Key);
                if (key.Length > 0 && !string.IsNullOrWhiteSpace(pair.Value))
                {
                    _authored[key] = pair.Value.Trim();
                }
            }
        }

        /// <summary>How many answers have a hand-written clue.</summary>
        public int AuthoredCount => _authored.Count;

        /// <summary>True when this answer would fall back to a category clue.</summary>
        public bool IsFallback(LexiconEntry entry) =>
            entry != null && !_authored.ContainsKey(entry.Normalized);

        public string ClueFor(LexiconEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            if (_authored.TryGetValue(entry.Normalized, out string? authored)) return authored;

            foreach (string tag in entry.Tags)
            {
                if (CategoryClues.TryGetValue(tag, out string? categoryClue)) return categoryClue;
            }

            // Last resort: a length clue is still solvable from crossings.
            return "واژه‌ای " + PersianText.ToPersianDigits(entry.Length) + " حرفی";
        }
    }
}

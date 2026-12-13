#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.SpellingBee
{
    /// <summary>A rank on the ladder from مبتدی to ملکه زنبور.</summary>
    public sealed class BeeRank
    {
        public BeeRank(string name, string persianName, double threshold)
        {
            Name = name;
            PersianName = persianName;
            Threshold = threshold;
        }

        public string Name { get; }
        public string PersianName { get; }

        /// <summary>Fraction of the maximum score required, in [0, 1].</summary>
        public double Threshold { get; }

        /// <summary>
        /// The ladder, easiest first. Thresholds follow the familiar curve:
        /// early ranks arrive quickly to hook the player, the last stretch to
        /// ملکه زنبور demands every word on the board.
        /// </summary>
        public static IReadOnlyList<BeeRank> Ladder { get; } = new[]
        {
            new BeeRank("Beginner", "مبتدی", 0.00),
            new BeeRank("GoodStart", "آغاز خوب", 0.02),
            new BeeRank("MovingUp", "رو به بالا", 0.05),
            new BeeRank("Good", "خوب", 0.08),
            new BeeRank("Solid", "استوار", 0.15),
            new BeeRank("Nice", "نیکو", 0.25),
            new BeeRank("Great", "عالی", 0.40),
            new BeeRank("Amazing", "شگفت‌انگیز", 0.50),
            new BeeRank("Genius", "نابغه", 0.70),
            new BeeRank("QueenBee", "ملکه زنبور", 1.00),
        };

        /// <summary>The highest rank earned at <paramref name="score"/> out of <paramref name="maxScore"/>.</summary>
        public static BeeRank ForScore(int score, int maxScore)
        {
            if (maxScore <= 0) return Ladder[0];

            double fraction = (double)score / maxScore;
            BeeRank earned = Ladder[0];
            for (int i = 0; i < Ladder.Count; i++)
            {
                if (fraction >= Ladder[i].Threshold) earned = Ladder[i];
            }
            return earned;
        }

        public override string ToString() => Name;
    }

    /// <summary>A generated hive: seven letters, one of them mandatory.</summary>
    public sealed class SpellingBeePuzzle
    {
        /// <summary>Letters in the hive, always seven.</summary>
        public const int LetterCount = 7;

        /// <summary>Shortest accepted word.</summary>
        public const int MinimumWordLength = 4;

        public SpellingBeePuzzle(
            char centerLetter,
            IReadOnlyList<char> outerLetters,
            IReadOnlyList<string> validWords,
            IReadOnlyList<string> pangrams,
            DifficultyTier tier)
        {
            if (outerLetters == null) throw new ArgumentNullException(nameof(outerLetters));
            if (outerLetters.Count != LetterCount - 1)
            {
                throw new ArgumentException("A hive has six outer letters.", nameof(outerLetters));
            }

            CenterLetter = centerLetter;
            OuterLetters = outerLetters;
            ValidWords = validWords ?? throw new ArgumentNullException(nameof(validWords));
            Pangrams = pangrams ?? throw new ArgumentNullException(nameof(pangrams));
            Tier = tier ?? throw new ArgumentNullException(nameof(tier));

            var all = new List<char>(LetterCount) { centerLetter };
            all.AddRange(outerLetters);
            AllLetters = all;

            int total = 0;
            for (int i = 0; i < ValidWords.Count; i++) total += ScoreWord(ValidWords[i]);
            MaxScore = total;
        }

        /// <summary>The mandatory letter at the centre of the hive.</summary>
        public char CenterLetter { get; }

        /// <summary>The six surrounding letters.</summary>
        public IReadOnlyList<char> OuterLetters { get; }

        /// <summary>All seven letters, centre first.</summary>
        public IReadOnlyList<char> AllLetters { get; }

        /// <summary>Every accepted answer, sorted.</summary>
        public IReadOnlyList<string> ValidWords { get; }

        /// <summary>Answers using all seven letters.</summary>
        public IReadOnlyList<string> Pangrams { get; }

        public DifficultyTier Tier { get; }

        /// <summary>Score for finding every word — the ملکه زنبور threshold.</summary>
        public int MaxScore { get; }

        /// <summary>
        /// Four letters score a single point; longer words score one point per
        /// letter; a pangram adds seven, so finding one is always the biggest
        /// single swing on the board.
        /// </summary>
        public int ScoreWord(string word)
        {
            string w = PersianText.NormalizeForPuzzle(word);
            if (w.Length < MinimumWordLength) return 0;

            int score = w.Length == MinimumWordLength ? 1 : w.Length;
            if (IsPangram(w)) score += LetterCount;
            return score;
        }

        /// <summary>True when <paramref name="word"/> uses all seven letters.</summary>
        public bool IsPangram(string word)
        {
            IReadOnlyCollection<char> distinct = PersianText.DistinctLetters(word);
            if (distinct.Count < LetterCount) return false;

            for (int i = 0; i < AllLetters.Count; i++)
            {
                bool found = false;
                foreach (char c in distinct)
                {
                    if (c == AllLetters[i]) { found = true; break; }
                }
                if (!found) return false;
            }
            return true;
        }

        /// <summary>True when <paramref name="word"/> is one of the accepted answers.</summary>
        public bool Accepts(string word)
        {
            string w = PersianText.NormalizeForPuzzle(word);
            for (int i = 0; i < ValidWords.Count; i++)
            {
                if (string.Equals(ValidWords[i], w, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }
}

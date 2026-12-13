#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.LetterBoxed
{
    /// <summary>A generated square: twelve letters, three to a side.</summary>
    public sealed class LetterBoxedPuzzle
    {
        /// <summary>Sides of the square.</summary>
        public const int SideCount = 4;

        /// <summary>Letters per side.</summary>
        public const int LettersPerSide = 3;

        /// <summary>Letters on the board.</summary>
        public const int LetterCount = SideCount * LettersPerSide;

        /// <summary>Shortest accepted word.</summary>
        public const int MinimumWordLength = 3;

        public LetterBoxedPuzzle(
            IReadOnlyList<IReadOnlyList<char>> sides,
            IReadOnlyList<string> exampleSolution,
            int maxWords,
            DifficultyTier tier)
        {
            if (sides == null) throw new ArgumentNullException(nameof(sides));
            if (sides.Count != SideCount)
            {
                throw new ArgumentException("A square has four sides.", nameof(sides));
            }

            for (int i = 0; i < sides.Count; i++)
            {
                if (sides[i].Count != LettersPerSide)
                {
                    throw new ArgumentException("Each side carries three letters.", nameof(sides));
                }
            }

            Sides = sides;
            ExampleSolution = exampleSolution ?? throw new ArgumentNullException(nameof(exampleSolution));
            MaxWords = maxWords;
            Tier = tier ?? throw new ArgumentNullException(nameof(tier));

            var all = new List<char>(LetterCount);
            var index = new Dictionary<char, int>(LetterCount);
            for (int side = 0; side < sides.Count; side++)
            {
                foreach (char c in sides[side])
                {
                    all.Add(c);
                    index[c] = side;
                }
            }

            AllLetters = all;
            _sideOf = index;
        }

        private readonly Dictionary<char, int> _sideOf;

        /// <summary>The four sides, each holding three letters.</summary>
        public IReadOnlyList<IReadOnlyList<char>> Sides { get; }

        /// <summary>All twelve letters.</summary>
        public IReadOnlyList<char> AllLetters { get; }

        /// <summary>A chain proving the board is solvable.</summary>
        public IReadOnlyList<string> ExampleSolution { get; }

        /// <summary>Word budget the player must finish within.</summary>
        public int MaxWords { get; }

        public DifficultyTier Tier { get; }

        /// <summary>Which side <paramref name="letter"/> sits on, or -1 if it is off the board.</summary>
        public int SideOf(char letter) => _sideOf.TryGetValue(letter, out int side) ? side : -1;

        /// <summary>
        /// True when a word is legal in isolation: long enough, built only from
        /// board letters, and never stepping twice along the same side.
        /// </summary>
        public bool IsLegalWord(string? word)
        {
            string w = PersianText.NormalizeForPuzzle(word);
            if (w.Length < MinimumWordLength) return false;

            int previousSide = SideOf(w[0]);
            if (previousSide < 0) return false;

            for (int i = 1; i < w.Length; i++)
            {
                int side = SideOf(w[i]);
                if (side < 0) return false;
                if (side == previousSide) return false; // consecutive letters must cross sides
                previousSide = side;
            }

            return true;
        }

        /// <summary>
        /// True when a chain solves the board: each word legal, each starting
        /// on the previous word's last letter, and the union covering all twelve
        /// letters inside the word budget.
        /// </summary>
        public bool IsSolved(IReadOnlyList<string>? words, ILexicon lexicon)
        {
            if (words == null || words.Count == 0) return false;
            if (words.Count > MaxWords) return false;
            if (lexicon == null) throw new ArgumentNullException(nameof(lexicon));

            var covered = new HashSet<char>();
            char? previousLast = null;

            foreach (string raw in words)
            {
                string w = PersianText.NormalizeForPuzzle(raw);
                if (!IsLegalWord(w)) return false;
                if (!lexicon.Contains(w)) return false;
                if (previousLast.HasValue && w[0] != previousLast.Value) return false;

                foreach (char c in w) covered.Add(c);
                previousLast = w[w.Length - 1];
            }

            return covered.Count == LetterCount;
        }
    }
}

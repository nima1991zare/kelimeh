#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Wordle
{
    /// <summary>
    /// Scores a guess against the answer.
    ///
    /// The repeated-letter rule is the part every clone gets wrong: a yellow
    /// tile means "this letter occurs somewhere else, *and has not already been
    /// accounted for*". So greens are claimed in a first pass, and only the
    /// letters left over can produce yellows. Guessing «ببر» against «ابر»
    /// must yield one grey ب and one green ب, never two yellows.
    /// </summary>
    public static class WordleEvaluator
    {
        /// <summary>
        /// Evaluates <paramref name="guess"/> against <paramref name="solution"/>.
        /// Both are normalized first, so a guess typed with an Arabic kaf scores
        /// identically to the Persian spelling.
        /// </summary>
        public static WordleGuessResult Evaluate(string guess, string solution)
        {
            string g = PersianText.NormalizeForPuzzle(guess);
            string s = PersianText.NormalizeForPuzzle(solution);

            if (g.Length != s.Length)
            {
                throw new ArgumentException(
                    "Guess length " + g.Length + " does not match solution length " + s.Length + ".",
                    nameof(guess));
            }

            var results = new LetterResult[g.Length];

            // Pass 1 — greens. Count only the solution letters left unmatched.
            var remaining = new Dictionary<char, int>();
            for (int i = 0; i < s.Length; i++)
            {
                if (g[i] == s[i])
                {
                    results[i] = LetterResult.Correct;
                }
                else
                {
                    remaining.TryGetValue(s[i], out int n);
                    remaining[s[i]] = n + 1;
                }
            }

            // Pass 2 — yellows, consuming from the unmatched pool so a letter is
            // never credited twice.
            for (int i = 0; i < g.Length; i++)
            {
                if (results[i] == LetterResult.Correct) continue;

                if (remaining.TryGetValue(g[i], out int available) && available > 0)
                {
                    results[i] = LetterResult.Present;
                    remaining[g[i]] = available - 1;
                }
                else
                {
                    results[i] = LetterResult.Absent;
                }
            }

            return new WordleGuessResult(g, results);
        }

        /// <summary>
        /// Validates a typed guess before it is scored.
        /// </summary>
        public static GuessRejection Validate(
            string guess, WordlePuzzle puzzle, ILexicon lexicon, IEnumerable<string>? previousGuesses = null)
        {
            if (puzzle == null) throw new ArgumentNullException(nameof(puzzle));
            if (lexicon == null) throw new ArgumentNullException(nameof(lexicon));

            string normalized = PersianText.NormalizeForPuzzle(guess);

            if (normalized.Length != puzzle.Length) return GuessRejection.WrongLength;
            if (!lexicon.Contains(normalized)) return GuessRejection.NotInLexicon;

            if (previousGuesses != null)
            {
                foreach (string previous in previousGuesses)
                {
                    if (string.Equals(PersianText.NormalizeForPuzzle(previous), normalized, StringComparison.Ordinal))
                    {
                        return GuessRejection.AlreadyGuessed;
                    }
                }
            }

            return GuessRejection.None;
        }

        /// <summary>Persian message for a rejection, ready for the toast.</summary>
        public static string DescribeRejection(GuessRejection rejection, int expectedLength)
        {
            switch (rejection)
            {
                case GuessRejection.WrongLength:
                    return "واژه باید " + PersianText.ToPersianDigits(expectedLength) + " حرف باشد";
                case GuessRejection.NotInLexicon:
                    return "این واژه در واژه‌نامه نیست";
                case GuessRejection.AlreadyGuessed:
                    return "این واژه را قبلاً حدس زده‌اید";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Enforces Hard mode: every clue already revealed must be reused.
        /// Returns null when the guess is acceptable, or a Persian explanation.
        /// </summary>
        public static string? ValidateHardMode(string guess, IReadOnlyList<WordleGuessResult> history)
        {
            if (history == null || history.Count == 0) return null;

            string g = PersianText.NormalizeForPuzzle(guess);

            foreach (WordleGuessResult past in history)
            {
                for (int i = 0; i < past.Results.Count; i++)
                {
                    char letter = past.Guess[i];

                    if (past.Results[i] == LetterResult.Correct && (i >= g.Length || g[i] != letter))
                    {
                        return "حرف «" + letter + "» باید در جایگاه " +
                               PersianText.ToPersianDigits(i + 1) + " بماند";
                    }

                    if (past.Results[i] == LetterResult.Present && g.IndexOf(letter) < 0)
                    {
                        return "واژه باید شامل حرف «" + letter + "» باشد";
                    }
                }
            }

            return null;
        }
    }
}

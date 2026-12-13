#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Wordle
{
    /// <summary>State of a single guessed letter, mirrored by the tile colour.</summary>
    public enum LetterResult
    {
        /// <summary>Not in the word at all — grey tile.</summary>
        Absent = 0,

        /// <summary>In the word, wrong position — yellow tile.</summary>
        Present = 1,

        /// <summary>Right letter, right position — green tile.</summary>
        Correct = 2,
    }

    /// <summary>Why a typed guess was rejected, so the UI can show a Persian toast.</summary>
    public enum GuessRejection
    {
        None = 0,
        WrongLength = 1,
        NotInLexicon = 2,
        AlreadyGuessed = 3,
    }

    /// <summary>A generated Wordle board: the answer plus its rules.</summary>
    public sealed class WordlePuzzle
    {
        public WordlePuzzle(LexiconEntry solution, int maxGuesses, DifficultyTier tier)
        {
            Solution = solution ?? throw new ArgumentNullException(nameof(solution));
            if (maxGuesses < 1) throw new ArgumentOutOfRangeException(nameof(maxGuesses));

            MaxGuesses = maxGuesses;
            Tier = tier ?? throw new ArgumentNullException(nameof(tier));
        }

        public LexiconEntry Solution { get; }

        /// <summary>Letters per row.</summary>
        public int Length => Solution.Length;

        public int MaxGuesses { get; }

        public DifficultyTier Tier { get; }

        /// <summary>
        /// Stable fingerprint of the answer. Lets a save file or a shared score
        /// be checked against a puzzle without storing the answer in plain text
        /// where a curious player would find it.
        /// </summary>
        public string SolutionHash => SolutionFingerprint.Of(Solution.Normalized);
    }

    /// <summary>The evaluated result of one guess row.</summary>
    public sealed class WordleGuessResult
    {
        public WordleGuessResult(string guess, IReadOnlyList<LetterResult> results)
        {
            Guess = guess;
            Results = results;
        }

        public string Guess { get; }
        public IReadOnlyList<LetterResult> Results { get; }

        /// <summary>True when every tile is green.</summary>
        public bool IsWin
        {
            get
            {
                for (int i = 0; i < Results.Count; i++)
                {
                    if (Results[i] != LetterResult.Correct) return false;
                }
                return true;
            }
        }

        /// <summary>The emoji row used by the share card.</summary>
        public string ToEmojiRow()
        {
            var sb = new StringBuilder(Results.Count * 2);
            for (int i = 0; i < Results.Count; i++)
            {
                switch (Results[i])
                {
                    case LetterResult.Correct: sb.Append("🟩"); break;
                    case LetterResult.Present: sb.Append("🟨"); break;
                    default: sb.Append("⬜"); break;
                }
            }
            return sb.ToString();
        }
    }

    /// <summary>Short, stable, non-reversible fingerprint of a solution string.</summary>
    public static class SolutionFingerprint
    {
        public static string Of(string normalized)
        {
            unchecked
            {
                ulong hash = 14695981039346656037UL;
                foreach (char c in normalized)
                {
                    hash ^= c;
                    hash *= 1099511628211UL;
                }
                return hash.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}

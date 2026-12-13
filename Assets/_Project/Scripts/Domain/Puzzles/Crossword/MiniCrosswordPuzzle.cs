#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Crossword
{
    /// <summary>A slot together with the answer that fills it and its clue.</summary>
    public sealed class CrosswordEntry
    {
        public CrosswordEntry(CrosswordSlot slot, string answer, string clue)
        {
            Slot = slot;
            Answer = answer;
            Clue = clue;
        }

        public CrosswordSlot Slot { get; }

        /// <summary>The normalized answer filling this slot.</summary>
        public string Answer { get; }

        /// <summary>The Persian clue shown to the player.</summary>
        public string Clue { get; }
    }

    /// <summary>A filled grid: shape, answers and clues.</summary>
    public sealed class MiniCrosswordPuzzle
    {
        private readonly char[] _solution;

        public MiniCrosswordPuzzle(CrosswordTemplate template, char[] solution,
                                   IReadOnlyList<CrosswordEntry> entries, DifficultyTier tier)
        {
            Template = template ?? throw new ArgumentNullException(nameof(template));
            _solution = solution ?? throw new ArgumentNullException(nameof(solution));
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));
            Tier = tier ?? throw new ArgumentNullException(nameof(tier));
        }

        public CrosswordTemplate Template { get; }

        /// <summary>Every across and down entry, in clue order.</summary>
        public IReadOnlyList<CrosswordEntry> Entries { get; }

        public DifficultyTier Tier { get; }

        /// <summary>The answer letter at a cell, or '\0' for a black square.</summary>
        public char SolutionAt(int row, int column) =>
            Template.IsBlocked(row, column) ? '\0' : _solution[(row * Template.Width) + column];

        /// <summary>Entries reading in <paramref name="direction"/>.</summary>
        public IReadOnlyList<CrosswordEntry> EntriesFor(SlotDirection direction)
        {
            var result = new List<CrosswordEntry>();
            foreach (CrosswordEntry entry in Entries)
            {
                if (entry.Slot.Direction == direction) result.Add(entry);
            }
            return result;
        }

        /// <summary>
        /// True when the player's grid matches the solution. Compared letter by
        /// letter after normalization, so a variant spelling still counts.
        /// </summary>
        public bool IsComplete(char[] playerGrid)
        {
            if (playerGrid == null) throw new ArgumentNullException(nameof(playerGrid));
            if (playerGrid.Length != _solution.Length) return false;

            for (int r = 0; r < Template.Height; r++)
            {
                for (int c = 0; c < Template.Width; c++)
                {
                    if (Template.IsBlocked(r, c)) continue;

                    int index = (r * Template.Width) + c;
                    if (Fold(playerGrid[index]) != _solution[index]) return false;
                }
            }
            return true;
        }

        /// <summary>Cells the player has filled incorrectly — the "check errors" hint.</summary>
        public IReadOnlyList<int> FindErrors(char[] playerGrid)
        {
            if (playerGrid == null) throw new ArgumentNullException(nameof(playerGrid));

            var errors = new List<int>();
            for (int r = 0; r < Template.Height; r++)
            {
                for (int c = 0; c < Template.Width; c++)
                {
                    if (Template.IsBlocked(r, c)) continue;

                    int index = (r * Template.Width) + c;
                    char typed = index < playerGrid.Length ? playerGrid[index] : '\0';
                    if (typed == '\0') continue; // blank is not yet wrong

                    if (Fold(typed) != _solution[index]) errors.Add(index);
                }
            }
            return errors;
        }

        private static char Fold(char c)
        {
            string folded = PersianText.NormalizeForPuzzle(c.ToString());
            return folded.Length == 1 ? folded[0] : '\0';
        }
    }
}

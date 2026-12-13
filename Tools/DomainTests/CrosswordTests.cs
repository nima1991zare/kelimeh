#nullable enable
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles;
using Kelimeh.Domain.Puzzles.Crossword;

namespace Kelimeh.DomainTests
{
    public static class CrosswordTests
    {
        /// <summary>
        /// A corpus containing a known 3x3 double word square:
        ///     بام / ابر / مرگ
        /// reads as those same three words down the columns, because the grid
        /// is symmetric. This pins the solver's behaviour regardless of how
        /// large the shipped word list is — the seed corpus is currently too
        /// small to fill any template, which the coverage report tracks.
        /// </summary>
        private static InMemoryLexicon Fixture()
        {
            var entries = new List<LexiconEntry>
            {
                new LexiconEntry("بام", 2, new[] { "OBJECT" }),
                new LexiconEntry("ابر", 1, new[] { "NATURE" }),
                new LexiconEntry("مرگ", 2),
                new LexiconEntry("نان", 1, new[] { "FOOD" }),
                new LexiconEntry("مار", 2, new[] { "ANIMAL" }),
                new LexiconEntry("راه", 1, new[] { "PLACE" }),
                new LexiconEntry("سال", 1, new[] { "TIME" }),
                new LexiconEntry("کتاب", 1, new[] { "OBJECT" }),
            };

            return new InMemoryLexicon(entries);
        }

        private static readonly IReadOnlyList<CrosswordTemplate> ThreeByThree =
            new[] { CrosswordTemplate.Parse("3x3", "...", "...", "...") };

        // The 3x3 square is symmetric, so answers necessarily repeat down the
        // columns; the product's 5x5 shapes keep the default no-repeat rule.
        private static MiniCrosswordGenerator Generator() =>
            new MiniCrosswordGenerator(Fixture(), new ClueProvider(), ThreeByThree, allowRepeatedAnswers: true);

        [Test("A template finds its across and down slots")]
        public static void TemplateFindsSlots()
        {
            CrosswordTemplate template = CrosswordTemplate.Parse("test", "#...#", ".....", ".....", ".....", "#...#");

            Check.Equal(5, template.Width, "five columns");
            Check.That(template.IsBlocked(0, 0), "top-left is a black square");
            Check.False(template.IsBlocked(0, 1), "the cell beside it is open");

            // Rows 0 and 4 give 3-cell runs; rows 1-3 give 5-cell runs.
            IReadOnlyList<CrosswordSlot> across =
                template.Slots.Where(s => s.Direction == SlotDirection.Across).ToList();
            Check.Equal(5, across.Count, "five across slots");
            Check.SequenceEqual(new[] { 3, 5, 5, 5, 3 }, across.Select(s => s.Length), "across lengths");
        }

        [Test("Runs shorter than three cells are not slots")]
        public static void IgnoresShortRuns()
        {
            CrosswordTemplate template = CrosswordTemplate.Parse("stub", "..#", "...", "..#");
            Check.False(template.Slots.Any(s => s.Length < CrosswordTemplate.MinimumSlotLength),
                "no slot is shorter than the minimum");
        }

        [Test("A generated grid is completely filled with real words")]
        public static void GridIsFilledWithRealWords()
        {
            InMemoryLexicon lexicon = Fixture();
            MiniCrosswordPuzzle puzzle =
                new MiniCrosswordGenerator(lexicon, new ClueProvider(), ThreeByThree, allowRepeatedAnswers: true)
                    .Generate(11UL, DifficultyTier.Medium);

            Check.Equal(puzzle.Template.Slots.Count, puzzle.Entries.Count, "every slot has an entry");

            foreach (CrosswordEntry entry in puzzle.Entries)
            {
                Check.Equal(entry.Slot.Length, entry.Answer.Length, entry.Answer + " fits its slot");
                Check.That(lexicon.Contains(entry.Answer), entry.Answer + " is a real word");
                Check.That(entry.Clue.Length > 0, entry.Answer + " has a clue");
            }
        }

        [Test("Crossing letters agree in both directions")]
        public static void CrossingsAreConsistent()
        {
            MiniCrosswordPuzzle puzzle = Generator().Generate(11UL, DifficultyTier.Medium);

            foreach (CrosswordEntry entry in puzzle.Entries)
            {
                for (int i = 0; i < entry.Slot.Length; i++)
                {
                    char inGrid = puzzle.SolutionAt(entry.Slot.RowAt(i), entry.Slot.ColumnAt(i));
                    Check.Equal(entry.Answer[i], inGrid,
                        "letter " + i + " of " + entry.Answer + " matches the grid");
                }
            }
        }

        [Test("Repeated answers are refused unless the shape requires them")]
        public static void RefusesRepeatedAnswersByDefault()
        {
            // The fixture's only 3x3 fill is the symmetric square بام/ابر/مرگ,
            // which repeats each word down a column. With the default rule the
            // generator must refuse it rather than ship a grid with duplicates.
            var strict = new MiniCrosswordGenerator(Fixture(), new ClueProvider(), ThreeByThree);
            Check.Throws<PuzzleGenerationException>(
                () => strict.Generate(11UL, DifficultyTier.Medium),
                "a duplicate-bearing grid is refused by default");

            MiniCrosswordPuzzle relaxed = Generator().Generate(11UL, DifficultyTier.Medium);
            Check.Equal(6, relaxed.Entries.Count, "the word square fills all six slots when allowed");
        }

        [Test("The solution grid completes the puzzle")]
        public static void SolutionCompletesThePuzzle()
        {
            MiniCrosswordPuzzle puzzle = Generator().Generate(11UL, DifficultyTier.Medium);

            var player = new char[puzzle.Template.Width * puzzle.Template.Height];
            for (int r = 0; r < puzzle.Template.Height; r++)
            {
                for (int c = 0; c < puzzle.Template.Width; c++)
                {
                    player[(r * puzzle.Template.Width) + c] = puzzle.SolutionAt(r, c);
                }
            }

            Check.That(puzzle.IsComplete(player), "the answer key completes the grid");
            Check.Equal(0, puzzle.FindErrors(player).Count, "the answer key has no errors");
        }

        [Test("Wrong letters are reported and blanks are not")]
        public static void FindsErrorsButIgnoresBlanks()
        {
            MiniCrosswordPuzzle puzzle = Generator().Generate(11UL, DifficultyTier.Medium);
            var player = new char[puzzle.Template.Width * puzzle.Template.Height];

            Check.Equal(0, puzzle.FindErrors(player).Count, "an empty grid has no errors yet");
            Check.False(puzzle.IsComplete(player), "an empty grid is not complete");

            CrosswordSlot slot = puzzle.Entries[0].Slot;
            int index = (slot.Row * puzzle.Template.Width) + slot.Column;
            char correct = puzzle.SolutionAt(slot.Row, slot.Column);
            player[index] = correct == 'ب' ? 'م' : 'ب';

            Check.Equal(1, puzzle.FindErrors(player).Count, "one wrong letter is reported");
        }

        [Test("Clues fall back to the word's category")]
        public static void CluesFallBackToCategory()
        {
            var provider = new ClueProvider(new Dictionary<string, string> { { "تهران", "پایتخت ایران" } });

            TestLexicon.Shared.TryGet("تهران", out LexiconEntry? tehran);
            TestLexicon.Shared.TryGet("شیراز", out LexiconEntry? shiraz);

            Check.Equal("پایتخت ایران", provider.ClueFor(tehran!), "the authored clue wins");
            Check.False(provider.IsFallback(tehran!), "Tehran has an authored clue");
            Check.Equal("از شهرهای ایران", provider.ClueFor(shiraz!), "Shiraz falls back to its category");
            Check.That(provider.IsFallback(shiraz!), "the fallback is reported for the validator");
        }

        [Test("The same date always yields the same grid")]
        public static void DailyGridIsDeterministic()
        {
            var date = new JalaliDate(1404, 3, 12);
            MiniCrosswordPuzzle a = Generator().GenerateDaily(date);
            MiniCrosswordPuzzle b = Generator().GenerateDaily(date);

            Check.SequenceEqual(a.Entries.Select(e => e.Answer), b.Entries.Select(e => e.Answer),
                "same answers in the same order");
        }
    }
}

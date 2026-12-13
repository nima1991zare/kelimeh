#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Crossword
{
    /// <summary>
    /// Fills a grid template by constraint satisfaction.
    ///
    /// Slots are variables and words are their domains. The solver assigns the
    /// most-constrained slot first — fewest candidates remaining — because
    /// filling the tightest slot early makes a doomed branch fail in a few
    /// steps instead of after a full grid of wasted work. Candidates come from
    /// the trie by pattern, so a partly-crossed slot only ever considers words
    /// that already agree with the letters placed in it.
    /// </summary>
    public sealed class MiniCrosswordGenerator : IPuzzleGenerator<MiniCrosswordPuzzle>
    {
        /// <summary>Backtracking steps before a template is abandoned.</summary>
        private const int MaxSteps = 200000;

        private const char Empty = '\0';
        private const char Wildcard = '?';

        private readonly ILexicon _lexicon;
        private readonly IClueProvider _clues;
        private readonly IReadOnlyList<CrosswordTemplate> _templates;
        private readonly bool _allowRepeatedAnswers;

        /// <param name="allowRepeatedAnswers">
        /// Repeating a word inside one grid is poor crossword form, so it is
        /// forbidden by default. Dense word squares are the exception: a 3x3
        /// with no black squares is almost always symmetric, meaning each row
        /// word reappears as a column word. Enable this only for such shapes.
        /// </param>
        public MiniCrosswordGenerator(
            ILexicon lexicon,
            IClueProvider clues,
            IReadOnlyList<CrosswordTemplate>? templates = null,
            bool allowRepeatedAnswers = false)
        {
            _lexicon = lexicon ?? throw new ArgumentNullException(nameof(lexicon));
            _clues = clues ?? throw new ArgumentNullException(nameof(clues));
            _templates = templates ?? DefaultTemplates;
            _allowRepeatedAnswers = allowRepeatedAnswers;

            if (_templates.Count == 0)
            {
                throw new ArgumentException("At least one template is required.", nameof(templates));
            }
        }

        public GameType Game => GameType.MiniCrossword;

        /// <summary>
        /// Stock grid shapes, easiest first. Blocked corners keep the slots
        /// short, which a mid-sized corpus can actually fill; the open 5x5 is
        /// last because it demands ten interlocking five-letter words.
        /// </summary>
        public static IReadOnlyList<CrosswordTemplate> DefaultTemplates { get; } = new[]
        {
            CrosswordTemplate.Parse("5x5-open-corners", "#...#", ".....", ".....", ".....", "#...#"),
            CrosswordTemplate.Parse("5x5-open", ".....", ".....", ".....", ".....", "....."),
        };

        public MiniCrosswordPuzzle Generate(ulong seed, DifficultyTier tier)
        {
            var random = new DeterministicRandom(seed);

            foreach (CrosswordTemplate template in _templates)
            {
                if (TryFill(template, random, tier, out MiniCrosswordPuzzle? puzzle)) return puzzle!;
            }

            throw new PuzzleGenerationException(
                "No template could be filled from the lexicon. Mini Crossword needs a denser corpus of " +
                "short words; run the importer before enabling this game.");
        }

        private bool TryFill(
            CrosswordTemplate template, DeterministicRandom random, DifficultyTier tier,
            out MiniCrosswordPuzzle? puzzle)
        {
            puzzle = null;

            var grid = new char[template.Width * template.Height];
            var assigned = new Dictionary<CrosswordSlot, string>();
            int steps = 0;

            if (!Solve(template, grid, assigned, random, ref steps)) return false;

            var entries = new List<CrosswordEntry>();
            foreach (CrosswordSlot slot in template.Slots)
            {
                string answer = assigned[slot];
                _lexicon.TryGet(answer, out LexiconEntry? entry);

                string clue = entry != null
                    ? _clues.ClueFor(entry)
                    : "واژه‌ای " + PersianText.ToPersianDigits(answer.Length) + " حرفی";

                entries.Add(new CrosswordEntry(slot, answer, clue));
            }

            puzzle = new MiniCrosswordPuzzle(template, grid, entries, tier);
            return true;
        }

        private bool Solve(
            CrosswordTemplate template, char[] grid, Dictionary<CrosswordSlot, string> assigned,
            DeterministicRandom random, ref int steps)
        {
            if (assigned.Count == template.Slots.Count) return true;
            if (++steps > MaxSteps) return false;

            // Most-constrained slot first.
            CrosswordSlot? target = null;
            List<string>? bestCandidates = null;

            foreach (CrosswordSlot slot in template.Slots)
            {
                if (assigned.ContainsKey(slot)) continue;

                List<string> candidates = Candidates(template, grid, slot);
                if (candidates.Count == 0) return false; // dead end: backtrack now

                if (bestCandidates == null || candidates.Count < bestCandidates.Count)
                {
                    target = slot;
                    bestCandidates = candidates;
                    if (candidates.Count == 1) break;
                }
            }

            if (target == null || bestCandidates == null) return true;

            random.Shuffle(bestCandidates);

            foreach (string candidate in bestCandidates)
            {
                // A word may fill only one slot per grid, unless the shape is
                // a word square that cannot be solved any other way.
                if (!_allowRepeatedAnswers && assigned.ContainsValue(candidate)) continue;

                char[] restore = Write(template, grid, target, candidate);
                assigned[target] = candidate;

                if (Solve(template, grid, assigned, random, ref steps)) return true;

                assigned.Remove(target);
                Restore(template, grid, target, restore);

                if (steps > MaxSteps) return false;
            }

            return false;
        }

        private List<string> Candidates(CrosswordTemplate template, char[] grid, CrosswordSlot slot)
        {
            var pattern = new char[slot.Length];
            for (int i = 0; i < slot.Length; i++)
            {
                char current = grid[(slot.RowAt(i) * template.Width) + slot.ColumnAt(i)];
                pattern[i] = current == Empty ? Wildcard : current;
            }

            var matches = new List<string>();
            foreach (string word in _lexicon.Trie.MatchPattern(new string(pattern), Wildcard))
            {
                matches.Add(word);
            }

            matches.Sort(StringComparer.Ordinal);
            return matches;
        }

        private static char[] Write(CrosswordTemplate template, char[] grid, CrosswordSlot slot, string word)
        {
            var previous = new char[slot.Length];
            for (int i = 0; i < slot.Length; i++)
            {
                int index = (slot.RowAt(i) * template.Width) + slot.ColumnAt(i);
                previous[i] = grid[index];
                grid[index] = word[i];
            }
            return previous;
        }

        private static void Restore(CrosswordTemplate template, char[] grid, CrosswordSlot slot, char[] previous)
        {
            for (int i = 0; i < slot.Length; i++)
            {
                grid[(slot.RowAt(i) * template.Width) + slot.ColumnAt(i)] = previous[i];
            }
        }

        /// <summary>The grid for a calendar day.</summary>
        public MiniCrosswordPuzzle GenerateDaily(JalaliDate date) =>
            Generate(PuzzleSeed.ForDaily(date, Game), DifficultyCurve.TierForDate(date));

        /// <summary>The n-th endless-mode grid.</summary>
        public MiniCrosswordPuzzle GenerateInfinite(long index, DifficultyTier tier) =>
            Generate(PuzzleSeed.ForInfinite(Game, index), tier);
    }
}

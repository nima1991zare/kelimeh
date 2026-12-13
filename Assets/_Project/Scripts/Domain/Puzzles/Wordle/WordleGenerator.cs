#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Wordle
{
    /// <summary>
    /// Picks the answer word for a board. Candidates are filtered by length and
    /// difficulty once, at construction, so generating a puzzle is a single
    /// indexed pick — cheap enough to run during a scene transition.
    /// </summary>
    public sealed class WordleGenerator : IPuzzleGenerator<WordlePuzzle>
    {
        /// <summary>Board width used by the daily puzzle.</summary>
        public const int DefaultLength = 5;

        /// <summary>Rows on the board.</summary>
        public const int DefaultMaxGuesses = 6;

        private readonly ILexicon _lexicon;
        private readonly DifficultyScorer _scorer;
        private readonly int _length;
        private readonly int _maxGuesses;

        // Answer pools per tier, sorted for a stable order across runs.
        private readonly Dictionary<string, List<LexiconEntry>> _pools =
            new Dictionary<string, List<LexiconEntry>>(StringComparer.Ordinal);

        public WordleGenerator(
            ILexicon lexicon,
            DifficultyScorer scorer,
            int length = DefaultLength,
            int maxGuesses = DefaultMaxGuesses)
        {
            _lexicon = lexicon ?? throw new ArgumentNullException(nameof(lexicon));
            _scorer = scorer ?? throw new ArgumentNullException(nameof(scorer));

            if (length < 3) throw new ArgumentOutOfRangeException(nameof(length), "Boards are at least 3 letters.");
            if (maxGuesses < 1) throw new ArgumentOutOfRangeException(nameof(maxGuesses));

            _length = length;
            _maxGuesses = maxGuesses;

            BuildPools();
        }

        public GameType Game => GameType.Wordle;

        /// <summary>Answer candidates available in <paramref name="tier"/>.</summary>
        public int PoolSize(DifficultyTier tier) => Pool(tier).Count;

        private void BuildPools()
        {
            IReadOnlyList<LexiconEntry> candidates = _lexicon.ByLength(_length);

            foreach (DifficultyTier tier in DifficultyTier.All)
            {
                var pool = new List<LexiconEntry>();
                foreach (LexiconEntry entry in candidates)
                {
                    if (_scorer.Matches(entry, tier)) pool.Add(entry);
                }

                // Ordinal sort keeps pool order independent of the word list's
                // insertion order, so re-ordering the TSV cannot silently
                // change which word a given date resolves to.
                pool.Sort((a, b) => string.CompareOrdinal(a.Normalized, b.Normalized));
                _pools[tier.Name] = pool;
            }
        }

        private List<LexiconEntry> Pool(DifficultyTier tier)
        {
            if (tier == null) throw new ArgumentNullException(nameof(tier));
            return _pools.TryGetValue(tier.Name, out List<LexiconEntry>? pool) ? pool : new List<LexiconEntry>();
        }

        public WordlePuzzle Generate(ulong seed, DifficultyTier tier)
        {
            List<LexiconEntry> pool = Pool(tier);

            if (pool.Count == 0)
            {
                // Degrade difficulty rather than the app: a thin corpus should
                // still produce a playable board for the day.
                foreach (DifficultyTier fallback in DifficultyTier.All)
                {
                    pool = Pool(fallback);
                    if (pool.Count > 0) break;
                }
            }

            if (pool.Count == 0)
            {
                throw new PuzzleGenerationException(
                    "No " + _length + "-letter answers in the lexicon; import a larger corpus.");
            }

            var random = new DeterministicRandom(seed);
            LexiconEntry solution = random.Pick(pool);
            return new WordlePuzzle(solution, _maxGuesses, tier);
        }

        /// <summary>The puzzle for a calendar day, with difficulty from the weekly curve.</summary>
        public WordlePuzzle GenerateDaily(JalaliDate date) =>
            Generate(PuzzleSeed.ForDaily(date, Game), DifficultyCurve.TierForDate(date));

        /// <summary>The n-th endless-mode puzzle for this player.</summary>
        public WordlePuzzle GenerateInfinite(long index, DifficultyTier tier) =>
            Generate(PuzzleSeed.ForInfinite(Game, index), tier);
    }
}

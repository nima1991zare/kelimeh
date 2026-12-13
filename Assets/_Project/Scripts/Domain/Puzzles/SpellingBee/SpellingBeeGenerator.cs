#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.SpellingBee
{
    /// <summary>
    /// Builds hives from the corpus.
    ///
    /// A hive is only interesting if it has at least one pangram, so candidate
    /// letter sets are derived *from* pangrams: every word with exactly seven
    /// distinct letters defines a set, and each of those seven letters in turn
    /// defines a centre. Candidates are precomputed once and cached, because
    /// scanning the corpus per request would stall a scene load.
    /// </summary>
    public sealed class SpellingBeeGenerator : IPuzzleGenerator<SpellingBeePuzzle>
    {
        /// <summary>A hive with fewer answers than this is filtered out when possible.</summary>
        public const int MinimumAnswers = 8;

        /// <summary>One candidate hive: a letter set plus its mandatory centre.</summary>
        private sealed class Candidate
        {
            public Candidate(string sortedLetters, char center, IReadOnlyList<string> words,
                             IReadOnlyList<string> pangrams)
            {
                SortedLetters = sortedLetters;
                Center = center;
                Words = words;
                Pangrams = pangrams;
            }

            public string SortedLetters { get; }
            public char Center { get; }
            public IReadOnlyList<string> Words { get; }
            public IReadOnlyList<string> Pangrams { get; }
        }

        private readonly ILexicon _lexicon;
        private readonly List<Candidate> _candidates = new List<Candidate>();

        public SpellingBeeGenerator(ILexicon lexicon)
        {
            _lexicon = lexicon ?? throw new ArgumentNullException(nameof(lexicon));
            BuildCandidates();
        }

        public GameType Game => GameType.SpellingBee;

        /// <summary>How many distinct hives the corpus supports.</summary>
        public int CandidateCount => _candidates.Count;

        private void BuildCandidates()
        {
            // Distinct seven-letter sets, keyed by their sorted letters so two
            // pangrams over the same letters collapse into one hive.
            var sets = new Dictionary<string, char[]>(StringComparer.Ordinal);

            foreach (LexiconEntry entry in _lexicon.Entries)
            {
                if (entry.Length < SpellingBeePuzzle.MinimumWordLength) continue;

                IReadOnlyCollection<char> distinct = PersianText.DistinctLetters(entry.Normalized);
                if (distinct.Count != SpellingBeePuzzle.LetterCount) continue;

                var letters = new char[SpellingBeePuzzle.LetterCount];
                int index = 0;
                foreach (char c in distinct) letters[index++] = c;
                Array.Sort(letters);

                string key = new string(letters);
                if (!sets.ContainsKey(key)) sets[key] = letters;
            }

            // Deterministic order: the candidate list must not depend on
            // Dictionary enumeration order, which is not contractual.
            var keys = new List<string>(sets.Keys);
            keys.Sort(StringComparer.Ordinal);

            foreach (string key in keys)
            {
                char[] letters = sets[key];

                foreach (char center in letters)
                {
                    IReadOnlyList<string> words =
                        _lexicon.Trie.WordsUsing(letters, center, SpellingBeePuzzle.MinimumWordLength);
                    if (words.Count == 0) continue;

                    var pangrams = new List<string>();
                    foreach (string word in words)
                    {
                        if (PersianText.DistinctLetters(word).Count == SpellingBeePuzzle.LetterCount)
                        {
                            pangrams.Add(word);
                        }
                    }

                    // Without a pangram the hive can never reach ملکه زنبور.
                    if (pangrams.Count == 0) continue;

                    _candidates.Add(new Candidate(key, center, words, pangrams));
                }
            }
        }

        public SpellingBeePuzzle Generate(ulong seed, DifficultyTier tier)
        {
            if (_candidates.Count == 0)
            {
                throw new PuzzleGenerationException(
                    "No seven-distinct-letter words in the lexicon; Spelling Bee needs a larger corpus.");
            }

            // Prefer hives with enough answers to sustain a session, but never
            // fail the day's puzzle over it.
            var rich = new List<Candidate>();
            foreach (Candidate candidate in _candidates)
            {
                if (candidate.Words.Count >= MinimumAnswers) rich.Add(candidate);
            }

            List<Candidate> pool = rich.Count > 0 ? rich : _candidates;

            var random = new DeterministicRandom(seed);
            Candidate chosen = pool[random.Next(pool.Count)];

            var outer = new List<char>(SpellingBeePuzzle.LetterCount - 1);
            foreach (char c in chosen.SortedLetters)
            {
                if (c != chosen.Center) outer.Add(c);
            }

            // The hive is drawn clockwise from this list, so shuffling it gives
            // the player a different-looking board for the same letter set.
            random.Shuffle(outer);

            return new SpellingBeePuzzle(chosen.Center, outer, chosen.Words, chosen.Pangrams, tier);
        }

        /// <summary>The hive for a calendar day.</summary>
        public SpellingBeePuzzle GenerateDaily(JalaliDate date) =>
            Generate(PuzzleSeed.ForDaily(date, Game), DifficultyCurve.TierForDate(date));

        /// <summary>The n-th endless-mode hive.</summary>
        public SpellingBeePuzzle GenerateInfinite(long index, DifficultyTier tier) =>
            Generate(PuzzleSeed.ForInfinite(Game, index), tier);
    }
}

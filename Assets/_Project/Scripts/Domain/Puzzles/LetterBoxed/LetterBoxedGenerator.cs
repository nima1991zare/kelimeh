#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.LetterBoxed
{
    /// <summary>
    /// Builds Letter Boxed squares back-to-front: find a solution first, then
    /// lay out a board that admits it.
    ///
    /// Generating twelve letters and hoping they are solvable does not work —
    /// the overwhelming majority of random squares have no solution at all. So
    /// the generator searches the corpus for a short chain of words whose union
    /// is exactly twelve distinct letters, then asks whether those letters can
    /// be seated three-to-a-side such that no word ever steps twice along the
    /// same side. That second half is graph colouring: letters adjacent inside
    /// a word must land on different sides, and every side holds exactly three.
    /// </summary>
    public sealed class LetterBoxedGenerator : IPuzzleGenerator<LetterBoxedPuzzle>
    {
        /// <summary>Word budget presented to the player.</summary>
        public const int DefaultMaxWords = 5;

        /// <summary>Chains longer than this are not searched.</summary>
        private const int MaxChainLength = 3;

        /// <summary>Cap on stored boards, keeping the precompute bounded.</summary>
        private const int MaxCandidates = 512;

        private sealed class Candidate
        {
            public Candidate(IReadOnlyList<string> chain, IReadOnlyList<IReadOnlyList<char>> sides)
            {
                Chain = chain;
                Sides = sides;
            }

            public IReadOnlyList<string> Chain { get; }
            public IReadOnlyList<IReadOnlyList<char>> Sides { get; }
        }

        private readonly ILexicon _lexicon;
        private readonly int _maxWords;
        private readonly List<Candidate> _candidates = new List<Candidate>();

        public LetterBoxedGenerator(ILexicon lexicon, int maxWords = DefaultMaxWords)
        {
            _lexicon = lexicon ?? throw new ArgumentNullException(nameof(lexicon));
            if (maxWords < 2) throw new ArgumentOutOfRangeException(nameof(maxWords));

            _maxWords = maxWords;
            BuildCandidates();
        }

        public GameType Game => GameType.LetterBoxed;

        /// <summary>How many solvable squares the corpus supports.</summary>
        public int CandidateCount => _candidates.Count;

        private void BuildCandidates()
        {
            // Only words that could contribute: long enough to be legal, and
            // free of repeated adjacent letters, which can never cross a side.
            var usable = new List<string>();
            foreach (LexiconEntry entry in _lexicon.Entries)
            {
                string w = entry.Normalized;
                if (w.Length < LetterBoxedPuzzle.MinimumWordLength) continue;
                if (w.Length > LetterBoxedPuzzle.LetterCount) continue;
                if (HasAdjacentRepeat(w)) continue;
                usable.Add(w);
            }
            usable.Sort(StringComparer.Ordinal);

            // Index by first letter so a chain step is a lookup, not a scan.
            var byFirstLetter = new Dictionary<char, List<string>>();
            foreach (string w in usable)
            {
                if (!byFirstLetter.TryGetValue(w[0], out List<string>? bucket))
                {
                    bucket = new List<string>();
                    byFirstLetter[w[0]] = bucket;
                }
                bucket.Add(w);
            }

            foreach (string first in usable)
            {
                if (_candidates.Count >= MaxCandidates) return;
                var chain = new List<string> { first };
                var letters = new HashSet<char>(first);
                Extend(chain, letters, byFirstLetter);
            }
        }

        private static bool HasAdjacentRepeat(string word)
        {
            for (int i = 1; i < word.Length; i++)
            {
                if (word[i] == word[i - 1]) return true;
            }
            return false;
        }

        private void Extend(List<string> chain, HashSet<char> letters, Dictionary<char, List<string>> byFirstLetter)
        {
            if (_candidates.Count >= MaxCandidates) return;

            if (letters.Count == LetterBoxedPuzzle.LetterCount)
            {
                if (TrySeatLetters(chain, out IReadOnlyList<IReadOnlyList<char>>? sides))
                {
                    _candidates.Add(new Candidate(new List<string>(chain), sides!));
                }
                return;
            }

            if (chain.Count >= MaxChainLength) return;
            if (letters.Count > LetterBoxedPuzzle.LetterCount) return;

            string last = chain[chain.Count - 1];
            if (!byFirstLetter.TryGetValue(last[last.Length - 1], out List<string>? next)) return;

            foreach (string candidate in next)
            {
                if (chain.Contains(candidate)) continue;

                var merged = new HashSet<char>(letters);
                foreach (char c in candidate) merged.Add(c);
                if (merged.Count > LetterBoxedPuzzle.LetterCount) continue;

                chain.Add(candidate);
                Extend(chain, merged, byFirstLetter);
                chain.RemoveAt(chain.Count - 1);

                if (_candidates.Count >= MaxCandidates) return;
            }
        }

        /// <summary>
        /// Seats the chain's twelve letters onto four sides of three so that no
        /// word ever moves between two letters sharing a side. Letters are
        /// visited most-constrained first, so impossible chains fail fast.
        /// </summary>
        private static bool TrySeatLetters(IReadOnlyList<string> chain, out IReadOnlyList<IReadOnlyList<char>>? sides)
        {
            sides = null;

            var letters = new List<char>();
            var adjacency = new Dictionary<char, HashSet<char>>();

            foreach (string word in chain)
            {
                foreach (char c in word)
                {
                    if (!adjacency.ContainsKey(c))
                    {
                        adjacency[c] = new HashSet<char>();
                        letters.Add(c);
                    }
                }

                for (int i = 1; i < word.Length; i++)
                {
                    adjacency[word[i]].Add(word[i - 1]);
                    adjacency[word[i - 1]].Add(word[i]);
                }
            }

            if (letters.Count != LetterBoxedPuzzle.LetterCount) return false;

            // Most-constrained-first, with an ordinal tiebreak so the layout is
            // identical across runs and platforms.
            letters.Sort((a, b) =>
            {
                int byDegree = adjacency[b].Count.CompareTo(adjacency[a].Count);
                return byDegree != 0 ? byDegree : a.CompareTo(b);
            });

            var assignment = new Dictionary<char, int>(LetterBoxedPuzzle.LetterCount);
            var counts = new int[LetterBoxedPuzzle.SideCount];

            if (!Seat(0, letters, adjacency, assignment, counts)) return false;

            var result = new List<IReadOnlyList<char>>(LetterBoxedPuzzle.SideCount);
            for (int side = 0; side < LetterBoxedPuzzle.SideCount; side++)
            {
                var members = new List<char>(LetterBoxedPuzzle.LettersPerSide);
                foreach (char letter in letters)
                {
                    if (assignment[letter] == side) members.Add(letter);
                }
                members.Sort();
                result.Add(members);
            }

            sides = result;
            return true;
        }

        private static bool Seat(
            int index,
            List<char> letters,
            Dictionary<char, HashSet<char>> adjacency,
            Dictionary<char, int> assignment,
            int[] counts)
        {
            if (index == letters.Count) return true;

            char letter = letters[index];

            for (int side = 0; side < LetterBoxedPuzzle.SideCount; side++)
            {
                if (counts[side] >= LetterBoxedPuzzle.LettersPerSide) continue;

                bool conflict = false;
                foreach (char neighbour in adjacency[letter])
                {
                    if (assignment.TryGetValue(neighbour, out int neighbourSide) && neighbourSide == side)
                    {
                        conflict = true;
                        break;
                    }
                }
                if (conflict) continue;

                assignment[letter] = side;
                counts[side]++;

                if (Seat(index + 1, letters, adjacency, assignment, counts)) return true;

                assignment.Remove(letter);
                counts[side]--;
            }

            return false;
        }

        public LetterBoxedPuzzle Generate(ulong seed, DifficultyTier tier)
        {
            if (_candidates.Count == 0)
            {
                throw new PuzzleGenerationException(
                    "No solvable twelve-letter square exists in the lexicon. Letter Boxed needs long, " +
                    "letter-diverse words; run the importer before enabling this game.");
            }

            var random = new DeterministicRandom(seed);
            Candidate chosen = _candidates[random.Next(_candidates.Count)];

            // Rotating the sides changes how the board looks without touching
            // its solution, so one chain can front several days.
            int rotation = random.Next(LetterBoxedPuzzle.SideCount);
            var rotated = new List<IReadOnlyList<char>>(LetterBoxedPuzzle.SideCount);
            for (int i = 0; i < LetterBoxedPuzzle.SideCount; i++)
            {
                rotated.Add(chosen.Sides[(i + rotation) % LetterBoxedPuzzle.SideCount]);
            }

            return new LetterBoxedPuzzle(rotated, chosen.Chain, _maxWords, tier);
        }

        /// <summary>The square for a calendar day.</summary>
        public LetterBoxedPuzzle GenerateDaily(JalaliDate date) =>
            Generate(PuzzleSeed.ForDaily(date, Game), DifficultyCurve.TierForDate(date));

        /// <summary>The n-th endless-mode square.</summary>
        public LetterBoxedPuzzle GenerateInfinite(long index, DifficultyTier tier) =>
            Generate(PuzzleSeed.ForInfinite(Game, index), tier);
    }
}

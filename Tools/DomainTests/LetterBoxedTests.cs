#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles;
using Kelimeh.Domain.Puzzles.LetterBoxed;

namespace Kelimeh.DomainTests
{
    public static class LetterBoxedTests
    {
        /// <summary>
        /// A corpus built to contain a known twelve-letter chain:
        /// خاکستری → یلدا → امشب covers خ ا ک س ت ر ی ل د م ش ب.
        /// This pins the solver's behaviour independently of how large the
        /// shipped word list happens to be.
        /// </summary>
        private static InMemoryLexicon Fixture()
        {
            string[] words =
            {
                "خاکستری", "یلدا", "امشب",
                "کتاب", "مدرسه", "ستاره", "بادام", "شلوار",
            };

            return new InMemoryLexicon(words.Select(w => new LexiconEntry(w, 2)));
        }

        [Test("The solver finds a solvable square in a corpus that contains one")]
        public static void FindsSolvableSquare()
        {
            var generator = new LetterBoxedGenerator(Fixture());
            Check.That(generator.CandidateCount > 0,
                "fixture yields " + generator.CandidateCount + " solvable squares");
        }

        [Test("A square is four sides of three distinct letters")]
        public static void SquareShapeIsCorrect()
        {
            LetterBoxedPuzzle puzzle = new LetterBoxedGenerator(Fixture()).Generate(3UL, DifficultyTier.Medium);

            Check.Equal(4, puzzle.Sides.Count, "four sides");
            foreach (IReadOnlyList<char> side in puzzle.Sides)
            {
                Check.Equal(3, side.Count, "three letters per side");
            }

            Check.Equal(12, puzzle.AllLetters.Count, "twelve letters");
            Check.Equal(12, puzzle.AllLetters.Distinct().Count(), "no letter appears on two sides");
        }

        [Test("The example solution actually solves its own board")]
        public static void ExampleSolutionSolvesTheBoard()
        {
            InMemoryLexicon lexicon = Fixture();
            var generator = new LetterBoxedGenerator(lexicon);

            for (int i = 0; i < 25; i++)
            {
                LetterBoxedPuzzle puzzle = generator.GenerateInfinite(i, DifficultyTier.Medium);
                Check.That(puzzle.IsSolved(puzzle.ExampleSolution, lexicon),
                    "square " + i + " is solved by its own example: " + string.Join(" → ", puzzle.ExampleSolution));
            }
        }

        [Test("Consecutive letters of a legal word are never on one side")]
        public static void WordsMustCrossSides()
        {
            LetterBoxedPuzzle puzzle = new LetterBoxedGenerator(Fixture()).Generate(3UL, DifficultyTier.Medium);

            foreach (string word in puzzle.ExampleSolution)
            {
                Check.That(puzzle.IsLegalWord(word), word + " is legal on its board");

                for (int i = 1; i < word.Length; i++)
                {
                    Check.False(puzzle.SideOf(word[i]) == puzzle.SideOf(word[i - 1]),
                        word + " crosses sides at position " + i);
                }
            }
        }

        [Test("Words using letters off the board are rejected")]
        public static void RejectsOffBoardLetters()
        {
            LetterBoxedPuzzle puzzle = new LetterBoxedGenerator(Fixture()).Generate(3UL, DifficultyTier.Medium);

            var offBoard = new string(PersianAlphabet.Letters.Where(c => puzzle.SideOf(c) < 0).Take(3).ToArray());
            Check.That(offBoard.Length == 3, "the board leaves letters unused");
            Check.False(puzzle.IsLegalWord(offBoard), "a word of off-board letters is illegal");
            Check.False(puzzle.IsLegalWord("اب"), "a two-letter word is too short");
        }

        [Test("A chain that breaks the link rule is not a solution")]
        public static void RejectsBrokenChains()
        {
            InMemoryLexicon lexicon = Fixture();
            LetterBoxedPuzzle puzzle = new LetterBoxedGenerator(lexicon).Generate(3UL, DifficultyTier.Medium);

            Check.False(puzzle.IsSolved(new List<string>(), lexicon), "an empty chain solves nothing");

            if (puzzle.ExampleSolution.Count > 1)
            {
                List<string> reversed = puzzle.ExampleSolution.Reverse().ToList();
                bool stillLinks = reversed[1][0] == reversed[0][reversed[0].Length - 1];
                if (!stillLinks)
                {
                    Check.False(puzzle.IsSolved(reversed, lexicon), "a chain whose links break is rejected");
                }
            }
        }

        [Test("Generation is deterministic for a date")]
        public static void DailySquareIsDeterministic()
        {
            var date = new JalaliDate(1404, 9, 30);
            LetterBoxedPuzzle a = new LetterBoxedGenerator(Fixture()).GenerateDaily(date);
            LetterBoxedPuzzle b = new LetterBoxedGenerator(Fixture()).GenerateDaily(date);

            Check.SequenceEqual(a.AllLetters, b.AllLetters, "same letters in the same seats");
            Check.SequenceEqual(a.ExampleSolution, b.ExampleSolution, "same reference solution");
        }

        [Test("A corpus with no solvable square fails loudly, not silently")]
        public static void ReportsUnsolvableCorpus()
        {
            var tiny = new InMemoryLexicon(new[] { new LexiconEntry("کتاب", 1), new LexiconEntry("مداد", 1) });
            var generator = new LetterBoxedGenerator(tiny);

            Check.Equal(0, generator.CandidateCount, "a tiny corpus supports no squares");
            Check.Throws<PuzzleGenerationException>(
                () => generator.Generate(1UL, DifficultyTier.Easy),
                "generation reports the corpus gap");
        }
    }
}

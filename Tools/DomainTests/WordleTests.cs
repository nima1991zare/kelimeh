#nullable enable
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles;
using Kelimeh.Domain.Puzzles.Wordle;

namespace Kelimeh.DomainTests
{
    public static class WordleTests
    {
        private static WordleGenerator Generator() =>
            new WordleGenerator(TestLexicon.Shared, new DifficultyScorer(TestLexicon.Shared.LetterFrequency));

        private static LetterResult[] Score(string guess, string solution) =>
            WordleEvaluator.Evaluate(guess, solution).Results.ToArray();

        [Test("An exact guess scores all green")]
        public static void ExactGuessIsAllGreen()
        {
            WordleGuessResult result = WordleEvaluator.Evaluate("کتاب", "کتاب");
            Check.That(result.IsWin, "identical guess wins");
            Check.Equal("🟩🟩🟩🟩", result.ToEmojiRow(), "share row is four greens");
        }

        [Test("Misplaced letters score yellow")]
        public static void MisplacedLettersAreYellow()
        {
            // A cyclic shift has no fixed point, so every tile is yellow:
            // ا ب ر  guessed against  ب ر ا.
            Check.SequenceEqual(
                new[] { LetterResult.Present, LetterResult.Present, LetterResult.Present },
                Score("ابر", "برا"),
                "a derangement is all yellow");

            // An anagram that happens to fix a letter keeps that tile green —
            // «برد» and «درب» share ر in the middle.
            Check.SequenceEqual(
                new[] { LetterResult.Present, LetterResult.Correct, LetterResult.Present },
                Score("برد", "درب"),
                "the shared middle letter stays green");
        }

        [Test("A repeated guess letter is not credited twice")]
        public static void RepeatedLetterIsNotDoubleCredited()
        {
            LetterResult[] results = Score("ببر", "ابر");
            Check.Equal(LetterResult.Absent, results[0], "the surplus be is grey");
            Check.Equal(LetterResult.Correct, results[1], "the in-place be is green");
            Check.Equal(LetterResult.Correct, results[2], "re is green");
        }

        [Test("Greens claim their letter before any yellow can")]
        public static void GreenTakesPriorityOverYellow()
        {
            LetterResult[] results = Score("امام", "ماما");
            Check.Equal(4, results.Length, "four tiles");
            Check.Equal(4, results.Count(r => r == LetterResult.Present), "all four are yellow");
        }

        [Test("Guesses are validated against the lexicon")]
        public static void ValidatesGuesses()
        {
            WordlePuzzle puzzle = Generator().Generate(1234UL, DifficultyTier.Easy);
            ILexicon lexicon = TestLexicon.Shared;

            Check.Equal(GuessRejection.WrongLength,
                WordleEvaluator.Validate("کتاب", puzzle, lexicon), "four letters on a five-letter board");
            Check.Equal(GuessRejection.NotInLexicon,
                WordleEvaluator.Validate("ببببب", puzzle, lexicon), "nonsense is rejected");
            Check.Equal(GuessRejection.None,
                WordleEvaluator.Validate("تهران", puzzle, lexicon), "a real five-letter word is accepted");
            Check.Equal(GuessRejection.AlreadyGuessed,
                WordleEvaluator.Validate("تهران", puzzle, lexicon, new[] { "تهران" }), "repeats are rejected");
        }

        [Test("A guess typed with Arabic letters is accepted")]
        public static void AcceptsArabicVariantSpelling()
        {
            WordlePuzzle puzzle = Generator().Generate(99UL, DifficultyTier.Easy);
            Check.Equal(GuessRejection.None,
                WordleEvaluator.Validate("كرمان", puzzle, TestLexicon.Shared),
                "variant spelling still validates");
        }

        [Test("Hard mode forces revealed clues to be reused")]
        public static void HardModeEnforcesClues()
        {
            var history = new List<WordleGuessResult> { WordleEvaluator.Evaluate("تهران", "تبریز") };

            Check.That(WordleEvaluator.ValidateHardMode("کرمان", history) != null,
                "dropping the green first letter is rejected");
            Check.That(WordleEvaluator.ValidateHardMode("تبریز", history) == null,
                "reusing every clue is accepted");
        }

        [Test("The same date always yields the same word")]
        public static void DailyPuzzleIsDeterministic()
        {
            var date = new JalaliDate(1404, 5, 14);
            WordlePuzzle a = Generator().GenerateDaily(date);
            WordlePuzzle b = Generator().GenerateDaily(date);

            Check.Equal(a.Solution.Normalized, b.Solution.Normalized, "same date, same answer");
            Check.Equal(a.SolutionHash, b.SolutionHash, "fingerprints agree");
        }

        [Test("Different dates yield different words")]
        public static void DailyPuzzleVariesByDate()
        {
            WordleGenerator generator = Generator();
            var answers = new HashSet<string>();
            var date = new JalaliDate(1404, 1, 1);

            for (int i = 0; i < 60; i++)
            {
                answers.Add(generator.GenerateDaily(date).Solution.Normalized);
                date = date.AddDays(1);
            }

            Check.That(answers.Count >= 20, "60 days produced " + answers.Count + " distinct answers");
        }

        [Test("Ten years of dailies all generate a valid board")]
        public static void TenYearsOfDailiesAreValid()
        {
            WordleGenerator generator = Generator();
            var date = new JalaliDate(1404, 1, 1);

            for (int i = 0; i < 3650; i++)
            {
                WordlePuzzle puzzle = generator.GenerateDaily(date);
                Check.Equal(WordleGenerator.DefaultLength, puzzle.Length, "board is five wide on " + date);
                Check.That(TestLexicon.Shared.Contains(puzzle.Solution.Normalized),
                    "answer is a real word on " + date);
                date = date.AddDays(1);
            }
        }
    }
}

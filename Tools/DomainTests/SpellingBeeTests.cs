#nullable enable
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles;
using Kelimeh.Domain.Puzzles.SpellingBee;

namespace Kelimeh.DomainTests
{
    public static class SpellingBeeTests
    {
        private static SpellingBeeGenerator Generator() => new SpellingBeeGenerator(TestLexicon.Shared);

        [Test("The corpus supports at least one hive")]
        public static void CorpusSupportsAHive()
        {
            Check.That(Generator().CandidateCount > 0,
                "seed corpus yields " + Generator().CandidateCount + " candidate hives");
        }

        [Test("A hive has seven letters with the centre included once")]
        public static void HiveHasSevenLetters()
        {
            SpellingBeePuzzle hive = Generator().Generate(7UL, DifficultyTier.Medium);

            Check.Equal(6, hive.OuterLetters.Count, "six outer letters");
            Check.Equal(7, hive.AllLetters.Count, "seven letters in total");
            Check.Equal(7, hive.AllLetters.Distinct().Count(), "no letter repeats");
            Check.False(hive.OuterLetters.Contains(hive.CenterLetter), "centre is not also an outer letter");
        }

        [Test("Every answer uses only hive letters and contains the centre")]
        public static void AnswersRespectTheHive()
        {
            SpellingBeePuzzle hive = Generator().Generate(7UL, DifficultyTier.Medium);
            var letters = new HashSet<char>(hive.AllLetters);

            foreach (string word in hive.ValidWords)
            {
                Check.That(word.Length >= SpellingBeePuzzle.MinimumWordLength, word + " is long enough");
                Check.That(PersianText.UsesOnly(word, letters), word + " uses only hive letters");
                Check.That(word.IndexOf(hive.CenterLetter) >= 0, word + " contains the centre letter");
                Check.That(TestLexicon.Shared.Contains(word), word + " is a real word");
            }
        }

        [Test("Every hive has at least one pangram")]
        public static void HiveAlwaysHasAPangram()
        {
            SpellingBeeGenerator generator = Generator();
            for (int i = 0; i < 50; i++)
            {
                SpellingBeePuzzle hive = generator.GenerateInfinite(i, DifficultyTier.Medium);
                Check.That(hive.Pangrams.Count > 0, "hive " + i + " has a pangram");

                foreach (string pangram in hive.Pangrams)
                {
                    Check.That(hive.IsPangram(pangram), pangram + " really uses all seven letters");
                }
            }
        }

        [Test("Scoring follows the four-letter and pangram rules")]
        public static void ScoresWordsCorrectly()
        {
            SpellingBeePuzzle hive = Generator().Generate(7UL, DifficultyTier.Medium);

            foreach (string word in hive.ValidWords)
            {
                int score = hive.ScoreWord(word);
                int expected = word.Length == 4 ? 1 : word.Length;
                if (hive.IsPangram(word)) expected += 7;

                Check.Equal(expected, score, "score for " + word);
            }

            Check.Equal(0, hive.ScoreWord("اب"), "a two-letter word scores nothing");
        }

        [Test("Max score is the sum of every answer")]
        public static void MaxScoreIsTheFullBoard()
        {
            SpellingBeePuzzle hive = Generator().Generate(7UL, DifficultyTier.Medium);
            int sum = hive.ValidWords.Sum(w => hive.ScoreWord(w));
            Check.Equal(sum, hive.MaxScore, "max score equals the whole board");
        }

        [Test("The rank ladder rises monotonically to ملکه زنبور")]
        public static void RankLadderIsMonotonic()
        {
            IReadOnlyList<BeeRank> ladder = BeeRank.Ladder;
            for (int i = 1; i < ladder.Count; i++)
            {
                Check.That(ladder[i].Threshold > ladder[i - 1].Threshold,
                    ladder[i].Name + " is above " + ladder[i - 1].Name);
            }

            Check.Equal("QueenBee", BeeRank.ForScore(100, 100).Name, "a full board is Queen Bee");
            Check.Equal("Beginner", BeeRank.ForScore(0, 100).Name, "an empty board is Beginner");
            Check.Equal("Beginner", BeeRank.ForScore(5, 0).Name, "an empty hive cannot rank up");
        }

        [Test("The same date always yields the same hive")]
        public static void DailyHiveIsDeterministic()
        {
            var date = new JalaliDate(1404, 8, 3);
            SpellingBeePuzzle a = Generator().GenerateDaily(date);
            SpellingBeePuzzle b = Generator().GenerateDaily(date);

            Check.Equal(a.CenterLetter, b.CenterLetter, "same centre letter");
            Check.SequenceEqual(a.ValidWords, b.ValidWords, "same answer list");
        }

        [Test("Ten years of daily hives are all playable")]
        public static void TenYearsOfHivesAreValid()
        {
            SpellingBeeGenerator generator = Generator();
            var date = new JalaliDate(1404, 1, 1);

            for (int i = 0; i < 3650; i++)
            {
                SpellingBeePuzzle hive = generator.GenerateDaily(date);
                Check.That(hive.ValidWords.Count > 0, "hive has answers on " + date);
                Check.That(hive.MaxScore > 0, "hive is scoreable on " + date);
                date = date.AddDays(1);
            }
        }
    }
}

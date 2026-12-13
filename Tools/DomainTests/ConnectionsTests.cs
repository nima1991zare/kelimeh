#nullable enable
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles;
using Kelimeh.Domain.Puzzles.Connections;

namespace Kelimeh.DomainTests
{
    public static class ConnectionsTests
    {
        private static ConnectionsGenerator Generator() =>
            new ConnectionsGenerator(TestLexicon.Shared, new DifficultyScorer(TestLexicon.Shared.LetterFrequency));

        [Test("The corpus has enough tagged categories")]
        public static void CorpusHasEnoughCategories()
        {
            Check.That(Generator().UsableTagCount >= 4,
                Generator().UsableTagCount + " tags have four or more words");
        }

        [Test("A board is four groups of four distinct words")]
        public static void BoardShapeIsCorrect()
        {
            ConnectionsPuzzle board = Generator().Generate(42UL, DifficultyTier.Medium);

            Check.Equal(4, board.Groups.Count, "four groups");
            Check.Equal(16, board.Tiles.Count, "sixteen tiles");
            Check.Equal(16, board.Tiles.Select(t => t.Normalized).Distinct().Count(), "no word appears twice");

            foreach (ConnectionGroup group in board.Groups)
            {
                Check.Equal(4, group.Members.Count, group.Tag + " holds four words");
            }
        }

        [Test("Every tile belongs to exactly one group")]
        public static void TilesPartitionTheGroups()
        {
            ConnectionsPuzzle board = Generator().Generate(42UL, DifficultyTier.Medium);

            var fromGroups = board.Groups.SelectMany(g => g.Members).Select(m => m.Normalized).OrderBy(x => x);
            var fromTiles = board.Tiles.Select(t => t.Normalized).OrderBy(x => x);

            Check.SequenceEqual(fromGroups, fromTiles, "tiles are exactly the group members");
        }

        [Test("No word satisfies two categories on the same board")]
        public static void SolutionIsUnambiguous()
        {
            ConnectionsGenerator generator = Generator();

            for (int i = 0; i < 200; i++)
            {
                ConnectionsPuzzle board = generator.GenerateInfinite(i, DifficultyTier.Medium);
                var tags = new HashSet<string>(board.Groups.Select(g => g.Tag),
                                               System.StringComparer.OrdinalIgnoreCase);

                foreach (ConnectionGroup group in board.Groups)
                {
                    foreach (LexiconEntry member in group.Members)
                    {
                        int matches = member.Tags.Count(t => tags.Contains(t));
                        Check.Equal(1, matches,
                            member.Surface + " fits " + matches + " of the board's categories (board " + i + ")");
                    }
                }
            }
        }

        [Test("Groups are coloured easiest to hardest")]
        public static void ColorsRunEasyToHard()
        {
            ConnectionsPuzzle board = Generator().Generate(42UL, DifficultyTier.Medium);

            for (int i = 0; i < board.Groups.Count; i++)
            {
                Check.Equal((GroupColor)i, board.Groups[i].Color, "group " + i + " has the matching colour");
            }
        }

        [Test("A correct selection resolves to its group")]
        public static void ResolvesCorrectSelection()
        {
            ConnectionsPuzzle board = Generator().Generate(42UL, DifficultyTier.Medium);
            ConnectionGroup expected = board.Groups[0];

            List<string> words = expected.Members.Select(m => m.Surface).ToList();
            ConnectionGroup? resolved = board.Resolve(words);

            Check.That(resolved != null, "a correct set resolves");
            Check.Equal(expected.Tag, resolved!.Tag, "it resolves to the right group");
        }

        [Test("Three-of-four is reported as one away")]
        public static void DetectsOneAway()
        {
            ConnectionsPuzzle board = Generator().Generate(42UL, DifficultyTier.Medium);

            List<string> nearMiss = board.Groups[0].Members.Take(3).Select(m => m.Surface).ToList();
            nearMiss.Add(board.Groups[1].Members[0].Surface);

            Check.That(board.IsOneAway(nearMiss), "three from one group is one away");
            Check.False(board.IsOneAway(board.Groups[0].Members.Select(m => m.Surface).ToList()),
                "a correct set is not one away");
        }

        [Test("Categories reveal a Persian title")]
        public static void GroupsHavePersianTitles()
        {
            ConnectionsPuzzle board = Generator().Generate(42UL, DifficultyTier.Medium);

            foreach (ConnectionGroup group in board.Groups)
            {
                Check.That(group.Title.Length > 0, group.Tag + " has a title");
                Check.False(group.Title == group.Tag, group.Tag + " title is translated, not the raw tag");
            }
        }

        [Test("Ten years of daily boards are all valid")]
        public static void TenYearsOfBoardsAreValid()
        {
            ConnectionsGenerator generator = Generator();
            var date = new JalaliDate(1404, 1, 1);

            for (int i = 0; i < 3650; i++)
            {
                ConnectionsPuzzle board = generator.GenerateDaily(date);
                Check.Equal(16, board.Tiles.Count, "board is complete on " + date);
                date = date.AddDays(1);
            }
        }
    }
}

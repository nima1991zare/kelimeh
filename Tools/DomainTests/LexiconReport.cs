#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;
using Kelimeh.Domain.Puzzles.Connections;
using Kelimeh.Domain.Puzzles.Crossword;
using Kelimeh.Domain.Puzzles.LetterBoxed;
using Kelimeh.Domain.Puzzles.SpellingBee;
using Kelimeh.Domain.Puzzles.Wordle;

namespace Kelimeh.DomainTests
{
    /// <summary>Prints corpus coverage so gaps in the word list are visible.</summary>
    public static class LexiconReport
    {
        public static void Print()
        {
            InMemoryLexicon lexicon = TestLexicon.Shared;
            Console.WriteLine();
            Console.WriteLine("  Lexicon coverage: " + lexicon.Entries.Count + " entries, "
                              + lexicon.Tags.Count + " tags, "
                              + lexicon.LetterFrequency.TotalLetters + " letters");

            Console.Write("    by length: ");
            IEnumerable<string> lengths = lexicon.Entries
                .GroupBy(e => e.Length)
                .OrderBy(g => g.Key)
                .Select(g => g.Key + ":" + g.Count());
            Console.WriteLine(string.Join("  ", lengths));

            Console.Write("    by tag:    ");
            IEnumerable<string> tags = lexicon.Tags
                .Select(t => t + ":" + lexicon.ByTag(t).Count)
                .OrderByDescending(t => int.Parse(t.Split(':')[1]));
            Console.WriteLine(string.Join("  ", tags));

            var scorer = new DifficultyScorer(lexicon.LetterFrequency);
            var wordle = new WordleGenerator(lexicon, scorer);
            Console.WriteLine("    generator readiness on the shipped corpus:");
            Console.WriteLine("      Wordle        answer pool  easy=" + wordle.PoolSize(DifficultyTier.Easy)
                              + " medium=" + wordle.PoolSize(DifficultyTier.Medium)
                              + " hard=" + wordle.PoolSize(DifficultyTier.Hard));
            Console.WriteLine("      SpellingBee   hives        " + new SpellingBeeGenerator(lexicon).CandidateCount);
            Console.WriteLine("      Connections   usable tags  " + new ConnectionsGenerator(lexicon, scorer).UsableTagCount);
            Console.WriteLine("      LetterBoxed   squares      " + new LetterBoxedGenerator(lexicon).CandidateCount);

            string crossword;
            try
            {
                var generator = new MiniCrosswordGenerator(lexicon, new ClueProvider());
                crossword = "fills " + generator.Generate(1UL, DifficultyTier.Easy).Template.Name;
            }
            catch (Kelimeh.Domain.Puzzles.PuzzleGenerationException)
            {
                crossword = "NO TEMPLATE FILLS — corpus too small (see Docs/CORPUS.md)";
            }
            Console.WriteLine("      MiniCrossword              " + crossword);
        }
    }
}

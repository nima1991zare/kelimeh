#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Kelimeh.Domain.Language;

namespace Kelimeh.DomainTests
{
    /// <summary>
    /// Loads the lexicon that actually ships in StreamingAssets, so the tests
    /// fail when the shipped data regresses — not just when the code does.
    /// </summary>
    public static class TestLexicon
    {
        private static InMemoryLexicon? _cached;

        public static InMemoryLexicon Shared => _cached ??= Load();

        private static InMemoryLexicon Load()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Lexicon", "fa-core.tsv");
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Shipped lexicon missing from test output.", path);
            }

            IReadOnlyList<LexiconEntry> entries =
                LexiconParser.Parse(File.ReadAllLines(path), out IReadOnlyList<LexiconParser.ParseError> errors);

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    "Shipped lexicon has malformed rows:" + Environment.NewLine +
                    string.Join(Environment.NewLine, errors));
            }

            return new InMemoryLexicon(entries);
        }
    }
}

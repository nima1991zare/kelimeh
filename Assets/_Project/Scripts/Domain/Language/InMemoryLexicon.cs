#nullable enable
using System;
using System.Collections.Generic;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Indexes a word list once at load and answers every generator query from
    /// memory. Built at boot from StreamingAssets, so gameplay never touches
    /// the file system or the network.
    /// </summary>
    public sealed class InMemoryLexicon : ILexicon
    {
        private readonly List<LexiconEntry> _entries = new List<LexiconEntry>();
        private readonly Dictionary<string, LexiconEntry> _byNormalized =
            new Dictionary<string, LexiconEntry>(StringComparer.Ordinal);
        private readonly Dictionary<int, List<LexiconEntry>> _byLength = new Dictionary<int, List<LexiconEntry>>();
        private readonly Dictionary<string, List<LexiconEntry>> _byTag =
            new Dictionary<string, List<LexiconEntry>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _tags = new List<string>();

        public InMemoryLexicon(IEnumerable<LexiconEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            foreach (LexiconEntry entry in entries)
            {
                // First spelling wins: the curated seed is loaded before any
                // imported corpus, so hand-checked tiers and tags survive.
                if (_byNormalized.ContainsKey(entry.Normalized)) continue;

                _entries.Add(entry);
                _byNormalized.Add(entry.Normalized, entry);
                Trie.Add(entry.Normalized);

                if (!_byLength.TryGetValue(entry.Length, out List<LexiconEntry>? lengthBucket))
                {
                    lengthBucket = new List<LexiconEntry>();
                    _byLength[entry.Length] = lengthBucket;
                }
                lengthBucket.Add(entry);

                foreach (string tag in entry.Tags)
                {
                    if (!_byTag.TryGetValue(tag, out List<LexiconEntry>? tagBucket))
                    {
                        tagBucket = new List<LexiconEntry>();
                        _byTag[tag] = tagBucket;
                        _tags.Add(tag);
                    }
                    tagBucket.Add(entry);
                }
            }

            _tags.Sort(StringComparer.Ordinal);
            LetterFrequency = LetterStatistics.FromLexicon(_entries);
        }

        public IReadOnlyList<LexiconEntry> Entries => _entries;

        public WordTrie Trie { get; } = new WordTrie();

        /// <summary>Corpus letter frequencies, used to score letter rarity.</summary>
        public LetterStatistics LetterFrequency { get; }

        public IReadOnlyList<string> Tags => _tags;

        public bool Contains(string? word) =>
            _byNormalized.ContainsKey(PersianText.NormalizeForPuzzle(word));

        public bool TryGet(string? word, out LexiconEntry? entry) =>
            _byNormalized.TryGetValue(PersianText.NormalizeForPuzzle(word), out entry);

        public IReadOnlyList<LexiconEntry> ByLength(int length) =>
            _byLength.TryGetValue(length, out List<LexiconEntry>? bucket)
                ? bucket
                : (IReadOnlyList<LexiconEntry>)Array.Empty<LexiconEntry>();

        public IReadOnlyList<LexiconEntry> ByTag(string tag) =>
            _byTag.TryGetValue(tag, out List<LexiconEntry>? bucket)
                ? bucket
                : (IReadOnlyList<LexiconEntry>)Array.Empty<LexiconEntry>();
    }
}

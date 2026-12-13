#nullable enable
using System.Collections.Generic;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Read-only word source. Generators depend on this interface only, so the
    /// seed list, an imported corpus and a test double are interchangeable.
    /// </summary>
    public interface ILexicon
    {
        /// <summary>Every entry, in insertion order.</summary>
        IReadOnlyList<LexiconEntry> Entries { get; }

        /// <summary>Prefix tree over the normalized forms.</summary>
        WordTrie Trie { get; }

        /// <summary>True when the word is a valid guess, whatever variant spelling was typed.</summary>
        bool Contains(string? word);

        /// <summary>Looks up an entry by any spelling of the word.</summary>
        bool TryGet(string? word, out LexiconEntry? entry);

        /// <summary>Entries whose normalized form has exactly <paramref name="length"/> letters.</summary>
        IReadOnlyList<LexiconEntry> ByLength(int length);

        /// <summary>Entries carrying <paramref name="tag"/>, case-insensitively.</summary>
        IReadOnlyList<LexiconEntry> ByTag(string tag);

        /// <summary>Every tag present in the lexicon, sorted.</summary>
        IReadOnlyList<string> Tags { get; }
    }
}

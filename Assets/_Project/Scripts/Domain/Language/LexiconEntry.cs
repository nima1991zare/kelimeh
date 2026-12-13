#nullable enable
using System;
using System.Collections.Generic;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// One dictionary word. <see cref="Surface"/> is what the player reads
    /// (ZWNJ and «آ» intact); <see cref="Normalized"/> is what the games
    /// compare against.
    /// </summary>
    public sealed class LexiconEntry
    {
        public LexiconEntry(string surface, int frequencyTier, IReadOnlyList<string>? tags = null)
        {
            if (string.IsNullOrWhiteSpace(surface))
                throw new ArgumentException("Surface form must not be blank.", nameof(surface));
            if (frequencyTier < 1 || frequencyTier > 5)
                throw new ArgumentOutOfRangeException(nameof(frequencyTier), "Frequency tier is 1..5.");

            Surface = PersianText.Normalize(surface, NormalizationOptions.Display);
            Normalized = PersianText.NormalizeForPuzzle(surface);
            FrequencyTier = frequencyTier;
            Tags = tags ?? Array.Empty<string>();

            if (Normalized.Length == 0)
                throw new ArgumentException("Surface form contains no Persian letters.", nameof(surface));
        }

        /// <summary>Display form, with ZWNJ and «آ» preserved.</summary>
        public string Surface { get; }

        /// <summary>Comparison form: canonical letters only.</summary>
        public string Normalized { get; }

        /// <summary>1 = everyday, 5 = rare or literary.</summary>
        public int FrequencyTier { get; }

        /// <summary>Semantic tags driving Connections groups and themed packs.</summary>
        public IReadOnlyList<string> Tags { get; }

        /// <summary>Letter count of the normalized form — the board length.</summary>
        public int Length => Normalized.Length;

        public bool HasTag(string tag)
        {
            for (int i = 0; i < Tags.Count; i++)
            {
                if (string.Equals(Tags[i], tag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public override string ToString() => Surface + " (t" + FrequencyTier + ")";
    }
}

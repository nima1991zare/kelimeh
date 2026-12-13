#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Connections
{
    /// <summary>
    /// Group difficulty, shown as the familiar four colours. Yellow is the
    /// group players spot first; purple hides the wordplay.
    /// </summary>
    public enum GroupColor
    {
        Yellow = 0,
        Green = 1,
        Blue = 2,
        Purple = 3,
    }

    /// <summary>One of the four categories on a board.</summary>
    public sealed class ConnectionGroup
    {
        /// <summary>Words per group — always four.</summary>
        public const int Size = 4;

        public ConnectionGroup(string tag, string title, GroupColor color, IReadOnlyList<LexiconEntry> members)
        {
            if (members == null) throw new ArgumentNullException(nameof(members));
            if (members.Count != Size)
            {
                throw new ArgumentException("A Connections group holds exactly four words.", nameof(members));
            }

            Tag = tag;
            Title = title;
            Color = color;
            Members = members;
        }

        /// <summary>The lexicon tag this group was drawn from.</summary>
        public string Tag { get; }

        /// <summary>The Persian category label revealed on a correct guess.</summary>
        public string Title { get; }

        public GroupColor Color { get; }

        public IReadOnlyList<LexiconEntry> Members { get; }

        /// <summary>True when <paramref name="words"/> is exactly this group.</summary>
        public bool Matches(IReadOnlyList<string> words)
        {
            if (words == null || words.Count != Size) return false;

            var remaining = new List<string>(Size);
            for (int i = 0; i < Members.Count; i++) remaining.Add(Members[i].Normalized);

            foreach (string word in words)
            {
                string normalized = PersianText.NormalizeForPuzzle(word);
                if (!remaining.Remove(normalized)) return false;
            }
            return remaining.Count == 0;
        }
    }

    /// <summary>A generated 4x4 board.</summary>
    public sealed class ConnectionsPuzzle
    {
        /// <summary>Groups on a board.</summary>
        public const int GroupCount = 4;

        /// <summary>Tiles on a board.</summary>
        public const int TileCount = GroupCount * ConnectionGroup.Size;

        /// <summary>Wrong guesses allowed before the board is lost.</summary>
        public const int MaxMistakes = 4;

        public ConnectionsPuzzle(IReadOnlyList<ConnectionGroup> groups, IReadOnlyList<LexiconEntry> shuffledTiles,
                                 DifficultyTier tier)
        {
            if (groups == null) throw new ArgumentNullException(nameof(groups));
            if (groups.Count != GroupCount)
            {
                throw new ArgumentException("A board has exactly four groups.", nameof(groups));
            }
            if (shuffledTiles == null) throw new ArgumentNullException(nameof(shuffledTiles));
            if (shuffledTiles.Count != TileCount)
            {
                throw new ArgumentException("A board has exactly sixteen tiles.", nameof(shuffledTiles));
            }

            Groups = groups;
            Tiles = shuffledTiles;
            Tier = tier ?? throw new ArgumentNullException(nameof(tier));
        }

        /// <summary>The four categories, easiest (yellow) first.</summary>
        public IReadOnlyList<ConnectionGroup> Groups { get; }

        /// <summary>The sixteen tiles in board order.</summary>
        public IReadOnlyList<LexiconEntry> Tiles { get; }

        public DifficultyTier Tier { get; }

        /// <summary>The group <paramref name="words"/> forms, or null if they do not form one.</summary>
        public ConnectionGroup? Resolve(IReadOnlyList<string> words)
        {
            for (int i = 0; i < Groups.Count; i++)
            {
                if (Groups[i].Matches(words)) return Groups[i];
            }
            return null;
        }

        /// <summary>
        /// True when a wrong selection holds three words from one group — the
        /// "one away" state that earns the near-miss shake.
        /// </summary>
        public bool IsOneAway(IReadOnlyList<string> words)
        {
            if (words == null || words.Count != ConnectionGroup.Size) return false;
            if (Resolve(words) != null) return false;

            foreach (ConnectionGroup group in Groups)
            {
                int shared = 0;
                foreach (string word in words)
                {
                    string normalized = PersianText.NormalizeForPuzzle(word);
                    foreach (LexiconEntry member in group.Members)
                    {
                        if (string.Equals(member.Normalized, normalized, StringComparison.Ordinal))
                        {
                            shared++;
                            break;
                        }
                    }
                }
                if (shared == ConnectionGroup.Size - 1) return true;
            }
            return false;
        }
    }
}

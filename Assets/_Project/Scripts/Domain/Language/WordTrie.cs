#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Prefix tree over normalized Persian words. Backs the three lookups the
    /// games perform constantly: exact membership (Wordle guesses), prefix
    /// probing (Letter Boxed path search) and pattern fill (Mini Crossword).
    /// </summary>
    public sealed class WordTrie
    {
        private sealed class Node
        {
            public readonly Dictionary<char, Node> Children = new Dictionary<char, Node>();
            public bool IsWord;
        }

        private readonly Node _root = new Node();

        /// <summary>Number of distinct words stored.</summary>
        public int Count { get; private set; }

        /// <summary>
        /// Adds a word, normalizing it first. Blank input and duplicates are
        /// ignored. Returns true when the word was newly added.
        /// </summary>
        public bool Add(string? word)
        {
            string w = PersianText.NormalizeForPuzzle(word);
            if (w.Length == 0) return false;

            Node node = _root;
            foreach (char c in w)
            {
                if (!node.Children.TryGetValue(c, out Node? next))
                {
                    next = new Node();
                    node.Children[c] = next;
                }
                node = next;
            }

            if (node.IsWord) return false;
            node.IsWord = true;
            Count++;
            return true;
        }

        /// <summary>True when the normalized form of <paramref name="word"/> is stored.</summary>
        public bool Contains(string? word)
        {
            Node? node = Descend(PersianText.NormalizeForPuzzle(word));
            return node != null && node.IsWord;
        }

        /// <summary>
        /// True when any stored word begins with <paramref name="prefix"/>. The
        /// empty prefix is true whenever the trie is non-empty.
        /// </summary>
        public bool HasPrefix(string? prefix) => Descend(PersianText.NormalizeForPuzzle(prefix)) != null;

        private Node? Descend(string word)
        {
            Node node = _root;
            foreach (char c in word)
            {
                if (!node.Children.TryGetValue(c, out Node? next)) return null;
                node = next;
            }
            return node;
        }

        /// <summary>
        /// Every word matching a fixed-length pattern where
        /// <paramref name="wildcard"/> stands for an unknown letter — the
        /// crossword generator's fill primitive. Results are yielded lazily so
        /// a backtracking search can stop at the first viable candidate.
        /// </summary>
        public IEnumerable<string> MatchPattern(string pattern, char wildcard = '?')
        {
            if (string.IsNullOrEmpty(pattern)) yield break;

            var buffer = new char[pattern.Length];
            foreach (string word in MatchFrom(_root, pattern, 0, buffer, wildcard))
            {
                yield return word;
            }
        }

        private static IEnumerable<string> MatchFrom(Node node, string pattern, int index, char[] buffer, char wildcard)
        {
            if (index == pattern.Length)
            {
                if (node.IsWord) yield return new string(buffer);
                yield break;
            }

            char expected = pattern[index];
            if (expected == wildcard)
            {
                foreach (KeyValuePair<char, Node> child in node.Children)
                {
                    buffer[index] = child.Key;
                    foreach (string word in MatchFrom(child.Value, pattern, index + 1, buffer, wildcard))
                    {
                        yield return word;
                    }
                }
            }
            else if (node.Children.TryGetValue(expected, out Node? next))
            {
                buffer[index] = expected;
                foreach (string word in MatchFrom(next, pattern, index + 1, buffer, wildcard))
                {
                    yield return word;
                }
            }
        }

        /// <summary>
        /// Every stored word of at least <paramref name="minLength"/> letters
        /// built only from <paramref name="allowed"/> and containing
        /// <paramref name="required"/> — exactly the Spelling Bee answer set.
        /// Pass '\0' for <paramref name="required"/> to drop that constraint.
        /// </summary>
        public IReadOnlyList<string> WordsUsing(IReadOnlyCollection<char> allowed, char required, int minLength)
        {
            var results = new List<string>();
            var allowedSet = new HashSet<char>(allowed);
            Collect(_root, new StringBuilder(), allowedSet, required, minLength, results);
            results.Sort(StringComparer.Ordinal);
            return results;
        }

        private static void Collect(Node node, StringBuilder prefix, HashSet<char> allowed,
                                    char required, int minLength, List<string> results)
        {
            if (node.IsWord && prefix.Length >= minLength)
            {
                if (required == '\0' || ContainsChar(prefix, required))
                {
                    results.Add(prefix.ToString());
                }
            }

            foreach (KeyValuePair<char, Node> child in node.Children)
            {
                if (!allowed.Contains(child.Key)) continue;
                prefix.Append(child.Key);
                Collect(child.Value, prefix, allowed, required, minLength, results);
                prefix.Length--;
            }
        }

        private static bool ContainsChar(StringBuilder sb, char c)
        {
            for (int i = 0; i < sb.Length; i++)
            {
                if (sb[i] == c) return true;
            }
            return false;
        }
    }
}

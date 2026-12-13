#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Parses the tab-separated lexicon format shipped in StreamingAssets:
    /// <c>surface TAB frequencyTier TAB comma,separated,tags</c>.
    /// Kept free of file I/O so the format is testable off-device; the
    /// infrastructure layer supplies the lines.
    /// </summary>
    public static class LexiconParser
    {
        /// <summary>A line that could not be parsed, reported rather than thrown.</summary>
        public sealed class ParseError
        {
            public ParseError(int lineNumber, string line, string reason)
            {
                LineNumber = lineNumber;
                Line = line;
                Reason = reason;
            }

            public int LineNumber { get; }
            public string Line { get; }
            public string Reason { get; }

            public override string ToString() =>
                "line " + LineNumber.ToString(CultureInfo.InvariantCulture) + ": " + Reason + " — " + Line;
        }

        /// <summary>
        /// Parses <paramref name="lines"/>, skipping blanks and '#' comments.
        /// Malformed rows are collected into <paramref name="errors"/> instead
        /// of aborting the load, so one bad row cannot brick the app at boot.
        /// </summary>
        public static IReadOnlyList<LexiconEntry> Parse(IEnumerable<string> lines, out IReadOnlyList<ParseError> errors)
        {
            if (lines == null) throw new ArgumentNullException(nameof(lines));

            var entries = new List<LexiconEntry>();
            var problems = new List<ParseError>();
            int lineNumber = 0;

            foreach (string raw in lines)
            {
                lineNumber++;
                string line = raw?.Trim() ?? string.Empty;
                if (line.Length == 0 || line[0] == '#') continue;

                string[] parts = line.Split('\t');
                if (parts.Length < 2)
                {
                    problems.Add(new ParseError(lineNumber, line, "expected at least surface and tier, tab separated"));
                    continue;
                }

                if (!int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tier))
                {
                    problems.Add(new ParseError(lineNumber, line, "frequency tier is not an integer"));
                    continue;
                }

                IReadOnlyList<string> tags = parts.Length >= 3
                    ? SplitTags(parts[2])
                    : Array.Empty<string>();

                try
                {
                    entries.Add(new LexiconEntry(parts[0].Trim(), tier, tags));
                }
                catch (ArgumentException ex)
                {
                    problems.Add(new ParseError(lineNumber, line, ex.Message));
                }
            }

            errors = problems;
            return entries;
        }

        private static IReadOnlyList<string> SplitTags(string field)
        {
            string[] split = field.Split(',');
            var tags = new List<string>(split.Length);
            foreach (string tag in split)
            {
                string trimmed = tag.Trim();
                if (trimmed.Length > 0) tags.Add(trimmed);
            }
            return tags;
        }
    }
}

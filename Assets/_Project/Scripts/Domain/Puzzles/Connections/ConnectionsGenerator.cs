#nullable enable
using System;
using System.Collections.Generic;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles.Connections
{
    /// <summary>
    /// Assembles 4x4 boards from tagged categories.
    ///
    /// The hard requirement is that the solution be *unique*. If «انار» is
    /// tagged both FRUIT and FOOD, a board carrying both categories has two
    /// defensible answers and the player is punished for being right. So a word
    /// is only eligible for a group when it carries none of the other three
    /// chosen tags — checked before the board is accepted, not after.
    /// </summary>
    public sealed class ConnectionsGenerator : IPuzzleGenerator<ConnectionsPuzzle>
    {
        /// <summary>Attempts before the generator gives up on a seed.</summary>
        private const int MaxAttempts = 200;

        /// <summary>Persian titles for the lexicon tags, shown on reveal.</summary>
        private static readonly Dictionary<string, string> TagTitles =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "CITY", "شهرهای ایران" },
                { "POET", "شاعران" },
                { "MONTH", "ماه‌های سال" },
                { "ANIMAL", "جانوران" },
                { "BIRD", "پرندگان" },
                { "FOOD", "خوراکی‌ها" },
                { "FRUIT", "میوه‌ها" },
                { "DRINK", "نوشیدنی‌ها" },
                { "COLOR", "رنگ‌ها" },
                { "BODY", "اندام‌های بدن" },
                { "NATURE", "طبیعت" },
                { "SEASON", "فصل‌ها" },
                { "SCIENCE", "دانش‌ها" },
                { "OBJECT", "اشیا" },
                { "CLOTHING", "پوشاک" },
                { "PLACE", "مکان‌ها" },
                { "TIME", "زمان" },
                { "EMOTION", "احساس‌ها" },
                { "MUSIC", "ساز و آواز" },
                { "SPORT", "ورزش‌ها" },
                { "FAMILY", "خویشاوندان" },
                { "JOB", "پیشه‌ها" },
                { "ADJ", "صفت‌ها" },
                { "COMMON", "واژگان روزمره" },
            };

        private readonly ILexicon _lexicon;
        private readonly DifficultyScorer _scorer;
        private readonly List<string> _usableTags = new List<string>();

        public ConnectionsGenerator(ILexicon lexicon, DifficultyScorer scorer)
        {
            _lexicon = lexicon ?? throw new ArgumentNullException(nameof(lexicon));
            _scorer = scorer ?? throw new ArgumentNullException(nameof(scorer));

            foreach (string tag in _lexicon.Tags)
            {
                if (_lexicon.ByTag(tag).Count >= ConnectionGroup.Size) _usableTags.Add(tag);
            }
            _usableTags.Sort(StringComparer.Ordinal);
        }

        public GameType Game => GameType.Connections;

        /// <summary>Tags with enough words to form a group.</summary>
        public int UsableTagCount => _usableTags.Count;

        public ConnectionsPuzzle Generate(ulong seed, DifficultyTier tier)
        {
            if (_usableTags.Count < ConnectionsPuzzle.GroupCount)
            {
                throw new PuzzleGenerationException(
                    "Only " + _usableTags.Count + " tags have four or more words; a board needs four.");
            }

            var random = new DeterministicRandom(seed);

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var tags = new List<string>(_usableTags);
                random.Shuffle(tags);
                tags = tags.GetRange(0, ConnectionsPuzzle.GroupCount);

                if (TryBuildBoard(tags, random, tier, out ConnectionsPuzzle? puzzle)) return puzzle!;
            }

            throw new PuzzleGenerationException(
                "Could not assemble an unambiguous board after " + MaxAttempts +
                " attempts; the corpus needs more words per category.");
        }

        private bool TryBuildBoard(
            List<string> tags, DeterministicRandom random, DifficultyTier tier, out ConnectionsPuzzle? puzzle)
        {
            puzzle = null;
            var chosen = new HashSet<string>(tags, StringComparer.OrdinalIgnoreCase);
            var groups = new List<ConnectionGroup>(ConnectionsPuzzle.GroupCount);
            var used = new HashSet<string>(StringComparer.Ordinal);

            foreach (string tag in tags)
            {
                var eligible = new List<LexiconEntry>();

                foreach (LexiconEntry entry in _lexicon.ByTag(tag))
                {
                    // Reject a word already placed, and any word that would also
                    // satisfy one of the other three categories on this board.
                    if (used.Contains(entry.Normalized)) continue;
                    if (BelongsToAnotherChosenTag(entry, tag, chosen)) continue;

                    eligible.Add(entry);
                }

                if (eligible.Count < ConnectionGroup.Size) return false;

                eligible.Sort((a, b) => string.CompareOrdinal(a.Normalized, b.Normalized));
                random.Shuffle(eligible);

                var members = eligible.GetRange(0, ConnectionGroup.Size);
                foreach (LexiconEntry member in members) used.Add(member.Normalized);

                groups.Add(new ConnectionGroup(tag, TitleFor(tag), GroupColor.Yellow, members));
            }

            // Colour by measured difficulty: the easiest category becomes
            // yellow, the hardest purple, so the ramp is earned rather than
            // assigned by whichever tag happened to be drawn first.
            groups.Sort((a, b) => AverageDifficulty(a).CompareTo(AverageDifficulty(b)));

            var coloured = new List<ConnectionGroup>(ConnectionsPuzzle.GroupCount);
            for (int i = 0; i < groups.Count; i++)
            {
                coloured.Add(new ConnectionGroup(groups[i].Tag, groups[i].Title, (GroupColor)i, groups[i].Members));
            }

            var tiles = new List<LexiconEntry>(ConnectionsPuzzle.TileCount);
            foreach (ConnectionGroup group in coloured) tiles.AddRange(group.Members);
            random.Shuffle(tiles);

            puzzle = new ConnectionsPuzzle(coloured, tiles, tier);
            return true;
        }

        private static bool BelongsToAnotherChosenTag(LexiconEntry entry, string ownTag, HashSet<string> chosen)
        {
            foreach (string tag in entry.Tags)
            {
                if (string.Equals(tag, ownTag, StringComparison.OrdinalIgnoreCase)) continue;
                if (chosen.Contains(tag)) return true;
            }
            return false;
        }

        private double AverageDifficulty(ConnectionGroup group)
        {
            double sum = 0.0;
            foreach (LexiconEntry member in group.Members) sum += _scorer.Score(member);
            return sum / group.Members.Count;
        }

        private static string TitleFor(string tag) =>
            TagTitles.TryGetValue(tag, out string? title) ? title : tag;

        /// <summary>The board for a calendar day.</summary>
        public ConnectionsPuzzle GenerateDaily(JalaliDate date) =>
            Generate(PuzzleSeed.ForDaily(date, Game), DifficultyCurve.TierForDate(date));

        /// <summary>The n-th endless-mode board.</summary>
        public ConnectionsPuzzle GenerateInfinite(long index, DifficultyTier tier) =>
            Generate(PuzzleSeed.ForInfinite(Game, index), tier);
    }
}

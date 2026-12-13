#nullable enable
using System.Collections.Generic;
using System.Linq;
using Kelimeh.Domain.Language;

namespace Kelimeh.DomainTests
{
    public static class PersianTextTests
    {
        [Test("Arabic kaf and yeh fold to their Persian forms")]
        public static void FoldsArabicVariants()
        {
            // U+0643 ARABIC KAF + U+064A ARABIC YEH, as produced by most
            // Arabic keyboards and pasted constantly by Persian users.
            Check.Equal("کتاب", PersianText.NormalizeForPuzzle("كتاب"), "Arabic kaf must fold");
            Check.Equal("ایران", PersianText.NormalizeForPuzzle("ايران"), "Arabic yeh must fold");
            Check.That(PersianText.AreEquivalent("كتاب", "کتاب"), "both spellings are one word");
        }

        [Test("Diacritics and tatweel are stripped")]
        public static void StripsDiacritics()
        {
            Check.Equal("کتاب", PersianText.NormalizeForPuzzle("کِتاب"), "kasra must be stripped");
            Check.Equal("سلام", PersianText.NormalizeForPuzzle("سـلام"), "tatweel must be stripped");
        }

        [Test("ZWNJ is removed for puzzles but preserved for display")]
        public static void HandlesZwnj()
        {
            const string withZwnj = "می‌رود";
            Check.Equal("میرود", PersianText.NormalizeForPuzzle(withZwnj), "puzzle form drops ZWNJ");

            string display = PersianText.Normalize(withZwnj, NormalizationOptions.Display);
            Check.That(display.IndexOf(PersianAlphabet.Zwnj) >= 0, "display form keeps ZWNJ");
        }

        [Test("ZWNJ splits a compound into its orthographic parts")]
        public static void SplitsZwnj()
        {
            Check.SequenceEqual(new[] { "می", "رود" }, PersianText.SplitZwnj("می‌رود"), "compound splits in two");
            Check.SequenceEqual(new[] { "کتاب" }, PersianText.SplitZwnj("کتاب"), "plain word yields one part");
        }

        [Test("Alef madda folds to plain alef so a board shows one glyph")]
        public static void FoldsAlefMadda()
        {
            Check.Equal("اب", PersianText.NormalizeForPuzzle("آب"), "madda folds for puzzles");
            Check.Equal("آب", PersianText.Normalize("آب", NormalizationOptions.Display), "display keeps madda");
        }

        [Test("Teh marbuta and hamza carriers fold")]
        public static void FoldsHamzaCarriers()
        {
            Check.Equal("مساله", PersianText.NormalizeForPuzzle("مسأله"), "hamza над alef folds to alef");
            Check.Equal("مسیول", PersianText.NormalizeForPuzzle("مسئول"), "yeh with hamza folds to yeh");
        }

        [Test("Non-letters are dropped from puzzle form")]
        public static void DropsNonLetters()
        {
            Check.Equal("سلامدنیا", PersianText.NormalizeForPuzzle("سلام، دنیا!"), "punctuation and space drop");
            Check.Equal(string.Empty, PersianText.NormalizeForPuzzle("   "), "blank input yields empty");
            Check.Equal(string.Empty, PersianText.NormalizeForPuzzle(null), "null input yields empty");
        }

        [Test("Letter counts and distinct letters describe a word")]
        public static void CountsLetters()
        {
            IReadOnlyDictionary<char, int> counts = PersianText.LetterCounts("ببر");
            Check.Equal(2, counts['ب'], "be appears twice");
            Check.Equal(1, counts['ر'], "re appears once");
            Check.Equal(2, PersianText.DistinctLetters("ببر").Count, "two distinct letters");
        }

        [Test("UsesOnly enforces the Spelling Bee letter set")]
        public static void ChecksAllowedLetters()
        {
            var allowed = new HashSet<char>("کتابمرد");
            Check.That(PersianText.UsesOnly("کتاب", allowed), "word inside the set is allowed");
            Check.False(PersianText.UsesOnly("سلام", allowed), "word using an outside letter is rejected");
            Check.False(PersianText.UsesOnly(string.Empty, allowed), "empty word is never valid");
        }

        [Test("Digits render in Persian numerals")]
        public static void RendersPersianDigits()
        {
            Check.Equal("۱۴۰۴", PersianText.ToPersianDigits(1404), "year renders in Persian digits");
            Check.Equal("۰", PersianText.ToPersianDigits(0), "zero renders");
        }

        [Test("The alphabet holds exactly 32 canonical letters")]
        public static void AlphabetIsComplete()
        {
            Check.Equal(32, PersianAlphabet.Letters.Count, "Persian has 32 letters");
            Check.Equal(32, PersianAlphabet.Letters.Distinct().Count(), "no duplicate letters");
            Check.That(PersianAlphabet.IsLetter('گ'), "gaf is a Persian letter");
            Check.False(PersianAlphabet.IsLetter('آ'), "madda is folded, never canonical");
            Check.False(PersianAlphabet.IsLetter('ك'), "Arabic kaf is never canonical");
        }
    }
}

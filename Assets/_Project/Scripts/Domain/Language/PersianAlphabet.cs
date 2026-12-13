#nullable enable
using System;
using System.Collections.Generic;

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// The canonical Persian letter inventory and the Unicode code points the
    /// normalizer folds away. Every game board, keyboard and generator draws
    /// its letters from <see cref="Letters"/>, so a character that is not
    /// listed here can never reach the presentation layer.
    /// </summary>
    public static class PersianAlphabet
    {
        // Canonical (post-normalization) Persian consonant/vowel inventory.
        // Deliberately excludes ARABIC LETTER ALEF WITH MADDA ABOVE: puzzles
        // fold it to plain alef so that boards never contain two glyphs the
        // player perceives as the same letter.
        private const string LetterSource = "ابپتثجچحخ" + // ا ب پ ت ث ج چ ح خ
                                            "دذرزژسش" +             // د ذ ر ز ژ س ش
                                            "صضطظعغ" +                   // ص ض ط ظ ع غ
                                            "فقکگلمن" +             // ف ق ک گ ل م ن
                                            "وهی";                                      // و ه ی

        /// <summary>The 32 canonical Persian letters, in alphabetical order.</summary>
        public static readonly IReadOnlyList<char> Letters = LetterSource.ToCharArray();

        /// <summary>ZERO WIDTH NON-JOINER — a word-internal separator, not a letter.</summary>
        public const char Zwnj = '‌';

        /// <summary>ARABIC TATWEEL, a purely cosmetic elongation glyph.</summary>
        public const char Tatweel = 'ـ';

        public const char Alef = 'ا';       // ا
        public const char AlefMadda = 'آ';  // آ
        public const char Heh = 'ه';        // ه
        public const char FarsiYeh = 'ی';   // ی
        public const char Keheh = 'ک';      // ک
        public const char Waw = 'و';        // و

        private static readonly HashSet<char> LetterSet = new HashSet<char>(LetterSource);

        /// <summary>True when <paramref name="c"/> is a canonical Persian letter.</summary>
        public static bool IsLetter(char c) => LetterSet.Contains(c);

        /// <summary>
        /// Harakat (fatha, kasra, damma, tanwin, shadda, sukun) plus the
        /// superscript alef. These carry pronunciation, never orthography, and
        /// are stripped before any letter comparison.
        /// </summary>
        public static bool IsDiacritic(char c) =>
            (c >= 'ً' && c <= 'ْ') || c == 'ٰ' || c == 'ٓ' || c == 'ٔ' || c == 'ٕ';

        /// <summary>
        /// Maps every Arabic-script variant Persian typists produce onto its
        /// canonical Persian form. Returns '\0' for characters that must be
        /// dropped entirely.
        /// </summary>
        public static char FoldVariant(char c)
        {
            switch (c)
            {
                case 'ك': return Keheh;    // ARABIC KAF  ك -> ک
                case 'ي': return FarsiYeh; // ARABIC YEH  ي -> ی
                case 'ى': return FarsiYeh; // ALEF MAKSURA ى -> ی
                case 'ے': return FarsiYeh; // YEH BARREE  ے -> ی
                case 'ة': return Heh;      // TEH MARBUTA ة -> ه
                case 'ۀ': return Heh;      // HEH WITH YEH ABOVE ۀ -> ه
                case 'أ': return Alef;     // ALEF WITH HAMZA ABOVE أ -> ا
                case 'إ': return Alef;     // ALEF WITH HAMZA BELOW إ -> ا
                case 'ٱ': return Alef;     // ALEF WASLA ٱ -> ا
                case 'ؤ': return Waw;      // WAW WITH HAMZA ؤ -> و
                case 'ئ': return FarsiYeh; // YEH WITH HAMZA ئ -> ی
                case 'ء': return '\0';     // bare HAMZA ء -> dropped
                default: return c;
            }
        }

        /// <summary>
        /// Converts Persian (U+06F0..U+06F9) and Arabic-Indic (U+0660..U+0669)
        /// digits to ASCII. Returns '\0' when the character is not a digit.
        /// </summary>
        public static char FoldDigit(char c)
        {
            if (c >= '۰' && c <= '۹') return (char)('0' + (c - '۰'));
            if (c >= '٠' && c <= '٩') return (char)('0' + (c - '٠'));
            return '\0';
        }
    }
}

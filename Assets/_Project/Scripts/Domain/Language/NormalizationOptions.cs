#nullable enable

namespace Kelimeh.Domain.Language
{
    /// <summary>
    /// Controls how aggressively <see cref="PersianText.Normalize"/> folds a
    /// string. Puzzle logic and on-screen display need different answers: a
    /// board must never show two glyphs the player reads as one letter, while
    /// a clue must keep the ZWNJ that separates «می‌رود» into its parts.
    /// </summary>
    public sealed class NormalizationOptions
    {
        /// <summary>Fold Arabic kaf/yeh/teh-marbuta and hamza carriers.</summary>
        public bool FoldArabicVariants { get; init; } = true;

        /// <summary>Remove harakat and the superscript alef.</summary>
        public bool StripDiacritics { get; init; } = true;

        /// <summary>Remove the cosmetic tatweel elongation glyph.</summary>
        public bool StripTatweel { get; init; } = true;

        /// <summary>Remove ZWNJ rather than preserving word-internal breaks.</summary>
        public bool RemoveZwnj { get; init; } = true;

        /// <summary>Fold «آ» to «ا» so a board never carries both forms.</summary>
        public bool FoldAlefMadda { get; init; } = true;

        /// <summary>Convert Persian and Arabic-Indic digits to ASCII.</summary>
        public bool NormalizeDigits { get; init; } = true;

        /// <summary>Drop every character that is not a canonical Persian letter.</summary>
        public bool LettersOnly { get; init; } = true;

        /// <summary>Strict folding used by every generator and validator.</summary>
        public static NormalizationOptions Puzzle { get; } = new NormalizationOptions();

        /// <summary>
        /// Cleans up typist variance but keeps the text readable: ZWNJ, «آ»,
        /// spaces and punctuation all survive.
        /// </summary>
        public static NormalizationOptions Display { get; } = new NormalizationOptions
        {
            RemoveZwnj = false,
            FoldAlefMadda = false,
            LettersOnly = false,
        };
    }
}

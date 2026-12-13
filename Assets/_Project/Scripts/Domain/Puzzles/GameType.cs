#nullable enable

namespace Kelimeh.Domain.Puzzles
{
    /// <summary>The five games in the suite. Persisted by name, never by ordinal.</summary>
    public enum GameType
    {
        Wordle = 0,
        Connections = 1,
        SpellingBee = 2,
        LetterBoxed = 3,
        MiniCrossword = 4,
    }
}

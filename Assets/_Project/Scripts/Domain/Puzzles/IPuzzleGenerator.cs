#nullable enable
using System;
using Kelimeh.Domain.Language;

namespace Kelimeh.Domain.Puzzles
{
    /// <summary>
    /// Builds a puzzle from a seed. Implementations must be pure: the same
    /// seed and tier always yield an identical puzzle, on every device, in
    /// every runtime. That property is what lets the suite ship without a
    /// puzzle server.
    /// </summary>
    public interface IPuzzleGenerator<out TPuzzle>
    {
        /// <summary>Which game this generator feeds.</summary>
        GameType Game { get; }

        /// <summary>
        /// Generates a puzzle. Throws <see cref="PuzzleGenerationException"/>
        /// when the lexicon cannot satisfy the request.
        /// </summary>
        TPuzzle Generate(ulong seed, DifficultyTier tier);
    }

    /// <summary>
    /// Raised when no valid puzzle exists for the requested seed and tier —
    /// almost always a corpus gap rather than a logic error.
    /// </summary>
    public sealed class PuzzleGenerationException : Exception
    {
        public PuzzleGenerationException(string message) : base(message) { }
        public PuzzleGenerationException(string message, Exception inner) : base(message, inner) { }
    }
}

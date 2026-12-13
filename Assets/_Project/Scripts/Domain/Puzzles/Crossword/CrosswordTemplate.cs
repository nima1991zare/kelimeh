#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace Kelimeh.Domain.Puzzles.Crossword
{
    /// <summary>Reading direction of a slot.</summary>
    public enum SlotDirection
    {
        /// <summary>افقی — right to left across a row, as Persian reads.</summary>
        Across = 0,

        /// <summary>عمودی — top to bottom down a column.</summary>
        Down = 1,
    }

    /// <summary>One run of open cells that a single word must fill.</summary>
    public sealed class CrosswordSlot
    {
        public CrosswordSlot(int number, SlotDirection direction, int row, int column, int length)
        {
            Number = number;
            Direction = direction;
            Row = row;
            Column = column;
            Length = length;
        }

        /// <summary>The clue number printed in the starting cell.</summary>
        public int Number { get; }

        public SlotDirection Direction { get; }

        /// <summary>Row of the first cell.</summary>
        public int Row { get; }

        /// <summary>Column of the first cell.</summary>
        public int Column { get; }

        public int Length { get; }

        /// <summary>Row of the cell at <paramref name="offset"/> along the slot.</summary>
        public int RowAt(int offset) => Direction == SlotDirection.Down ? Row + offset : Row;

        /// <summary>Column of the cell at <paramref name="offset"/> along the slot.</summary>
        public int ColumnAt(int offset) => Direction == SlotDirection.Across ? Column + offset : Column;

        public override string ToString() =>
            Number + (Direction == SlotDirection.Across ? " افقی" : " عمودی") + " (" + Length + ")";
    }

    /// <summary>
    /// The black-and-white shape of a grid, independent of any words in it.
    /// Templates are authored as text so a designer can add one without code.
    /// </summary>
    public sealed class CrosswordTemplate
    {
        /// <summary>Shortest run that counts as a slot rather than a stray cell.</summary>
        public const int MinimumSlotLength = 3;

        private readonly bool[] _blocked;

        private CrosswordTemplate(string name, int width, int height, bool[] blocked, IReadOnlyList<CrosswordSlot> slots)
        {
            Name = name;
            Width = width;
            Height = height;
            _blocked = blocked;
            Slots = slots;
        }

        public string Name { get; }
        public int Width { get; }
        public int Height { get; }

        /// <summary>Every slot, numbered in reading order.</summary>
        public IReadOnlyList<CrosswordSlot> Slots { get; }

        /// <summary>True when the cell is a black square.</summary>
        public bool IsBlocked(int row, int column) => _blocked[(row * Width) + column];

        /// <summary>
        /// Parses rows where '#' is a black square and any other character is
        /// open. Every row must be the same width.
        /// </summary>
        public static CrosswordTemplate Parse(string name, params string[] rows)
        {
            if (rows == null || rows.Length == 0) throw new ArgumentException("A template needs rows.", nameof(rows));

            int height = rows.Length;
            int width = rows[0].Length;

            for (int r = 0; r < height; r++)
            {
                if (rows[r].Length != width)
                {
                    throw new ArgumentException("Template rows must all be the same width.", nameof(rows));
                }
            }

            var blocked = new bool[width * height];
            for (int r = 0; r < height; r++)
            {
                for (int c = 0; c < width; c++)
                {
                    blocked[(r * width) + c] = rows[r][c] == '#';
                }
            }

            return new CrosswordTemplate(name, width, height, blocked, FindSlots(width, height, blocked));
        }

        private static IReadOnlyList<CrosswordSlot> FindSlots(int width, int height, bool[] blocked)
        {
            var slots = new List<CrosswordSlot>();
            int number = 0;

            for (int r = 0; r < height; r++)
            {
                for (int c = 0; c < width; c++)
                {
                    if (blocked[(r * width) + c]) continue;

                    bool startsAcross = (c == 0 || blocked[(r * width) + c - 1]) && RunLength(width, height, blocked, r, c, SlotDirection.Across) >= MinimumSlotLength;
                    bool startsDown = (r == 0 || blocked[((r - 1) * width) + c]) && RunLength(width, height, blocked, r, c, SlotDirection.Down) >= MinimumSlotLength;

                    if (!startsAcross && !startsDown) continue;

                    number++;
                    if (startsAcross)
                    {
                        slots.Add(new CrosswordSlot(number, SlotDirection.Across, r, c,
                            RunLength(width, height, blocked, r, c, SlotDirection.Across)));
                    }
                    if (startsDown)
                    {
                        slots.Add(new CrosswordSlot(number, SlotDirection.Down, r, c,
                            RunLength(width, height, blocked, r, c, SlotDirection.Down)));
                    }
                }
            }

            return slots;
        }

        private static int RunLength(int width, int height, bool[] blocked, int row, int column, SlotDirection direction)
        {
            int length = 0;
            int r = row;
            int c = column;

            while (r < height && c < width && !blocked[(r * width) + c])
            {
                length++;
                if (direction == SlotDirection.Across) c++;
                else r++;
            }

            return length;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            for (int r = 0; r < Height; r++)
            {
                for (int c = 0; c < Width; c++) sb.Append(IsBlocked(r, c) ? '#' : '.');
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}

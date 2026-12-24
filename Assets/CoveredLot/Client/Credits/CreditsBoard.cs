using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Client.Credits
{
    /// <summary>
    /// The lot on the credits' ticket for a window (docs/design-q198/pick/settings.html, "LOTS"): taller, wider or smaller, with
    /// always the same pieces from its upper left corner, and a tarp that is turned back half off it. It is a drawing, no level.
    /// </summary>
    internal sealed class CreditsBoard
    {
        private static readonly PicturedPiece[] Tall =
        {
            Piece(row: 0, column: 0, length: 2, Facing.West, Swatch.Blue),
            Piece(row: 0, column: 3, length: 2, Facing.East, Swatch.Yellow),
            Piece(row: 1, column: 0, length: 2, Facing.South, Swatch.Green),
            Piece(row: 1, column: 1, length: 3, Facing.East, Swatch.Blue),
            Piece(row: 1, column: 4, length: 2, Facing.South, Swatch.Red),
            Piece(row: 2, column: 1, length: 2, Facing.West, Swatch.Pink),
            Piece(row: 2, column: 3, length: 2, Facing.South, Swatch.Green),
            Piece(row: 3, column: 0, length: 2, Facing.North, Swatch.Red),
            Piece(row: 3, column: 1, length: 2, Facing.East, Swatch.Orange),
            Piece(row: 4, column: 1, length: 2, Facing.West, Swatch.Yellow),
            Covered(row: 4, column: 3, Facing.East),
            Piece(row: 5, column: 0, length: 2, Facing.West, Swatch.Orange),
            Piece(row: 5, column: 2, length: 3, Facing.West, Swatch.Red),
            Piece(row: 6, column: 0, length: 2, Facing.South, Swatch.Yellow),
            Piece(row: 6, column: 2, length: 2, Facing.East, Swatch.Pink),
            Piece(row: 6, column: 4, length: 2, Facing.South, Swatch.Blue),
            Piece(row: 7, column: 2, length: 2, Facing.West, Swatch.Green),
        };

        /// <summary>What one more column at its right holds.</summary>
        private static readonly PicturedPiece[] ColumnMore =
        {
            Piece(row: 0, column: 5, length: 2, Facing.North, Swatch.Orange),
            Piece(row: 3, column: 5, length: 2, Facing.South, Swatch.Blue),
        };

        private static readonly PicturedPiece[] Wide =
        {
            Piece(row: 0, column: 0, length: 2, Facing.West, Swatch.Blue),
            Piece(row: 0, column: 2, length: 2, Facing.East, Swatch.Yellow),
            Piece(row: 0, column: 5, length: 2, Facing.East, Swatch.Yellow),
            Piece(row: 0, column: 7, length: 2, Facing.South, Swatch.Green),
            Piece(row: 0, column: 8, length: 2, Facing.North, Swatch.Red),
            Piece(row: 1, column: 0, length: 2, Facing.South, Swatch.Green),
            Piece(row: 1, column: 3, length: 3, Facing.East, Swatch.Blue),
            Piece(row: 2, column: 3, length: 2, Facing.West, Swatch.Pink),
            Piece(row: 2, column: 5, length: 2, Facing.East, Swatch.Orange),
            Piece(row: 2, column: 7, length: 2, Facing.North, Swatch.Blue),
            Piece(row: 2, column: 8, length: 2, Facing.South, Swatch.Yellow),
            Piece(row: 3, column: 0, length: 2, Facing.North, Swatch.Red),
            Piece(row: 3, column: 3, length: 2, Facing.East, Swatch.Green),
            Covered(row: 3, column: 5, Facing.East),
            Piece(row: 4, column: 3, length: 3, Facing.West, Swatch.Red),
            Covered(row: 4, column: 7, Facing.East),
            Piece(row: 5, column: 0, length: 2, Facing.West, Swatch.Orange),
            Piece(row: 5, column: 2, length: 2, Facing.East, Swatch.Pink),
            Piece(row: 5, column: 4, length: 2, Facing.West, Swatch.Blue),
            Piece(row: 5, column: 6, length: 3, Facing.East, Swatch.Pink),
        };

        private static readonly CreditsBoard OnAPhone = new(
            cell: 56f,
            PicturedLot.With(Tall, new LotCells(across: 5, down: 6)),
            new[] { (Row: 3, Column: 4) },
            new TurnedHem(2.5f, (0f, 1.2f), (0.17f, 1.44f), (0.4f, 1.1f), (0.57f, 1.36f), (0.84f, 1.06f), (1f, 1.26f)));

        private static readonly CreditsBoard OnASplitScreen = new(
            cell: 63f,
            PicturedLot.With(Tall, new LotCells(across: 5, down: 5)),
            new[] { (Row: 3, Column: 4) },
            new TurnedHem(2.5f, (0f, 1.2f), (0.21f, 1.45f), (0.48f, 1.1f), (0.68f, 1.38f), (1f, 1.12f)));

        private static readonly CreditsBoard OnATallWindow = new(
            cell: 66f,
            PicturedLot.With(Tall.Concat(ColumnMore), new LotCells(across: 6, down: 5)),
            new[] { (Row: 3, Column: 4), (Row: 2, Column: 5) },
            new TurnedHem(2.8f, (0f, 1.3f), (0.21f, 1.6f), (0.48f, 1.2f), (0.68f, 1.5f), (1f, 1.22f)));

        private static readonly CreditsBoard OnAnInnerScreen = OnASquareWindow(cell: 65f);

        /// <summary>The same a little larger, for the inner screen held sideways.</summary>
        private static readonly CreditsBoard OnAnInnerScreenSideways = OnASquareWindow(cell: 68f);

        private static readonly CreditsBoard OnAWideWindow = new(
            cell: 83f,
            PicturedLot.With(Wide, new LotCells(across: 9, down: 6)),
            new[] { (Row: 1, Column: 6) },
            new TurnedHem(4.1f, (0f, 1.5f), (0.18f, 1.86f), (0.41f, 1.36f), (0.59f, 1.74f), (0.85f, 1.3f), (1f, 1.56f)));

        private CreditsBoard(float cell, PicturedLot lot, IReadOnlyList<(int Row, int Column)> pillars, TurnedHem hem)
        {
            Cell = cell;
            Lot = lot;
            Pillars = pillars;
            Hem = hem;
        }

        /// <summary>How large a cell is, in units.</summary>
        public float Cell { get; }

        public PicturedLot Lot { get; }

        public IReadOnlyList<(int Row, int Column)> Pillars { get; }

        /// <summary>Where the tarp is turned back, and how far it then reaches.</summary>
        public TurnedHem Hem { get; }

        public static CreditsBoard For(WindowShape window) => window.Ticket switch
        {
            TicketForm.Phone => OnAPhone,
            TicketForm.Split => OnASplitScreen,
            TicketForm.Tall => OnATallWindow,
            TicketForm.Square => window.FoldsAcrossTheMiddle ? OnAnInnerScreenSideways : OnAnInnerScreen,
            TicketForm.Wide => OnAWideWindow,
            _ => throw new ArgumentOutOfRangeException(nameof(window), window.Ticket, "The credits have no lot for this window."),
        };

        private static CreditsBoard OnASquareWindow(float cell) => new(
            cell,
            PicturedLot.With(Tall, new LotCells(across: 5, down: 8)),
            new[] { (Row: 3, Column: 4) },
            new TurnedHem(2.5f, (0f, 1.2f), (0.12f, 1.42f), (0.3f, 1.1f), (0.43f, 1.36f), (0.64f, 1.02f), (0.8f, 1.36f), (1f, 1.14f)));

        private static PicturedPiece Piece(int row, int column, int length, Facing facing, Swatch swatch) => new(row, column, facing, Option.Some(swatch), length);

        /// <summary>One that still has a cover of its own, with a number on it.</summary>
        private static PicturedPiece Covered(int row, int column, Facing facing) => new(row, column, facing, Option.None<Swatch>());
    }
}

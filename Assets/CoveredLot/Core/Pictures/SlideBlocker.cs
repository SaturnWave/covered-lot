using System;
using System.Collections.Generic;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What stops a piece's slide now (Covered Lot v2: the prototype's drag limit, from its blocker): the first thing on
    /// the piece's path in the session's state, a piece or a pillar, and how many free cells lie before it, so that the
    /// slide runs up to it and no further. The engine finds it (LotLevel.FirstBlocker); Core hands it to the Client, which
    /// drives no rules code. Closed.
    /// </summary>
    public abstract class SlideBlocker
    {
        private SlideBlocker(int freeCells) => FreeCells = freeCells;

        /// <summary>The free cells between the piece's front and the blocker.</summary>
        public int FreeCells { get; }

        /// <summary>A piece stands in the way.</summary>
        public sealed class Piece : SlideBlocker
        {
            internal Piece(PieceId id, int freeCells)
                : base(freeCells) => Id = id;

            public PieceId Id { get; }
        }

        /// <summary>A pillar stands in the way.</summary>
        public sealed class Pillar : SlideBlocker
        {
            internal Pillar(GridCell cell, int freeCells)
                : base(freeCells) => Cell = cell;

            public GridCell Cell { get; }
        }

        /// <summary>
        /// The first blocker on the piece's path in the session's state; None when the path to the lot's edge is clear, or
        /// when the piece has left. The piece must be one of the level's.
        /// </summary>
        public static Option<SlideBlocker> Of(GameSession session, PieceId piece)
        {
            LotLevel level = session.Entry.Level;
            LotState state = session.State;
            if (state.HasExited(piece) || !level.FirstBlocker(piece, state.Exited).TryGet(out Blocker? blocker))
            {
                return Option.None<SlideBlocker>();
            }

            IReadOnlyList<LotCell> path = level.PathOf(piece);
            return blocker switch
            {
                Blocker.Piece other => Option.Some<SlideBlocker>(new Piece(other.Id, FreeCellsBefore(path, level.FootprintOf(other.Id)))),
                Blocker.Pillar pillar => Option.Some<SlideBlocker>(new Pillar(new GridCell(pillar.Cell, level.Size), FreeCellsBefore(path, pillar.Cell.Bit))),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        private static int FreeCellsBefore(IReadOnlyList<LotCell> path, ulong blocked)
        {
            for (int index = 0; index < path.Count; index++)
            {
                if ((blocked & path[index].Bit) != 0)
                {
                    return index;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(blocked), "The blocker stands on the piece's path.");
        }
    }
}

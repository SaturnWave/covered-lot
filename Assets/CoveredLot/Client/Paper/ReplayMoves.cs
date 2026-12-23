using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The sheet of a replay's moves (docs/design-q198/pick/replay.html): the lot's pieces in the order they leave it, those
    /// still to leave pale. The page's plates lie over its foot, or beside it on a square window, where its lower corners are
    /// cut as well.
    /// </summary>
    public sealed class ReplayMoves : VisualElement
    {
        private readonly TicketPaper _paper;
        private readonly List<MoveToken> _tokens = new();

        private ReplayMoves(Ink ink, WindowShape window)
        {
            AddToClassList(StyleNames.ReplayMoves);
            pickingMode = PickingMode.Ignore;
            _paper = new TicketPaper(ink, PaperCut.Large, StyleNames.ReplayPaper)
            {
                Foot = window.Ticket == TicketForm.Square ? PaperEdge.Cut : PaperEdge.Square,
            };
            _paper.MakeOf(_paper);
            Add(_paper);
        }

        /// <summary>The sheet with nothing on it, while there is no try to watch.</summary>
        public static ReplayMoves Blank(Ink ink, WindowShape window) => new(ink, window);

        /// <summary>The sheet of this try.</summary>
        public static ReplayMoves Of(ReplayBodyPicture.Shown replay, Ink ink, WindowShape window)
        {
            var moves = new ReplayMoves(ink, window);
            if (replay.NoMoves.TryGet(out string? sentence))
            {
                moves._paper.Add(PaperText.Print(StyleNames.ReplaySay, sentence));
            }
            else
            {
                moves.PrintRows(replay.RowsOn(window.Ticket), ink, TokenSizeIn(window));
            }

            return moves;
        }

        /// <summary>Shows how far the try has come: which pieces have left, and which was the last.</summary>
        public void Show(ReadOnlyArray<ReplayMovePicture> moves)
        {
            for (int index = 0; index < _tokens.Count; index++)
            {
                _tokens[index].Show(moves[index].State);
            }
        }

        /// <summary>Prints a large word in the sheet's middle.</summary>
        public void AddWord(string word) => _paper.Add(PaperText.Print(StyleNames.ReplayWord, word));

        private void PrintRows(IReadOnlyList<ReadOnlyArray<Option<ReplayMovePicture>>> rows, Ink ink, float size)
        {
            foreach (ReadOnlyArray<Option<ReplayMovePicture>> places in rows)
            {
                VisualElement row = Classed.Element(StyleNames.ReplayRow, PickingMode.Ignore);
                row.EnableInClassList(StyleNames.ReplayRowNext, _paper.childCount > 0);
                foreach (Option<ReplayMovePicture> place in places)
                {
                    row.Add(place.TryGet(out ReplayMovePicture? move) ? TokenOf(move, ink, size) : EmptyPlace(size));
                }

                _paper.Add(row);
            }
        }

        private MoveToken TokenOf(ReplayMovePicture move, Ink ink, float size)
        {
            var token = new MoveToken(ink, move.Swatch, size);
            _tokens.Add(token);
            return token;
        }

        /// <summary>The place that a shorter row has left, which keeps its pieces under those of the row over it.</summary>
        private static VisualElement EmptyPlace(float size)
        {
            VisualElement place = Classed.Element(StyleNames.ReplayMove, PickingMode.Ignore);
            place.style.width = size;
            place.style.height = size;
            return place;
        }

        private static float TokenSizeIn(WindowShape window) => window.Ticket switch
        {
            TicketForm.Phone => 22f,
            TicketForm.Tall => 27f,
            TicketForm.Wide => 36f,
            _ => 24f,
        };
    }
}

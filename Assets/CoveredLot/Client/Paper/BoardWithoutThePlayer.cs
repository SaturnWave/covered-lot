using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The rating board of a player who is not on it (docs/design-q198/pick/board.html, "empty"): the head of the list on one
    /// paper, or an empty lot while nobody is on the board; and torn off it the player's own rating, why it has no place
    /// there, and the plate that starts a duel. On a square or a wide window each paper is made of two stubs, which meet
    /// where an inner screen folds.
    /// </summary>
    public sealed class BoardWithoutThePlayer : VisualElement
    {
        private readonly Ink _ink;
        private readonly TicketForm _form;

        /// <param name="heading">What stands over the list.</param>
        /// <param name="start">The plate that starts a duel, which the page keeps and prints on.</param>
        public BoardWithoutThePlayer(Ink ink, RatingBoardBodyPicture.WithoutThePlayer board, string heading, WindowShape window, WordPlate start)
        {
            _ink = ink;
            _form = window.Ticket;
            AddToClassList(StyleNames.BoardVacant);
            EnableInClassList(StyleNames.BoardNobody, board.Top.IsEmpty);
            pickingMode = PickingMode.Ignore;
            Add(TopOf(board, heading));
            Add(Classed.Box(StyleNames.BoardMine, PaperOf(board.You), start));
        }

        private bool HasTwoStubs => _form is TicketForm.Square or TicketForm.Wide;

        /// <summary>The list's paper. The empty lot lies on the last stub when no row is printed there.</summary>
        private VisualElement TopOf(RatingBoardBodyPicture.WithoutThePlayer board, string heading)
        {
            ReadOnlyArray<RatingListPicture> columns = board.TopOn(_form);
            VisualElement first = Classed.Box(StyleNames.BoardStub, RatingPrint.Heading(heading));
            if (columns.IsEmpty)
            {
                first.Add(PaperText.Lines(StyleNames.BoardNoOne, RatingBoardBodyPicture.WithoutThePlayer.NoOneOn(_form)));
            }
            else
            {
                AddRows(first, columns[0]);
            }

            var rest = Option.None<VisualElement>();
            if (HasTwoStubs)
            {
                VisualElement second = Classed.Box(StyleNames.BoardStub);
                if (columns.Count > 1)
                {
                    second.Add(RatingPrint.Heading(string.Empty));
                    AddRows(second, columns[1]);
                    SprocketHoles.PunchRight(_ink, second);
                }

                rest = Option.Some(second);
            }

            VisualElement top = Classed.Box(StyleNames.BoardVacantTop, PaperWith(first, rest, PaperEdge.Cut, PaperEdge.Torn));
            bool isTheLastStubFree = columns.Count < (HasTwoStubs ? 2 : 1);
            if (isTheLastStubFree)
            {
                top.Add(EmptyLot.On(_form, _ink));
            }

            return top;
        }

        /// <summary>The paper with the player's own rating.</summary>
        private TicketPaper PaperOf(RatingOffTheBoardPicture you)
        {
            VisualElement first = Classed.Box(StyleNames.BoardStub);
            if (you.Heading.TryGet(out string? heading))
            {
                first.Add(RatingPrint.Heading(heading));
            }

            first.Add(PaperText.Fitted(StyleNames.BoardMineRating, you.Rating));
            VisualElement why = Classed.Element(StyleNames.BoardMineWhy, PickingMode.Ignore);
            foreach (string sentence in you.Why)
            {
                why.Add(PaperText.Sentence(StyleNames.BoardMineSay, sentence));
            }

            first.Add(why);
            var rest = Option.None<VisualElement>();
            if (HasTwoStubs)
            {
                VisualElement second = Classed.Box(StyleNames.BoardStub);
                SprocketHoles.PunchRight(_ink, second);
                rest = Option.Some(second);
            }

            return PaperWith(first, rest, PaperEdge.Torn, PaperEdge.Square);
        }

        /// <summary>A paper of one stub, whose two edges are punched, or of two, the first punched down its left edge.</summary>
        private TicketPaper PaperWith(VisualElement first, Option<VisualElement> rest, PaperEdge head, PaperEdge foot)
        {
            var paper = new TicketPaper(_ink, PaperCut.Sheet, StyleNames.BoardPaper) { Head = head, Foot = foot };
            SprocketHoles.PunchLeft(_ink, first);
            paper.Add(first);
            if (rest.TryGet(out VisualElement? second))
            {
                paper.Add(second);
                paper.MakeOf(first, second);
                return paper;
            }

            SprocketHoles.PunchRight(_ink, first);
            paper.MakeOf(first);
            return paper;
        }

        private static void AddRows(VisualElement stub, RatingListPicture list)
        {
            foreach (VisualElement row in RatingPrint.RowsOf(list.Above))
            {
                stub.Add(row);
            }
        }
    }
}

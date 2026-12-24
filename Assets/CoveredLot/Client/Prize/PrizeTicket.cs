using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// The ticket of a prize (docs/design-q198/pick/reward.html): how many days are solved, a hole for each of them, and hanging
    /// from its paper the board with the ground they gave. On a phone and a tall window it is turned a little, and the board
    /// hangs from its foot over the dark ground, so that both turn together. On the others it lies open: the words in its left
    /// half, and the board before its right one.
    /// </summary>
    internal sealed class PrizeTicket : VisualElement
    {
        private readonly VisualElement _hook = Classed.Element(StyleNames.PrizeHook, PickingMode.Ignore);
        private readonly HangingBoard _board;

        public PrizeTicket(Ink ink, PrizePicture prize, WindowShape window)
        {
            PrizeMeasures measures = PrizeMeasures.For(window, prize.Skin, prize.Days);
            bool liesOpen = window.Ticket is TicketForm.Square or TicketForm.Wide;
            _board = new HangingBoard(ink, prize, measures.Board, prize.StacksOn(window.Ticket));
            _hook.Add(_board);
            AddToClassList(StyleNames.PrizeTicket);
            pickingMode = PickingMode.Ignore;
            Add(PaperOf(ink, prize, measures, liesOpen));
            Add(_hook);
        }

        /// <summary>Has the board end over this height of the ticket's, told from its head.</summary>
        public void KeepTheBoardOver(float foot) => _board.FitInto(foot - _hook.layout.y);

        private static TicketPaper PaperOf(Ink ink, PrizePicture prize, PrizeMeasures measures, bool liesOpen)
        {
            VisualElement done = Classed.Box(StyleNames.PrizeDone, PaperText.Print(StyleNames.PrizeHead, prize.Head), TallyOf(prize, measures));
            VisualElement days = Classed.Element(StyleNames.PrizeDays, PickingMode.Ignore);
            if (measures.Holes.TryGet(out HoleGrid holes))
            {
                days.Add(new PunchedDays(ink, holes));
            }

            var paper = new TicketPaper(ink, PaperCut.Large, StyleNames.PrizePaper);
            paper.Add(Classed.Box(StyleNames.PrizeHalf, done, days));
            var stubs = new List<VisualElement> { done, days };
            if (liesOpen)
            {
                days.Add(PaperText.Print(StyleNames.PrizeTheirs, prize.Theirs));
                VisualElement right = Classed.Element(StyleNames.PrizeGround, PickingMode.Ignore);
                paper.Add(right);
                stubs.Add(right);
            }

            paper.MakeOf(stubs.ToArray());
            return paper;
        }

        /// <summary>The total and its two words, which fill the ticket's line together, or a line each.</summary>
        private static VisualElement TallyOf(PrizePicture prize, PrizeMeasures measures)
        {
            VisualElement tally = Classed.Box(StyleNames.PrizeTally, LineOf(StyleNames.PrizeFigure, prize.Total, measures.Figure));
            tally.EnableInClassList(StyleNames.PrizeTallyUnder, measures.WordsStandUnder);
            tally.Add(measures.WordsStandUnder
                ? LineOf(StyleNames.PrizeWord, prize.TotalWordsInOneLine, measures.BothWords)
                : Classed.Box(
                    StyleNames.PrizeWords,
                    LineOf(StyleNames.PrizeWord, prize.TotalWords[0], measures.FirstWord),
                    LineOf(StyleNames.PrizeWord, prize.TotalWords[1], measures.SecondWord)));
            return tally;
        }

        private static Label LineOf(string className, string text, LineMeasures measures)
        {
            Label line = PaperText.Print(className, text);
            line.style.fontSize = measures.Size;
            line.style.height = measures.Height;
            line.style.marginLeft = measures.Left;
            return line;
        }
    }
}

using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A duel that is over, as a row of the page's list (docs/design-q198/pick/duel.html, ".pr"): one small ticket with the
    /// player's half and their opponent's, and "TO" over the tear line between them. The half that won is bright and the
    /// other has gone dull; a draw leaves both bright. Of a duel without a result only the player's half is left, and beside
    /// it stands what happened. A press on the row opens the duel's own page.
    /// </summary>
    internal static class DuelRow
    {
        private const float SignSize = 21f;

        /// <param name="show">Opens a duel's own page.</param>
        public static VisualElement Of(Ink ink, DuelRowPicture duel, WindowShape window, Action<DuelId> show)
        {
            VisualElement row = duel switch
            {
                DuelRowPicture.Played played => PairOf(ink, played, CutFor(window)),
                DuelRowPicture.WithoutResult without => HalfAlone(ink, without, CutFor(window)),
                _ => throw new ArgumentOutOfRangeException(nameof(duel), "The list has no ticket for this kind of row."),
            };
            if (duel.Badge.TryGet(out string? badge))
            {
                row.Add(PaperText.Print(StyleNames.DuelRowBadge, badge));
            }

            Classed.OpenByAPress(row, () => show(duel.Duel));
            return row;
        }

        private static VisualElement PairOf(Ink ink, DuelRowPicture.Played duel, PaperCut cut)
        {
            VisualElement mine = Classed.Box(StyleNames.DuelRowMine, OutcomeOf(duel), PrintOf(duel.Mine));
            VisualElement theirs = Classed.Box(
                StyleNames.DuelRowTheirs,
                PrintOf(duel.Theirs),
                new FittedLines(StyleNames.DuelRowName, StyleNames.DuelRowNameLine, duel.Opponent.First, duel.Opponent.Second));
            if (duel.Opponent.Sign.TryGet(out Icon sign))
            {
                theirs.Add(LeaguePrint.SignFigure(sign, SignSize));
            }

            var paper = new TicketPaper(ink, cut, StyleNames.DuelRowPaper)
            {
                DarklyTorn = Option.Some(theirs),
                Dull = duel.Outcome switch
                {
                    DuelOutcome.Won => Option.Some(theirs),
                    DuelOutcome.Lost => Option.Some(mine),
                    DuelOutcome.Drawn => Option.None<VisualElement>(),
                    _ => throw new ArgumentOutOfRangeException(nameof(duel), duel.Outcome, "Neither half has lost by this outcome."),
                },
            };
            paper.Add(mine);
            paper.Add(theirs);
            paper.MakeOf(mine, theirs);

            VisualElement row = Classed.Box(StyleNames.DuelRow, paper, new InkPlate(ink, StyleNames.DuelRowTo, duel.To, corner: 4f));
            row.EnableInClassList(StyleNames.DuelRowWon, duel.Outcome == DuelOutcome.Won);
            row.EnableInClassList(StyleNames.DuelRowLost, duel.Outcome == DuelOutcome.Lost);
            return row;
        }

        private static VisualElement HalfAlone(Ink ink, DuelRowPicture.WithoutResult duel, PaperCut cut)
        {
            VisualElement mine = Classed.Box(StyleNames.DuelRowMine, PaperText.Fitted(StyleNames.DuelRowWord, duel.Word));
            var paper = new TicketPaper(ink, cut, StyleNames.DuelRowPaper) { IsTornAtTheRight = true, Dull = Option.Some(mine) };
            paper.Add(mine);
            paper.MakeOf(mine);
            VisualElement row = Classed.Box(StyleNames.DuelRow, paper, PaperText.Fitted(StyleNames.DuelRowSentence, duel.Sentence));
            row.AddToClassList(StyleNames.DuelRowVoid);
            return row;
        }

        /// <summary>How it ended for the player, over what that made of their rating, or that it was a friend's duel, which changes none.</summary>
        private static VisualElement OutcomeOf(DuelRowPicture.Played duel)
        {
            VisualElement outcome = Classed.Box(StyleNames.DuelRowOutcome, PaperText.Print(StyleNames.DuelRowWord, duel.Word));
            if (duel.Change.TryGet(out string? change))
            {
                outcome.Add(PaperText.Print(StyleNames.DuelRowChange, change));
            }

            if (duel.Friend.TryGet(out string? friend))
            {
                outcome.Add(PaperText.Caption(friend));
            }

            return outcome;
        }

        private static VisualElement PrintOf(TryPicture outcome) => outcome switch
        {
            TryPicture.Bays bays => PaperText.Print(StyleNames.DuelRowBays, bays.Figure),
            TryPicture.Words words => PaperText.Lines(StyleNames.DuelRowUnsolved, new[] { words.Top, words.Bottom }),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), "A row has no print for this kind of try."),
        };

        private static PaperCut CutFor(WindowShape window) => window.Ticket == TicketForm.Wide ? PaperCut.LargePair : PaperCut.Pair;
    }
}

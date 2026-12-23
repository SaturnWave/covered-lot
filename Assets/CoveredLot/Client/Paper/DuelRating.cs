using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The ticket the duels' page begins with (docs/design-q198/pick/duel.html, ".rate"): the player's rating over their
    /// counts. A try that is not in stands on a stub on top of them: an open one with its lot half out of the tarp on the
    /// stub's corner, and one that could not be sent, whose stub opens the duel's own page.
    /// </summary>
    internal static class DuelRating
    {
        /// <param name="show">Opens a duel's own page.</param>
        public static VisualElement Of(Ink ink, DuelsPicture duels, Action<DuelId> show)
        {
            var stubs = new List<VisualElement>();
            if (duels.Try.TryGet(out DuelTryStubPicture? notIn))
            {
                stubs.Add(TryStub(notIn, show));
            }

            stubs.Add(RatingStub(duels));
            stubs.Add(CountsStub(duels));

            var paper = new TicketPaper(ink, PaperCut.Large, StyleNames.DuelRatePaper);
            foreach (VisualElement stub in stubs)
            {
                paper.Add(stub);
            }

            paper.MakeOf(stubs.ToArray());
            VisualElement ticket = Classed.Box(StyleNames.DuelRateTicket, paper);
            if (notIn is { Page: { HasValue: false } })
            {
                ticket.Add(new OpenTryLot(ink));
            }

            return new Enlarged(ticket, StyleNames.DuelRate);
        }

        private static VisualElement TryStub(DuelTryStubPicture notIn, Action<DuelId> show)
        {
            VisualElement stub = Classed.Box(
                StyleNames.DuelTry,
                PaperText.Print(StyleNames.DuelTryStart, notIn.Start),
                PaperText.Print(StyleNames.DuelTryEnd, notIn.End),
                PaperText.Print(StyleNames.DuelTrySentence, notIn.Sentence));
            if (notIn.Page.TryGet(out DuelId? duel))
            {
                stub.AddToClassList(StyleNames.DuelTryUnsent);
                Classed.OpenByAPress(stub, () => show(duel));
            }

            return stub;
        }

        private static VisualElement RatingStub(DuelsPicture duels)
        {
            VisualElement stub = Classed.Box(
                StyleNames.DuelRating,
                PaperText.Print(StyleNames.DuelHeading, duels.RatingHeading),
                PaperText.Print(StyleNames.DuelRatingFigure, duels.Rating));
            if (duels.RatingSettles.TryGet(out string? settles))
            {
                stub.Add(PaperText.Print(StyleNames.DuelRatingSettles, settles));
            }

            return stub;
        }

        private static VisualElement CountsStub(DuelsPicture duels)
        {
            VisualElement stub = Classed.Element(StyleNames.DuelCounts, PickingMode.Ignore);
            foreach (DuelCountPicture count in duels.Counts)
            {
                stub.Add(Classed.Box(
                    StyleNames.DuelCount,
                    PaperText.Print(StyleNames.DuelCountFigure, count.Count),
                    PaperText.Caption(count.Word)));
            }

            return stub;
        }
    }
}

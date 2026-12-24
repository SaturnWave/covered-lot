using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The player's record (Q101; docs/design-q198/pick/stats.html): a season ticket in three stubs, hung by its cord. The
    /// campaign's has the levels passed in giant print, the stars, and the covered levels won without Insight; the next one has
    /// the game's own bays, with the wins sorted by the most bays they had in use; and the Daily Lot's has the days solved. On a
    /// phone and a tall window the stubs hang one under the other, a little askew; on a square window the ticket lies open, the
    /// campaign over the Daily Lot in its left half and the bays in its right one; and on a wide window the three stand side by
    /// side, the bays last. The sheet has the sizes; a ticket is made anew for each size of the paper.
    /// </summary>
    public sealed class StatsTicket : VisualElement
    {
        /// <summary>The star's outline, on its square of 24 units.</summary>
        private const float StarStroke = 1.8f;

        private readonly Ink _ink;
        private readonly bool _isLarge;

        public StatsTicket(Ink ink, StatsPicture picture, TicketForm form)
        {
            _ink = ink;
            _isLarge = form is TicketForm.Square or TicketForm.Wide;
            AddToClassList(StyleNames.StatsTicket);
            pickingMode = PickingMode.Ignore;
            Add(new TicketCord(ink, CordStrand.BehindThePaper));
            Add(PaperOf(picture));
            Add(new TicketCord(ink, CordStrand.OverThePaper));
        }

        private TicketPaper PaperOf(StatsPicture picture)
        {
            VisualElement campaign = CampaignOf(picture.Campaign);
            VisualElement bays = Classed.Box(StyleNames.StatsBays, HeadOf(picture.Bays.Heading), new StatsBaysFigure(_ink, picture.Bays));
            VisualElement daily = DailyOf(picture.Daily);

            // On a square window two stubs meet at the third one's side, where the design has no hole in the paper.
            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.StatsPaper) { NotchesInside = false };
            if (_isLarge)
            {
                paper.Add(Classed.Box(StyleNames.StatsLeft, campaign, daily));
                paper.Add(bays);
            }
            else
            {
                paper.Add(campaign);
                paper.Add(bays);
                paper.Add(daily);
            }

            paper.MakeOf(campaign, bays, daily);

            return paper;
        }

        private static VisualElement CampaignOf(StatsCampaignPicture campaign)
        {
            VisualElement got = Classed.Box(StyleNames.StatsGot, StarsOf(campaign.Stars));
            if (campaign.Covered.TryGet(out StatsFigure? covered))
            {
                got.Add(Classed.Box(StyleNames.StatsCovered, PaperText.Fitted(StyleNames.StatsCoveredFigure, covered.Figure), WordsOf(covered.Lines)));
            }

            return Classed.Box(
                StyleNames.StatsCampaign,
                HeadOf(campaign.Heading),
                new GiantFigure(StyleNames.StatsGiant, campaign.Passed),
                PaperText.Print(StyleNames.StatsPassed, campaign.PassedWords),
                got);
        }

        /// <summary>The number of stars and a star, both smaller where the number has more digits than fit beside what stands next to it.</summary>
        private static VisualElement StarsOf(string stars)
        {
            var star = new StarFigure(StarStroke, LineJoin.Miter);
            star.AddToClassList(StyleNames.StatsStar);

            Label figure = PaperText.Print(StyleNames.StatsStarsFigure, stars);

            return new FittedBox(StyleNames.StatsStars, Classed.Box(StyleNames.StatsStarsPrint, figure, star));
        }

        private VisualElement DailyOf(StatsDailyPicture daily)
        {
            VisualElement stub = Classed.Box(StyleNames.StatsDaily, HeadOf(daily.Heading));
            switch (daily)
            {
                case StatsDailyPicture.StillToCome waiting:
                    stub.Add(PaperText.Lines(StyleNames.StatsSentence, waiting.Sentence));
                    var lot = new CoveredLotFigure(_ink);
                    lot.AddToClassList(StyleNames.StatsLot);
                    stub.Add(lot);
                    break;
                case StatsDailyPicture.Totals totals:
                    VisualElement onTheFirstTry = PairOf(StyleNames.StatsOther, totals.OnTheFirstTry);
                    VisualElement bestStreak = PairOf(StyleNames.StatsOther, totals.BestStreak);
                    stub.Add(PairOf(StyleNames.StatsSolved, totals.Solved));
                    stub.Add(Classed.Box(StyleNames.StatsOthers, onTheFirstTry, bestStreak));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(daily), "The ticket has no stub for this standing with the Daily Lot.");
            }

            return stub;
        }

        /// <summary>A figure and its words: beside it on two lines, or on a large ticket under it on one.</summary>
        private VisualElement PairOf(string place, StatsFigure figure) => new FittedBox(
            place,
            Classed.Box(
                StyleNames.StatsPair,
                PaperText.Print(StyleNames.StatsFigure, figure.Figure),
                WordsOf(_isLarge ? ReadOnlyArray.Of(figure.InOneLine) : figure.Lines)));

        private static VisualElement HeadOf(string heading) => PaperText.Print(StyleNames.StatsHead, heading);

        private static VisualElement WordsOf(ReadOnlyArray<string> lines) => PaperText.Lines(StyleNames.StatsWords, lines);
    }
}

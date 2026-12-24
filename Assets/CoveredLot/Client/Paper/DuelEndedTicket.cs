using System;
using CoveredLot.Client.Chrome;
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
    /// The ticket on a duel's own page (docs/design-q198/pick/result.html), as large as the window: the player's half with the
    /// most bays they used at once, their opponent's beside it, the lot's par on a plate over the tear line between them, the
    /// foot with what the duel made of the rating, and the stamp across the halves. The half that lost is dull. While the
    /// opponent's half is still to come its place is dashed on the ground, and says what the duel waits for; when none came
    /// it is torn out, and the stamp lies on the foot. On a wide window the foot stands beside the halves. Once both have
    /// played, the foot of each half has a place for the ready-made line that its player says to the other (Q232). The sheet
    /// has the sizes; a ticket is made anew for each page and each size of the paper.
    /// </summary>
    public sealed class DuelEndedTicket : VisualElement
    {
        /// <summary>How far the corners of the par's plate are cut.</summary>
        private const float ParCorner = 5f;

        /// <summary>The arrow's stroke on its 24-unit square, as the design's SVG gives it.</summary>
        private const float ArrowStroke = 2.3f;

        private readonly Ink _ink;
        private readonly TicketForm _form;

        /// <summary>Over the free place: who is to come. Nothing stands over one that was torn out.</summary>
        private readonly Label _awaited = PaperText.Print(StyleNames.EndedAwaited, string.Empty);

        /// <param name="ink">The design's colours.</param>
        /// <param name="duel">What the page says of the duel.</param>
        /// <param name="form">The size of the paper.</param>
        /// <param name="sayALine">Offers the lines, on a press on the free place for the player's own.</param>
        public DuelEndedTicket(Ink ink, DuelEndedPicture duel, TicketForm form, Action sayALine)
        {
            _ink = ink;
            _form = form;
            AddToClassList(StyleNames.EndedTicket);
            pickingMode = PickingMode.Ignore;
            bool isAlone = duel.Other is not OtherHalfPicture.Theirs;
            EnableInClassList(StyleNames.EndedAlone, isAlone);
            EnableInClassList(StyleNames.EndedTorn, duel.Other is OtherHalfPicture.TornOff);
            EnableInClassList(StyleNames.EndedWon, duel.Outcome == Option.Some(DuelOutcome.Won));
            EnableInClassList(StyleNames.EndedLost, duel.Outcome == Option.Some(DuelOutcome.Lost));

            VisualElement mine = HalfOf(duel.Mine);
            mine.AddToClassList(StyleNames.EndedMine);
            Add(PaperOf(duel, mine, FootOf(duel.Foot)));
            if (duel.Par.TryGet(out string? par))
            {
                (isAlone ? mine : this).Add(new InkPlate(ink, StyleNames.EndedPar, par, ParCorner));
            }

            if (duel.Stamp.TryGet(out DuelStampPicture? stamp))
            {
                bool standsOnTheFootsSide = isAlone && form == TicketForm.Wide;
                Add(Classed.Box(StyleNames.EndedMark, StampFigure.Of(stamp, inOneLine: !standsOnTheFootsSide)));
            }

            if (duel.Lines.TryGet(out DuelLinesPicture? lines))
            {
                AddLines(lines, sayALine);
            }
        }

        private bool IsLarge => _form is TicketForm.Square or TicketForm.Wide;

        /// <summary>Says this over the free place.</summary>
        public void SayOverTheFreePlace(string word) => _awaited.text = word;

        /// <summary>What the two have said, each at the foot of their own half. The ticket has room for both from the start, so that nothing moves when a line comes in.</summary>
        private void AddLines(DuelLinesPicture lines, Action sayALine)
        {
            VisualElement mine = lines.Mine.TryGet(out LinePicture? said) ? StampFigure.Of(said) : new LinePlace(lines.SayIt, sayALine);
            AddToClassList(StyleNames.EndedLined);
            Add(Classed.Box(StyleNames.EndedMyLine, mine));
            if (lines.Theirs.TryGet(out LinePicture? heard))
            {
                Add(Classed.Box(StyleNames.EndedTheirLine, StampFigure.Of(heard)));
            }
        }

        private TicketPaper PaperOf(DuelEndedPicture duel, VisualElement mine, VisualElement foot) => duel.Other switch
        {
            OtherHalfPicture.Theirs theirs => PaperOfBoth(duel.Outcome, mine, HalfOf(theirs.Half), foot),
            OtherHalfPicture.Asked => PaperOfOne(mine, FreePlace(string.Empty, ReadOnlyArray.Empty<string>(), ReadOnlyArray.Empty<string>()), MissingStub.NotPrinted, foot),
            OtherHalfPicture.Free free => PaperOfOne(mine, FreePlace(free.Heading, free.Sentence, free.After), MissingStub.NotPrinted, foot),
            OtherHalfPicture.TornOff torn => PaperOfOne(mine, FreePlace(string.Empty, torn.Why, torn.RatingStays), MissingStub.TornOut, foot),
            _ => throw new ArgumentOutOfRangeException(nameof(duel), "The ticket has no such other half."),
        };

        private TicketPaper PaperOfBoth(Option<DuelOutcome> outcome, VisualElement mine, VisualElement theirs, VisualElement foot)
        {
            theirs.AddToClassList(StyleNames.EndedTheirs);
            Option<VisualElement> lost = outcome.TryGet(out DuelOutcome how) ? DuelHalves.LostOne(how, mine, theirs) : Option.None<VisualElement>();
            TicketPaper paper = PaperWith(mine, theirs, foot);
            paper.Dull = lost;
            paper.DarklyTorn = lost.HasValue ? Option.Some(theirs) : Option.None<VisualElement>();
            paper.MakeOf(mine, theirs, foot);
            return paper;
        }

        private TicketPaper PaperOfOne(VisualElement mine, VisualElement freePlace, MissingStub why, VisualElement foot)
        {
            TicketPaper paper = PaperWith(mine, freePlace, foot);
            paper.MakeOf(mine, foot);
            paper.LeaveOut(freePlace, why);
            return paper;
        }

        private TicketPaper PaperWith(VisualElement mine, VisualElement beside, VisualElement foot)
        {
            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.EndedPaper);
            paper.Add(Classed.Box(StyleNames.EndedHalves, mine, beside));
            paper.Add(foot);
            return paper;
        }

        /// <summary>A player's half: their name with the sign beside it, over their bays or the two words of a try without any.</summary>
        private VisualElement HalfOf(DuelHalfPicture player)
        {
            VisualElement who = Classed.Box(StyleNames.EndedWho, PaperText.Fitted(StyleNames.EndedName, player.Name));
            if (player.Sign.TryGet(out Icon sign))
            {
                who.Add(LeaguePrint.SignFigure(sign, IsLarge ? 24f : 17f));
            }

            VisualElement half = Classed.Box(StyleNames.EndedHalf, who);
            switch (player.Try)
            {
                case TryPicture.Bays bays:
                    half.Add(PaperText.Print(StyleNames.EndedBays, bays.Figure));
                    half.Add(PaperText.Caption(bays.Word));
                    break;
                case TryPicture.Words words:
                    VisualElement print = PaperText.Lines(StyleNames.EndedWords, new[] { words.Top, words.Bottom });
                    print.EnableInClassList(StyleNames.EndedWordsLong, words.IsLong);
                    half.Add(print);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(player), "A half has no print for this kind of try.");
            }

            return half;
        }

        private VisualElement FreePlace(string awaited, ReadOnlyArray<string> sentence, ReadOnlyArray<string> after)
        {
            SayOverTheFreePlace(awaited);
            return Classed.Box(StyleNames.EndedFree, _awaited, PaperText.Lines(StyleNames.EndedSay, sentence), PaperText.Lines(StyleNames.EndedThen, after));
        }

        private VisualElement FootOf(DuelFootPicture foot) => foot switch
        {
            DuelFootPicture.RatingChanged rating => Classed.Box(StyleNames.EndedFoot, PaperText.Print(StyleNames.DuelHeading, rating.Heading), FiguresOf(rating)),
            DuelFootPicture.RatingKept kept => Classed.Box(StyleNames.EndedFoot, PaperText.Balanced(StyleNames.EndedKept, kept.Sentence)),
            DuelFootPicture.Headline headline => Classed.Box(StyleNames.EndedFoot, PaperText.Lines(StyleNames.EndedHeadline, headline.LinesOn(_form))),
            DuelFootPicture.Bare => Classed.Box(StyleNames.EndedFoot),
            _ => throw new ArgumentOutOfRangeException(nameof(foot), "The ticket has no such foot."),
        };

        /// <summary>The rating before the duel, an arrow to the one after it, and the change, which gives way when a first duel's is a large one.</summary>
        private VisualElement FiguresOf(DuelFootPicture.RatingChanged rating) => Classed.Box(
            StyleNames.EndedRating,
            PaperText.Print(StyleNames.EndedBefore, rating.Before),
            new IconFigure(Icon.Next, ArrowSize(), ArrowStroke, IconStroke.Round),
            PaperText.Print(StyleNames.EndedAfter, rating.After),
            PaperText.Fitted(StyleNames.EndedChange, rating.Change));

        private float ArrowSize() => _form switch
        {
            TicketForm.Wide => 34f,
            TicketForm.Square => 28f,
            _ => 20f,
        };
    }
}

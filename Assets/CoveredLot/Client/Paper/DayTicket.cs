using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The day's ticket on the Daily Lot's page (docs/design-q198/pick/daily.html): its date, the largest thing on the
    /// screen; what the player should know before the try, or what came of it; everyone's first tries once the player's has
    /// ended; and the player's days. The covered lot lies over the paper's edge until then, and a stamp over the date from
    /// then on. On a phone and a tall window its stubs hang one under the other; on a square window it lies open, two over
    /// two, and on a wide one its three stand side by side. The sheet has the sizes; a ticket is made anew for each page and
    /// each size of the paper.
    /// </summary>
    public sealed class DayTicket : VisualElement
    {
        /// <summary>The most figures a total has at its full size, where the totals stand alone.</summary>
        private const int FiguresOfFullSize = 2;

        private readonly Ink _ink;
        private readonly TicketForm _form;

        public DayTicket(Ink ink, DailyPicture picture, TicketForm form)
        {
            _ink = ink;
            _form = form;
            AddToClassList(StyleNames.DailyTicket);
            pickingMode = PickingMode.Ignore;
            Add(PaperOf(picture));
            Add(OverThePaper(picture.Face));
        }

        private bool HangsInOneColumn => _form is TicketForm.Phone or TicketForm.Split or TicketForm.Tall;

        /// <summary>
        /// The paper with its stubs. Before the try has ended a wide window's words stand in the middle stub, under the
        /// covered lot, which on a square window has the middle stub to itself; the other windows have no middle stub yet.
        /// </summary>
        private TicketPaper PaperOf(DailyPicture picture)
        {
            bool hasEnded = picture.Everyone.TryGet(out EveryonePicture? everyone);
            VisualElement date = DateOf(picture);
            VisualElement words = Classed.Box(StyleNames.DailyWords);
            VisualElement middle = Classed.Box(StyleNames.DailyMiddle);
            VisualElement days = DaysOf(picture.Days);
            bool wordsStandInTheMiddle = _form == TicketForm.Wide && !hasEnded;
            AddWords(wordsStandInTheMiddle ? middle : words, picture.Face);
            if (everyone is not null)
            {
                AddEveryone(middle, everyone);
            }

            VisualElement front = Classed.Box(StyleNames.DailyFront, date);
            if (!wordsStandInTheMiddle)
            {
                front.Add(words);
            }

            bool hasAMiddleStub = hasEnded || !HangsInOneColumn;
            VisualElement rest = Classed.Box(StyleNames.DailyRest);
            if (hasAMiddleStub)
            {
                rest.Add(middle);
            }

            rest.Add(days);
            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.DailyPaper);
            paper.Add(front);
            paper.Add(rest);
            if (_form == TicketForm.Square)
            {
                paper.MakeOf(date, words, middle, days);
            }
            else if (hasAMiddleStub)
            {
                paper.MakeOf(front, middle, days);
            }
            else
            {
                paper.MakeOf(front, days);
            }

            return paper;
        }

        private static VisualElement DateOf(DailyPicture picture)
        {
            VisualElement date = Classed.Box(StyleNames.DailyDate);
            AddFitted(StyleNames.DailyWeekday, picture.Weekday);
            AddFitted(StyleNames.DailyNumber, picture.DayOfMonth);
            AddFitted(StyleNames.DailyMonth, picture.Month);
            return date;

            void AddFitted(string className, string text)
            {
                var line = new FittedLabel(className);
                line.Show(text);
                date.Add(line);
            }
        }

        /// <summary>The covered lot with its gold, or the stamp of how the day went.</summary>
        private VisualElement OverThePaper(DailyFacePicture face) => face switch
        {
            DailyFacePicture.Covered covered => LotWith(covered.GoldTag),
            DailyFacePicture.TryOpen open => LotWith(open.GoldTag),
            DailyFacePicture.Solved solved => Classed.Box(StyleNames.DailyMark, StampFigure.WithStars(solved.Win.Stamp, solved.Win.Stars)),
            DailyFacePicture.NotSolved unsolved => Classed.Box(StyleNames.DailyMark, StampFigure.Quiet(unsolved.Stamp)),
            DailyFacePicture.SolvedLater later => Classed.Box(StyleNames.DailyMark, StampFigure.WithStars(later.Win.Stamp, later.Win.Stars, later.Under)),
            _ => throw new ArgumentOutOfRangeException(nameof(face), "Nothing lies over the paper for this face of the day."),
        };

        private VisualElement LotWith(string gold)
        {
            var tag = new CreamTag(_ink, StyleNames.GoldTag, gold);
            return Classed.Box(StyleNames.DailyLot, new CoveredLotFigure(_ink), tag);
        }

        private void AddWords(VisualElement stub, DailyFacePicture face)
        {
            switch (face)
            {
                case DailyFacePicture.Covered covered:
                    VisualElement tries = PaperText.Lines(StyleNames.DailyLines, new[] { covered.FirstTryCounts, covered.LaterTries });
                    tries.AddToClassList(StyleNames.PaperSay);
                    stub.Add(Classed.Box(StyleNames.DailyText, PaperText.Sentence(StyleNames.PaperBold, covered.SameForAll), tries));
                    break;
                case DailyFacePicture.TryOpen open:
                    VisualElement cry = Classed.Box(
                        StyleNames.DailyText,
                        PaperText.Print(StyleNames.DailyCry, open.OpenStart),
                        PaperText.Print(StyleNames.DailyCry, open.OpenEnd),
                        PaperText.Sentence(StyleNames.PaperBold, open.FinishToday));
                    cry.AddToClassList(StyleNames.DailyOpen);
                    stub.Add(cry);
                    break;
                case DailyFacePicture.Solved solved:
                    stub.Add(ResultOf(solved.Win));
                    break;
                case DailyFacePicture.NotSolved unsolved:
                    AddParAndWhatIsLeft(stub, unsolved);
                    break;
                case DailyFacePicture.SolvedLater later:
                    stub.Add(ResultOf(later.Win));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(face), "The ticket has no words for this face of the day.");
            }
        }

        /// <summary>What the win came to: its bays, the par, and its gold, a coin for each star.</summary>
        private VisualElement ResultOf(DailyWinPicture win) => Classed.Box(
            StyleNames.DailyResult,
            Classed.Box(
                StyleNames.DailyPairs,
                Classed.Box(StyleNames.DailyPair, PaperText.Figure(win.Bays), PaperText.Caption(win.BaysWord)),
                Classed.Box(StyleNames.DailyPair, PaperText.Caption(win.ParWord), PaperText.Figure(win.Par))),
            Classed.Box(StyleNames.DailyPair, CoinsFor(win.Stars), PaperText.Figure(win.Gold), PaperText.Caption(win.GoldWord)));

        private CoinsFigure CoinsFor(StarRating stars) => new(_ink, ReadOnlyArray.Of((int)stars));

        /// <summary>
        /// Par, a pair as the win's are, and what a later try still earns. On the one hanging ticket par stands on the month's
        /// line, over this stub, so it is placed from the stub itself; on the open ones it stands before the sentence.
        /// </summary>
        private void AddParAndWhatIsLeft(VisualElement stub, DailyFacePicture.NotSolved unsolved)
        {
            VisualElement par = Classed.Box(StyleNames.DailyPair, PaperText.Caption(unsolved.ParWord), PaperText.Figure(unsolved.Par));
            par.AddToClassList(StyleNames.DailyPar);
            VisualElement left = PaperText.Lines(StyleNames.DailyCounts, WhatIsLeftInLines(unsolved));
            if (HangsInOneColumn)
            {
                stub.Add(left);
                stub.Add(par);
                return;
            }

            stub.Add(Classed.Box(StyleNames.DailyAside, par, left));
        }

        /// <summary>The sentence's three parts, each on a line on a square window; the last two on one on a wide one; and all on one on the hanging ticket.</summary>
        private string[] WhatIsLeftInLines(DailyFacePicture.NotSolved unsolved) => _form switch
        {
            TicketForm.Square => new[] { unsolved.LaterEarnsStart, unsolved.LaterEarnsDay, unsolved.LaterEarnsGold },
            TicketForm.Wide => new[] { unsolved.LaterEarnsStart, unsolved.LaterEarnsDay + " " + unsolved.LaterEarnsGold },
            _ => new[] { unsolved.LaterEarnsStart + " " + unsolved.LaterEarnsDay + " " + unsolved.LaterEarnsGold },
        };

        private void AddEveryone(VisualElement middle, EveryonePicture everyone)
        {
            switch (everyone)
            {
                case EveryonePicture.Figures figures:
                    middle.Add(Classed.Box(
                        StyleNames.DailyPercent,
                        PaperText.Print(StyleNames.DailyPercentFigure, figures.Percent),
                        PaperText.Caption(figures.SolvedIt)));
                    middle.Add(new TriesChart(_ink, figures, _form));
                    break;
                case EveryonePicture.Later later:
                    middle.Add(PaperText.Sentence(StyleNames.DailyFiguresLine, later.Line));
                    break;
                case EveryonePicture.NotCounted notCounted:
                    middle.Add(PaperText.Sentence(StyleNames.DailyFiguresLine, notCounted.Line));
                    break;
                case EveryonePicture.Deleted deleted:
                    middle.Add(PaperText.Sentence(StyleNames.DailyFiguresLine, deleted.Line));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(everyone), "The ticket has no stub for these figures.");
            }
        }

        /// <summary>
        /// The player's days: the row of seven, the totals, and the reward, which on the first day stands beside the one total.
        /// With the streak off the totals stand alone, large.
        /// </summary>
        private VisualElement DaysOf(DailyDaysPicture days)
        {
            VisualElement stub;
            switch (days)
            {
                case DailyDaysPicture.FirstDay first:
                    VisualElement total = Classed.Box(StyleNames.DailyTotals, MainTotalOf(first.Solved, first.SolvedWords));
                    AddReward(total, first.Reward);
                    stub = Classed.Box(StyleNames.DailyDays, RowOf(first.Row, showsPoints: false), total);
                    break;
                case DailyDaysPicture.Running running:
                    stub = Classed.Box(StyleNames.DailyDays, RowOf(running.Row, showsPoints: true), new FittedBox(StyleNames.DailyTotals, TotalsOf(running)));
                    AddReward(stub, running.Reward);
                    break;
                case DailyDaysPicture.Totals alone:
                    stub = Classed.Box(StyleNames.DailyDays, new FittedBox(StyleNames.DailySumsPlace, SumsOf(alone)));
                    AddReward(stub, alone.Reward);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(days), "The ticket has no stub for these days.");
            }

            return stub;
        }

        /// <summary>The seven days, each its name over its hole, and over its points in a row that shows them, one without any left blank.</summary>
        private VisualElement RowOf(ReadOnlyArray<DailyDayPicture> days, bool showsPoints)
        {
            VisualElement row = Classed.Box(StyleNames.DailyWeek);
            foreach (DailyDayPicture day in days)
            {
                var hole = new HoleFigure(_ink);
                hole.Show(day.Hole);
                VisualElement column = Classed.Box(StyleNames.DailyDay, PaperText.Caption(day.Name), hole);
                column.EnableInClassList(StyleNames.DailyToday, day.IsToday);
                if (showsPoints)
                {
                    column.Add(PaperText.Print(StyleNames.DailyPoints, day.Points.Or(string.Empty)));
                }

                row.Add(column);
            }

            return row;
        }

        /// <summary>The three totals of a player with their streak on, which together can be wider than the stub from a hundred days on.</summary>
        private static VisualElement TotalsOf(DailyDaysPicture.Running running) => Classed.Box(
            StyleNames.DailyTotalsRow,
            MainTotalOf(running.Solved, running.SolvedWords),
            Classed.Box(StyleNames.DailyTotal, PaperText.Figure(running.InARow), WordsOf(running.InARowWords)),
            Classed.Box(StyleNames.DailyTotal, WordsOf(ReadOnlyArray.Of(running.BestWord)), PaperText.Figure(running.Best)));

        private static VisualElement MainTotalOf(string figure, ReadOnlyArray<string> words)
        {
            VisualElement total = Classed.Box(StyleNames.DailyTotal, PaperText.Figure(figure), WordsOf(words));
            total.AddToClassList(StyleNames.DailyTotalMain);
            return total;
        }

        /// <summary>The two totals that stand alone, each large over its word.</summary>
        private static VisualElement SumsOf(DailyDaysPicture.Totals alone)
        {
            VisualElement solved = SumOf(alone.Solved, alone.SolvedWord);
            solved.AddToClassList(StyleNames.DailySumMain);
            VisualElement sums = Classed.Box(StyleNames.DailySums, solved, SumOf(alone.Best, alone.BestWord));
            sums.EnableInClassList(StyleNames.DailySumsLong, alone.Solved.Length > FiguresOfFullSize || alone.Best.Length > FiguresOfFullSize);
            return sums;
        }

        private static VisualElement SumOf(string figure, string word) =>
            Classed.Box(StyleNames.DailySum, PaperText.Print(StyleNames.DailySumFigure, figure), PaperText.Caption(word));

        /// <summary>A total's words, one under the other.</summary>
        private static VisualElement WordsOf(ReadOnlyArray<string> words)
        {
            VisualElement stack = Classed.Box(StyleNames.DailyTotalWords);
            foreach (string word in words)
            {
                stack.Add(PaperText.Caption(word));
            }

            return stack;
        }

        private static void AddReward(VisualElement place, Option<RewardLine> reward)
        {
            if (reward.TryGet(out RewardLine? line))
            {
                VisualElement print = PaperText.Lines(StyleNames.DailyReward, new[] { line.Days, line.Given });
                print.AddToClassList(StyleNames.PaperSay);
                place.Add(print);
            }
        }
    }
}

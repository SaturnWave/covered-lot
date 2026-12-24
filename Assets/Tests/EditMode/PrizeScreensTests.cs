using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Prize;
using CoveredLot.Core.Development;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The card of a ground that the Daily Lot has just given (Q222, drawn as Q229 approved), for the players of
    /// <see cref="PrizeSamples"/>: it says how many days gave which ground, with a hole for each day where the ticket has the
    /// room, and lays the ground under the lots or leaves them as they are, before the day's page follows. Its board hangs
    /// where it is drawn, and in a window that leaves it less room it is smaller and covers nothing.
    /// </summary>
    [HostileCulture]
    public sealed class PrizeScreensTests : PaperScreensFixture
    {
        /// <summary>How far two things may lie from where they belong: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        /// <summary>How far a place may lie from the drawing's, whose boxes were read in whole units: on the tablet a pixel is two thirds of one.</summary>
        private const float FromTheDrawing = 2f;

        private static readonly PaperWindow[] Windows = PaperWindow.All.Concat(PaperWindow.Narrower).Append(PaperWindow.PhoneBetweenBars).ToArray();

        /// <summary>Where the middle between the board's eyelets is drawn, for each card in the windows of <see cref="PaperWindow.All"/>.</summary>
        private static IEnumerable<TestCaseData> DrawnHooks()
        {
            yield return Drawn(PrizeSample.Week, (180f, 243f), (198f, 216f), (250f, 207f));
            yield return Drawn(PrizeSample.Month, (180f, 241f), (198f, 212f), (250f, 180f));
            yield return Drawn(PrizeSample.Hundred, (180f, 250f), (198f, 223f), (250f, 219f));
            yield return Drawn(PrizeSample.Year, (180f, 248f), (198f, 221f), (250f, 216f));

            static TestCaseData Drawn(PrizeSample sample, params (float X, float Y)[] underATicket) =>
                new(sample, underATicket.Concat(new[] { (574f, 48f), (617f, 48f), (846f, 44f) }).ToArray());
        }

        [TestCase(PrizeSample.Week, "DAILY LOT 7 DAYS SOLVED COBBLE +100 GOLD It is yours for good. USE IT KEEP CONCRETE")]
        [TestCase(PrizeSample.Month, "DAILY LOT 30 DAYS SOLVED TIMBER +300 GOLD It is yours for good. USE IT KEEP CONCRETE")]
        [TestCase(PrizeSample.Hundred, "DAILY LOT 100 DAYS SOLVED MARBLE +1,000 GOLD It is yours for good. USE IT KEEP TIMBER")]
        [TestCase(PrizeSample.Year, "DAILY LOT 365 DAYS SOLVED BRASS +3,650 GOLD It is yours for good. USE IT KEEP MARBLE")]
        public void The_card_says_which_ground_so_many_days_gave(PrizeSample sample, string words)
        {
            ScreenHost host = ShowOnAPhone(At(sample));

            // A raised name is a pile of its own copies.
            Assert.That(string.Join(" ", ShownElements.LabelTexts(host.Prize).Distinct()), Is.EqualTo(words));
        }

        [Test]
        public void The_card_lies_whole_in_every_window([Values] PrizeSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = Show(At(sample), window);
                faults.AddRange(FaultsOf(host.Prize, window).Select(fault => "at " + window + " " + fault));
                faults.AddRange(GoldOf(host).Where(gold => !window.HoldsClear(gold.worldBound)).Select(gold => "at " + window + " runs off the window: " + gold));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [TestCaseSource(nameof(DrawnHooks))]
        public void The_board_hangs_where_the_drawing_has_it(PrizeSample sample, (float X, float Y)[] drawn)
        {
            foreach ((PaperWindow window, (float x, float y)) in PaperWindow.All.Zip(drawn, (window, hook) => (window, hook)))
            {
                ScreenHost host = Show(At(sample), window);
                Vector2 hook = LaidOutAt(TheOne(host.Prize, StyleNames.PrizeHook), host);
                HangingBoard board = host.Prize.Q<HangingBoard>();

                Assert.That(hook.x, Is.EqualTo(x).Within(FromTheDrawing), "from the left at " + window);
                Assert.That(hook.y, Is.EqualTo(y).Within(FromTheDrawing), "from the top at " + window);
                Assert.That(board.resolvedStyle.scale.value.x, Is.EqualTo(1f), "how large the board is against the drawing's at " + window);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The tops of the sentence, on an open ticket of its print, and of the two plates.</summary>
        [TestCase("phone", 617f, 648f, 731f)]
        [TestCase("split", 557f, 588f, 671f)]
        [TestCase("tablet-up", 567f, 600f, 683f)]
        [TestCase("inner-up", 512f, 588f, 671f)]
        [TestCase("inner-side", 509f, 588f, 671f)]
        [TestCase("tablet-side", 521f, 600f, 683f)]
        public void What_stands_at_the_foot_lies_where_the_drawing_has_it(string name, float sentence, float use, float keep)
        {
            PaperWindow window = PaperWindow.All.Single(drawn => drawn.ToString() == name);
            ScreenHost host = Show(At(PrizeSample.Month), window);
            float[] plates = Plates(host.Prize, StyleNames.WordPlate).Select(plate => plate.worldBound.yMin).ToArray();

            Assert.That(TheOne(host.Prize, StyleNames.PrizeTheirs).worldBound.yMin, Is.EqualTo(sentence).Within(FromTheDrawing), "the sentence's top");
            Assert.That(plates, Is.EqualTo(new[] { use, keep }).Within(FromTheDrawing), "the plates' tops");
        }

        /// <summary>The board ends over the sentence under a phone's ticket, and on an open one's right half.</summary>
        [Test]
        public void The_board_covers_nothing_but_its_own_paper([Values] PrizeSample sample)
        {
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = Show(At(sample), window);
                Rect board = host.Prize.Q<PrizeBoard>().worldBound;
                Rect[] halves = ShownElements.WithClass(host.Prize, StyleNames.PrizeGround).Select(half => half.worldBound).ToArray();
                Rect[] print = PrintOf(host).Select(line => line.worldBound).ToArray();
                Rect[] plates = Plates(host.Prize, StyleNames.WordPlate).Select(plate => plate.worldBound).ToArray();
                Rect[] hanging = GoldOf(host).Select(gold => gold.worldBound).Append(board).ToArray();

                Assert.That(print.Length, Is.GreaterThanOrEqualTo(4), "the premise: the lines of print at " + window);
                Assert.That(hanging.SelectMany(part => print.Concat(plates).Where(other => LieOnEachOther(part, other))), Is.Empty, "the print and the plates that the board covers at " + window);
                Assert.That(halves.All(half => hanging.All(part => half.xMin < part.xMin && part.xMax < half.xMax && part.yMax < half.yMax)), Is.True, "whether it keeps on its half of the ticket at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void With_less_room_under_the_ticket_the_board_is_smaller_and_ends_over_the_sentence([Values] PrizeSample sample)
        {
            ScreenHost host = Show(At(sample), PaperWindow.PhoneBetweenBars);
            float scale = host.Prize.Q<HangingBoard>().resolvedStyle.scale.value.x;

            Assert.That(scale, Is.InRange(0.75f, 0.95f), "how large the board is against the drawing's");
            float gap = TheOne(host.Prize, StyleNames.PrizeTheirs).worldBound.yMin - host.Prize.Q<PrizeBoard>().worldBound.yMax;
            Assert.That(gap, Is.InRange(1f, 5f), "the room between its foot and the sentence");
        }

        /// <summary>Beside the figure its two words are as wide as each other; under it and on an open ticket every line is as wide as the print's column.</summary>
        [Test]
        public void The_print_fills_the_ticket_from_side_to_side([Values] PrizeSample sample)
        {
            foreach (PaperWindow window in PaperWindow.All)
            {
                ScreenHost host = Show(At(sample), window);
                Label figure = TheLine(host, StyleNames.PrizeFigure);
                Label[] words = ShownElements.WithClass(host.Prize, StyleNames.PrizeWord).Cast<Label>().ToArray();
                bool liesOpen = ShownElements.WithClass(host.Prize, StyleNames.PrizeGround).Count > 0;
                float column = TheOne(host.Prize, StyleNames.PrizeDone).contentRect.width;

                if (words.Length == 2)
                {
                    Assert.That(WidthOfWords(words[0]), Is.EqualTo(WidthOfWords(words[1])).Within(3f), "the first word against the second at " + window);
                    Assert.That(words[0].layout.xMin + words[0].parent.layout.xMin - WidthOfWords(figure) - figure.layout.xMin, Is.InRange(4f, 22f), "the room between the figure and them at " + window);
                }
                else
                {
                    Assert.That(WidthOfPrint(words.Single()), Is.EqualTo(column).Within(0.03f * column), "the words' line at " + window);
                }

                if (words.Length == 1 && sample != PrizeSample.Week)
                {
                    Assert.That(WidthOfPrint(figure), Is.EqualTo(column).Within(0.03f * column), "the figure at " + window);
                }

                if (liesOpen)
                {
                    Assert.That(WidthOfPrint(TheLine(host, StyleNames.PrizeHead)), Is.EqualTo(column).Within(0.03f * column), "the heading at " + window);
                    Assert.That(WidthOfPrint(TheLine(host, StyleNames.PrizeTheirs)), Is.EqualTo(column).Within(0.03f * column), "the sentence at " + window);
                }

                host.RemoveFromHierarchy();
            }
        }

        /// <summary>Beside the name lie the holes for the ropes, but on a square window's board, which has the name under them.</summary>
        [Test]
        public void The_ground_s_name_lies_between_the_ropes([Values] PrizeSample sample)
        {
            foreach (PaperWindow window in PaperWindow.All)
            {
                ScreenHost host = Show(At(sample), window);
                Label name = ShownElements.WithClass(host.Prize, StyleNames.HangingPrint).Cast<Label>().Last();
                BoardMeasures board = BoardMeasures.For(window.Shape, SkinOf(sample));

                Assert.That(name.ClassListContains(StyleNames.HangingRaised), Is.False, "the premise: whether the line on top is one of the copies at " + window);
                Assert.That(WidthOfWords(name), Is.LessThan(board.Size.x - 12f), "the name, on the board at " + window);
                if (board.Name == board.Holes)
                {
                    Assert.That(WidthOfWords(name) / 2f, Is.LessThan(board.Eyelet - (17f * board.Unit) - 2f), "half the name, against the hole beside it at " + window);
                }

                host.RemoveFromHierarchy();
            }
        }

        [TestCase(PrizeSample.Week, 7)]
        [TestCase(PrizeSample.Month, 30)]
        [TestCase(PrizeSample.Hundred, 0)]
        [TestCase(PrizeSample.Year, 0)]
        public void A_phone_s_ticket_has_a_hole_for_every_day_of_a_month(PrizeSample sample, int holes)
        {
            ScreenHost host = ShowOnAPhone(At(sample));

            Assert.That(host.Prize.Query<PunchedDays>().ToList().Sum(punched => punched.Count), Is.EqualTo(holes));
        }

        [Test]
        public void An_open_ticket_has_one_for_every_day_of_a_year([Values] PrizeSample sample)
        {
            ScreenHost host = Show(At(sample), PaperWindow.TabletSide);

            Assert.That(host.Prize.Q<PunchedDays>().Count.ToString(), Is.EqualTo(TheLine(host, StyleNames.PrizeFigure).text));
        }

        [Test]
        public void USE_IT_lays_the_ground_under_the_lots_and_the_day_s_page_follows([Values] PrizeSample sample)
        {
            ScreenHost host = ShowOnAPhone(At(sample));

            ClickReading(simulate, host, host.Prize, "USE IT");

            Assert.That(host.Ink.Laid, Is.EqualTo(SkinOf(sample)), "the skin the lots have");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page shows");
            Assert.That(Shows(host, StyleNames.PrizePage), Is.False, "whether the card still shows");
        }

        [Test]
        public void The_other_plate_leaves_the_lots_as_they_are_and_the_card_is_not_shown_again()
        {
            ScreenHost host = ShowOnAPhone(At(PrizeSample.Month));

            ClickReading(simulate, host, host.Prize, "KEEP CONCRETE");
            bool followed = Shows(host, StyleNames.Daily);
            Click(simulate, host, host.Daily.Q<PaperBar>(), StyleNames.Press4);
            bool isHome = Shows(host, StyleNames.Home);
            host.Navigator.ShowDaily();
            host.Repaint();
            Settle(simulate, host);

            Assert.That(host.Ink.Laid, Is.EqualTo(LotSkin.Concrete), "the skin the lots have");
            Assert.That(followed, Is.True, "whether the day's page followed");
            Assert.That(isHome, Is.True, "the premise: whether the way back led home");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page shows at once the next time");
        }

        [Test]
        public void The_card_is_printed_anew_when_the_window_becomes_another()
        {
            ScreenHost host = ShowOnAPhone(At(PrizeSample.Month));
            int before = ShownElements.WithClass(host.Prize, StyleNames.PrizeGround).Count;

            panelSize = PaperWindow.TabletSide.Size;
            Settle(simulate, host);

            Assert.That(before, Is.EqualTo(0), "the premise: the right halves of a phone's ticket");
            Assert.That(ShownElements.WithClass(host.Prize, StyleNames.PrizeGround).Count, Is.EqualTo(1), "the right halves of an open one");
        }

        /// <summary>How wide a line is without the blank beside its first and last letters: its margin hangs the first one's out over the column's side.</summary>
        private static float WidthOfPrint(Label line) => WidthOfWords(line) + (2f * line.resolvedStyle.marginLeft);

        private static LotSkin SkinOf(PrizeSample sample) => sample switch
        {
            PrizeSample.Week => LotSkin.Cobble,
            PrizeSample.Month => LotSkin.Timber,
            PrizeSample.Hundred => LotSkin.Marble,
            PrizeSample.Year => LotSkin.Brass,
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "This sample has no prize."),
        };

        private static Label TheLine(ScreenHost host, string className) => (Label)TheOne(host.Prize, className);

        /// <summary>The coins and the tag on the board.</summary>
        private static IEnumerable<VisualElement> GoldOf(ScreenHost host) =>
            new VisualElement[] { host.Prize.Q<CoinsFigure>(), host.Prize.Q<CreamTag>() };

        /// <summary>The lines on the ticket and under it, but for the name and the sum on the board.</summary>
        private static List<Label> PrintOf(ScreenHost host) => ShownElements.OfType<Label>(host.Prize)
            .Where(label => label.GetFirstAncestorOfType<PrizeBoard>() is null && label.GetFirstAncestorOfType<PlateButton>() is null)
            .ToList();

        /// <summary>Where an element is laid out in the window, before anything is turned.</summary>
        private static Vector2 LaidOutAt(VisualElement element, VisualElement within)
        {
            Vector2 at = Vector2.zero;
            for (VisualElement part = element; part != within; part = part.hierarchy.parent)
            {
                at += part.layout.position;
            }

            return at;
        }

        private static bool LieOnEachOther(Rect one, Rect other) =>
            Math.Min(one.xMax, other.xMax) - Math.Max(one.xMin, other.xMin) > Rounding && Math.Min(one.yMax, other.yMax) - Math.Max(one.yMin, other.yMin) > Rounding;
    }
}

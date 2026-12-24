using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Development;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The ready-made lines that a duel's two can say to each other (Q232), driven as a player drives them, for the picked
    /// design's own player (<see cref="DuelSamples"/>): the free place on the ticket offers six rubber stamps, a pressed one stays
    /// down until the server has answered, and a line that finds no connection is offered once more. In every window the stamps
    /// lie whole and off the fold, and what the two have said lies clear of the rest of the ticket. The settings switch it all off.
    /// </summary>
    [HostileCulture]
    public sealed class DuelLinesScreensTests : PaperScreensFixture
    {
        /// <summary>Shorter, and longer, than the server may take before the pressed stamp says it is being asked, in seconds.</summary>
        private const double ShortWait = 0.1;
        private const double LongWait = 1.2;

        /// <summary>The least that two shapes share when one is said to lie on the other, in square units.</summary>
        private const float Touch = 1f;

        /// <summary>How far an edge may lie off its place: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        private static readonly string[] Lines = { "WELL PLAYED", "GOOD DUEL", "TOUGH LOT", "THAT WAS TIGHT", "THANKS", "AGAIN SOON" };

        [Test]
        public void SAY_IT_offers_the_six_lines_and_BACK_puts_them_away()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Won));

            Press(host, TheOne(host.DuelEnded, StyleNames.LinePlace));
            List<string> heading = Texts(LinesSlipOf(host), StyleNames.SlipHeading);
            List<string> sentence = Texts(LinesSlipOf(host), StyleNames.SlipSentence);
            List<string> offered = LinesOffered(host);
            ClickReading(simulate, host, LinesSlipOf(host), "BACK");

            Assert.That(heading, Is.EqualTo(new[] { "FOR COPPER FINCH" }), "whom the lines are for");
            Assert.That(sentence, Is.EqualTo(new[] { "One line." }), "how many can be said");
            Assert.That(offered, Is.EqualTo(Lines), "what the stamps say");
            Assert.That(OffersLines(host), Is.False, "whether the slip still shows after BACK");
            Assert.That(Shows(host.DuelEnded, StyleNames.LinePlace), Is.True, "whether the player's place is still free");
        }

        [Test]
        public void Android_s_Back_puts_the_lines_away_and_then_leaves_the_page()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.ChoosingALine));

            host.Back();
            Settle(simulate, host);
            (bool Offers, bool Shows) first = (OffersLines(host), Shows(host, StyleNames.DuelEnded));
            host.Back();
            Settle(simulate, host);

            Assert.That(first, Is.EqualTo((false, true)), "whether the lines and the duel's page show after Back");
            Assert.That(Shows(host, StyleNames.Duels), Is.True, "whether the duels' page shows after Back once more");
        }

        [Test]
        public void A_pressed_line_stays_down_until_the_server_has_answered_and_nothing_else_takes_a_press()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.ChoosingALine));

            simulate.Click(StampReading(host, "TOUGH LOT"));
            simulate.FrameUpdate(ShortWait);
            List<string> soon = LinesOffered(host);
            List<string> down = ShownElements.WithClass(LinesSlipOf(host), StyleNames.Rubber)
                .Where(stamp => stamp.ClassListContains(StyleNames.PlateAsking)).Select(WordsOn).ToList();
            simulate.FrameUpdate(LongWait);
            Settle(simulate, host);
            List<string> late = LinesOffered(host);
            Press(host, StampReading(host, "WELL PLAYED"));
            ClickReading(simulate, host, LinesSlipOf(host), "BACK");

            Assert.That(down, Is.EqualTo(new[] { "TOUGH LOT" }), "the stamps that are down");
            Assert.That(soon, Is.EqualTo(Lines), "what the stamps say while the answer may still come at once");
            Assert.That(late, Is.EqualTo(new[] { "WELL PLAYED", "GOOD DUEL", "ONE MOMENT", "THAT WAS TIGHT", "THANKS", "AGAIN SOON" }), "what they say once it takes long");
            Assert.That(LinesOffered(host), Is.EqualTo(late), "what they say after a press on another one and on BACK");
        }

        [Test]
        public void Without_a_connection_the_line_can_be_said_once_more_or_not_at_all()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Won));

            Press(host, TheOne(host.DuelEnded, StyleNames.LinePlace));
            Press(host, StampReading(host, "WELL PLAYED"));
            VisualElement notice = SlipOver(host.DuelEnded);
            List<string> heading = Texts(notice, StyleNames.SlipHeading);
            List<string> plates = Texts(notice, StyleNames.ButtonLabel);
            bool offers = OffersLines(host);
            ClickReading(simulate, host, notice, "TRY AGAIN");
            List<string> again = Texts(notice, StyleNames.SlipHeading);
            ClickReading(simulate, host, notice, "BACK");

            Assert.That(heading, Is.EqualTo(new[] { "NO CONNECTION" }), "what the slip says");
            Assert.That(plates, Is.EqualTo(new[] { "TRY AGAIN", "BACK" }), "its plates");
            Assert.That(offers, Is.False, "whether the lines are still offered under it");
            Assert.That(again, Is.EqualTo(heading), "what it says after TRY AGAIN without a connection");
            Assert.That(Shows(host.DuelEnded, StyleNames.SlipCard), Is.False, "whether a slip shows after BACK");
            Assert.That(Shows(host.DuelEnded, StyleNames.LinePlace), Is.True, "whether the player's place is still free");
        }

        [Test]
        public void Each_one_s_line_stands_at_the_foot_of_their_own_half()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.LinesSaid));

            Assert.That(Texts(TheOne(host.DuelEnded, StyleNames.EndedMyLine), StyleNames.StampWord), Is.EqualTo(new[] { "GOOD", "DUEL" }), "the player's");
            Assert.That(Texts(TheOne(host.DuelEnded, StyleNames.EndedTheirLine), StyleNames.StampWord), Is.EqualTo(new[] { "WELL", "PLAYED" }), "their opponent's");
            Assert.That(Shows(host.DuelEnded, StyleNames.LinePlace), Is.False, "whether there is a free place besides");
        }

        [Test]
        public void DUEL_LINES_switched_OFF_takes_them_and_their_places_off_the_tickets_and_ON_brings_them_back()
        {
            ScreenHost host = ShowOnAPhone(AtHome(DailySample.NotPlayed, DuelSample.LinesSaid));

            Switch(host, "OFF");
            bool showsAnyOff = ShowsLinesOnTheNewestDuel(host);
            Switch(host, "ON");
            bool showsAnyOn = ShowsLinesOnTheNewestDuel(host);

            Assert.That(showsAnyOff, Is.False, "whether the ticket has a line or a place for one with the lines switched off");
            Assert.That(showsAnyOn, Is.True, "whether it has them again once they are switched on");
        }

        [Test]
        [LongerInSwedish]
        public void The_six_stamps_lie_whole_in_every_window_off_its_fold_and_hold_their_words()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every.Append(PaperWindow.PhoneBetweenBars))
            {
                ScreenHost host = Show(At(DuelSample.ChoosingALine), window);
                List<VisualElement> stamps = ShownElements.WithClass(LinesSlipOf(host), StyleNames.Rubber);
                Assert.That(stamps.Count, Is.EqualTo(Lines.Length), "the stamps at " + window);

                faults.AddRange(stamps.SelectMany(stamp => FaultsOf(stamp, stamps, window)).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(string.Join("\n", faults), Is.Empty);
        }

        /// <summary>
        /// Each small stamp, and the free place for one, lies on its own half of the ticket, and on nothing that stands there, the
        /// big stamp and the par's plate among it, however the duel ended.
        /// </summary>
        [Test]
        public void What_the_two_say_lies_clear_of_the_rest_of_the_ticket(
            [Values(DuelSample.Won, DuelSample.FirstWin, DuelSample.Lost, DuelSample.Drawn, DuelSample.NeitherSolved, DuelSample.FriendWon, DuelSample.LinesSaid)]
            DuelSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(At(sample), window);
                faults.AddRange(FaultsOfTheLinesOn(TheOne(host.DuelEnded, StyleNames.EndedTicket)).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(string.Join("\n", faults), Is.Empty);
        }

        /// <summary>
        /// The free place has its frame's cut corners whole, with half a dash on either side of each, and between two of them as
        /// many dashes as fit best: along each side all stand as far from each other, about two thicknesses of the line.
        /// </summary>
        [TestCase(104f, 45f, 2.6f, 7f)]
        [TestCase(112f, 47f, 2.6f, 7f)]
        [TestCase(104f, 49f, 3f, 8f)]
        [TestCase(120f, 57f, 3.2f, 9f)]
        public void The_dashes_of_the_free_place_turn_its_corners_whole_and_stand_as_far_apart_along_each_side(float width, float height, float line, float corner)
        {
            float cut = corner - (0.293f * line);
            var corners = new Vector2[8];
            var mesh = new FillMesh();
            Shapes.Octagon(corners, line / 2f, line / 2f, width - line, height - line, cut);

            List<Vector2[]> dashes = LinePlace.DashesOf(corners, line);
            List<List<float>> gaps = GapsBySide(dashes);

            Assert.That(dashes.Count(dash => dash.Length == 4), Is.EqualTo(4), "the dashes that turn a cut corner");
            Assert.That(dashes.Select(LengthOf), Is.All.EqualTo(2.8f * line).Within(1e-3f).Or.EqualTo((2.8f * line) + (cut * Mathf.Sqrt(2f))).Within(1e-3f), "the dashes' lengths");
            Assert.That(gaps.Count, Is.EqualTo(4), "the sides with gaps");
            Assert.That(gaps.Select(side => side.Max() - side.Min()), Is.All.LessThan(1e-3f), "by how much a side's gaps differ");
            Assert.That(gaps.SelectMany(side => side), Is.All.InRange(1.2f * line, 3.4f * line), "the gaps");
            Assert.That(dashes.Select(dash => Shapes.StrokeOutline(dash, line / 2f)).Where(outline => !mesh.Build(outline, outline.Length, Vector2.zero, Color.white)), Is.Empty, "the dashes that no mesh fills");
        }

        private static VisualElement LinesSlipOf(ScreenHost host) => TheOne(host.DuelEnded, StyleNames.LinesSlip);

        private static bool OffersLines(ScreenHost host) => Shows(host.DuelEnded, StyleNames.LinesSlip);

        /// <summary>What the slip's stamps say, in their order.</summary>
        private static List<string> LinesOffered(ScreenHost host) => ShownElements.WithClass(LinesSlipOf(host), StyleNames.Rubber).Select(WordsOn).ToList();

        private static VisualElement StampReading(ScreenHost host, string line) =>
            ShownElements.WithClass(LinesSlipOf(host), StyleNames.Rubber).Single(stamp => WordsOn(stamp) == line);

        private static string WordsOn(VisualElement stamp) => string.Join(" ", Texts(stamp, StyleNames.RubberWord));

        /// <summary>From the home: opens the settings, picks this for the lines, and goes back home.</summary>
        private void Switch(ScreenHost host, string choice)
        {
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            VisualElement row = SettingRow(host, "DUEL LINES");
            host.SettingsView.Q<ScrollView>(className: StyleNames.SettingsScroll).ScrollTo(row);
            Settle(simulate, host);
            ClickReading(simulate, host, row, choice);
            GoBack(host);
        }

        /// <summary>From the home and back there: whether the ticket of the newest duel that is over has a line, or a place for one.</summary>
        private bool ShowsLinesOnTheNewestDuel(ScreenHost host)
        {
            Press(host, host.Home.Query<HomeTicket>().ToList().Last());
            Press(host, ShownElements.WithClass(host.Duels, StyleNames.DuelRow)[0]);
            Assert.That(Shows(host, StyleNames.DuelEnded), Is.True, "whether the duel's page shows");
            bool shows = Shows(host.DuelEnded, StyleNames.EndedMyLine) || Shows(host.DuelEnded, StyleNames.EndedTheirLine);
            GoBack(host);
            GoBack(host);

            return shows;
        }

        private void GoBack(ScreenHost host)
        {
            host.Back();
            Settle(simulate, host);
        }

        /// <summary>What is wrong with where the stamp lies among the others in the window, and with its words.</summary>
        private static IEnumerable<string> FaultsOf(VisualElement stamp, IEnumerable<VisualElement> stamps, PaperWindow window)
        {
            string words = WordsOn(stamp);
            Rect bound = stamp.worldBound;
            VisualElement paper = stamp.GetFirstAncestorOfType<TicketPaper>();
            Rect onThePaper = stamp.ChangeCoordinatesTo(paper, new Rect(Vector2.zero, stamp.layout.size));
            if (!window.HoldsClear(bound))
            {
                yield return words + " runs off the window: " + bound;
            }

            if (window.FoldsThrough(bound))
            {
                yield return words + " lies on the fold: " + bound;
            }

            if (onThePaper.xMin < 0f || onThePaper.xMax > paper.layout.width || onThePaper.yMax > paper.layout.height)
            {
                yield return words + " runs off the paper of " + paper.layout.size + ": " + onThePaper;
            }

            foreach (VisualElement other in stamps.Where(other => other != stamp && other.layout.Overlaps(stamp.layout)))
            {
                yield return words + " lies on " + WordsOn(other);
            }

            foreach (Label word in stamp.Query<Label>().ToList().Where(word => WidthAsDrawn(word) > stamp.layout.width * 0.88f))
            {
                yield return word.text + " is too wide for its stamp: " + WidthAsDrawn(word) + " of " + stamp.layout.width;
            }
        }

        /// <summary>What is wrong with where the lines lie on the ticket: a line that runs off its half, or lies on what else stands there.</summary>
        private static IEnumerable<string> FaultsOfTheLinesOn(VisualElement ticket)
        {
            VisualElement mine = TheOne(ticket, StyleNames.EndedMyLine);
            var lines = new List<(VisualElement Line, VisualElement Half)> { (mine, TheOne(ticket, StyleNames.EndedMine)) };
            lines.AddRange(ShownElements.WithClass(ticket, StyleNames.EndedTheirLine).Select(line => (line, TheOne(ticket, StyleNames.EndedTheirs))));
            List<(string Name, Vector2[] Corners)> rest = ShownElements.OfType<Label>(ticket)
                .Where(label => label.text.Length > 0 && !lines.Any(each => each.Line.Contains(label)))
                .Select(label => (label.text, CornersOn(ticket, label, PrintIn(label))))
                .Append(("the big stamp", CornersOf(ticket, TheOne(ticket, StyleNames.EndedMark).Q<StampFigure>())))
                .Append(("the par's plate", CornersOf(ticket, TheOne(ticket, StyleNames.EndedPar))))
                .ToList();

            foreach ((VisualElement line, VisualElement half) in lines)
            {
                string name = string.Join(" ", ShownElements.LabelTexts(line));
                Vector2[] corners = CornersOf(ticket, line);
                Rect room = half.ChangeCoordinatesTo(ticket, new Rect(Vector2.zero, half.layout.size));
                if (corners.Any(corner => corner.x < room.xMin - Rounding || corner.x > room.xMax + Rounding || corner.y < room.yMin - Rounding || corner.y > room.yMax + Rounding))
                {
                    yield return name + " runs off its half, " + room + ": " + string.Join(" ", corners);
                }

                foreach ((string other, Vector2[] _) in rest.Where(each => LieOnEachOther(corners, each.Corners)))
                {
                    yield return name + " lies on " + other;
                }
            }
        }

        private static Vector2[] CornersOf(VisualElement ticket, VisualElement part) => CornersOn(ticket, part, new Rect(Vector2.zero, part.layout.size));

        /// <summary>The corners of a box of the part as places on the ticket, however the part is turned.</summary>
        private static Vector2[] CornersOn(VisualElement ticket, VisualElement part, Rect box) =>
            new[] { box.min, new Vector2(box.xMax, box.yMin), box.max, new Vector2(box.xMin, box.yMax) }.Select(corner => part.ChangeCoordinatesTo(ticket, corner)).ToArray();

        private static bool LieOnEachOther(Vector2[] one, Vector2[] other)
        {
            Vector2[] shared = Shapes.ClipToConvex(one, other, other.Length);
            return shared.Length > 2 && Mathf.Abs(Shapes.SignedArea(shared, shared.Length)) > Touch;
        }

        /// <summary>Where the label's words lie in its box, which may be wider than they are.</summary>
        private static Rect PrintIn(Label label)
        {
            float width = WidthOfWords(label);
            float room = label.layout.width - width;
            float left = label.resolvedStyle.unityTextAlign switch
            {
                TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter => room / 2f,
                TextAnchor.UpperRight or TextAnchor.MiddleRight or TextAnchor.LowerRight => room,
                _ => 0f,
            };

            return new Rect(left, 0f, width, label.layout.height);
        }

        private static float LengthOf(Vector2[] dash) => dash.Skip(1).Select((point, index) => Vector2.Distance(dash[index], point)).Sum();

        /// <summary>The gaps between the dashes, side by side of the frame: a side ends with the dash that turns its corner.</summary>
        private static List<List<float>> GapsBySide(List<Vector2[]> dashes)
        {
            var sides = new List<List<float>> { new() };
            Vector2[] before = dashes[dashes.Count - 1];
            foreach (Vector2[] dash in dashes)
            {
                sides[sides.Count - 1].Add(Vector2.Distance(before[before.Length - 1], dash[0]));
                before = dash;
                if (dash.Length > 2)
                {
                    sides.Add(new List<float>());
                }
            }

            return sides.Where(side => side.Count > 0).ToList();
        }
    }
}

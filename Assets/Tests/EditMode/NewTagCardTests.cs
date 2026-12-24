using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Tags;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tags;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The card that explains a kind of tag over the first lot that has one (Q230, Q234; docs/design-q198/pick/tag.html), driven as
    /// a player drives it, for the tags the design draws and for the other counts a tag can have (<see cref="NewTagSamples"/>), in
    /// the windows the design was drawn in and in three others. It lies whole in every window, its words clear of its small lot. On
    /// a square or a wide window the tag's own row stays lit at the head of the list; what the card would cover only in part is
    /// away until it has been read. GOT IT and Android's Back put it away for good, and the next kind's card follows, with
    /// Insight's after the last.
    /// </summary>
    [HostileCulture]
    public sealed class NewTagCardTests : PaperScreensFixture
    {
        [Test]
        [LongerInSwedish]
        public void The_card_lies_whole_in_every_window([Values] NewTagSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = UnderTheCard(sample, window);
                faults.AddRange(FaultsOf(CardOver(host), window).Concat(OverlapsOn(host)).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(string.Join("\n", faults), Is.Empty);
        }

        [TestCase(NewTagSample.NotAColour, "UNDER A TARP|Read|its tag.|1|not|R|Its colour is hidden.|This tag says it is not red.|1|GOT IT")]
        [TestCase(NewTagSample.SameAsAhead, "A NEW TAG|Same as|ahead.|1|same as ahead|At the start, the first piece|in its way has the same colour.|1|GOT IT")]
        [TestCase(NewTagSample.DiffersFromAhead, "A NEW TAG|Differs|from ahead.|2|differs from ahead|At the start, the first piece|in its way has another colour.|2|GOT IT")]
        [TestCase(NewTagSample.TouchesTwo, "A NEW TAG|Touches|2 green.|1|touches 2|G|At the start, exactly|2 green pieces touch it.|1|GOT IT")]
        [TestCase(NewTagSample.TouchesOne, "A NEW TAG|Touches|1 pink.|2|touches 1|P|At the start, exactly|1 pink piece touches it.|2|GOT IT")]
        [TestCase(NewTagSample.TouchesNone, "A NEW TAG|Touches|no blue.|1|touches 0|B|At the start,|no blue piece touches it.|1|GOT IT")]
        [TestCase(NewTagSample.TouchesThree, "A NEW TAG|Touches|3 pink.|2|touches 3|P|At the start, exactly|3 pink pieces touch it.|2|GOT IT")]
        public void The_card_says_what_the_lot_s_own_tag_says(NewTagSample sample, string print)
        {
            ScreenHost host = UnderTheCard(sample, PaperWindow.Phone);

            Assert.That(string.Join("|", ShownElements.LabelTexts(TheOne(CardOver(host), StyleNames.SlipCard))), Is.EqualTo(print));
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_card_s_parts_lie_on_its_sheet_as_they_are_drawn(PaperWindow window)
        {
            ScreenHost host = UnderTheCard(NewTagSample.SameAsAhead, window);
            VisualElement card = TheOne(CardOver(host), StyleNames.SlipCard);
            Rect lot = PlaceOn(card, card.Q<NewTagLotFigure>());
            (float LotsFoot, float Tag, float Meaning, float LotsWidth) drawn = window.Shape.Ticket switch
            {
                TicketForm.Tall => (490f, 512f, 569f, 400f),
                TicketForm.Square or TicketForm.Wide => (307f, 236f, 304f, 328f),
                _ => (423f, 445f, 502f, 328f),
            };

            float pixel = 1.01f / window.PixelsPerUnit;
            Assert.That(lot.yMax, Is.EqualTo(drawn.LotsFoot).Within(pixel), "the small lot's foot, from the sheet's head");
            Assert.That(lot.width, Is.EqualTo(drawn.LotsWidth).Within(pixel), "its width");
            Assert.That(PlaceOn(card, card.Q<ClueWindow>()).yMin, Is.EqualTo(drawn.Tag).Within(pixel), "the head of the window with the tag");
            Assert.That(PlaceOn(card, TheOne(card, StyleNames.NewTagMeaning)).yMin, Is.EqualTo(drawn.Meaning).Within(pixel), "the head of what the tag means");
            Assert.That(PlaceOn(card, GotIt(host)).xMax, Is.EqualTo(lot.xMax).Within(pixel), "the plate's right side, against the lot's");
            Assert.That(PlaceOn(card, GotIt(host)).width, Is.EqualTo(lot.width).Within(pixel), "its width, against the lot's");
        }

        /// <summary>
        /// The tag is on the second piece of the list, whose first row has an older kind. A wide window's list stands its rows beside
        /// each other about its middle, where the lit one then stands alone.
        /// </summary>
        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_tag_s_own_row_stays_lit_at_the_head_of_the_list_where_the_card_leaves_room_for_it(PaperWindow window)
        {
            ScreenHost host = UnderTheCard(NewTagSample.DiffersFromAhead, window);
            VisualElement list = ListOf(host);
            TagRow[] rows = ShownElements.OfType<TagRow>(list).ToArray();
            TagRow[] lit = ShownElements.OfType<TagRow>(CardOver(host)).ToArray();

            Assert.That(list.resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "the list under the card");
            Assert.That(rows.Length, Is.GreaterThan(1), "the premise: the list's rows");
            Assert.That(lit.Length, Is.EqualTo(IsLarge(window) ? 1 : 0), "the rows that stay lit");
            foreach (TagRow row in lit)
            {
                Rect head = rows[0].worldBound;
                Assert.That(ShownElements.LabelTexts(row), Is.EqualTo(ShownElements.LabelTexts(rows[1])), "the words of the lit row, against the second's");
                if (window.Shape.Ticket == TicketForm.Wide)
                {
                    Assert.That(row.worldBound.center.x, Is.EqualTo(list.worldBound.center.x).Within(1f), "its middle, against the list's");
                }
                else
                {
                    Assert.That(row.worldBound.xMin, Is.EqualTo(head.xMin).Within(1f), "its left side, against the first row's");
                }

                Assert.That(row.worldBound.yMin, Is.EqualTo(head.yMin).Within(1f), "its head");
                Assert.That(row.worldBound.Overlaps(BoundOf(CardOver(host), StyleNames.SlipSheet)), Is.False, "whether the card lies on it");
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void What_the_card_covers_only_in_part_is_away_until_it_has_been_read(PaperWindow window)
        {
            ScreenHost host = UnderTheCard(NewTagSample.NotAColour, window);
            VisualElement[] around = { ListOf(host), host.Play.Q(className: StyleNames.Ledger), host.Play.Q(className: StyleNames.Boosters) };
            Visibility[] under = around.Select(element => element.resolvedStyle.visibility).ToArray();

            ClickReading(simulate, host, CardOver(host), "GOT IT");

            Visibility inAColumn = window.Shape.Layout == ScreenLayout.Column ? Visibility.Hidden : Visibility.Visible;
            Assert.That(under, Is.EqualTo(new[] { Visibility.Hidden, inAColumn, inAColumn }), "the list, STILL COVERED and INSIGHT with MARK under the card");
            Assert.That(around.Select(element => element.resolvedStyle.visibility), Is.All.EqualTo(Visibility.Visible), "the same once it has been read");
        }

        [Test]
        public void Got_it_and_android_s_back_put_the_card_away_for_good([Values(true, false)] bool byThePlate)
        {
            var books = new Books(NewTagSamples.BookOf(NewTagSample.NotAColour));
            ScreenHost host = OnTheLevel(NewTagSample.NotAColour, PaperWindow.Phone, Desks.None.With(new TagDesk(books)));

            if (byThePlate)
            {
                ClickReading(simulate, host, CardOver(host), "GOT IT");
            }
            else
            {
                Assert.That(host.Back(), Is.True, "whether Back was taken");
            }

            bool stays = Shows(host, StyleNames.NewTag);
            NextFrame(host);

            Assert.That(stays, Is.False, "whether the card shows");
            Assert.That(Shows(host, StyleNames.NewTag), Is.False, "whether it shows again in the next frame");
            Assert.That(host.Navigator.Screen, Is.InstanceOf<AppScreen.Playing>(), "the screen after it");
            Assert.That(TagKinds.All.All(books.Kept.Has), Is.True, "whether the book has every kind now");
        }

        /// <summary>The play clock stands still under the card: the hooks hold it while the board is told covered (<see cref="StallHooks"/>).</summary>
        [Test]
        public void The_board_counts_as_covered_while_the_card_shows()
        {
            ScreenHost host = BeforeTheCard(NewTagSample.NotAColour, PaperWindow.Phone, DesksWith(NewTagSample.NotAColour));
            var told = new List<bool>();
            host.PlayCovered += told.Add;

            NextFrame(host);
            ClickReading(simulate, host, CardOver(host), "GOT IT");

            Assert.That(told, Is.EqualTo(new[] { true, false }));
        }

        /// <summary>On Level 30 Insight is due, too, for a player who has never had it.</summary>
        [Test]
        public void Each_new_kind_on_the_lot_has_its_card_and_insight_s_comes_after_the_last()
        {
            Desks desks = Desks.None.With(new TagDesk(new Books(TagBook.Empty))).With(InsightSamples.DeskOf(InsightSample.Due));
            ScreenHost host = OnTheLevel(NewTagSample.TouchesOne, PaperWindow.InnerSide, desks);
            int kinds = SessionOf(host).Entry.Level.Clues.Select(TagKinds.Of).Distinct().Count();
            var titles = new List<string>();

            while (Shows(host, StyleNames.NewTag) && titles.Count <= kinds)
            {
                titles.Add(string.Join(" ", Texts(TheOne(CardOver(host), StyleNames.SlipSentence), StyleNames.Line)));
                Assert.That(Shows(host, StyleNames.InsightCard), Is.False, "whether Insight's card shows with the tag's");
                ClickReading(simulate, host, CardOver(host), "GOT IT");
                NextFrame(host);
            }

            Assert.That(titles.Count, Is.EqualTo(kinds), "the cards: " + string.Join(", ", titles));
            Assert.That(titles, Is.Unique);
            Assert.That(Shows(host, StyleNames.InsightCard), Is.True, "whether Insight's card came after them");
        }

        [Test]
        public void The_card_waits_while_something_else_is_open_over_the_lot()
        {
            ScreenHost host = BeforeTheCard(NewTagSample.NotAColour, PaperWindow.Phone, DesksWith(NewTagSample.NotAColour));

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            NextFrame(host);
            bool overTheLeaveCard = Shows(host, StyleNames.NewTag);
            Assert.That(host.Back(), Is.True, "the premise: whether the leave card takes Back");
            Settle(simulate, host);
            NextFrame(host);

            Assert.That(overTheLeaveCard, Is.False, "whether it came over the leave card");
            Assert.That(Shows(host, StyleNames.NewTag), Is.True, "whether it came once nothing was open");
        }

        /// <summary>A press goes on in the scene until the finger lifts, so the card must end it, or a move is made under the card.</summary>
        [Test]
        public void A_press_held_on_the_lot_as_the_card_comes_makes_no_move()
        {
            ScreenHost host = BeforeTheCard(NewTagSample.NotAColour, PaperWindow.Phone, DesksWith(NewTagSample.NotAColour));
            GameSession session = SessionOf(host);
            var leaves = new PieceId((byte)ParPathOf(session.Entry.Level)[0]);

            host.Play.Scene.ScriptDown(leaves);
            for (int frame = 0; frame < 20 && !Shows(host, StyleNames.NewTag); frame++)
            {
                host.EachFrame();
                simulate.FrameUpdate(0.05);
            }

            host.Play.Scene.ScriptUp();
            Settle(simulate, host);

            Assert.That(Shows(host, StyleNames.NewTag), Is.True, "whether the card came");
            Assert.That(session.MovesMade.Value, Is.Zero, "the moves made");
        }

        [Test]
        public void A_window_that_opens_or_turns_lays_the_card_out_anew_and_it_still_takes_its_press()
        {
            ScreenHost host = UnderTheCard(NewTagSample.DiffersFromAhead, PaperWindow.Phone);
            foreach (PaperWindow window in new[] { PaperWindow.InnerSide, PaperWindow.TabletSide, PaperWindow.Phone, PaperWindow.InnerSide })
            {
                pixelsPerPoint = window.PixelsPerUnit;
                panelSize = window.Size;
                host.Pad(window.Insets);
                Settle(simulate, host);

                Assert.That(FaultsOf(CardOver(host), window).Concat(OverlapsOn(host)), Is.Empty, "at " + window);
                Assert.That(ShownElements.OfType<TagRow>(CardOver(host)).Count, Is.EqualTo(IsLarge(window) ? 1 : 0), "the lit rows at " + window);
            }

            ClickReading(simulate, host, CardOver(host), "GOT IT");

            Assert.That(Shows(host, StyleNames.NewTag), Is.False, "whether the card shows after GOT IT");
        }

        /// <summary>
        /// Sizes are rounded to the display's pixels, so a part that takes its place from another's size may rest at one density
        /// and go back and forth for ever at the next. The panel then logs an error, which fails the test.
        /// </summary>
        [Test]
        public void The_card_comes_to_rest_at_other_densities_too([Values(2f, 2.3f, 2.56f, 3.2f, 3.6f)] float pixelsPerUnit)
        {
            foreach (PaperWindow window in PaperWindow.All)
            {
                ScreenHost host = UnderTheCard(NewTagSample.DiffersFromAhead, window.At(pixelsPerUnit));
                Assert.That(CardOver(host).Q<NewTagLotFigure>().layout.height, Is.GreaterThan(0f), "the small lot's height at " + window);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The sample's level with the card over it.</summary>
        private ScreenHost UnderTheCard(NewTagSample sample, PaperWindow window)
        {
            ScreenHost host = OnTheLevel(sample, window, DesksWith(sample));
            Assert.That(Shows(host, StyleNames.NewTag), Is.True, "the premise: whether the card shows at " + window);

            return host;
        }

        /// <summary>The sample's level, once the lot lies still and a frame of the game has passed.</summary>
        private ScreenHost OnTheLevel(NewTagSample sample, PaperWindow window, Desks desks)
        {
            ScreenHost host = BeforeTheCard(sample, window, desks);
            NextFrame(host);

            return host;
        }

        /// <summary>The same before that frame.</summary>
        private ScreenHost BeforeTheCard(NewTagSample sample, PaperWindow window, Desks desks)
        {
            Navigator navigator = PlayerOver(NewTagSamples.SaveOf(sample), desks);
            navigator.Play();

            return Show(navigator, window);
        }

        /// <summary>What the game does in a frame, which the tests' panel does not, and what comes of it.</summary>
        private void NextFrame(ScreenHost host)
        {
            host.EachFrame();
            Settle(simulate, host);
        }

        private static Desks DesksWith(NewTagSample sample) => Desks.None.With(new TagDesk(new Books(NewTagSamples.BookOf(sample))));

        /// <summary>The card's words that lie on its small lot or on its plate, on the card as if its sheet were not turned.</summary>
        private static IEnumerable<string> OverlapsOn(ScreenHost host)
        {
            VisualElement card = TheOne(CardOver(host), StyleNames.SlipCard);
            VisualElement words = TheOne(card, StyleNames.NewTagPart);
            Rect lot = PlaceOn(card, card.Q<NewTagLotFigure>());
            Rect plate = PlaceOn(card, GotIt(host));

            return ShownElements.OfType<Label>(words).Select(label => (label.text, Place: PrintOn(card, label)))
                .Append((text: "the tag's window", Place: PlaceOn(card, words.Q<ClueWindow>())))
                .SelectMany(part => new[] { ("the lot", lot), ("the plate", plate) }
                    .Where(other => part.Place.Overlaps(other.Item2))
                    .Select(other => "lies on " + other.Item1 + ": " + part.text + " at " + part.Place));
        }

        /// <summary>Where the label's words lie on the card: from its left side as far as they go, however wide its box is.</summary>
        private static Rect PrintOn(VisualElement card, Label label)
        {
            Rect box = PlaceOn(card, label);

            return new Rect(box.position, new Vector2(WidthAsDrawn(label), box.height));
        }

        /// <summary>Where a part of the card lies on it, as if the card's sheet were not turned.</summary>
        private static Rect PlaceOn(VisualElement card, VisualElement part)
        {
            Vector2 place = part.layout.position;
            for (VisualElement holder = part.hierarchy.parent; holder != card; holder = holder.hierarchy.parent)
            {
                place += holder.layout.position;
            }

            return new Rect(place, part.layout.size);
        }

        private static VisualElement CardOver(ScreenHost host) => TheOne(host.Play, StyleNames.NewTag);

        private static PlateButton GotIt(ScreenHost host) => TheOne(CardOver(host), StyleNames.SlipPlates).Q<PlateButton>();

        /// <summary>The play screen's own list of tags, which stands before the card's.</summary>
        private static VisualElement ListOf(ScreenHost host) => host.Play.Q(className: StyleNames.Tags);

        private static bool IsLarge(PaperWindow window) => window.Shape.Ticket is TicketForm.Square or TicketForm.Wide;

        private static GameSession SessionOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");

        /// <summary>The phone's book of the kinds of tags the player knows, in memory.</summary>
        private sealed class Books : ITagBooks
        {
            public Books(TagBook book) => Kept = book;

            public TagBook Kept { get; private set; }

            public Option<TagBook> Read() => Option.Some(Kept);

            public void Write(TagBook book) => Kept = book;
        }
    }
}

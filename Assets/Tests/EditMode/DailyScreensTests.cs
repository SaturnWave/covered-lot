using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The Daily Lot on the design's screens (Q199), driven as a player drives it, for the picked design's own player
    /// (<see cref="DailySamples"/>), in the windows the design was drawn in, each with its safe area in units. The home's
    /// ticket, alone as a player without duels has it, says how the day stands, keeps clear of a fold, and opens the day's
    /// page; a tester has none. The page's ticket lies whole over its plates in every state and window, its words whole and
    /// its print sharp. PLAY begins the first try, which has the day on the play screen's plate, no Insight and no Restart;
    /// leaving it asks in a slip, which holds the play clock; a win goes to the day's page at once, and a fail says why
    /// first. A day the first try solved can be shared, as a card that holds the longest date whole. With no connection PLAY
    /// brings a slip that says so. The settings turn the streak off, which leaves the page the days solved and the best streak
    /// alone, and the totals of a year lie whole on their stub both ways (Q103).
    /// </summary>
    [HostileCulture]
    public sealed class DailyScreensTests : PaperScreensFixture
    {
        private long _steadyMs;

        private static readonly DailySample[] PagesDrawn =
        {
            DailySample.FirstDay, DailySample.NotPlayed, DailySample.TryOpen, DailySample.Solved, DailySample.SolvedOverPar, DailySample.NotSolved,
            DailySample.SolvedLater,
        };

        private static readonly DailySample[] TriesEnded = { DailySample.Solved, DailySample.SolvedOverPar, DailySample.NotSolved, DailySample.SolvedLater };

        [SetUp]
        public void StopTheSteadyClock() => _steadyMs = 0;

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        [LongerInSwedish]
        public void The_home_s_ticket_lies_whole_over_the_levels_and_off_the_fold(PaperWindow window)
        {
            ScreenHost host = Show(PlayerWith(DailySample.NotPlayed), window);
            HomeTicket ticket = TicketOf(host);
            Rect levels = BoundOf(host.Home, StyleNames.Levels);

            Assert.That(ShownElements.IsShown(ticket), Is.True, "whether the ticket shows");
            Assert.That(window.HoldsClear(ticket.worldBound), Is.True, "whether the ticket lies whole in the window: " + ticket.worldBound);
            Assert.That(ticket.worldBound.yMax, Is.LessThanOrEqualTo(levels.yMin), "the ticket's foot, against the top of LEVELS");
            Assert.That(ticket.worldBound.Overlaps(BoundOf(host.Home, StyleNames.Attract)), Is.False, "whether the ticket lies on the attract lot's box");
            Assert.That(window.HoldsClear(levels), Is.True, "whether the levels lie whole in the window: " + levels);
            Assert.That(StretchedPrint(ticket), Is.Empty, "the ticket's print drawn too large for its glyphs");
            Assert.That(SqueezedLabels(ticket), Is.Empty, "the ticket's words with less room than they need");
            Assert.That(window.FoldsThrough(ticket.worldBound), Is.False, "whether the ticket lies on the fold's band: " + ticket.worldBound);
        }

        [TestCase(DailySample.FirstDay, "NOT PLAYED YET", true, true, 0)]
        [TestCase(DailySample.NotPlayed, "NOT PLAYED YET", true, false, 0)]
        [TestCase(DailySample.TryOpen, "TRY IS OPEN", true, false, 0)]
        [TestCase(DailySample.Solved, "SOLVED", false, false, 3)]
        [TestCase(DailySample.SolvedOverPar, "SOLVED", false, false, 2)]
        [TestCase(DailySample.NotSolved, "NOT SOLVED", false, false, 0)]
        [TestCase(DailySample.SolvedLater, "SOLVED LATER", false, false, 0)]
        public void The_home_s_ticket_says_how_the_day_stands(DailySample sample, string says, bool isCovered, bool isNew, int stars)
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(sample));
            HomeTicket ticket = TicketOf(host);

            Assert.That(Texts(ticket, StyleNames.HomeTicketName), Is.EqualTo(new[] { "DAILY LOT" }), "the ticket's name");
            Assert.That(Texts(ticket, StyleNames.HomeTicketDay), Is.EqualTo(new[] { "17" }), "the ticket's day");
            Assert.That(Texts(ticket, StyleNames.HomeTicketWord), Is.EqualTo(new[] { says }), "how the day stands");
            Assert.That(Shows(ticket, StyleNames.CoveredLot), Is.EqualTo(isCovered), "whether the covered lot lies on the ticket");
            Assert.That(Texts(ticket, StyleNames.HomeTicketBadge), Is.EqualTo(isNew ? new[] { "NEW" } : System.Array.Empty<string>()), "the ticket's badge");
            Assert.That(ShownElements.WithClass(ticket, StyleNames.Won).Count, Is.EqualTo(stars), "the stars won");
        }

        [Test]
        public void A_press_on_the_home_s_ticket_opens_the_day_s_page_and_Back_leads_home()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.FirstDay));

            simulate.Click(TicketOf(host));
            Settle(simulate, host);
            bool pageShows = Shows(host, StyleNames.Daily);
            Click(simulate, host, host.Daily, StyleNames.Press4);

            Assert.That(pageShows, Is.True, "whether the day's page showed");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home shows after Back");
            Assert.That(Shows(TicketOf(host), StyleNames.HomeTicketBadge), Is.False, "whether the ticket is new once the page has been seen");
        }

        [Test]
        public void A_tester_s_home_has_no_ticket_and_its_levels_stand_where_they_stood()
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(5)));
            ScreenHost host = ShowOnAPhone(new Navigator(saves, Catalogue, TestOwner));

            Assert.That(host.Home.Query<HomeTicket>().ToList(), Is.Empty, "the tickets on the home");
            Assert.That(host.Home.ClassListContains(StyleNames.HomeWithTicket), Is.False, "whether the home is laid out for a ticket");
        }

        [Test]
        [LongerInSwedish]
        public void The_day_s_ticket_lies_whole_over_its_plates_in_every_window_and_state(
            [ValueSource(nameof(PagesDrawn))] DailySample sample, [Values] StreakSwitch streak)
        {
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(OnThePageOf(sample, streak), window);
                Rect paper = BoundOf(host.Daily, StyleNames.DailyPaper);
                List<WordPlate> plates = ShownElements.OfType<WordPlate>(host.Daily);
                string where = " at " + window;

                Assert.That(window.HoldsClear(paper), Is.True, "whether the ticket lies in the window" + where + ": " + paper);
                Assert.That(plates, Is.Not.Empty, "the page's plates" + where);
                foreach (WordPlate plate in plates)
                {
                    string which = plate.Word + where + ": " + plate.worldBound;
                    Assert.That(window.HoldsClear(plate.worldBound), Is.True, "whether the plate lies in the window, " + which);
                    Assert.That(paper.yMax, Is.LessThanOrEqualTo(plate.worldBound.yMin + 0.5f), "the ticket's foot, against the top of " + which);
                    Assert.That(window.FoldsThrough(plate.worldBound), Is.False, "whether the plate lies on the fold's band, " + which);
                    Assert.That(LiesOn(plate.worldBound, WordOn(plate)), Is.True, "whether the word lies on its plate, " + which);
                }

                Assert.That(SqueezedLabels(host.Daily), Is.Empty, "the page's words with less room than they need" + where);
                Assert.That(StretchedPrint(host.Daily), Is.Empty, "the page's print drawn too large for its glyphs" + where);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>
        /// Par's flag, the counts and the player's YOU share little room, and least when par's bar and the next one are both the
        /// day's fullest: no two of the stub's words may lie on each other, and the ticket still lies over its plates.
        /// </summary>
        [Test]
        public void The_words_among_everyone_s_tries_lie_clear_of_each_other_in_every_window(
            [ValueSource(nameof(TriesEnded))] DailySample sample, [Values] bool isAnEasyDay)
        {
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(isAnEasyDay ? OnThePageOfAnEasyDay(sample) : OnThePageOf(sample), window);
                VisualElement stub = TheOne(host.Daily, StyleNames.DailyMiddle);
                List<Label> print = ShownElements.OfType<Label>(stub).Where(label => label.text.Length > 0).ToList();
                float paperEnds = BoundOf(host.Daily, StyleNames.DailyPaper).yMax;

                Assert.That(print.Select(label => label.text), Does.Contain("PAR").And.Contain("YOU"), "the stub's words at " + window);
                Assert.That(LyingOnEachOther(print, stub), Is.Empty, "the stub's words that lie on each other at " + window);
                Assert.That(
                    ShownElements.OfType<WordPlate>(host.Daily).Where(plate => plate.worldBound.yMin < paperEnds - 0.5f).Select(plate => plate.Word),
                    Is.Empty,
                    "the plates under the ticket's foot at " + window);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The stamp and its stub go by the day's best try (Q227), a later one's stamp with a line more, and a coin lies there for each star.</summary>
        [TestCase(DailySample.Solved, new[] { "SOLVED" }, 3, new[] { "3", "BAYS", "PAR", "3", "+30", "GOLD" })]
        [TestCase(DailySample.SolvedOverPar, new[] { "SOLVED" }, 2, new[] { "4", "BAYS", "PAR", "3", "+20", "GOLD" })]
        [TestCase(DailySample.SolvedLater, new[] { "SOLVED", "ON A LATER TRY" }, 2, new[] { "4", "BAYS", "PAR", "3", "+20", "GOLD" })]
        [TestCase(DailySample.NotSolved, new[] { "NOT SOLVED" }, 0, new[] { "A later try still earns the day and its gold.", "PAR", "3" })]
        public void The_day_s_ticket_says_what_its_best_try_came_to(DailySample sample, string[] stamp, int stars, string[] stub)
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(sample));
            VisualElement mark = TheOne(host.Daily, StyleNames.DailyMark);
            VisualElement words = TheOne(host.Daily, StyleNames.DailyWords);

            Assert.That(ShownElements.LabelTexts(mark), Is.EqualTo(stamp), "the stamp's words");
            Assert.That(ShownElements.WithClass(mark, StyleNames.Won).Count, Is.EqualTo(stars), "the stars won on the stamp");
            Assert.That(ShownElements.LabelTexts(words), Is.EqualTo(stub), "the words of the stub under the date");
            Assert.That(ShownElements.OfType<CoinsFigure>(words).Select(pile => pile.Coins), Is.EqualTo(stars == 0 ? System.Array.Empty<int>() : new[] { stars }), "the coins beside the gold");
        }

        [Test]
        public void With_the_streak_off_the_page_shows_the_days_solved_and_the_best_streak_alone()
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(DailySample.NotPlayed, StreakSwitch.Off));
            VisualElement stub = TheOne(host.Daily, StyleNames.DailyDays);

            Assert.That(ShownElements.LabelTexts(stub), Is.EqualTo(new[] { "23", "DAYS SOLVED", "11", "BEST STREAK", "At 30 days:", "300 gold and a skin." }), "the stub's words");
            Assert.That(ShownElements.WithClass(stub, StyleNames.DailyDay), Is.Empty, "the days of the row of seven");
        }

        /// <summary>
        /// Totals of three figures are wider than the design's at their size: they are drawn smaller, to stay on the paper, and
        /// the last one ends with the stub's room.
        /// </summary>
        [Test]
        [LongerInSwedish]
        public void The_totals_of_a_year_lie_whole_on_their_stub_in_every_window([Values] StreakSwitch streak)
        {
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(OnThePageAfterAYear(streak), window);
                VisualElement stub = TheOne(host.Daily, StyleNames.DailyDays);
                float right = stub.contentRect.xMax + 0.5f;
                List<Label> print = ShownElements.OfType<Label>(stub).Where(label => label.text.Length > 0).ToList();

                Assert.That(print.Count(label => label.text == "364"), Is.EqualTo(streak == StreakSwitch.On ? 3 : 2), "the totals of a year at " + window);
                Assert.That(
                    print.Where(label => PrintedRight(label, stub) > right).Select(label => label.text + " ends at " + PrintedRight(label, stub) + " of " + right),
                    Is.Empty,
                    "the words that run past the stub's room at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void The_settings_turn_the_streak_off_and_on_once_the_player_knows_the_page()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.FirstDay));
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            List<string> before = Texts(host.SettingsView, StyleNames.SettingHead);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);
            simulate.Click(TicketOf(host));
            Settle(simulate, host);
            Click(simulate, host, host.Daily, StyleNames.Press4);

            List<string> once = SwitchInTheSettings(host, "OFF");
            bool rowWithoutIt = ShowsTheRowOfSeven(host);
            _ = SwitchInTheSettings(host, "ON");
            bool rowWithIt = ShowsTheRowOfSeven(host);

            Assert.That(before, Does.Not.Contain("DAILY STREAK"), "the settings' headings before the player has seen the page");
            Assert.That(once, Does.Contain("DAILY STREAK"), "the settings' headings once they have");
            Assert.That(rowWithoutIt, Is.False, "whether the page shows the row of seven with the streak off");
            Assert.That(rowWithIt, Is.True, "whether the page shows the row of seven with the streak on again");
        }

        [TestCase(DailySample.NotPlayed, new[] { "PLAY" })]
        [TestCase(DailySample.TryOpen, new[] { "CONTINUE" })]
        [TestCase(DailySample.Solved, new[] { "SHARE", "PLAY AGAIN" })]
        [TestCase(DailySample.NotSolved, new[] { "PLAY AGAIN" })]
        [TestCase(DailySample.SolvedLater, new[] { "PLAY AGAIN" })]
        public void SHARE_stands_before_PLAY_AGAIN_once_the_first_try_has_solved_the_lot_alone(DailySample sample, string[] words)
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(sample));

            Assert.That(ShownElements.OfType<WordPlate>(host.Daily).Select(plate => plate.Word), Is.EqualTo(words), "the page's own plates");
        }

        /// <summary>Beside SHARE the plate that plays is a small one, and while the server is asked for the lot it says so.</summary>
        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void ONE_MOMENT_fits_the_plate_beside_SHARE(PaperWindow window)
        {
            Navigator navigator = OnThePageOf(DailySample.Solved);
            ScreenHost host = Show(navigator, window);
            WordPlate plate = ShownElements.OfType<WordPlate>(host.Daily).Last();

            plate.Word = PictureOf(host).AskingPlate;
            Settle(simulate, host);

            Assert.That(plate.Word, Is.EqualTo("ONE MOMENT"), "the plate's word while the lot is asked for");
            Assert.That(LiesOn(plate.worldBound, WordOn(plate)), Is.True, "whether the word lies on its plate: " + WordOn(plate) + " on " + plate.worldBound);
            Assert.That(SqueezedLabels(plate), Is.Empty, "the plate's word with less room than it needs");
        }

        [Test]
        public void SHARE_sends_a_picture_of_the_day_and_leaves_the_page_as_it_is()
        {
            var phone = new GameOnlySharing();
            ScreenHost host = Show(OnThePageOf(DailySample.Solved), PaperWindow.Phone, phone);

            ClickReading(simulate, host, host.Daily, "SHARE");
            SharedDayCard card = CardSentTo(phone);

            Assert.That(
                ShownElements.LabelTexts(card),
                Is.EqualTo(new[] { "COVERED", "DAILY LOT", "17", "DECEMBER", "3", "BAYS", "PAR", "3", "SOLVED" }),
                "the words of the picture");
            Assert.That(ShownElements.OfType<LotPlate>(card).Count, Is.EqualTo(1), "the title's LOT plate, which draws its own letters");
            Assert.That(ShownElements.WithClass(card, StyleNames.Won).Count, Is.EqualTo(3), "the stars on its stamp");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page still shows");
        }

        /// <summary>
        /// The card goes to other people alone, with no window around it, so what runs over its edge is lost. It is printed at
        /// three pixels to the unit, as the phone's window has here.
        /// </summary>
        [TestCase("17", "DECEMBER")]
        [TestCase("28", "SEPTEMBER")]
        public void The_shared_card_holds_its_words_whole(string day, string month)
        {
            var phone = new GameOnlySharing();
            ScreenHost host = Show(OnThePageOf(DailySample.Solved), PaperWindow.Phone, phone);
            ClickReading(simulate, host, host.Daily, "SHARE");
            SharedDayCard card = CardSentTo(phone);
            rootVisualElement.Add(card);
            card.Q<FittedLabel>(className: StyleNames.SharedNumber).Show(day);
            card.Q<Label>(className: StyleNames.SharedMonth).text = month;
            Settle(simulate, host);

            Assert.That(card.worldBound.size, Is.EqualTo(new Vector2(SharedDayCard.Width, SharedDayCard.Height)), "the card's size");
            Assert.That(
                ShownElements.OfType<Label>(card).Where(label => !LiesOn(card.worldBound, label.worldBound)).Select(label => label.text + " at " + label.worldBound),
                Is.Empty,
                "the words that run off the card");
            Assert.That(SqueezedLabels(card), Is.Empty, "the card's words with less room than they need");
            Assert.That(StretchedPrint(card), Is.Empty, "the card's print drawn too large for its glyphs");
        }

        /// <summary>
        /// The design's day, THU 17 DECEMBER, is not the longest there is. The wide window's stub is the one the longest run past:
        /// they are drawn smaller there, and a short one after them at its own size again.
        /// </summary>
        [TestCase(StyleNames.DailyWeekday, "WEDNESDAY", "MONDAY")]
        [TestCase(StyleNames.DailyNumber, "24", "7")]
        [TestCase(StyleNames.DailyMonth, "SEPTEMBER", "MAY")]
        public void A_date_longer_than_its_stub_is_drawn_smaller_until_it_fits(string className, string longest, string shortest)
        {
            const float StubWidth = 418f;
            var page = new VisualElement();
            page.AddToClassList(StyleNames.Screen);
            page.AddToClassList(StyleNames.Daily);
            PaperSize.SetOn(page, TicketForm.Wide);
            var stub = new VisualElement();
            stub.style.width = StubWidth;
            stub.style.alignItems = Align.FlexStart;
            var line = new FittedLabel(className);
            stub.Add(line);
            page.Add(stub);
            rootVisualElement.Add(page);

            line.Show(longest);
            Settle();
            float room = StubWidth - line.resolvedStyle.marginLeft;
            float atItsSize = WidthOfWords(line);
            float asDrawn = WidthAsDrawn(line);
            line.Show(shortest);
            Settle();

            Assert.That(atItsSize, Is.GreaterThan(room), longest + " at its own size, against the stub's room");
            Assert.That(asDrawn, Is.EqualTo(room).Within(0.5f), longest + " as drawn, against the stub's room");
            Assert.That(WidthAsDrawn(line), Is.EqualTo(WidthOfWords(line)), shortest + " as drawn, against its own size");

            void Settle()
            {
                simulate.FrameUpdate();
                simulate.FrameUpdate();
            }
        }

        [Test]
        public void PLAY_begins_the_first_try_with_the_day_on_the_plate_and_no_help()
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(DailySample.NotPlayed));

            ClickReading(simulate, host, host.Daily, "PLAY");

            Assert.That(host.Navigator.Screen, Is.InstanceOf<AppScreen.PlayingDaily>(), "the screen after PLAY");
            Assert.That(Texts(host.Play, StyleNames.PlateKicker), Is.EqualTo(new[] { "DAILY LOT" }), "the plate's kicker");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "THU 17" }), "the plate's day");
            Assert.That(InsightOf(host).resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "whether INSIGHT is hidden, in the place it keeps");
            Assert.That(Plates(TopBar(host), StyleNames.Press4).Count, Is.EqualTo(2), "the top bar's plates: Home and Rules, no Restart");
        }

        [Test]
        public void Home_over_a_first_try_asks_in_a_slip_that_holds_the_play_clock_and_KEEP_PLAYING_goes_on()
        {
            var clock = new FrontPlayClock(() => _steadyMs);
            Navigator navigator = PlayerWith(DailySample.TryOpen);
            ScreenHost host = ShowOnAPhone(navigator);
            StallHooks.Connect(host, clock);
            Begin(host);

            _steadyMs = 2_000;
            Click(simulate, host, TopBar(host), StyleNames.Press4);
            List<string> asked = Texts(SlipOver(host.Play), StyleNames.ButtonLabel);
            List<string> quiet = Texts(SlipOver(host.Play), StyleNames.SlipQuietWord);
            _steadyMs = 9_000;
            ElapsedMs underTheSlip = clock.Elapsed;
            ClickReading(simulate, host, SlipOver(host.Play), "KEEP PLAYING");
            _steadyMs = 10_000;

            Assert.That(asked.Concat(quiet), Is.EqualTo(new[] { "KEEP PLAYING", "LEAVE", "GIVE UP" }), "the slip's plates");
            Assert.That(underTheSlip, Is.EqualTo(new ElapsedMs(2_000)), "the play time while the slip lay over the lot");
            Assert.That(clock.Elapsed, Is.EqualTo(new ElapsedMs(3_000)), "the play time a second after KEEP PLAYING");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.PlayingDaily>(), "the screen after KEEP PLAYING");
            Assert.That(Shows(host.Play, StyleNames.SlipCard), Is.False, "whether the slip still shows");
        }

        [Test]
        public void LEAVE_keeps_the_first_try_open_and_the_page_goes_on_with_it()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            Begin(host);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            ClickReading(simulate, host, SlipOver(host.Play), "LEAVE");

            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page shows");
            Assert.That(PlateReading(host.Daily, "CONTINUE"), Is.Not.Null, "the page's plate");
        }

        [Test]
        public void GIVE_UP_ends_the_first_try_unsolved()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            Begin(host);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            Click(simulate, host, SlipOver(host.Play), StyleNames.SlipQuiet);

            Assert.That(PictureOf(host).Face, Is.InstanceOf<DailyFacePicture.NotSolved>(), "the day's face after GIVE UP");
        }

        [Test]
        public void A_first_try_won_goes_to_the_day_s_page_with_its_stamp()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            LotLevel lot = Begin(host).Entry.Level;

            SlideAll(simulate, host, ParPathOf(lot));

            Assert.That(PictureOf(host).Face, Is.InstanceOf<DailyFacePicture.Solved>(), "the day's face after the win");
            Assert.That(Shows(host, StyleNames.WinCard), Is.False, "whether the levels' win card shows");
        }

        [Test]
        public void A_first_try_lost_says_why_before_the_day_s_page()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            int[] losing = LosingTaps.For(Begin(host).Entry);
            SlideAll(simulate, host, losing.Take(losing.Length - 1).ToArray());

            host.Play.Scene.ScriptSlide(new PieceId((byte)losing[losing.Length - 1]));
            var said = new HashSet<string>();
            for (int step = 0; step < 200 && host.Navigator.Screen is AppScreen.PlayingDaily; step++)
            {
                host.Advance(100f);
                simulate.FrameUpdate();
                said.Add(Toast(host));
            }

            Settle(simulate, host);

            Assert.That(said.Any(text => text.Length > 0), Is.True, "whether a toast said why the try ended");
            Assert.That(Shows(host, StyleNames.FailCard), Is.False, "whether the levels' fail card shows");
            Assert.That(PictureOf(host).Face, Is.InstanceOf<DailyFacePicture.NotSolved>(), "the day's face after the fail");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void Without_a_connection_PLAY_brings_a_slip_whole_and_off_the_fold_and_BACK_puts_it_away(PaperWindow window)
        {
            ScreenHost host = Show(OnThePageOf(DailySample.Offline), window);

            ClickReading(simulate, host, host.Daily, "PLAY");
            VisualElement slip = SlipOver(host.Daily);
            List<WordPlate> plates = slip.Query<WordPlate>().ToList().Where(ShownElements.IsShown).ToList();
            List<string> words = plates.Select(plate => plate.Word).ToList();
            List<string> squeezed = SqueezedLabels(slip);
            bool isWhole = window.Holds(BoundOf(slip, StyleNames.SlipSheet)) && plates.All(plate => window.HoldsClear(plate.worldBound));
            bool isOnTheFold = plates.Any(plate => window.FoldsThrough(plate.worldBound));
            ClickReading(simulate, host, slip, "BACK");

            Assert.That(words, Is.EquivalentTo(new[] { "TRY AGAIN", "BACK" }), "the slip's plates");
            Assert.That(squeezed, Is.Empty, "the slip's words with less room than they need");
            Assert.That(isWhole, Is.True, "whether the slip and its plates lie in the window");
            Assert.That(isOnTheFold, Is.False, "whether a plate of the slip lies on the fold's band");
            Assert.That(Shows(host.Daily, StyleNames.SlipCard), Is.False, "whether the slip still shows after BACK");
        }

        /// <summary>Begins the day's first try from the page.</summary>
        private GameSession Begin(ScreenHost host)
        {
            host.Navigator.ShowDaily();
            host.Navigator.PlayDaily();
            host.Repaint();
            Settle(simulate, host);
            return host.Navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new AssertionException("No try is in play.");
        }

        /// <summary>Goes from the home to the settings, presses this choice of the streak's and goes back home; the settings' headings.</summary>
        private List<string> SwitchInTheSettings(ScreenHost host, string choice)
        {
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            List<string> headings = Texts(host.SettingsView, StyleNames.SettingHead);
            ClickReading(simulate, host, SettingRow(host, "DAILY STREAK"), choice);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);

            return headings;
        }

        /// <summary>Whether the day's page shows the row of seven, on a visit from the home and back.</summary>
        private bool ShowsTheRowOfSeven(ScreenHost host)
        {
            simulate.Click(TicketOf(host));
            Settle(simulate, host);
            bool shows = Shows(host.Daily, StyleNames.DailyDay);
            Click(simulate, host, host.Daily, StyleNames.Press4);

            return shows;
        }

        /// <summary>Where the label's words end, in the measure of the element they stand in, which may be turned.</summary>
        private static float PrintedRight(Label label, VisualElement within) => label.ChangeCoordinatesTo(within, new Vector2(WidthOfWords(label), 0f)).x;

        /// <summary>The words whose boxes lie on each other, two by two, in the measure of the element they stand in, which may be turned.</summary>
        private static List<string> LyingOnEachOther(List<Label> print, VisualElement within)
        {
            const float Touching = 0.5f;
            List<(string Words, Rect Box)> boxes = print
                .Select(label => (label.text, label.ChangeCoordinatesTo(within, new Rect(Vector2.zero, label.layout.size))))
                .ToList();

            return boxes
                .SelectMany((one, index) => boxes.Skip(index + 1).Where(other => LieOnEachOther(one.Box, other.Box)).Select(other => one + " and " + other))
                .ToList();

            static bool LieOnEachOther(Rect one, Rect other) =>
                one.xMin + Touching < other.xMax && other.xMin + Touching < one.xMax && one.yMin + Touching < other.yMax && other.yMin + Touching < one.yMax;
        }

        private static SharedDayCard CardSentTo(GameOnlySharing phone) =>
            phone.SharedCard.TryGet(out SharedDayCard? card) ? card : throw new AssertionException("Nothing was shared.");

        /// <summary>Where the plate's word stands.</summary>
        private static Rect WordOn(WordPlate plate) => BoundOf(plate, StyleNames.ButtonLabel);

        private static bool LiesOn(Rect paper, Rect print) =>
            print.xMin >= paper.xMin && print.xMax <= paper.xMax && print.yMin >= paper.yMin && print.yMax <= paper.yMax;

        private static DailyPicture PictureOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Daily page ? DailyPicture.Of(page) : throw new AssertionException("The day's page does not show.");

        private static HomeTicket TicketOf(ScreenHost host) => host.Home.Q<HomeTicket>() ?? throw new AssertionException("The home has no ticket.");
    }
}

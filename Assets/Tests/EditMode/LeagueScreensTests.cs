using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The league on the design's screens (Q184 to Q190, drawn as Q199 picked), driven as a player drives it, for the picked
    /// design's own player (<see cref="LeagueSamples"/>), in the windows the design was drawn in. Each of its pages lies whole
    /// in the window, its words whole and its print sharp, and what is pressed keeps clear of a fold. The league tells how it
    /// works once and asks whether the player is in; SETTINGS changes the answer. The table's tabs turn between the week and
    /// the month, the player's plate waits at the window's foot while their row lies below it, and opens the choice of their
    /// sign. A closed week shows once, a table that takes long says so, and one that does not come brings a slip.
    /// </summary>
    [HostileCulture]
    public sealed class LeagueScreensTests : PaperScreensFixture
    {
        private const int InAWeeksGroup = 30;
        private const int InAMonthsGroup = 100;

        /// <summary>How far the strip under the waiting plate reaches over the last row seen, below its words: it hides the next hole whole.</summary>
        private const float StripOverARow = 3f;

        /// <summary>How far under the ticket's head the hole of a tag lies at least, for the ring round it.</summary>
        private const float RoomForARing = 16f;

        /// <summary>The least room between the place on the home's ticket and what stands beside it.</summary>
        private const float ClearOnTheTicket = 3f;

        /// <summary>Shorter, and longer, than the server may take before the sheet says it is being asked, in seconds.</summary>
        private const double ShortWait = 0.1;
        private const double LongWait = 1.0;

        [Test]
        public void A_page_of_the_league_lies_whole_in_every_window([Values] LeagueSample sample)
        {
            foreach (PaperWindow window in PaperWindow.All)
            {
                ScreenHost host = Show(At(sample), window);
                VisualElement page = PageOf(host);
                List<PlateButton> plates = page.Query<PlateButton>().ToList().Where(ShownElements.IsShown).Where(IsNotOnTheSheet).ToList();
                List<string> off = page.Query<Label>().ToList()
                    .Where(label => ShownElements.IsShown(label) && label.text.Length > 0 && IsNotOnTheSheet(label) && !window.HoldsClear(label.worldBound))
                    .Select(label => label.text + " at " + label.worldBound)
                    .ToList();

                Assert.That(off, Is.Empty, "the words that run off the window at " + window);
                Assert.That(plates, Is.Not.Empty, "the page's plates at " + window);
                Assert.That(plates.Where(plate => !window.HoldsClear(plate.worldBound)).Select(NameOf), Is.Empty, "the plates that run off the window at " + window);
                Assert.That(plates.Where(plate => window.FoldsThrough(plate.worldBound)).Select(NameOf), Is.Empty, "the plates on the fold's band at " + window);
                Assert.That(SqueezedLabels(page), Is.Empty, "the page's words with less room than they need at " + window);
                Assert.That(StretchedPrint(page), Is.Empty, "the page's print drawn too large for its glyphs at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void The_table_has_a_row_for_every_player_the_last_of_them_over_the_window_s_foot_once_it_is_scrolled_there(PaperWindow window)
        {
            ScreenHost host = Show(At(LeagueSample.Month), window);
            ScrollView scroll = host.League.List.Q<ScrollView>();
            scroll.scrollOffset = new Vector2(0f, scroll.verticalScroller.highValue);
            Settle(simulate, host);
            List<VisualElement> rows = host.League.List.Query(className: StyleNames.LeagueRow).ToList();
            Rect last = rows[rows.Count - 1].worldBound;

            Assert.That(rows.Count, Is.EqualTo(InAMonthsGroup - 1), "the rows of the others");
            Assert.That(last.height, Is.GreaterThan(0f), "the last row's height");
            Assert.That(window.HoldsClear(last), Is.True, "whether the last row lies in the window: " + last);
        }

        [Test]
        public void On_a_wide_window_the_first_column_stays_while_the_longer_one_runs_on()
        {
            ScreenHost host = Show(At(LeagueSample.Month), PaperWindow.TabletSide);
            ScrollView scroll = host.League.List.Q<ScrollView>();
            Rect before = host.League.List.Sheets[0].worldBound;
            float longerBefore = host.League.List.Sheets[1].worldBound.yMin;
            scroll.scrollOffset = new Vector2(0f, scroll.verticalScroller.highValue);
            Settle(simulate, host);

            Assert.That(PaperWindow.TabletSide.HoldsClear(before), Is.True, "whether the first column lies whole in the window: " + before);
            Assert.That(host.League.List.Sheets[1].worldBound.yMin, Is.LessThan(longerBefore - before.height), "the longer column's head once it is scrolled to its end");
            Assert.That(host.League.List.Sheets[0].worldBound.yMin, Is.EqualTo(before.yMin).Within(0.5f), "the first column's head then");
        }

        [Test]
        public void The_month_s_hundredth_place_stays_on_its_row_with_the_others()
        {
            ScreenHost host = ShowOnAPhone(At(LeagueSample.Month));
            List<Label> places = host.League.List.Query(className: StyleNames.LeagueRow).ToList().Select(row => row.Q<Label>(className: StyleNames.LeagueRowPlace)).ToList();

            Assert.That(places.Select(place => place.text), Does.Contain("100"));
            Assert.That(places.Where(place => place.worldBound.xMax - WidthAsDrawn(place) < place.parent.worldBound.xMin).Select(place => place.text), Is.Empty, "the places off their rows");
        }

        [Test]
        public void The_tags_to_win_hang_on_the_ticket_clear_of_the_words_over_them()
        {
            foreach (PaperWindow window in PaperWindow.All)
            {
                ScreenHost host = Show(At(LeagueSample.Intro), window);
                Rect paper = BoundOf(host.LeagueIntro, StyleNames.IntroPaper);
                Rect words = BoundOf(host.LeagueIntro, StyleNames.IntroSentence);
                List<Rect> tags = host.LeagueIntro.Query<HangingTag>().ToList().Select(tag => tag.worldBound).ToList();

                Assert.That(tags.Count, Is.EqualTo(6), "the tags at " + window);
                Assert.That(tags.Where(tag => tag.yMin < paper.yMin + RoomForARing || tag.yMax > paper.yMax), Is.Empty, "the tags off the ticket, " + paper + ", at " + window);
                Assert.That(tags.Where(tag => tag.Overlaps(words)), Is.Empty, "the tags over the words, " + words + ", at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void The_league_s_plate_first_tells_how_the_league_works_and_I_AM_IN_opens_its_page()
        {
            ScreenHost host = ShowOnAPhone(OnTheFirstDay());
            List<string> name = Texts(host.Daily, StyleNames.LeaguePlateName);
            List<string> badge = Texts(host.Daily, StyleNames.LeaguePlateBadge);

            PressTheLeaguesPlate(host);
            bool told = Shows(host, StyleNames.LeagueIntro);
            ClickReading(simulate, host, host.LeagueIntro, "I AM IN");

            Assert.That(name, Is.EqualTo(new[] { "LEAGUE" }), "the plate's words before the player knows the league");
            Assert.That(badge, Is.EqualTo(new[] { "NEW" }), "the plate's badge before the player knows the league");
            Assert.That(told, Is.True, "whether the page of how the league works showed");
            Assert.That(Shows(host, StyleNames.League), Is.True, "whether the league's page shows after I AM IN");
        }

        [Test]
        public void STAY_OUT_takes_the_league_s_plate_off_the_day_s_page_until_the_settings_turn_it_on()
        {
            ScreenHost host = ShowOnAPhone(OnTheFirstDay());
            PressTheLeaguesPlate(host);
            ClickReading(simulate, host, host.LeagueIntro, "STAY OUT");
            bool isBack = Shows(host, StyleNames.Daily);
            bool hasPlate = Shows(host.Daily, StyleNames.LeaguePlate);

            Click(simulate, host, host.Daily, StyleNames.Press4);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            PressTheLeaguesChoice(host, "ON");
            Click(simulate, host, host.SettingsView, StyleNames.Press4);
            simulate.Click(host.Home.Q<HomeTicket>());
            Settle(simulate, host);

            Assert.That(isBack, Is.True, "whether the day's page showed after STAY OUT");
            Assert.That(hasPlate, Is.False, "whether the day's page had the league's plate for a player who is out");
            Assert.That(Shows(host.Daily, StyleNames.LeaguePlate), Is.True, "whether the day's page has the plate once the settings turned the league on");
        }

        [Test]
        public void The_settings_say_nothing_of_the_league_before_the_player_has_been_told_of_it()
        {
            ScreenHost host = ShowOnAPhone(OnTheFirstDay());
            Click(simulate, host, host.Daily, StyleNames.Press4);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            Assert.That(Texts(host.SettingsView, StyleNames.SettingHead), Does.Not.Contain("LEAGUE"), "the settings' headings");
        }

        [Test]
        public void The_tabs_turn_between_the_week_s_table_and_the_month_s()
        {
            ScreenHost host = ShowOnAPhone(At(LeagueSample.Week));
            int inTheWeek = RowsOf(host);
            PressTheTab(host, place: 1);
            int inTheMonth = RowsOf(host);
            LeagueKind afterMonth = PictureOf(host).Kind;
            PressTheTab(host, place: 0);

            Assert.That(inTheWeek, Is.EqualTo(InAWeeksGroup - 1), "the week's rows of the others");
            Assert.That(afterMonth, Is.EqualTo(LeagueKind.Monthly), "the table after the month's tab");
            Assert.That(inTheMonth, Is.EqualTo(InAMonthsGroup - 1), "the month's rows of the others");
            Assert.That(PictureOf(host).Kind, Is.EqualTo(LeagueKind.Weekly), "the table after the week's tab");
        }

        [Test]
        public void The_player_s_plate_waits_at_the_window_s_foot_until_their_row_comes_up()
        {
            ScreenHost host = ShowOnAPhone(At(LeagueSample.Month));
            LeagueYouPlate waiting = host.League.List.WaitingPlate.TryGet(out LeagueYouPlate? plate) ? plate : throw new AssertionException("No plate waits on a phone.");
            LeagueYouPlate own = host.League.List.Sheets[0].You.TryGet(out LeagueYouPlate? row) ? row : throw new AssertionException("The sheet has no row of the player's.");
            Visibility below = waiting.resolvedStyle.visibility;
            float firstRowUnderIt = own.worldBound.yMin;

            ScrollView scroll = host.League.List.Q<ScrollView>();
            scroll.scrollOffset = new Vector2(0f, own.worldBound.yMin - scroll.worldBound.center.y);
            Settle(simulate, host);

            Assert.That(firstRowUnderIt, Is.GreaterThan(waiting.worldBound.yMin), "the player's row, against the waiting plate, before the scroll");
            Assert.That(below, Is.EqualTo(Visibility.Visible), "whether the plate waits while the row is below it");
            Assert.That(PaperWindow.Phone.HoldsClear(waiting.worldBound), Is.True, "whether the waiting plate lies whole in the window");
            Assert.That(waiting.resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "whether the plate waits once the row has come up");
        }

        [Test]
        public void The_list_shows_whole_rows_over_the_waiting_plate([Values(LeagueSample.Week, LeagueSample.Month)] LeagueSample sample)
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f))
            {
                ScreenHost host = Show(At(sample), window);
                float foot = BoundOf(host.League, StyleNames.LeagueStrip).yMin;
                List<Rect> cut = host.League.List.Query(className: StyleNames.LeagueRow).ToList().Select(row => row.worldBound)
                    .Where(row => row.yMin < foot && row.yMax > foot + StripOverARow + 0.5f)
                    .ToList();
                bool waits = Waits(host.League.List.WaitingPlate);

                Assert.That(waits ? cut : new List<Rect>(), Is.Empty, "the rows cut by the waiting plate's strip, whose head is at " + foot + ", at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void A_press_on_the_player_s_plate_opens_the_choice_of_their_sign_and_DONE_keeps_the_picked_one(PaperWindow window)
        {
            ScreenHost host = Show(At(LeagueSample.Week), window);
            simulate.Click(PlatesOfThePlayer(host)[0]);
            Settle(simulate, host);
            bool chooses = Shows(host.League, StyleNames.Signs);
            int plates = host.League.Signs.Plates.Count;

            simulate.Click(host.League.Signs.Plates[(int)PlayerSign.Moon]);
            Settle(simulate, host);
            Option<Icon> picked = SignsOf(host).Sign;
            ClickReading(simulate, host, host.League.Signs, "DONE");

            Assert.That(chooses, Is.True, "whether the choice shows after a press on the plate");
            Assert.That(plates, Is.EqualTo(10), "the eight signs' plates, none's and DONE");
            Assert.That(picked, Is.EqualTo(Option.Some(Icon.Moon)), "the sign on the badge after its plate was pressed");
            Assert.That(Shows(host.League, StyleNames.Signs), Is.False, "whether the choice still shows after DONE");
            Assert.That(YouOf(host).Sign, Is.EqualTo(Option.Some(Icon.Moon)), "the sign on the player's row after DONE");
        }

        [Test]
        public void A_closed_week_shows_once_with_its_tag_and_leads_on_to_the_present_one()
        {
            ScreenHost host = ShowOnAPhone(At(LeagueSample.Closed));
            bool shows = Shows(host, StyleNames.LeagueClosed);
            int tags = host.LeagueClosed.Query<HangingTag>().ToList().Count(ShownElements.IsShown);
            ClickReading(simulate, host, host.LeagueClosed, "THIS WEEK");
            bool leadsOn = Shows(host, StyleNames.League);
            Click(simulate, host, host.League, StyleNames.Press4);
            PressTheLeaguesPlate(host);

            Assert.That(shows, Is.True, "whether the closed week shows first");
            Assert.That(tags, Is.EqualTo(1), "the tags that hang on it");
            Assert.That(leadsOn, Is.True, "whether the present week's page shows after THIS WEEK");
            Assert.That(Shows(host, StyleNames.LeagueClosed), Is.False, "whether the closed week shows a second time");
        }

        [Test]
        public void A_table_that_takes_long_says_one_moment()
        {
            ScreenHost host = ShowOnAPhone(At(LeagueSample.Asking));
            Click(simulate, host, host.League, StyleNames.Press4);
            simulate.Click(Plates(host.Daily, StyleNames.LeaguePlate).Single());
            simulate.FrameUpdate(ShortWait);
            bool shows = Shows(host, StyleNames.League);
            List<string> before = Texts(host.League, StyleNames.LeagueStartWord);
            simulate.FrameUpdate(LongWait);
            Settle(simulate, host);

            Assert.That(shows, Is.True, "whether the league's page shows as soon as its plate is pressed");
            Assert.That(before, Is.Empty, "the sheet's words while the answer may still come at once");
            Assert.That(Texts(host.League, StyleNames.LeagueStartWord), Is.EqualTo(new[] { "ONE MOMENT" }), "the sheet's words once it takes long");
        }

        [Test]
        public void Without_a_connection_a_slip_says_so_and_its_BACK_leads_to_the_day_s_page()
        {
            ScreenHost host = ShowOnAPhone(At(LeagueSample.Offline));
            VisualElement slip = host.League.Q(className: StyleNames.Slip) ?? throw new AssertionException("The page has no slip.");
            List<string> plates = Texts(slip, StyleNames.ButtonLabel);
            ClickReading(simulate, host, slip, "BACK");

            Assert.That(plates, Is.EquivalentTo(new[] { "TRY AGAIN", "BACK" }), "the slip's plates");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page shows after BACK");
        }

        [Test]
        public void The_home_s_ticket_and_the_day_s_page_have_the_player_s_place_in_the_week()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.Solved));
            HomeTicket ticket = host.Home.Q<HomeTicket>();
            List<string> place = Texts(ticket, StyleNames.HomeTicketPlace);
            List<string> day = Texts(ticket, StyleNames.HomeTicketDay);
            simulate.Click(ticket);
            Settle(simulate, host);

            Assert.That(place, Is.EqualTo(new[] { "4TH" }), "the place on the home's ticket");
            Assert.That(day, Is.Empty, "the day's number, whose room the place has taken");
            Assert.That(Texts(host.Daily, StyleNames.LeaguePlateNumber), Is.EqualTo(new[] { "4TH" }), "the place on the league's plate");
            Assert.That(Texts(host.Daily, StyleNames.LeaguePlatePoints), Is.EqualTo(new[] { "11 POINTS" }), "the points on the league's plate");
        }

        /// <summary>The day's lot lies over the ticket's end until the first try has ended; the place is printed between it and the tear line.</summary>
        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void The_place_on_the_home_s_ticket_keeps_clear_of_its_tear_line_and_of_the_day_s_lot(PaperWindow window)
        {
            HomeTicket ticket = Show(PlayerWith(DailySample.NotPlayed), window).Home.Q<HomeTicket>();
            Label place = ticket.Q<Label>(className: StyleNames.HomeTicketPlace);
            Rect words = place.ChangeCoordinatesTo(ticket, new Rect(0f, 0f, WidthOfWords(place), place.layout.height));
            Rect front = BoundOn(ticket, StyleNames.HomeTicketFront);
            Rect lot = BoundOn(ticket, StyleNames.CoveredLot);

            Assert.That(place.text, Is.EqualTo("10TH"));
            Assert.That(lot.xMin - words.xMax, Is.GreaterThan(ClearOnTheTicket), "the room between the place, " + words + ", and the lot, " + lot);
            Assert.That(Mathf.Max(words.xMin - front.xMax, words.yMin - front.yMax), Is.GreaterThan(ClearOnTheTicket), "the room between the tear line, at the end of " + front + ", and the place, " + words);
        }

        private static Navigator PlayerWith(DailySample sample)
        {
            DailyDesk daily = DailySamples.DeskOf(sample, new ResourcesLevelTexts());
            return PlayerOver(daily, LeagueSamples.DeskBeside(sample, daily));
        }

        /// <summary>The day's page of a player who does not know the league yet.</summary>
        private static Navigator OnTheFirstDay()
        {
            Navigator navigator = PlayerWith(DailySample.FirstDay);
            navigator.ShowDaily();

            return navigator;
        }

        private static Navigator At(LeagueSample sample)
        {
            DailyDesk daily = LeagueSamples.DailyOf(sample, new ResourcesLevelTexts());
            Navigator navigator = PlayerOver(daily, LeagueSamples.DeskOf(sample, daily));
            LeagueSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>The league's page that shows.</summary>
        private static VisualElement PageOf(ScreenHost host) => host.Navigator.Screen switch
        {
            AppScreen.League => host.League,
            AppScreen.LeagueIntro => host.LeagueIntro,
            AppScreen.LeagueClosed => host.LeagueClosed,
            _ => throw new AssertionException("No page of the league shows."),
        };

        /// <summary>Where the part of the ticket lies on it, as the ticket would lie straight.</summary>
        private static Rect BoundOn(HomeTicket ticket, string className)
        {
            VisualElement part = ticket.Q(className: className) ?? throw new AssertionException("The ticket has no " + className + ".");
            return part.ChangeCoordinatesTo(ticket, new Rect(Vector2.zero, part.layout.size));
        }

        /// <summary>Whether this is none of the table's own, which scrolls and runs off the window's foot.</summary>
        private static bool IsNotOnTheSheet(VisualElement element) => element.GetFirstAncestorOfType<ScrollView>() is null;

        private static string NameOf(PlateButton plate) => string.Join(".", plate.GetClasses()) + " at " + plate.worldBound;

        private static bool Waits(Option<LeagueYouPlate> waiting) =>
            waiting.TryGet(out LeagueYouPlate? plate) && plate.resolvedStyle.visibility == Visibility.Visible;

        /// <summary>The player's plates that show and can be pressed: their row's, and the one that waits for it.</summary>
        private static List<LeagueYouPlate> PlatesOfThePlayer(ScreenHost host) => host.League.List.Query<LeagueYouPlate>().ToList()
            .Where(plate => ShownElements.IsShown(plate) && plate.resolvedStyle.visibility == Visibility.Visible)
            .ToList();

        private static LeaguePicture PictureOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.League page ? LeaguePicture.Of(page) : throw new AssertionException("The league's page does not show.");

        private static SignsPicture SignsOf(ScreenHost host) =>
            PictureOf(host).Signs.TryGet(out SignsPicture? signs) ? signs : throw new AssertionException("The choice of a sign does not show.");

        private static LeagueYouPicture YouOf(ScreenHost host) =>
            PictureOf(host).Body is LeagueBodyPicture.Table table ? table.Group.You : throw new AssertionException("The league's page has no table.");

        private static int RowsOf(ScreenHost host) => host.League.List.Query(className: StyleNames.LeagueRow).ToList().Count;

        private void PressTheLeaguesPlate(ScreenHost host) => Click(simulate, host, host.Daily, StyleNames.LeaguePlate);

        /// <summary>Presses the tab at this place over the table: the week's, or the month's after it.</summary>
        private void PressTheTab(ScreenHost host, int place)
        {
            simulate.Click(host.League.Query<PaperTab>().ToList()[place]);
            Settle(simulate, host);
        }

        /// <summary>Presses a choice of the league's switch, whose row is the last of the settings'.</summary>
        private void PressTheLeaguesChoice(ScreenHost host, string choice)
        {
            VisualElement row = host.SettingsView.Query(className: StyleNames.SettingRow).ToList().Last(ShownElements.IsShown);
            ClickReading(simulate, host, row, choice);
        }
    }
}

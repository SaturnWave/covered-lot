using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The duels on the design's screens (Q191 to Q197, drawn as Q199 picked), driven as a player drives them, for the picked
    /// design's own player (<see cref="DuelSamples"/>), in the windows the design was drawn in. Each of their pages lies whole
    /// in the window, its words whole and its print sharp, and what is pressed keeps clear of a fold; so do the home's two
    /// tickets, of which the second opens the duels. A try is played on the play screen without help, asks in a slip before it
    /// is left, and leads to the duel's own page, where the opponent can be blocked and both tries watched. A friend's code is
    /// sent and typed. On the rating board the player's plate waits at the window's foot while their row lies below it.
    /// </summary>
    [HostileCulture]
    public sealed class DuelScreensTests : PaperScreensFixture
    {
        /// <summary>The past duels of the design's player.</summary>
        private const int PastDuels = 25;

        /// <summary>The least room between the tear line of a home's ticket and what is printed beside it.</summary>
        private const float ClearOfTheTear = 3f;

        /// <summary>How far an edge may lie off its place: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        /// <summary>Shorter, and longer, than the server may take before a page says it is being asked, in seconds.</summary>
        private const double ShortWait = 0.1;
        private const double LongWait = 1.0;

        /// <summary>Longer than COPIED stands in the place of COPY, in seconds.</summary>
        private const double LongerThanCopied = 2.1;

        /// <summary>The least that a free place for a result keeps beside a friend's ticket with its code on it.</summary>
        private const float LeastFreePlace = 50f;

        /// <summary>The widest window that prints a slip's sentence in the lines it has room for; a larger one keeps its parts.</summary>
        private const float WidestNarrowWindow = 500f;

        private static readonly (DailySample Day, DuelSample Duels)[] Homes =
        {
            (DailySample.FirstDay, DuelSample.FirstVisit), (DailySample.NotPlayed, DuelSample.Page), (DailySample.Solved, DuelSample.TryOpen),
        };

        [Test]
        public void A_page_of_the_duels_lies_whole_in_every_window([Values] DuelSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.All)
            {
                ScreenHost host = Show(At(sample), window);
                faults.AddRange(FaultsOf(PageOf(host), window).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        /// <summary>
        /// Sizes are rounded to the display's pixels, so a part that takes its room from another's size may rest at one density
        /// and go back and forth for ever at the next. The panel then logs an error, which fails the test.
        /// </summary>
        [Test]
        public void The_pages_come_to_rest_at_other_densities_too([Values(2f, 2.3f, 2.56f, 3.2f, 3.6f)] float pixelsPerUnit)
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f).Append(PaperWindow.InnerSide))
            {
                foreach (DuelSample sample in new[] { DuelSample.Page, DuelSample.TryOpen, DuelSample.Won, DuelSample.BoardFarDown, DuelSample.Watching })
                {
                    ScreenHost host = Show(At(sample), window.At(pixelsPerUnit));
                    Assert.That(PageOf(host).worldBound.height, Is.GreaterThan(0f), "the page's height at " + window);
                    host.RemoveFromHierarchy();
                }
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void The_home_s_two_tickets_lie_whole_over_the_levels_and_off_the_fold(PaperWindow window)
        {
            foreach ((DailySample day, DuelSample duels) in Homes)
            {
                ScreenHost host = Show(AtHome(day, duels), window);
                List<HomeTicket> tickets = host.Home.Query<HomeTicket>().ToList();
                Rect levels = BoundOf(host.Home, StyleNames.Levels);
                Rect attract = BoundOf(host.Home, StyleNames.Attract);
                string of = " with the day " + day + " and the duels " + duels;

                Assert.That(tickets.Count, Is.EqualTo(2), "the tickets on the home" + of);
                Assert.That(tickets[0].worldBound.Overlaps(tickets[1].worldBound), Is.False, "whether one ticket lies on the other" + of);
                Assert.That(window.HoldsClear(levels), Is.True, "whether the levels lie whole in the window" + of + ": " + levels);
                foreach (HomeTicket ticket in tickets)
                {
                    Rect bound = ticket.worldBound;

                    Assert.That(window.HoldsClear(bound), Is.True, "whether the ticket lies whole in the window" + of + ": " + bound);
                    Assert.That(bound.yMax, Is.LessThanOrEqualTo(levels.yMin), "the ticket's foot, against the top of LEVELS" + of);
                    Assert.That(bound.Overlaps(attract), Is.False, "whether the ticket, " + bound + ", lies on the attract lot's box, " + attract + of);
                    Assert.That(window.FoldsThrough(bound), Is.False, "whether the ticket lies on the fold's band" + of + ": " + bound);
                    Assert.That(SqueezedLabels(ticket), Is.Empty, "the ticket's words with less room than they need" + of);
                    Assert.That(StretchedPrint(ticket), Is.Empty, "the ticket's print drawn too large for its glyphs" + of);
                }

                host.RemoveFromHierarchy();
            }
        }

        /// <summary>A stub's print keeps to the stub, clear of the tear line, and the day's lot lies on none of it.</summary>
        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void What_is_printed_on_the_home_s_tickets_keeps_to_its_stub(PaperWindow window)
        {
            foreach ((DailySample day, DuelSample duels) in Homes)
            {
                ScreenHost host = Show(AtHome(day, duels), window);
                foreach (HomeTicket ticket in host.Home.Query<HomeTicket>().ToList())
                {
                    Rect name = PlaceOn(ticket, TheOne(ticket, StyleNames.HomeTicketFront));
                    Rect rest = PlaceOn(ticket, TheOne(ticket, StyleNames.HomeTicketRest));
                    Rect clear = name.xMax <= rest.xMin + 0.5f
                        ? Rect.MinMaxRect(rest.xMin + ClearOfTheTear, rest.yMin, rest.xMax, rest.yMax)
                        : Rect.MinMaxRect(rest.xMin, rest.yMin + ClearOfTheTear, rest.xMax, rest.yMax);
                    List<(string Words, Rect Place)> print = ShownElements.OfType<Label>(TheOne(ticket, StyleNames.HomeTicketRest))
                        .Select(label => (label.text, WordsOn(ticket, label)))
                        .ToList();
                    List<Rect> lots = ShownElements.WithClass(ticket, StyleNames.CoveredLot).Select(lot => PlaceOn(ticket, lot)).ToList();
                    string where = " at " + window + " with the day " + day + " and the duels " + duels;

                    Assert.That(print, Is.Not.Empty, "what is printed beyond the tear line" + where);
                    Assert.That(print.Where(each => !Holds(clear, each.Place)), Is.Empty, "the print off its stub's clear part, " + clear + "," + where);
                    Assert.That(print.Where(each => lots.Any(each.Place.Overlaps)), Is.Empty, "the print under the day's lot, " + string.Join(" ", lots) + "," + where);
                }

                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void A_new_player_s_tickets_say_what_the_day_and_a_duel_are()
        {
            ScreenHost host = ShowOnAPhone(AtHome(DailySample.FirstDay, DuelSample.FirstVisit));
            List<HomeTicket> tickets = host.Home.Query<HomeTicket>().ToList();

            Assert.That(tickets.Select(ticket => Texts(ticket, StyleNames.HomeTicketName).Single()), Is.EqualTo(new[] { "DAILY LOT", "DUEL" }));
            Assert.That(tickets.Select(ticket => Texts(ticket, StyleNames.HomeTicketBadge).Single()), Is.EqualTo(new[] { "NEW", "NEW" }));
            Assert.That(Texts(tickets[0], StyleNames.HomeTicketDay), Is.EqualTo(new[] { "17" }), "the day");
            Assert.That(Shows(tickets[0], StyleNames.CoveredLot), Is.True, "whether the day's lot lies on its ticket");
            Assert.That(ShownElements.LabelTexts(TheOne(tickets[1], StyleNames.HomeTicketRest)), Is.EqualTo(new[] { "SAME LOT,", "ONE TRY EACH" }), "what a duel is");
        }

        [Test]
        public void A_press_on_the_duels_ticket_opens_their_page_and_the_way_back_leads_home_where_the_new_result_is_seen()
        {
            ScreenHost host = ShowOnAPhone(AtHome(DailySample.NotPlayed, DuelSample.Page));
            List<string> before = ShownElements.LabelTexts(DuelsTicketOf(host));

            Press(host, DuelsTicketOf(host));
            bool shows = Shows(host, StyleNames.Duels);
            PressTheWayBack(host);

            Assert.That(before, Is.EqualTo(new[] { "DUEL", "1,586", "RATING", "1 NEW RESULT" }), "the duels' ticket");
            Assert.That(shows, Is.True, "whether the duels' page showed");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home shows after the way back");
            Assert.That(Texts(DuelsTicketOf(host), StyleNames.HomeTicketWord), Is.EqualTo(new[] { "2 WAITING" }), "how the duels stand once their page has been seen");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void The_oldest_duel_comes_up_over_the_window_s_foot_once_the_list_is_scrolled(PaperWindow window)
        {
            ScreenHost host = Show(At(DuelSample.Page), window);
            ScrollView scroll = host.Duels.Q<ScrollView>();
            ScrollTo(host, scroll, scroll.verticalScroller.highValue);
            List<VisualElement> rows = ShownElements.WithClass(host.Duels, StyleNames.DuelRow);
            Rect last = rows[rows.Count - 1].worldBound;

            Assert.That(rows.Count, Is.EqualTo(PastDuels), "the duels that are over");
            Assert.That(last.height, Is.GreaterThan(0f), "the last row's height");
            Assert.That(window.HoldsClear(last), Is.True, "whether the oldest duel lies in the window: " + last);
        }

        [Test]
        public void A_press_on_a_duel_s_ticket_opens_its_own_page_and_the_way_back_leads_to_the_list()
        {
            ScreenHost host = Show(At(DuelSample.Page), PaperWindow.TabletSide);

            Press(host, ShownElements.WithClass(host.Duels, StyleNames.DuelRow)[0]);
            List<string> over = Texts(host.DuelEnded, StyleNames.ButtonLabel);
            PressTheWayBack(host);
            bool isBack = Shows(host, StyleNames.Duels);
            Press(host, ShownElements.WithClass(host.Duels, StyleNames.DuelHalf)[0]);

            Assert.That(over, Is.EqualTo(new[] { "WATCH YOURS", "WATCH THEIRS", "NEXT DUEL" }), "the plates of a duel that is over");
            Assert.That(isBack, Is.True, "whether the duels' page showed after the way back");
            Assert.That(Texts(host.DuelEnded, StyleNames.ButtonLabel), Is.EqualTo(new[] { "DUELS", "START ANOTHER" }), "the plates of a duel that waits for a rival");
        }

        [Test]
        public void The_way_back_from_a_duel_leads_to_where_the_player_was_on_the_list()
        {
            ScreenHost host = ShowOnAPhone(AtHome(DailySample.NotPlayed, DuelSample.Page));
            Press(host, DuelsTicketOf(host));
            ScrollView scroll = host.Duels.Q<ScrollView>();
            ScrollTo(host, scroll, scroll.verticalScroller.highValue);
            float left = scroll.scrollOffset.y;

            Press(host, ShownElements.WithClass(host.Duels, StyleNames.DuelRow).Last());
            bool showsTheDuel = Shows(host, StyleNames.DuelEnded);
            PressTheWayBack(host);
            float back = scroll.scrollOffset.y;
            PressTheWayBack(host);
            Press(host, DuelsTicketOf(host));

            Assert.That(showsTheDuel, Is.True, "whether the duel's page showed");
            Assert.That(left, Is.GreaterThan(0f), "how far down the list the player was");
            Assert.That(back, Is.EqualTo(left).Within(Rounding), "how far down it stands after the way back from the duel");
            Assert.That(scroll.scrollOffset.y, Is.Zero, "how far down it stands once the page is opened from the home");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void The_places_for_three_results_share_their_row_and_a_friend_s_code_leaves_the_free_one_its_frame(PaperWindow window)
        {
            foreach (DuelSample sample in new[] { DuelSample.FirstVisit, DuelSample.Page, DuelSample.Full, DuelSample.TryOpen })
            {
                ScreenHost host = Show(At(sample), window);
                VisualElement row = TheOne(host.Duels, StyleNames.DuelPlaces);
                List<float> widths = row.Children().Select(place => place.layout.width).ToList();
                string of = " with the duels " + sample + ": " + string.Join(", ", widths);

                Assert.That(widths.Count, Is.EqualTo(3), "the places" + of);
                if (row.ClassListContains(StyleNames.DuelPlacesCoded))
                {
                    Assert.That(widths[2], Is.GreaterThanOrEqualTo(LeastFreePlace), "the free place's width" + of);
                }
                else
                {
                    Assert.That(widths.Max() - widths.Min(), Is.LessThan(1f), "how much wider one place is than another" + of);
                }

                host.RemoveFromHierarchy();
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void A_slip_s_sentence_has_the_lines_that_the_design_gives_it(PaperWindow window)
        {
            bool isNarrow = window.Size.x <= WidestNarrowWindow;
            string[] full = isNarrow ? new[] { "No rival", "is waiting", "right now." } : new[] { "No rival is waiting", "right now." };
            string[] why = isNarrow
                ? new[] { "Your three results still wait for one.", "Try again later." }
                : new[] { "Your three results still wait for one. Try again later." };

            Assert.That(LinesOver(DuelSample.Full, window, StyleNames.SlipSentence), Is.EqualTo(full), "with three results that wait");
            Assert.That(LinesOver(DuelSample.Full, window, StyleNames.SlipLine), Is.EqualTo(why), "under it");
            Assert.That(LinesOver(DuelSample.NoLot, window, StyleNames.SlipSentence), Is.EqualTo(new[] { "No lot is ready", "right now." }), "without a lot");
            Assert.That(LinesOver(DuelSample.Offline, window, StyleNames.SlipSentence), Is.EqualTo(new[] { "A duel needs", "the internet." }), "without an answer");
        }

        [Test]
        public void With_three_results_waiting_a_slip_says_so_and_leads_to_a_friend_s_code()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Full));
            List<string> plates = Texts(SlipOver(host.Duels), StyleNames.ButtonLabel);
            ClickReading(simulate, host, SlipOver(host.Duels), "BACK");
            bool isAway = !Shows(host.Duels, StyleNames.SlipCard);
            Click(simulate, host, host.Duels, StyleNames.DuelStart);
            ClickReading(simulate, host, SlipOver(host.Duels), "ENTER A CODE");

            Assert.That(plates, Is.EquivalentTo(new[] { "ENTER A CODE", "BACK" }), "the slip's plates");
            Assert.That(isAway, Is.True, "whether BACK put the slip away");
            Assert.That(Shows(host, StyleNames.TypingCode), Is.True, "whether the page where a code is typed shows after ENTER A CODE");
        }

        [Test]
        public void The_open_try_goes_on_with_DUEL_on_the_plate_and_no_help()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.TryOpen));

            BeginTheTry(host);

            Assert.That(host.Navigator.Screen, Is.InstanceOf<AppScreen.PlayingDuel>(), "the screen after the page's plate");
            Assert.That(Texts(host.Play, StyleNames.PlateKicker), Is.EqualTo(new[] { "DUEL" }), "the plate's kicker");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "ONE TRY" }), "the plate's words");
            Assert.That(InsightOf(host).resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "whether INSIGHT is hidden, in the place it keeps");
            Assert.That(Plates(TopBar(host), StyleNames.Press4).Count, Is.EqualTo(2), "the top bar's plates: Home and Rules, no Restart");
        }

        [Test]
        public void Home_over_a_duel_s_try_asks_in_a_slip_and_LEAVE_keeps_the_try_open()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.TryOpen));
            BeginTheTry(host);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            List<string> asked = Texts(SlipOver(host.Play), StyleNames.ButtonLabel).Concat(Texts(SlipOver(host.Play), StyleNames.SlipQuietWord)).ToList();
            ClickReading(simulate, host, SlipOver(host.Play), "LEAVE");

            Assert.That(asked, Is.EqualTo(new[] { "KEEP PLAYING", "LEAVE", "GIVE UP" }), "the slip's plates");
            Assert.That(Shows(host, StyleNames.Duels), Is.True, "whether the duels' page shows after LEAVE");
            Assert.That(Texts(host.Duels, StyleNames.DuelTryEnd), Is.EqualTo(new[] { "IS OPEN" }), "the try on the page");
        }

        [Test]
        public void GIVE_UP_ends_the_try_unsolved_and_leads_to_the_duel_s_page()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.TryOpen));
            BeginTheTry(host);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            Click(simulate, host, SlipOver(host.Play), StyleNames.SlipQuiet);

            Assert.That(Shows(host, StyleNames.DuelEnded), Is.True, "whether the duel's page shows");
            Assert.That(ShownElements.LabelTexts(host.DuelEnded), Is.SupersetOf(new[] { "NOT", "SOLVED" }), "what the page has of the try");
        }

        [Test]
        public void A_duel_s_try_won_leads_to_the_duel_s_page_at_once()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.TryOpen));

            SlideAll(simulate, host, ParPathOf(BeginTheTry(host).Entry.Level));

            Assert.That(Shows(host, StyleNames.DuelEnded), Is.True, "whether the duel's page shows after the win");
            Assert.That(Shows(host, StyleNames.WinCard), Is.False, "whether the levels' win card shows");
        }

        [Test]
        public void A_duel_s_try_lost_says_why_before_the_duel_s_page()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.TryOpen));
            int[] losing = LosingTaps.For(BeginTheTry(host).Entry);
            SlideAll(simulate, host, losing.Take(losing.Length - 1).ToArray());

            host.Play.Scene.ScriptSlide(new PieceId((byte)losing[losing.Length - 1]));
            var said = new HashSet<string>();
            for (int step = 0; step < 200 && host.Navigator.Screen is AppScreen.PlayingDuel; step++)
            {
                host.Advance(100f);
                simulate.FrameUpdate();
                said.Add(Toast(host));
            }

            Settle(simulate, host);

            Assert.That(said.Any(text => text.Length > 0), Is.True, "whether a toast said why the try ended");
            Assert.That(Shows(host, StyleNames.FailCard), Is.False, "whether the levels' fail card shows");
            Assert.That(Shows(host, StyleNames.DuelEnded), Is.True, "whether the duel's page shows after the fail");
        }

        [Test]
        public void While_the_server_counts_the_try_the_duel_s_page_says_one_moment_once_that_takes_long()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Sending));
            PressTheWayBack(host);
            simulate.Click(TheOne(host.Duels, StyleNames.DuelTryUnsent));
            simulate.FrameUpdate(ShortWait);
            bool shows = Shows(host, StyleNames.DuelEnded);
            List<string> before = ShownElements.LabelTexts(host.DuelEnded);
            simulate.FrameUpdate(LongWait);
            Settle(simulate, host);

            Assert.That(shows, Is.True, "whether the duel's page shows as soon as its stub is pressed");
            Assert.That(before, Does.Not.Contain("ONE MOMENT"), "the page's words while the answer may still come at once");
            Assert.That(ShownElements.LabelTexts(host.DuelEnded), Does.Contain("ONE MOMENT"), "the page's words once it takes long");
        }

        [Test]
        public void BLOCK_asks_first_and_KEEP_puts_the_question_away()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Won));

            Press(host, TheOne(host.DuelEnded, StyleNames.BlockCorner));
            List<string> asked = Texts(SlipOver(host.DuelEnded), StyleNames.ButtonLabel);
            ClickReading(simulate, host, SlipOver(host.DuelEnded), "KEEP");

            Assert.That(asked, Is.EquivalentTo(new[] { "BLOCK", "KEEP" }), "the slip's plates");
            Assert.That(Shows(host.DuelEnded, StyleNames.SlipCard), Is.False, "whether the slip still shows after KEEP");
            Assert.That(Shows(host, StyleNames.DuelEnded), Is.True, "whether the duel's page still shows");
        }

        [Test]
        public void A_friend_s_code_is_typed_on_the_game_s_own_keys_and_PLAY_waits_until_it_is_whole()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Page));
            Click(simulate, host, host.Duels, StyleNames.DuelWay, place: 1);
            foreach (char letter in "7KQ4MXT")
            {
                Press(host, KeyReading(host, letter.ToString()));
            }

            bool isDull = PlateReading(host.TypingCode, "PLAY").IsDull;
            Press(host, KeyReading(host, "8"));
            string whole = CodeOn(host);
            bool isReady = !PlateReading(host.TypingCode, "PLAY").IsDull;
            Press(host, Plates(host.TypingCode, StyleNames.Key).Last());

            Assert.That(isDull, Is.True, "whether PLAY takes no press while a character is missing");
            Assert.That(whole, Is.EqualTo("7KQ4MXT8"), "the code in the wells");
            Assert.That(isReady, Is.True, "whether PLAY takes a press once the code is whole");
            Assert.That(CodeOn(host), Is.EqualTo("7KQ4MXT"), "the code once its last character is taken back");
        }

        [Test]
        public void PASTE_types_the_code_that_the_player_copied()
        {
            var texts = new GameOnlyTexts();
            texts.Copy("Duel me in Covered Lot! Open DUELS, tap ENTER A CODE and paste this: 7KQ4 MXT8");
            ScreenHost host = Show(At(DuelSample.Typing), PaperWindow.Phone, texts);

            Press(host, KeyReading(host, "PASTE"));

            Assert.That(CodeOn(host), Is.EqualTo("7KQ4MXT8"));
        }

        [Test]
        public void SHARE_sends_the_code_s_invitation_and_COPY_says_COPIED_for_a_while()
        {
            var texts = new GameOnlyTexts();
            ScreenHost host = Show(At(DuelSample.CodeToSend), PaperWindow.Phone, texts);

            ClickReading(simulate, host, host.CodeToSend, "SHARE");
            simulate.Click(PlateReading(host.CodeToSend, "COPY"));
            simulate.FrameUpdate(ShortWait);
            List<string> copied = Texts(host.CodeToSend, StyleNames.ButtonLabel);
            simulate.FrameUpdate(LongerThanCopied);
            Settle(simulate, host);

            Assert.That(texts.Shared, Does.EndWith(": 7KQ4 MXT9"), "what is shared");
            Assert.That(texts.Copied, Is.EqualTo("7KQ4 MXT9"), "what is copied");
            Assert.That(copied, Is.EqualTo(new[] { "SHARE", "COPIED" }), "the plates once the code is copied");
            Assert.That(Texts(host.CodeToSend, StyleNames.ButtonLabel), Is.EqualTo(new[] { "SHARE", "COPY" }), "the plates a while later");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void A_watched_lot_lies_whole_beside_the_sheet_and_the_plates_of_its_page(PaperWindow window)
        {
            ScreenHost host = Show(At(DuelSample.Watching), window);
            List<Rect> pieces = ShownElements.OfType<PieceFigure>(host.Replay).Where(figure => figure.Id.HasValue).Select(piece => piece.worldBound).ToList();
            List<Rect> over = Plates(host.Replay, StyleNames.ReplayPlate).Select(plate => plate.worldBound)
                .Append(BoundOf(host.Replay, StyleNames.ReplayPaper))
                .Append(BoundOf(host.Replay, StyleNames.ReplayTitle))
                .ToList();

            Assert.That(pieces, Is.Not.Empty, "the pieces on the page");
            Assert.That(pieces.Where(piece => !window.HoldsClear(piece)), Is.Empty, "the pieces that run off the window");
            Assert.That(pieces.Where(piece => over.Any(piece.Overlaps)), Is.Empty, "the pieces under the sheet, the plates or the title, " + string.Join(" ", over));
        }

        [Test]
        public void A_watched_try_plays_by_itself_and_its_plates_step_it_stop_it_and_begin_it_again()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Watching));
            Watching watching = WatchedOn(host);
            List<PlateButton> plates = Plates(host.Replay, StyleNames.ReplayPlate);
            int stopped = watching.Step;

            Press(host, plates[0]);
            (int step, int toCome) back = (watching.Step, ToComeOn(host));
            Press(host, plates[2]);
            int on = watching.Step;
            simulate.Click(plates[1]);
            bool plays = watching.IsPlaying;
            for (int wait = 0; wait < 5 && !watching.IsOver; wait++)
            {
                Settle(simulate, host);
            }

            bool playedToTheEnd = watching.IsOver;
            int leftAtTheEnd = ToComeOn(host);
            simulate.Click(plates[1]);

            int pieces = watching.Try.Order.Count;
            Assert.That(back, Is.EqualTo((stopped - 1, pieces - stopped + 1)), "the pieces that have left and those to come after one step back");
            Assert.That(on, Is.EqualTo(stopped), "the pieces that have left after one step on");
            Assert.That(plays, Is.True, "whether the try plays after its red plate was pressed");
            Assert.That(playedToTheEnd, Is.True, "whether it played to its end");
            Assert.That(leftAtTheEnd, Is.Zero, "the pieces to come on the sheet at the end");
            Assert.That((watching.Step, watching.IsPlaying), Is.EqualTo((0, true)), "where it stands once the red plate is pressed at the end");
        }

        [Test]
        public void A_watched_try_plays_twice_as_fast_once_2X_is_pressed()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Won));
            OpenTheirTry(host);
            int usual = LeftInFiveSeconds(host);
            PressTheWayBack(host);

            OpenTheirTry(host);
            simulate.Click(Plates(host.Replay, StyleNames.ReplayPlate).Last());

            Assert.That(usual, Is.InRange(3, 8), "the pieces that leave in the first five seconds");
            Assert.That(LeftInFiveSeconds(host), Is.EqualTo(2 * usual).Within(1), "the pieces that leave in them at 2X");
        }

        [Test]
        public void The_player_s_plate_waits_at_the_board_s_foot_until_their_row_comes_up()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.BoardFarDown));
            RatingList list = host.RatingBoard.List;
            RatingYouPlate waiting = Held(list.WaitingPlate);
            RatingYouPlate own = Held(list.Sheets[0].You);
            Visibility below = waiting.resolvedStyle.visibility;
            bool isWhole = PaperWindow.Phone.HoldsClear(waiting.worldBound);

            ScrollView scroll = list.Q<ScrollView>();
            ScrollTo(host, scroll, own.worldBound.yMin - scroll.worldBound.center.y);

            Assert.That(below, Is.EqualTo(Visibility.Visible), "whether the plate waits while the row is below it");
            Assert.That(isWhole, Is.True, "whether the waiting plate lies whole in the window");
            Assert.That(PaperWindow.Phone.HoldsClear(own.worldBound), Is.True, "whether the player's own row has come up: " + own.worldBound);
            Assert.That(waiting.resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "whether the plate waits once it has");
        }

        [Test]
        public void The_board_shows_whole_rows_over_the_waiting_plate()
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f))
            {
                ScreenHost host = Show(At(DuelSample.BoardFarDown), window);
                float foot = BoundOf(host.RatingBoard, StyleNames.BoardStrip).yMin;
                List<Rect> rows = host.RatingBoard.List.Query(className: StyleNames.BoardRow).ToList().Select(row => row.worldBound).ToList();

                Assert.That(rows.Any(row => row.yMin > foot), Is.True, "whether rows go on under the strip at " + window);
                Assert.That(rows.Where(row => row.yMin < foot - Rounding && row.yMax > foot + (2f * Rounding)), Is.Empty, "the rows cut by the strip, whose head is at " + foot + ", at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void The_hundredth_place_comes_up_over_the_window_s_foot_once_the_board_is_scrolled()
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f))
            {
                ScreenHost host = Show(At(DuelSample.BoardFarDown), window);
                ScrollView scroll = host.RatingBoard.List.Q<ScrollView>();
                ScrollTo(host, scroll, scroll.verticalScroller.highValue);
                List<VisualElement> rows = ShownElements.WithClass(host.RatingBoard, StyleNames.BoardRow);

                Assert.That(Texts(rows[rows.Count - 1], StyleNames.BoardPlace), Is.EqualTo(new[] { "100" }), "the last row's place at " + window);
                Assert.That(window.HoldsClear(rows[rows.Count - 1].worldBound), Is.True, "whether the last row lies in the window at " + window + ": " + rows[rows.Count - 1].worldBound);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The owner's home with the day and the duels standing so.</summary>
        private static Navigator AtHome(DailySample day, DuelSample duels)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(day, texts);
            return PlayerOver(daily, LeagueSamples.DeskBeside(day, daily), DuelSamples.DeskOf(duels, texts));
        }

        private static Navigator At(DuelSample sample)
        {
            Navigator navigator = AtHome(DailySample.Solved, sample);
            DuelSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>The duels' page that shows.</summary>
        private static VisualElement PageOf(ScreenHost host) => host.Navigator.Screen switch
        {
            AppScreen.Duels => host.Duels,
            AppScreen.DuelEnded => host.DuelEnded,
            AppScreen.FriendDuel => host.FriendDuel,
            AppScreen.CodeToSend => host.CodeToSend,
            AppScreen.TypingCode => host.TypingCode,
            AppScreen.RatingBoard => host.RatingBoard,
            AppScreen.Replay => host.Replay,
            _ => throw new AssertionException("No page of the duels shows."),
        };

        /// <summary>
        /// The page's words and plates that do not lie whole in the window, what takes a press on the window's fold (a plate
        /// that only shows something may lie across it), and the words with too little room or drawn too large for their glyphs.
        /// </summary>
        private IEnumerable<string> FaultsOf(VisualElement page, PaperWindow window)
        {
            List<Label> print = ShownElements.OfType<Label>(page).Where(label => label.text.Length > 0).ToList();
            List<PlateButton> plates = ShownElements.OfType<PlateButton>(page);
            Assert.That(print, Is.Not.Empty, "the page's words at " + window);
            Assert.That(plates, Is.Not.Empty, "the page's plates at " + window);

            return print.Where(label => !LiesIn(window, label)).Select(label => "runs off the window: " + label.text + " at " + label.worldBound)
                .Concat(plates.Where(plate => !LiesIn(window, plate)).Select(plate => "runs off the window: " + NameOf(plate)))
                .Concat(plates.Where(plate => TakesAPress(plate) && !Scrolls(plate) && window.FoldsThrough(plate.worldBound)).Select(plate => "lies on the fold: " + NameOf(plate)))
                .Concat(SqueezedLabels(page).Select(words => "has too little room: " + words))
                .Concat(StretchedPrint(page).Select(words => "is drawn too large for its glyphs: " + words));
        }

        private static bool TakesAPress(PlateButton plate) => plate.ClassListContains(StyleNames.Pressable);

        /// <summary>Whether this lies whole in the window; of what scrolls, which runs off its foot, whether it lies between its sides.</summary>
        private static bool LiesIn(PaperWindow window, VisualElement element) =>
            Scrolls(element) ? window.HoldsAcross(element.worldBound) : window.HoldsClear(element.worldBound);

        private static bool Scrolls(VisualElement element) => element.GetFirstAncestorOfType<ScrollView>() is not null;

        private static string NameOf(PlateButton plate) => string.Join(".", plate.GetClasses()) + " at " + plate.worldBound;

        private static T Held<T>(Option<T> plate)
            where T : class => plate.TryGet(out T? held) ? held : throw new AssertionException("The board has no such plate.");

        /// <summary>The one shown element of the class.</summary>
        private static VisualElement TheOne(VisualElement within, string className) => ShownElements.WithClass(within, className).Single();

        /// <summary>The lines of the sentences with this class on the slip over the duels' page.</summary>
        private List<string> LinesOver(DuelSample sample, PaperWindow window, string className)
        {
            ScreenHost host = Show(At(sample), window);
            List<string> lines = ShownElements.WithClass(SlipOver(host.Duels), className).SelectMany(sentence => Texts(sentence, StyleNames.Line)).ToList();
            host.RemoveFromHierarchy();

            return lines;
        }

        private static HomeTicket DuelsTicketOf(ScreenHost host) => host.Home.Query<HomeTicket>().ToList().Last();

        /// <summary>Where the part of the ticket lies on it, as the ticket would lie straight.</summary>
        private static Rect PlaceOn(HomeTicket ticket, VisualElement part) => part.ChangeCoordinatesTo(ticket, new Rect(Vector2.zero, part.layout.size));

        /// <summary>Where the label's words lie on the ticket: from its left end, as far as they run.</summary>
        private static Rect WordsOn(HomeTicket ticket, Label label) =>
            label.ChangeCoordinatesTo(ticket, new Rect(label.contentRect.position, new Vector2(WidthOfWords(label), label.contentRect.height)));

        private static bool Holds(Rect room, Rect print) =>
            print.xMin >= room.xMin - Rounding && print.xMax <= room.xMax + Rounding && print.yMin >= room.yMin - Rounding && print.yMax <= room.yMax + Rounding;

        private static PlateButton KeyReading(ScreenHost host, string word) =>
            Plates(host.TypingCode, StyleNames.Key).Single(key => ShownElements.LabelTexts(key).Contains(word));

        private static string CodeOn(ScreenHost host) => string.Concat(Texts(host.TypingCode, StyleNames.WellLetter));

        private static Watching WatchedOn(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Replay { State: ReplayState.Given given } ? given.Watching : throw new AssertionException("No try is watched.");

        /// <summary>Opens the rival's try from the page of a duel that is over: it begins to play as its page is laid out.</summary>
        private void OpenTheirTry(ScreenHost host)
        {
            simulate.Click(PlateReading(host.DuelEnded, "WATCH THEIRS"));
            simulate.FrameUpdate();
        }

        /// <summary>How many pieces of the watched try have left after five seconds more, which pass in steps about as short as a frame's.</summary>
        private static int LeftInFiveSeconds(ScreenHost host)
        {
            for (int step = 0; step < 250; step++)
            {
                host.Advance(20f);
            }

            return WatchedOn(host).Step;
        }

        /// <summary>How many pieces the sheet has as still in the lot.</summary>
        private static int ToComeOn(ScreenHost host) => ShownElements.WithClass(host.Replay, StyleNames.ReplayMoveToCome).Count;

        private void Press(ScreenHost host, VisualElement pressed)
        {
            simulate.Click(pressed);
            Settle(simulate, host);
        }

        private void PressTheWayBack(ScreenHost host) => Click(simulate, host, PageOf(host).Q<PaperBar>(), StyleNames.Press4);

        private void ScrollTo(ScreenHost host, ScrollView scroll, float offset)
        {
            scroll.scrollOffset = new Vector2(0f, offset);
            Settle(simulate, host);
        }

        /// <summary>Goes on with the open try from the duels' page.</summary>
        private GameSession BeginTheTry(ScreenHost host)
        {
            Click(simulate, host, host.Duels, StyleNames.DuelStart);
            return host.Navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new AssertionException("No try is in play.");
        }
    }
}

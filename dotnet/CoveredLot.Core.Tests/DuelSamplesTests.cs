using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of the duels show what the picked design's pages show (docs/design-q198/STATES.md and
    /// pick/duel.html, friend.html, result.html, replay.html, board.html and home.html, with the players of kit/data.js and
    /// pick/states.js): the same words and numbers in each state, on 17 December 2026, so the captures can be laid beside the
    /// design's pictures. Where the design has no state of its own, for a try without a connection, a friend who is playing,
    /// a replay that does not come and a rating that is settling beside a board that is full, the words are the game's.
    /// </summary>
    public sealed class DuelSamplesTests
    {
        [Fact]
        public void The_duels_page_says_what_the_design_s_says()
        {
            DuelsPicture page = DuelsOf(DuelSample.Page);

            Assert.Equal(("DUELS", "YOUR RATING", "1,586", true), (page.Title, page.RatingHeading, page.Rating, page.IsSettled));
            Assert.False(page.RatingSettles.HasValue);
            Assert.Equal(new[] { "13 WON", "4 DRAWN", "7 LOST" }, page.Counts.Select(count => count.Count + " " + count.Word));
            Assert.Equal(("START A DUEL", "Same lot, one try each. Fewest bays wins.", false), (page.Plate, page.PlateUnder, page.IsAsking));
            Assert.Equal(
                new[] { "PlayAFriend Friend PLAY A/FRIEND", "EnterACode Key ENTER/A CODE", "RatingBoard Trophy RATING/BOARD" },
                page.Ways.Select(way => way.Way + " " + way.Icon + " " + way.Top + "/" + way.Bottom));
            Assert.All(page.Ways, way => Assert.True(way.IsOpen));
            Assert.Equal(("WAITING FOR A RIVAL", "2 OF 3", "RESULTS"), (page.WaitingHeading, page.WaitingCount, page.ResultsHeading));
            Assert.Equal(new[] { "3 BAYS TODAY", "4 BAYS YESTERDAY", "free" }, page.Waiting.Select(DuelWords.Of));
            Assert.False(page.Try.HasValue);
            Assert.False(page.Slip.HasValue);
        }

        /// <summary>The design's ten past duels, but for the words of names that the game's own lists do not hold.</summary>
        [Fact]
        public void The_results_are_the_design_s()
        {
            DuelsPicture page = DuelsOf(DuelSample.Page);

            Assert.Equal(
                new[]
                {
                    "WON +12 3 BAYS TO 4 BAYS Copper Finch Thumb NEW",
                    "DREW +1 4 BAYS TO 4 BAYS Early Kestrel Flag",
                    "LOST -9 5 BAYS TO 4 BAYS Epic Magpie Hat",
                    "WON FRIEND 4 BAYS TO NOT SOLVED Hidden Wren",
                    "NO RIVAL Nobody took it in 7 days.",
                    "WON +12 3 BAYS TO 5 BAYS Lucky Newt Wave",
                    "LOST -11 NOT SOLVED TO 4 BAYS Jolly Plover Cup",
                    "DREW +1 4 BAYS TO 4 BAYS A removed player",
                    "WON +11 4 BAYS TO NOT SENT Gentle Moose Heart",
                    "WON +12 3 BAYS TO 4 BAYS Prime Raven Hat",
                },
                page.Results.Take(10).Select(DuelWords.Of));
        }

        [Fact]
        public void Before_the_first_duel_the_page_says_what_the_design_s_says()
        {
            DuelsPicture page = DuelsOf(DuelSample.FirstVisit);

            Assert.Equal(("1,500?", false, "The ? goes when your rating settles."), (page.Rating, page.IsSettled, DuelWords.Or(page.RatingSettles)));
            Assert.Equal(new[] { "0 WON", "0 DRAWN", "0 LOST" }, page.Counts.Select(count => count.Count + " " + count.Word));
            Assert.Equal("0 OF 3", page.WaitingCount);
            Assert.Equal(new[] { "free", "free", "free" }, page.Waiting.Select(DuelWords.Of));
            Assert.Equal((true, "No duels yet.", "TO"), (page.Results.IsEmpty, page.NoResults, page.To));
        }

        [Fact]
        public void A_try_left_open_stands_on_top_and_comes_before_every_new_duel()
        {
            DuelsPicture page = DuelsOf(DuelSample.TryOpen);
            DuelTryStubPicture stub = Held(page.Try);

            Assert.Equal(("YOUR TRY", "IS OPEN", "Send it by tomorrow, 14:20.", false), (stub.Start, stub.End, stub.Sentence, stub.Page.HasValue));
            Assert.Equal(("CONTINUE", "Same lot, one try each. Fewest bays wins."), (page.Plate, page.PlateUnder));
            Assert.Equal(new[] { false, false, true }, page.Ways.Select(way => way.IsOpen));
            Assert.Equal(new[] { "3 BAYS TODAY", "5 BAYS FRIEND R9BD H2WX", "free" }, page.Waiting.Select(DuelWords.Of));
        }

        [Fact]
        public void A_try_that_had_no_answer_stands_there_too_and_leads_to_its_page()
        {
            DuelsPicture page = DuelsOf(DuelSample.TryNotSent);
            DuelTryStubPicture stub = Held(page.Try);

            Assert.Equal(("YOUR TRY", "IS NOT SENT", "Send it by tomorrow, 14:20.", true), (stub.Start, stub.End, stub.Sentence, stub.Page.HasValue));
            Assert.Equal("START A DUEL", page.Plate);
        }

        /// <summary>What needs the internet is said in the same two lines in every window; a narrow window breaks any other sentence itself.</summary>
        [Theory]
        [InlineData(DuelSample.Offline, true, "A duel needs the internet.")]
        [InlineData(DuelSample.Full, false, "No rival is waiting right now.")]
        [InlineData(DuelSample.NoLot, false, "No lot is ready right now.")]
        public void Only_the_slip_about_the_internet_keeps_its_lines(DuelSample sample, bool keepsItsLines, string sentence)
        {
            SlipPicture slip = Held(DuelsOf(sample).Slip);

            Assert.Equal((keepsItsLines, sentence), (slip.KeepsItsLines, slip.WholeSentence));
        }

        [Theory]
        [InlineData(DuelSample.Full, "3 OF 3 WAIT/No rival is waiting+right now./Your three results still wait for one.+Try again later.", "EnterCode Main Key ENTER A CODE, Back Plain BACK")]
        [InlineData(DuelSample.NoLot, "DUEL/No lot is ready+right now./Try again later.", "Back Main BACK")]
        [InlineData(DuelSample.Offline, "NO CONNECTION/A duel needs+the internet./Levels play without it.", "TryAgain Main TRY AGAIN, Back Plain BACK")]
        public void When_no_duel_comes_the_slip_says_why(DuelSample sample, string says, string plates)
        {
            SlipPicture slip = Held(DuelsOf(sample).Slip);

            Assert.Equal((says, plates), (DuelWords.Of(slip), DuelWords.PlatesOf(slip)));
        }

        [Fact]
        public void The_page_a_friend_duel_starts_from_says_what_the_design_s_says()
        {
            FriendDuelPicture page = FriendDuelPicture.Of(Assert.IsType<AppScreen.FriendDuel>(PlayerOn(DuelSample.FriendStart).Screen));

            Assert.Equal(("FRIEND DUEL", "Then you get a code for one friend.", "They play the same lot."), (page.Title, page.ThenACode, page.SameLot));
            Assert.Equal(new[] { "YOU", "PLAY", "FIRST" }, page.Tarp);
            Assert.Equal(new[] { "One try each.", "Fewest bays wins." }, page.Rule);
            Assert.Equal(("Friend duels do not change your rating.", "PLAY", false), (page.RatingStays, page.Plate, page.IsAsking));
        }

        [Fact]
        public void The_code_s_page_says_what_the_design_s_says()
        {
            CodeToSendPicture page = CodeToSendPicture.Of(Assert.IsType<AppScreen.CodeToSend>(PlayerOn(DuelSample.CodeToSend).Screen));

            Assert.Equal(("FRIEND DUEL", "SEND THEM THIS CODE", "7KQ4MXT9"), (page.Title, page.Heading, string.Concat(page.Letters)));
            Assert.Equal(("For one friend, for 7 days.", "They open DUELS and tap ENTER A CODE."), (page.GoodFor, page.WhatTheyDo));
            Assert.Equal(("YOUR TRY IS IN", "3 BAYS", "Your friend sees it after their own try."), (page.TryHeading, DuelWords.Of(page.Try), page.FriendSeesIt));
            Assert.Equal(("Friend duels do not change your rating.", "SHARE", "COPY", "COPIED"), (page.RatingStays, page.SharePlate, page.CopyPlate, page.CopiedPlate));
            Assert.Equal("7KQ4 MXT9", page.ToCopy);
            Assert.Equal("Duel me in Covered Lot! Open DUELS, tap ENTER A CODE and paste this: 7KQ4 MXT9", page.ToShare);
        }

        [Fact]
        public void A_friend_s_code_is_typed_on_the_design_s_keys()
        {
            TypingCodePicture page = TypingOf(DuelSample.Typing);

            Assert.Equal(("ENTER A CODE", "The 8 letters and numbers your friend sent."), (page.Title, page.Sentence));
            Assert.Equal(new[] { "7", "K", "Q", "", "", "", "", "" }, page.Letters);
            Assert.Equal((Option.Some(3), "PLAY", false, false), (page.Next, page.Plate, page.CanPlay, page.Stamp.HasValue));
            Assert.Equal("23456789BCDFGHJKMNPQRSTVWXYZ", string.Concat(page.Keys.Select(key => key.Text)));
            Assert.Equal("PASTE", page.PasteKey);
        }

        [Fact]
        public void A_code_that_opens_no_duel_carries_the_design_s_stamp()
        {
            TypingCodePicture page = TypingOf(DuelSample.CodeRefused);

            Assert.Equal(("ALREADY USED", "This code is already used. Ask for a new one."), (DuelWords.Or(page.Stamp), page.Sentence));
            Assert.Equal(("7KQ4MXT8", false, false), (string.Concat(page.Letters), page.Next.HasValue, page.CanPlay));
        }

        /// <summary>A duel's own page: the player's half, what stands beside it, the par, the foot, the stamp and the plates.</summary>
        [Theory]
        [InlineData(DuelSample.Won, "YOU Snail 3 BAYS | COPPER FINCH Thumb 4 BAYS | PAR 3 | RATING 1,574 1,586 +12 | YOU WON! | NEXT DUEL")]
        [InlineData(DuelSample.FirstWin, "YOU Snail 3 BAYS | COPPER FINCH Thumb 4 BAYS | PAR 3 | RATING 1,500 1,741 +241 | YOU WON! | NEXT DUEL")]
        [InlineData(DuelSample.Lost, "YOU Snail 5 BAYS | EPIC MAGPIE Hat 4 BAYS | PAR 4 | RATING 1,582 1,573 -9 | YOU LOST | NEXT DUEL")]
        [InlineData(DuelSample.Drawn, "YOU Snail 4 BAYS | EARLY KESTREL Flag 4 BAYS | PAR 3 | RATING 1,573 1,574 +1 | A DRAW | NEXT DUEL")]
        [InlineData(DuelSample.NeitherSolved, "YOU Snail NOT SOLVED | COPPER FINCH Thumb NOT SOLVED | PAR 3 | RATING 1,585 1,586 +1 | A DRAW | NEXT DUEL")]
        [InlineData(DuelSample.OpponentLeft, "YOU Snail 4 BAYS | A REMOVED PLAYER 4 BAYS | PAR 4 | RATING 1,580 1,581 +1 | A DRAW | NEXT DUEL")]
        [InlineData(DuelSample.FriendWon, "YOU Snail 4 BAYS | HIDDEN WREN 5 BAYS | PAR 3 | Friend duels do not change your rating. | YOU WON! | NEXT DUEL")]
        [InlineData(DuelSample.RivalNotSent, "YOU Snail 4 BAYS | GENTLE MOOSE Heart NOT SENT | PAR 3 | RATING 1,569 1,580 +11 | YOU WON! | NEXT DUEL")]
        [InlineData(DuelSample.NoRival, "YOU Snail 3 BAYS | torn: Nobody took it in 7 days. Your rating does not change. | PAR 3 | bare | NO RIVAL | NEXT DUEL")]
        [InlineData(DuelSample.CalledOff, "YOU Snail 3 BAYS | torn: Your rival left the game. Your rating does not change. | PAR 3 | bare | CALLED OFF | NEXT DUEL")]
        [InlineData(DuelSample.Waiting, "YOU Snail 3 BAYS | free: A RIVAL It waits for a rival, for 7 days. You see the result in DUELS. | PAR 3 | YOUR TRY/IS IN | - | START ANOTHER DUELS")]
        [InlineData(DuelSample.WaitingNotSolved, "YOU Snail NOT SOLVED | free: A RIVAL It waits for a rival, for 7 days. You see the result in DUELS. | PAR 3 | YOUR TRY/IS IN | - | START ANOTHER DUELS")]
        [InlineData(DuelSample.FriendPlays, "YOU Snail 3 BAYS | free: YOUR FRIEND Your friend has the code and one day to play. You see the result in DUELS. | PAR 3 | YOUR TRY/IS IN | - | START ANOTHER DUELS")]
        [InlineData(DuelSample.NotSent, "YOU Snail 3 BAYS | free: NO CONNECTION It needs the internet. Send it by tomorrow, 14:20. | PAR 3 | NOT SENT/YET | - | TRY AGAIN DUELS")]
        [InlineData(DuelSample.Sending, "YOU Snail 3 BAYS | ONE MOMENT | PAR 3 | bare | - | DUELS")]
        public void A_duel_s_own_page_says_what_came_of_it(DuelSample sample, string says)
        {
            DuelEndedPicture page = EndedOf(sample);

            Assert.Equal(says, string.Join(
                " | ",
                DuelWords.Of(page.Mine),
                DuelWords.Of(page.Other),
                DuelWords.Or(page.Par),
                DuelWords.Of(page.Foot),
                page.Stamp.TryGet(out DuelStampPicture? stamp) ? stamp.Word + (stamp.IsLoud ? "!" : string.Empty) : "-",
                ((page.Main.TryGet(out DuelEndedPlatePicture? main) ? main.Text : string.Empty) + " " + DuelWords.Or(page.Duels)).Trim()));
        }

        [Theory]
        [InlineData(DuelSample.Won, "free: SAY IT | -")]
        [InlineData(DuelSample.Lost, "free: SAY IT | -")]
        [InlineData(DuelSample.FriendWon, "free: SAY IT | -")]
        [InlineData(DuelSample.ChoosingALine, "free: SAY IT | -")]
        [InlineData(DuelSample.LinesSaid, "GOOD/DUEL | WELL/PLAYED")]
        [InlineData(DuelSample.LinesOff, "none")]
        [InlineData(DuelSample.OpponentLeft, "none")]
        [InlineData(DuelSample.RivalNotSent, "none")]
        [InlineData(DuelSample.NoRival, "none")]
        [InlineData(DuelSample.CalledOff, "none")]
        [InlineData(DuelSample.Waiting, "none")]
        public void The_lines_stand_on_the_ticket_of_a_duel_that_both_have_played(DuelSample sample, string lines) =>
            Assert.Equal(lines, DuelWords.Of(EndedOf(sample).Lines));

        [Fact]
        public void The_slip_that_offers_the_lines_is_the_design_s()
        {
            DuelEndedPicture page = EndedOf(DuelSample.ChoosingALine);
            LinesSlipPicture slip = Held(page.LinesSlip);

            Assert.Equal(("FOR COPPER FINCH", "One line."), (slip.Heading, slip.Sentence));
            Assert.Equal(
                "WELL/PLAYED, GOOD/DUEL, TOUGH/LOT, THAT WAS/TIGHT, THANKS, AGAIN/SOON", string.Join(", ", slip.Lines.Select(line => DuelWords.Of(line))));
            Assert.Equal("SayNothing Plain BACK", DuelWords.PlatesOf(ReadOnlyArray.Of(slip.WayBack)));
            Assert.False(slip.Sending.HasValue || page.Slip.HasValue || EndedOf(DuelSample.Won).LinesSlip.HasValue);
        }

        /// <summary>The foot's line is one on a square window; on a wide one, whose foot stands upright, each of its words but the last two has a line of its own.</summary>
        [Theory]
        [InlineData(DuelSample.Waiting, TicketForm.Phone, "YOUR TRY/IS IN")]
        [InlineData(DuelSample.Waiting, TicketForm.Split, "YOUR TRY/IS IN")]
        [InlineData(DuelSample.Waiting, TicketForm.Tall, "YOUR TRY/IS IN")]
        [InlineData(DuelSample.Waiting, TicketForm.Square, "YOUR TRY IS IN")]
        [InlineData(DuelSample.Waiting, TicketForm.Wide, "YOUR/TRY/IS IN")]
        [InlineData(DuelSample.NotSent, TicketForm.Square, "NOT SENT YET")]
        [InlineData(DuelSample.NotSent, TicketForm.Wide, "NOT/SENT/YET")]
        public void The_foot_s_line_breaks_as_the_design_s_does(DuelSample sample, TicketForm form, string lines)
        {
            DuelFootPicture.Headline foot = Assert.IsType<DuelFootPicture.Headline>(EndedOf(sample).Foot);

            Assert.Equal(lines, string.Join('/', foot.LinesOn(form)));
        }

        /// <summary>The page dulls the half that lost, so it knows how a duel ended that both have played, and nothing of any other.</summary>
        [Theory]
        [InlineData(DuelSample.Won, "Won")]
        [InlineData(DuelSample.FriendWon, "Won")]
        [InlineData(DuelSample.RivalNotSent, "Won")]
        [InlineData(DuelSample.Lost, "Lost")]
        [InlineData(DuelSample.Drawn, "Drawn")]
        [InlineData(DuelSample.NeitherSolved, "Drawn")]
        [InlineData(DuelSample.NoRival, "")]
        [InlineData(DuelSample.CalledOff, "")]
        [InlineData(DuelSample.Waiting, "")]
        [InlineData(DuelSample.Sending, "")]
        public void The_page_knows_which_half_has_lost(DuelSample sample, string outcome)
        {
            Assert.Equal(outcome, EndedOf(sample).Outcome.TryGet(out DuelOutcome how) ? how.ToString() : string.Empty);
        }

        /// <summary>SOLVED is longer than SENT, and CALLED OFF than the other stamps, so the page prints them smaller.</summary>
        [Fact]
        public void The_words_too_long_for_their_place_are_marked()
        {
            TryPicture.Words notSolved = Assert.IsType<TryPicture.Words>(EndedOf(DuelSample.NeitherSolved).Mine.Try);
            TryPicture.Words notSent = Assert.IsType<TryPicture.Words>(Assert.IsType<OtherHalfPicture.Theirs>(EndedOf(DuelSample.RivalNotSent).Other).Half.Try);

            Assert.Equal((true, false), (notSolved.IsLong, notSent.IsLong));
            Assert.Equal(
                new[] { "CALLED OFF" },
                Enum.GetValues<DuelSample>().Select(sample => PictureOf(PlayerOn(sample).Screen)).OfType<DuelEndedPicture>()
                    .Select(page => page.Stamp).Where(stamp => stamp.HasValue).Select(Held).Where(stamp => stamp.IsLong).Select(stamp => stamp.Word).Distinct());
        }

        /// <summary>Both tries can be watched after a duel that both played; the player's own, after one that no rival has played or that a rival did not send.</summary>
        [Theory]
        [InlineData(DuelSample.Won, "Mine WATCH YOURS, Theirs WATCH THEIRS", "Replays stay 30 days.")]
        [InlineData(DuelSample.FriendWon, "Mine WATCH YOURS, Theirs WATCH THEIRS", "Replays stay 30 days.")]
        [InlineData(DuelSample.OpponentLeft, "Mine WATCH YOURS", "Replays stay 30 days.")]
        [InlineData(DuelSample.RivalNotSent, "Mine WATCH YOURS", "Replays stay 30 days.")]
        [InlineData(DuelSample.NoRival, "Mine WATCH YOURS", "Replays stay 30 days.")]
        [InlineData(DuelSample.CalledOff, "Mine WATCH YOURS", "Replays stay 30 days.")]
        [InlineData(DuelSample.Waiting, "", "")]
        [InlineData(DuelSample.NotSent, "", "")]
        public void The_plates_that_watch_a_duel_s_tries_are_the_design_s(DuelSample sample, string plates, string sentence)
        {
            DuelEndedPicture page = EndedOf(sample);

            Assert.Equal((plates, sentence), (string.Join(", ", page.Replays.Select(plate => plate.Side + " " + plate.Text)), DuelWords.Or(page.ReplaysStay)));
        }

        /// <summary>The design's moment, but stopped: the ninth piece of the rival's try has just left, and those to come are pale.</summary>
        [Fact]
        public void The_rival_s_try_is_watched_as_the_design_draws_it()
        {
            ReplayPicture page = ReplayOf(DuelSample.Watching);
            ReplayBodyPicture.Shown body = Assert.IsType<ReplayBodyPicture.Shown>(page.Body);

            Assert.Equal("COPPER FINCH Thumb 4 BAYS PAR 3", DuelWords.Of(page.Title));
            Assert.Equal(new[] { "COPPER", "FINCH" }, page.Title.NameLines);
            Assert.Equal("xxxxxxxxX............", DuelWords.Of(body.Moves));
            Assert.Equal("OneBack Play OneOn 2X", DuelWords.PlatesOf(body));
            Assert.Equal((false, false), (body.NoMoves.HasValue, page.Slip.HasValue));
        }

        /// <summary>The 21 pieces lie in two rows of eleven places, the last of them empty, and on the wide window in three of seven, as the design lays its 18 out in two rows and in three.</summary>
        [Theory]
        [InlineData(TicketForm.Phone, "xxxxxxxxX.. .........._")]
        [InlineData(TicketForm.Split, "xxxxxxxxX.. .........._")]
        [InlineData(TicketForm.Tall, "xxxxxxxxX.. .........._")]
        [InlineData(TicketForm.Square, "xxxxxxxxX.. .........._")]
        [InlineData(TicketForm.Wide, "xxxxxxx xX..... .......")]
        public void The_sheet_of_moves_has_the_design_s_rows(TicketForm form, string rows)
        {
            ReplayBodyPicture.Shown body = Assert.IsType<ReplayBodyPicture.Shown>(ReplayOf(DuelSample.Watching).Body);

            Assert.Equal(rows, string.Join(' ', body.RowsOn(form).Select(DuelWords.Of)));
        }

        /// <summary>What the page's plate says of the rival's try is what the player sees: it solves the lot with four bays.</summary>
        [Fact]
        public void The_rival_s_try_comes_to_what_its_plate_says()
        {
            Watching watching = Assert.IsType<ReplayState.Given>(Assert.IsType<AppScreen.Replay>(PlayerOn(DuelSample.Watching).Screen).State).Watching;

            while (watching.StepOn().HasValue)
            {
            }

            Assert.IsType<Outcome.Won>(watching.Session.Outcome);
            Assert.Equal(4, watching.Session.Peak.Bays.Value);
        }

        [Theory]
        [InlineData(DuelSample.ReplayOffline, "NO CONNECTION/A replay needs+the internet./Levels play without it.", "TryAgain Main TRY AGAIN, Back Plain BACK")]
        [InlineData(DuelSample.ReplayGone, "REPLAY/This replay+is gone./Replays stay 30 days.", "Back Main BACK")]
        public void When_no_try_comes_to_watch_the_slip_says_why(DuelSample sample, string says, string plates)
        {
            ReplayPicture page = ReplayOf(sample);
            SlipPicture slip = Held(page.Slip);

            Assert.IsType<ReplayBodyPicture.Blank>(page.Body);
            Assert.Equal("COPPER FINCH Thumb 4 BAYS PAR 3", DuelWords.Of(page.Title));
            Assert.Equal((says, plates), (DuelWords.Of(slip), DuelWords.PlatesOf(slip)));
        }

        [Fact]
        public void The_question_whether_to_block_is_the_design_s()
        {
            DuelEndedPicture page = EndedOf(DuelSample.Blocking);
            SlipPicture slip = Held(page.Slip);

            Assert.Equal("BLOCK/Copper Finch?/You will never be paired again.+They are not told.", DuelWords.Of(slip));
            Assert.Equal("BlockOpponent Main Block BLOCK, KeepOpponent Plain KEEP", DuelWords.PlatesOf(slip));
            Assert.Equal(("BLOCK", false), (Held(page.Block).Word, Held(page.Block).IsDone));
        }

        [Fact]
        public void The_rating_board_shows_the_design_s_top_and_the_players_around_the_player()
        {
            RatingBoardPicture page = BoardOf(DuelSample.Board);
            RatingBoardBodyPicture.UnderTheTop body = Assert.IsType<RatingBoardBodyPicture.UnderTheTop>(page.Body);

            Assert.Equal(("RATING BOARD", "TOP 100", "AROUND YOU", "Only the top 100 have a place."), (page.Title, page.TopHeading, body.AroundHeading, body.NoPlace));
            Assert.Equal(new[] { "1 Moon Velvet Hare 2,214", "2 Cup Noble Stork 2,187", "2 Wave Brisk Otter 2,187", "4 Zesty Carp 2,160" }, body.Top.Take(4).Select(DuelWords.Of));
            Assert.Equal(100, body.Top.Count);
            Assert.Equal(new[] { "Keen Falcon 1,604", "Snail Sandy Skua 1,599", "Tidy Robin 1,597", "Wave Lucky Newt 1,591", "Dusty Lynx 1,588" }, body.Around.Above.Select(DuelWords.Of));
            Assert.Equal(("Snail YOU 1,586", true), (DuelWords.Of(Held(body.Around.You)), body.Around.GoesOn));
            Assert.Equal(new[] { "Polar Dove 1,583", "Cup Misty Owl 1,580", "Mellow Crab 1,574", "Flag Vivid Puffin 1,571", "Hat Prime Raven 1,566" }, body.Around.Below.Select(DuelWords.Of));
        }

        [Fact]
        public void A_player_in_the_top_has_their_plate_in_its_list()
        {
            RatingListPicture list = Assert.IsType<RatingBoardBodyPicture.InTheTop>(BoardOf(DuelSample.BoardTop).Body).List;

            Assert.Equal((12, "12 Snail YOU 2,059", 87, false), (list.Above.Count, DuelWords.Of(Held(list.You)), list.Below.Count, list.GoesOn));
            Assert.Equal(("12 Frosty Mole 2,059", "14 Calm Badger 2,047"), (DuelWords.Of(list.Above[11]), DuelWords.Of(list.Below[0])));
        }

        [Fact]
        public void A_player_far_down_in_the_top_has_their_own_place_there()
        {
            RatingListPicture list = Assert.IsType<RatingBoardBodyPicture.InTheTop>(BoardOf(DuelSample.BoardFarDown).Body).List;

            Assert.Equal((62, "63 Snail YOU 1,926", 37), (list.Above.Count, DuelWords.Of(Held(list.You)), list.Below.Count));
        }

        /// <summary>The design's <c>top</c> state on a square or a wide window: eleven rows, and beside them the twelfth, the plate and the seven after it.</summary>
        [Fact]
        public void A_large_window_has_the_list_in_the_design_s_two_halves()
        {
            ReadOnlyArray<RatingListPicture> halves = Assert.IsType<RatingBoardBodyPicture.InTheTop>(BoardOf(DuelSample.BoardTop).Body).Halves;

            Assert.Equal(new[] { "1-11", "12 [12] 14-20" }, halves.Select(DuelWords.PlacesOf));
            Assert.All(halves, half => Assert.True(half.GoesOn));
        }

        [Fact]
        public void With_nobody_on_the_board_the_page_says_what_the_design_s_says()
        {
            RatingBoardBodyPicture.WithoutThePlayer body = Assert.IsType<RatingBoardBodyPicture.WithoutThePlayer>(BoardOf(DuelSample.BoardEmpty).Body);

            Assert.True(body.Top.IsEmpty);
            Assert.Equal("No one is on/the board yet.", string.Join('/', RatingBoardBodyPicture.WithoutThePlayer.NoOneOn(TicketForm.Phone)));
            Assert.Equal("No one/is on the/board yet.", string.Join('/', RatingBoardBodyPicture.WithoutThePlayer.NoOneOn(TicketForm.Square)));
            Assert.Equal((false, "1,662?", "START A DUEL"), (body.You.Heading.HasValue, body.You.Rating, body.You.Plate));
            Assert.Equal(new[] { "Your rating is still settling.", "Play more rated duels." }, body.You.Why);
        }

        [Fact]
        public void A_player_whose_rating_is_settling_sees_the_top_and_their_own_rating()
        {
            RatingBoardBodyPicture.WithoutThePlayer body = Assert.IsType<RatingBoardBodyPicture.WithoutThePlayer>(BoardOf(DuelSample.BoardSettling).Body);

            Assert.Equal((100, "YOUR RATING", "1,662?"), (body.Top.Count, DuelWords.Or(body.You.Heading), body.You.Rating));
        }

        [Fact]
        public void Without_a_connection_the_rating_board_says_so()
        {
            RatingBoardPicture page = BoardOf(DuelSample.BoardOffline);

            Assert.IsType<RatingBoardBodyPicture.Blank>(page.Body);
            Assert.Equal("NO CONNECTION/The board needs+the internet./Levels play without it.", DuelWords.Of(Held(page.Slip)));
        }

        /// <summary>The design tears the top's list after seven rows on the narrow windows and after two columns of ten on the wide one; on the square one it scrolls.</summary>
        [Theory]
        [InlineData(TicketForm.Phone, "1-7+")]
        [InlineData(TicketForm.Split, "1-7+")]
        [InlineData(TicketForm.Tall, "1-7+")]
        [InlineData(TicketForm.Square, "1-100")]
        [InlineData(TicketForm.Wide, "1-10+ 11-20+")]
        public void A_window_has_as_much_of_the_top_as_the_design_s(TicketForm form, string rows)
        {
            RatingBoardBodyPicture.UnderTheTop body = Assert.IsType<RatingBoardBodyPicture.UnderTheTop>(BoardOf(DuelSample.Board).Body);

            Assert.Equal(rows, ColumnsOf(body.TopOn(form)));
        }

        /// <summary>Over the rating of a player who is not on the board the list stands on the paper that says otherwise that nobody is, as much of it as the paper holds.</summary>
        [Theory]
        [InlineData(DuelSample.BoardSettling, TicketForm.Phone, "1-11+")]
        [InlineData(DuelSample.BoardSettling, TicketForm.Split, "1-11+")]
        [InlineData(DuelSample.BoardSettling, TicketForm.Tall, "1-11+")]
        [InlineData(DuelSample.BoardSettling, TicketForm.Square, "1-9+ 10-18+")]
        [InlineData(DuelSample.BoardInactive, TicketForm.Wide, "1-9+ 10-18+")]
        [InlineData(DuelSample.BoardEmpty, TicketForm.Phone, "")]
        [InlineData(DuelSample.BoardEmpty, TicketForm.Wide, "")]
        public void Over_a_rating_that_has_no_place_a_window_has_as_much_of_the_top_as_its_paper_holds(DuelSample sample, TicketForm form, string rows)
        {
            RatingBoardBodyPicture.WithoutThePlayer body = Assert.IsType<RatingBoardBodyPicture.WithoutThePlayer>(BoardOf(sample).Body);

            Assert.Equal(rows, ColumnsOf(body.TopOn(form)));
        }

        [Theory]
        [InlineData(DuelSample.Page, "DUEL 1,586 RATING 1 NEW RESULT !")]
        [InlineData(DuelSample.Waiting, "DUEL 1,586 RATING 1 NEW RESULT !")]
        [InlineData(DuelSample.TryOpen, "DUEL 1,586 RATING TRY IS OPEN !")]
        [InlineData(DuelSample.TryNotSent, "DUEL 1,586 RATING NOT SENT YET !")]
        [InlineData(DuelSample.FirstVisit, "DUEL SAME LOT, ONE TRY EACH NEW")]
        public void Home_s_ticket_says_what_is_up_with_the_duels(DuelSample sample, string says)
        {
            Assert.Equal(says, Ticket(PlayerAt(sample)));
        }

        /// <summary>The design's <c>played</c> state of the home: nothing is new, and two results wait.</summary>
        [Fact]
        public void Home_s_ticket_says_that_results_wait_once_nothing_is_new()
        {
            Navigator navigator = PlayerOn(DuelSample.Page);
            navigator.LeaveDuels();

            Assert.Equal("DUEL 1,586 RATING 2 WAITING", Ticket(navigator));
        }

        [Fact]
        public void A_player_who_has_not_duelled_for_a_week_sees_the_top_and_why_they_are_not_on_it()
        {
            RatingBoardBodyPicture.WithoutThePlayer body = Assert.IsType<RatingBoardBodyPicture.WithoutThePlayer>(BoardOf(DuelSample.BoardInactive).Body);

            Assert.Equal((100, "1,586"), (body.Top.Count, body.You.Rating));
            Assert.Equal("The board shows players who duelled in the last 7 days.", Assert.Single(body.You.Why));
        }

        [Fact]
        public void Every_string_of_the_samples_pages_keeps_the_copy_rules()
        {
            object[] pictures = Enum.GetValues<DuelSample>().SelectMany(sample => new[] { PictureOf(PlayerOn(sample).Screen), TicketOf(PlayerAt(sample)) }).ToArray();

            IReadOnlyList<string> strings = PictureStrings.Of(pictures);

            Assert.True(strings.Count > 2000, "The walk found only " + DuelWords.Number(strings.Count) + " strings.");
            Assert.Empty(strings.Distinct().SelectMany(text => CopyRules.BrokenBy(text).Select(rule => "'" + text + "' " + rule)));
        }

        private static object PictureOf(AppScreen screen) => screen switch
        {
            AppScreen.Duels duels => DuelsPicture.Of(duels),
            AppScreen.DuelEnded ended => DuelEndedPicture.Of(ended),
            AppScreen.FriendDuel friend => FriendDuelPicture.Of(friend),
            AppScreen.CodeToSend code => CodeToSendPicture.Of(code),
            AppScreen.TypingCode typing => TypingCodePicture.Of(typing),
            AppScreen.RatingBoard board => RatingBoardPicture.Of(board),
            AppScreen.Replay replay => ReplayPicture.Of(replay),
            _ => throw new XunitException("A sample shows a screen that is none of the duels': " + screen.GetType().Name),
        };

        private static DuelTicketPicture TicketOf(Navigator navigator) =>
            DuelTicketPicture.Of(Held(Assert.IsType<AppScreen.Home>(navigator.Screen).DuelTicket));

        private static string Ticket(Navigator navigator)
        {
            DuelTicketPicture ticket = TicketOf(navigator);
            string figure = ticket.Rule.IsEmpty ? ticket.Rating + " " + ticket.RatingWord : string.Join(" ", ticket.Rule);
            return string.Join(" ", new[] { ticket.Name, figure, DuelWords.Or(ticket.State), ticket.AsksForThePlayer ? "!" : string.Empty, DuelWords.Or(ticket.Badge) }.Where(word => word.Length > 0));
        }

        private static DuelsPicture DuelsOf(DuelSample sample) => DuelsPicture.Of(Assert.IsType<AppScreen.Duels>(PlayerOn(sample).Screen));

        private static TypingCodePicture TypingOf(DuelSample sample) => TypingCodePicture.Of(Assert.IsType<AppScreen.TypingCode>(PlayerOn(sample).Screen));

        private static DuelEndedPicture EndedOf(DuelSample sample) => DuelEndedPicture.Of(Assert.IsType<AppScreen.DuelEnded>(PlayerOn(sample).Screen));

        /// <summary>The rows of each column by their number in the list, not by their places, which players share; a plus where the list goes on.</summary>
        private static string ColumnsOf(ReadOnlyArray<RatingListPicture> columns)
        {
            var spans = new List<string>();
            int before = 0;
            foreach (RatingListPicture column in columns)
            {
                Assert.True(column.Below.IsEmpty && !column.You.HasValue, "A column of the top has the player's plate.");
                spans.Add(DuelWords.Number(before + 1) + "-" + DuelWords.Number(before + column.Above.Count) + (column.GoesOn ? "+" : string.Empty));
                before += column.Above.Count;
            }

            return string.Join(' ', spans);
        }

        private static RatingBoardPicture BoardOf(DuelSample sample) => RatingBoardPicture.Of(Assert.IsType<AppScreen.RatingBoard>(PlayerOn(sample).Screen));

        private static ReplayPicture ReplayOf(DuelSample sample) => ReplayPicture.Of(Assert.IsType<AppScreen.Replay>(PlayerOn(sample).Screen));

        /// <summary>The design's player on the sample's page.</summary>
        private static Navigator PlayerOn(DuelSample sample)
        {
            Navigator navigator = PlayerAt(sample);
            DuelSamples.Open(sample, navigator);
            return navigator;
        }

        /// <summary>The design's player at home, their duels standing as in the sample.</summary>
        private static Navigator PlayerAt(DuelSample sample) => SamplePlayers.With(DailySample.Solved, sample);

        private static T Held<T>(Option<T> option)
            where T : class => option.TryGet(out T? value) ? value : throw new XunitException("Nothing is held.");
    }
}

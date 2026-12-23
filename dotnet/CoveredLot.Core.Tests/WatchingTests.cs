using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Watching a try of a duel (<see cref="Watching"/>) and what its page shows meanwhile (<see cref="ReplayPicture"/>): the
    /// pieces leave in the order the player drove them out, by themselves or one at a press, and come back one at a press; the
    /// lot stands as it stood after each. The tries are the player's own in a duel against the module's own code in memory.
    /// </summary>
    public sealed class WatchingTests
    {
        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        /// <summary>The page of the try the test made last.</summary>
        private AppScreen.Replay? _page;

        [Fact]
        public void A_try_plays_from_the_start_to_its_last_piece_and_stops_there()
        {
            Watching watching = Solved();
            Assert.Equal((0, true, true, false), (watching.Step, watching.IsPlaying, watching.IsAtTheStart, watching.IsFast));

            List<PieceId> left = PlayedToTheEnd(watching);

            Assert.Equal(LotPlays.ParPathOf(watching.Try.Entry.Level).Select(exit => exit.Piece), left);
            Assert.IsType<Outcome.Won>(watching.Session.Outcome);
            Assert.Equal((left.Count, false, true), (watching.Step, watching.IsPlaying, watching.IsOver));
        }

        /// <summary>So the red plate begins the try again as soon as its last piece leaves, and not a second later.</summary>
        [Fact]
        public void The_play_stops_as_the_last_piece_leaves()
        {
            Watching watching = Solved();

            for (int piece = 0; piece < watching.Try.Order.Count; piece++)
            {
                Assert.True(watching.IsPlaying);
                Assert.True(watching.PlayOn().HasValue);
            }

            Assert.Equal((true, false), (watching.IsOver, watching.IsPlaying));
        }

        [Fact]
        public void A_try_that_failed_ends_at_its_last_piece_with_the_lot_as_it_was()
        {
            Watching watching = Own(LotPlays.Lose);

            List<PieceId> left = PlayedToTheEnd(watching);

            Assert.IsType<Outcome.Failed>(watching.Session.Outcome);
            Assert.True(left.Count < watching.Try.Entry.Level.VehicleCount);
        }

        [Fact]
        public void Stopped_no_piece_leaves_by_itself_until_the_play_goes_on_from_there()
        {
            Watching watching = Solved();
            _ = watching.PlayOn();
            _ = watching.PlayOn();

            watching.PlayOrStop();
            Assert.False(watching.PlayOn().HasValue);
            Assert.Equal((2, false), (watching.Step, watching.IsPlaying));
            watching.PlayOrStop();

            Assert.True(watching.PlayOn().HasValue);
            Assert.Equal((3, true), (watching.Step, watching.IsPlaying));
        }

        [Fact]
        public void One_piece_on_and_one_back_stop_the_play()
        {
            Watching on = Solved();
            Watching back = Solved();
            _ = back.PlayOn();

            Assert.True(on.StepOn().HasValue);
            back.StepBack();

            Assert.Equal((1, false), (on.Step, on.IsPlaying));
            Assert.Equal((0, false), (back.Step, back.IsPlaying));
        }

        /// <summary>Each step back leaves the lot as it stood there before: the same pieces in it, the same bays taken and the same covers on.</summary>
        [Fact]
        public void One_piece_back_leaves_the_lot_as_it_stood_before_it()
        {
            Watching watching = Solved();
            var stood = new Stack<(LotState State, string Covered)>();
            do
            {
                stood.Push(LotNow(watching));
            }
            while (watching.StepOn().HasValue);

            Assert.True(stood.Select(lot => lot.Covered).Distinct().Count() > 1, "No cover lifts in this try.");
            Assert.Equal(stood.Pop(), LotNow(watching));
            while (!watching.IsAtTheStart)
            {
                watching.StepBack();
                Assert.Equal(stood.Pop(), LotNow(watching));
            }

            Assert.Empty(stood);
        }

        [Fact]
        public void At_the_start_nothing_comes_back_and_at_the_end_nothing_leaves()
        {
            Watching watching = Solved();
            watching.StepBack();
            Assert.Equal((0, false), (watching.Step, watching.IsPlaying));

            watching.PlayOrStop();
            _ = PlayedToTheEnd(watching);

            Assert.False(watching.StepOn().HasValue);
            Assert.False(watching.PlayOn().HasValue);
            Assert.Equal(watching.Try.Order.Count, watching.Step);
        }

        [Fact]
        public void At_the_end_the_play_begins_again()
        {
            Watching watching = Solved();
            (LotState State, string Covered) start = LotNow(watching);
            _ = PlayedToTheEnd(watching);

            watching.PlayOrStop();

            Assert.Equal((0, true), (watching.Step, watching.IsPlaying));
            Assert.Equal(start, LotNow(watching));
        }

        [Fact]
        public void The_speed_stays_as_it_is_set_whatever_else_is_pressed()
        {
            Watching watching = Solved();

            watching.ChangeSpeed();
            _ = PlayedToTheEnd(watching);
            watching.PlayOrStop();
            watching.StepBack();
            Assert.True(watching.IsFast);
            watching.ChangeSpeed();

            Assert.False(watching.IsFast);
        }

        [Fact]
        public void The_page_s_plates_and_sheet_follow_the_play()
        {
            Watching watching = Solved();
            int pieces = watching.Try.Order.Count;
            ReplayBodyPicture.Shown start = Page();
            _ = watching.PlayOn();
            _ = watching.PlayOn();
            ReplayBodyPicture.Shown playing = Page();
            watching.PlayOrStop();
            watching.ChangeSpeed();
            ReplayBodyPicture.Shown stopped = Page();
            watching.PlayOrStop();
            _ = PlayedToTheEnd(watching);
            ReplayBodyPicture.Shown end = Page();

            Assert.Equal((new string('.', pieces), "(OneBack) Bars OneOn 2X"), (DuelWords.Of(start.Moves), DuelWords.PlatesOf(start)));
            Assert.Equal(("xX" + new string('.', pieces - 2), "OneBack Bars OneOn 2X"), (DuelWords.Of(playing.Moves), DuelWords.PlatesOf(playing)));
            Assert.Equal("OneBack Play OneOn 2X!", DuelWords.PlatesOf(stopped));
            Assert.Equal((new string('x', pieces - 1) + "X", "OneBack Restart (OneOn) 2X!"), (DuelWords.Of(end.Moves), DuelWords.PlatesOf(end)));
        }

        [Fact]
        public void The_sheet_lists_the_pieces_in_their_colours()
        {
            Watching watching = Solved();

            Assert.Equal(
                watching.Try.Order.Select(piece => Palette.SwatchOf(watching.Try.Entry.Level.VehicleOf(piece).Colour)),
                Page().Moves.Select(move => move.Swatch));
        }

        /// <summary>A lot's rows are as many and as long for a try that ended early as for one that solved it, so that the two sheets look alike.</summary>
        [Theory]
        [InlineData(TicketForm.Phone)]
        [InlineData(TicketForm.Wide)]
        public void The_rows_of_a_try_that_ended_early_are_those_of_a_solved_one(TicketForm form)
        {
            _ = Solved();
            int[] solved = Page().RowsOn(form).Select(row => row.Count).ToArray();
            Watching watching = Own(session => LotPlays.PlayTheFirst(3, session));

            Assert.True(solved.Sum() >= watching.Try.Entry.Level.VehicleCount, "The rows have no place for every piece.");
            Assert.Equal(solved, Page().RowsOn(form).Select(row => row.Count));
            Assert.Equal("..." + new string('_', solved.Sum() - 3), string.Concat(Page().RowsOn(form).Select(DuelWords.Of)));
        }

        /// <summary>A try given up before its first move is a try all the same: nothing plays, and the sheet says why.</summary>
        [Fact]
        public void A_try_in_which_no_piece_left_says_so()
        {
            Watching watching = Own(_ => { });
            ReplayBodyPicture.Shown page = Page();
            watching.PlayOrStop();

            Assert.Equal((0, false), (watching.Step, watching.IsPlaying));
            Assert.Equal(("", "No piece left the lot.", "(OneBack) (Restart) (OneOn) 2X"), (DuelWords.Of(page.Moves), DuelWords.Or(page.NoMoves), DuelWords.PlatesOf(page)));
            Assert.All(page.RowsOn(TicketForm.Phone), row => Assert.DoesNotContain(row, place => place.HasValue));
        }

        [Fact]
        public void A_try_given_up_later_shows_the_pieces_that_had_left()
        {
            Watching watching = Own(session => LotPlays.PlayTheFirst(3, session));

            List<PieceId> left = PlayedToTheEnd(watching);

            Assert.Equal(LotPlays.ParPathOf(watching.Try.Entry.Level).Take(3).Select(exit => exit.Piece), left);
            Assert.IsType<Outcome.InPlay>(watching.Session.Outcome);
        }

        /// <summary>The page as it shows the player's try now.</summary>
        private ReplayBodyPicture.Shown Page() => Assert.IsType<ReplayBodyPicture.Shown>(ReplayPicture.Of(_page!).Body);

        /// <summary>Lets the pieces leave by themselves until the play stops: the pieces in the order they left.</summary>
        private static List<PieceId> PlayedToTheEnd(Watching watching)
        {
            var left = new List<PieceId>();
            while (watching.PlayOn().TryGet(out TapFeedback.Moved? moved))
            {
                left.Add(moved.Piece);
            }

            return left;
        }

        /// <summary>The lot as the player sees it: which pieces have left, what waits in the bays and which pieces are covered.</summary>
        private static (LotState State, string Covered) LotNow(Watching watching) => (
            watching.Session.State,
            string.Join(' ', watching.Try.Entry.Level.Vehicles.Where(vehicle => watching.Session.IsShownCovered(vehicle.Id)).Select(vehicle => vehicle.Id.Value)));

        private Watching Solved() => Own(LotPlays.WinAtPar);

        /// <summary>The player's own try of a duel at a lot with covers, played with these moves and given up when they do not end it, as they begin to watch it.</summary>
        private Watching Own(Action<GameSession> moves)
        {
            var server = new ModuleDuelServer(Noon, new[] { PoolBoards.WithACover() });
            _ = server.PlaysRated("a-rival-of-the-test", solves: true);
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three));
            Navigator navigator = DuelNavigators.Started(server, Option.Some(new MemoryDuelBooks()), saves, () => { });
            navigator.ShowDuels();
            navigator.StartDuel();
            moves(navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No try is in play."));
            if (!navigator.GiveUpTheTry())
            {
                navigator.LeaveTheTry();
            }

            navigator.Watch(DuelSide.Mine);
            _page = Assert.IsType<AppScreen.Replay>(navigator.Screen);
            return Assert.IsType<ReplayState.Given>(_page.State).Watching;
        }
    }
}

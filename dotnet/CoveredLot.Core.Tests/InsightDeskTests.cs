using System;
using System.Linq;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's Insight on the phone (InsightDesk; Q105, Q124). The teaching gives three charges, once. Every third
    /// covered level won after it earns one, and so does each Daily Lot solved; three are held at most, and one earned beside
    /// three is lost. A charge lifts one cover a level, and the book holds both at once. Once an update has put another board
    /// at the level, its covers are down again and its Insight is there again, while the level stays one Insight helped with.
    /// </summary>
    public sealed class InsightDeskTests
    {
        private static readonly LevelRef Eleven = Board("campaign-jam-0010", 'a');
        private static readonly LevelRef TwentySix = Board("campaign-jam-0025", 'b');
        private static readonly LevelRef ElevenAfterAnUpdate = Board("campaign-jam-0010", 'c');

        private MemoryInsightBooks _books = new();

        [Fact]
        public void Before_the_teaching_nothing_is_earned_and_nothing_kept()
        {
            var desk = new InsightDesk(_books);

            desk.CoveredLevelWon();
            desk.CoveredLevelWon();
            desk.CoveredLevelWon();
            desk.DailySolved();

            Assert.False(desk.Charges.HasValue);
            Assert.False(desk.MayLiftOn(Eleven));
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void The_teaching_gives_three_charges_once()
        {
            var desk = new InsightDesk(_books);

            desk.Taught();
            Option<int> taught = desk.Charges;
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);
            desk.Taught();

            Assert.Equal(Option.Some(3), taught);
            Assert.Equal(Option.Some(2), desk.Charges);
            Assert.Equal(2, _books.Written.Count);
        }

        [Fact]
        public void A_fail_on_a_covered_level_makes_the_teaching_due_until_it_is_done_also_with_the_game_started_again()
        {
            var desk = new InsightDesk(_books);
            bool atFirst = desk.IsTeachingDue;

            desk.FailedUnderCovers();
            desk.FailedUnderCovers();
            int kept = _books.Written.Count;
            var startedAgain = new InsightDesk(_books);
            bool stillDue = startedAgain.IsTeachingDue;
            startedAgain.Taught();
            startedAgain.FailedUnderCovers();

            Assert.False(atFirst);
            Assert.True(desk.IsTeachingDue && stillDue);
            Assert.Equal(1, kept);
            Assert.False(startedAgain.IsTeachingDue);
            Assert.Equal(2, _books.Written.Count);
        }

        [Fact]
        public void Every_third_covered_level_won_earns_a_charge()
        {
            _books = MemoryInsightBooks.WithCharges(0);
            var desk = new InsightDesk(_books);

            (bool Earned, int Charges)[] wins = Enumerable.Range(1, 7).Select(_ => Won(desk)).ToArray();

            Assert.Equal(new[] { 0, 0, 1, 1, 1, 2, 2 }, wins.Select(win => win.Charges));
            Assert.Equal(new[] { false, false, true, false, false, true, false }, wins.Select(win => win.Earned));
        }

        [Fact]
        public void A_charge_earned_beside_three_is_lost_and_the_wins_are_counted_from_the_start_again()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            var desk = new InsightDesk(_books);

            _ = desk.CoveredLevelWon();
            _ = desk.CoveredLevelWon();
            (bool Earned, int Charges) third = Won(desk);
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);
            (bool Earned, int Charges)[] later = Enumerable.Range(1, 3).Select(_ => Won(desk)).ToArray();

            Assert.Equal((false, 3), third);
            Assert.Equal(new[] { (false, 2), (false, 2), (true, 3) }, later);
        }

        [Fact]
        public void A_solved_daily_earns_a_charge_up_to_three_and_leaves_the_count_of_the_wins()
        {
            _books = MemoryInsightBooks.WithCharges(1);
            var desk = new InsightDesk(_books);
            _ = desk.CoveredLevelWon();
            _ = desk.CoveredLevelWon();

            int[] solved = Enumerable.Range(1, 3).Select(_ => After(desk, desk.DailySolved)).ToArray();
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);

            Assert.Equal(new[] { 2, 3, 3 }, solved);
            Assert.Equal((true, 3), Won(desk));
        }

        [Fact]
        public void A_charge_lifts_one_cover_a_level_and_both_are_in_the_same_book()
        {
            _books = MemoryInsightBooks.WithCharges(2);
            var desk = new InsightDesk(_books);

            desk.Lifted(TwentySix, new PieceId(7), afterAWin: true);
            InsightBook written = Assert.Single(_books.Written);
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);

            Assert.Equal(1, written.Stock.TryGet(out InsightStock? stock) ? stock.Charges : -1);
            LiftedCover kept = Assert.Single(written.Covers);
            Assert.Equal((TwentySix.Level, TwentySix.Fingerprint, new PieceId(7), true), (kept.Level, kept.Board, kept.Vehicle, kept.AfterAWin));
            Assert.Equal(new[] { Eleven.Level, TwentySix.Level }, _books.Written[^1].Covers.Select(cover => cover.Level));
            Assert.Equal(Option.Some(0), desk.Charges);
        }

        [Fact]
        public void No_cover_is_lifted_without_a_charge_nor_a_second_on_a_level()
        {
            _books = MemoryInsightBooks.WithCharges(2);
            var desk = new InsightDesk(_books);
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);
            bool again = desk.MayLiftOn(Eleven);
            bool elsewhere = desk.MayLiftOn(TwentySix);
            var spent = new InsightDesk(MemoryInsightBooks.WithCharges(0));

            Assert.Equal((false, true, false), (again, elsewhere, spent.MayLiftOn(TwentySix)));
            _ = Assert.Throws<InvalidOperationException>(() => desk.Lifted(Eleven, new PieceId(4), afterAWin: false));
            _ = Assert.Throws<InvalidOperationException>(() => spent.Lifted(TwentySix, new PieceId(4), afterAWin: false));
            Assert.Single(_books.Written);
        }

        [Fact]
        public void Another_board_at_the_level_has_every_cover_down_and_its_Insight_again()
        {
            _books = MemoryInsightBooks.WithCharges(2);
            var desk = new InsightDesk(_books);
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);

            bool isDown = !desk.CoverOn(ElevenAfterAnUpdate).HasValue;
            bool may = desk.MayLiftOn(ElevenAfterAnUpdate);
            desk.Lifted(ElevenAfterAnUpdate, new PieceId(5), afterAWin: true);

            Assert.Equal((true, true), (isDown, may));
            Assert.Equal(Option.Some(0), desk.Charges);
            Assert.False(desk.CoverOn(Eleven).HasValue);
            LiftedCover kept = Assert.Single(_books.Written[^1].Covers);
            Assert.Equal((Eleven.Level, ElevenAfterAnUpdate.Fingerprint, new PieceId(5)), (kept.Level, kept.Board, kept.Vehicle));
        }

        [Fact]
        public void A_level_that_Insight_helped_with_stays_one_whatever_its_board()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            var desk = new InsightDesk(_books);
            desk.Lifted(Eleven, new PieceId(3), afterAWin: false);
            desk.Lifted(TwentySix, new PieceId(7), afterAWin: true);

            desk.Lifted(ElevenAfterAnUpdate, new PieceId(5), afterAWin: true);

            Assert.Equal((true, false), (desk.HelpedOn(Eleven.Level), desk.HelpedOn(TwentySix.Level)));
        }

        [Fact]
        public void The_book_brings_everything_back_when_the_game_starts_again()
        {
            var before = new InsightDesk(_books);
            before.Taught();
            before.Lifted(Eleven, new PieceId(3), afterAWin: false);
            _ = before.CoveredLevelWon();
            _ = before.CoveredLevelWon();

            var after = new InsightDesk(_books);
            int charges = after.Charges.Or(-1);
            bool keepsTheCover = after.CoverOn(Eleven).TryGet(out LiftedCover? cover) && cover.Vehicle == new PieceId(3);

            Assert.Equal((2, true), (charges, keepsTheCover));
            Assert.Equal((true, 3), Won(after));
        }

        /// <summary>The desk is told of a covered level won: whether that earned a charge, and the charges held then.</summary>
        private static (bool Earned, int Charges) Won(InsightDesk desk)
        {
            bool earned = desk.CoveredLevelWon();
            return (earned, desk.Charges.Or(-1));
        }

        private static int After(InsightDesk desk, Action happens)
        {
            happens();
            return desk.Charges.Or(-1);
        }

        /// <summary>The level at this slot of the campaign with a board whose fingerprint is this digit over and over.</summary>
        private static LevelRef Board(string id, char digit) =>
            PackId.Parse(ShippedCampaign.PackName).TryGet(out PackId pack) && LevelFingerprint.Parse(new string(digit, 64)).TryGet(out LevelFingerprint board)
                ? new LevelRef(pack, FakeLevelTexts.Id(id), board)
                : throw new Xunit.Sdk.XunitException("The test's board does not parse.");
    }
}

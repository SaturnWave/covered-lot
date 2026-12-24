using System;
using System.Linq;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Records;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's Insight on the phone (InsightDesk; Q105, Q124). The teaching gives three charges, once. Every third
    /// covered level won after it earns one, and so does each Daily Lot solved; three are held at most, and one earned beside
    /// three is lost. A charge lifts one cover a level, and the book holds both at once.
    /// </summary>
    public sealed class InsightDeskTests
    {
        private static readonly LevelId Eleven = Level("greybox-jam-1-a-0011");
        private static readonly LevelId TwentySix = Level("greybox-jam-1-a-0026");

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
            Assert.Equal((TwentySix, new PieceId(7), true), (kept.Level, kept.Vehicle, kept.AfterAWin));
            Assert.Equal(new[] { Eleven, TwentySix }, _books.Written[^1].Covers.Select(cover => cover.Level));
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

        private static LevelId Level(string id) =>
            LevelId.Parse(id).TryGet(out LevelId level) ? level : throw new Xunit.Sdk.XunitException(id + " is no level's id.");
    }
}

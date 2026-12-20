using System;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using SharedClient;
using Xunit;
using Xunit.Sdk;
using DailyLot = CoveredLot.Core.Daily.DailyLot;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A served board as the phone plays it (Core's DailyLot): the board's level with its par and its day's title, whose
    /// record names the served board, so that the server takes it; and no lot from a text the engine does not load, or of a
    /// day that is none.
    /// </summary>
    public sealed class ServedLotTests
    {
        private const string Today = "2026-12-17";

        private static readonly PoolBoard Board = PoolBoards.Board(2);

        [Fact]
        public void A_served_board_is_its_day_s_lot()
        {
            DailyLot lot = Lot(Served(Today, Board.Text));

            Assert.Equal(new UtcDay((long)(new DateTime(2026, 12, 17) - DateTime.UnixEpoch).TotalDays), lot.Day);
            Assert.Equal(Board.Text, LotText.Write(lot.Entry.Level));
            Assert.Equal(Board.Par, lot.Entry.PeakPar);
            Assert.Equal(lot.Day, Assert.IsType<Catalogue.EntryTitle.Daily>(lot.Entry.Title).Day);
        }

        [Fact]
        public void The_record_of_a_try_names_the_served_board_and_the_Daily_Lot_s_mode()
        {
            ServedBoard served = Served(Today, Board.Text);
            DailyLot lot = Lot(served);
            var session = new GameSession(lot.Entry, PlayMode.DailyProof, new ManualClock(0), _ => { });
            LotPlays.PlayTheFirst(2, session);

            ActionRecord<Exit> record = lot.RecordOf(session.Kept.Actions);

            Assert.Equal(served.Level, record.Level);
            Assert.Equal((GameKind.Jam, PlayMode.DailyProof, LotText.RulesVersion), (record.Game, record.Mode, record.RulesVersion));
            Assert.Equal(session.Kept.Actions, record.Actions);
        }

        /// <summary>A text of the right form that the engine does not load: the reader of the answer passes it on, as it holds a level's lines.</summary>
        [Fact]
        public void A_level_the_engine_refuses_makes_no_lot()
        {
            string[] refused = BrokenLevelTexts.ByCase.Values.Where(broken => broken.Problem is ExpectedProblem.Rejected).Select(broken => broken.Text).ToArray();

            Assert.NotEmpty(refused);
            Assert.All(refused, text => Assert.False(DailyLot.Of(Served(Today, text)).HasValue));
        }

        /// <summary>A key may name any day of the calendar, but the days are counted from 1970 on.</summary>
        [Fact]
        public void A_day_before_1970_makes_no_lot()
        {
            Assert.False(DailyLot.Of(Served("1969-12-31", Board.Text)).HasValue);
        }

        /// <summary>The board in the module's answer, as the phone reads it.</summary>
        private static ServedBoard Served(string day, string text)
        {
            string reply = JsonConvert.SerializeObject(new { output = new { state = "open", day, text, par = Board.Par.Bays.Value } });
            return DailyAnswerJson.ReadDaily(reply) is FileLoadResult<DailyAnswer>.Loaded { Value: DailyAnswer.Open open }
                ? open.Board
                : throw new XunitException("The answer does not read.");
        }

        private static DailyLot Lot(ServedBoard board) =>
            DailyLot.Of(board).TryGet(out DailyLot? lot) ? lot : throw new XunitException("The board makes no lot.");
    }
}

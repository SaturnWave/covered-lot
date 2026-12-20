using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>A day's board as the phone plays it: the board the server served, the UTC day it is for, and the entry a session plays.</summary>
    public sealed class DailyLot
    {
        private DailyLot(ServedBoard board, UtcDay day, CatalogueEntry entry)
        {
            Board = board;
            Day = day;
            Entry = entry;
        }

        public ServedBoard Board { get; }

        /// <summary>The board's day, by the server's clock.</summary>
        public UtcDay Day { get; }

        public CatalogueEntry Entry { get; }

        /// <summary>The record of a first try at the lot that applied these actions.</summary>
        public ActionRecord<Exit> RecordOf(ReadOnlyArray<RecordAction<Exit>> actions) =>
            new(GameKind.Jam, PlayMode.DailyProof, Board.Level, LotText.RulesVersion, actions);

        /// <summary>The served board, loaded; None when the engine does not load its text as a level, or its day is before 1970.</summary>
        public static Option<DailyLot> Of(ServedBoard board)
        {
            if (!DailyLevel.DayOf(board.Day).TryGet(out UtcDay day)
                || !(LotText.Read(board.Text) is LotTextResult.Read read)
                || !(LotLoader.Load(read.Definition) is LoadResult.Loaded loaded))
            {
                return Option.None<DailyLot>();
            }

            return Option.Some(new DailyLot(board, day, CatalogueEntry.ForDaily(day, loaded.Level, board.Par, board.Level)));
        }
    }
}

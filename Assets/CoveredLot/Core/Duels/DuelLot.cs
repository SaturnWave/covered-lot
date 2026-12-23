using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Duels
{
    /// <summary>A duel's board as the phone plays it: the attempt the server opened for the player, the moment it must be sent by, and the entry a session plays.</summary>
    public sealed class DuelLot
    {
        private DuelLot(DuelAttempt attempt, UtcInstant due, CatalogueEntry entry)
        {
            Attempt = attempt;
            Due = due;
            Entry = entry;
        }

        public DuelAttempt Attempt { get; }

        public DuelId Duel => Attempt.Board.Duel;

        /// <summary>When the attempt's day is over, by the server's clock: one not sent by then counts as given up (Q193).</summary>
        public UtcInstant Due { get; }

        public CatalogueEntry Entry { get; }

        /// <summary>When the attempt must be sent by, as the player tells it; None once its day is over.</summary>
        internal Option<NearMoment> DueAsOf(UtcInstant now, Func<UtcInstant, NearMoment> near) =>
            now.UnixSeconds < Due.UnixSeconds ? Option.Some(near(Due)) : Option.None<NearMoment>();

        /// <summary>The record of an attempt at the lot that applied these actions.</summary>
        public ActionRecord<Exit> RecordOf(ReadOnlyArray<RecordAction<Exit>> actions) =>
            new(GameKind.Jam, PlayMode.Competitive, Attempt.Board.Level, LotText.RulesVersion, actions);

        /// <summary>The attempt's board, loaded; None when the engine does not load its text as a level, or its day is before 1970.</summary>
        public static Option<DuelLot> Of(DuelAttempt attempt) =>
            DuelAnswerJson.InstantOf(attempt.Due).TryGet(out UtcInstant due) && EntryOf(attempt.Board).TryGet(out CatalogueEntry? entry)
                ? Option.Some(new DuelLot(attempt, due, entry))
                : Option.None<DuelLot>();

        /// <summary>The board as a session plays it; None when the engine does not load its text as a level.</summary>
        internal static Option<CatalogueEntry> EntryOf(DuelBoard board) =>
            LotText.Read(board.Text) is LotTextResult.Read read && LotLoader.Load(read.Definition) is LoadResult.Loaded loaded
                ? Option.Some(CatalogueEntry.ForDuel(loaded.Level, board.Par, board.Level))
                : Option.None<CatalogueEntry>();
    }
}

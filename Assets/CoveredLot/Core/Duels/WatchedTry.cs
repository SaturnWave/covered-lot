using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Core.Duels
{
    /// <summary>A try in a duel as it can be watched: the lot, and the pieces in the order its player drove them out.</summary>
    public sealed class WatchedTry
    {
        private WatchedTry(CatalogueEntry entry, ReadOnlyArray<PieceId> order)
        {
            Entry = entry;
            Order = order;
        }

        public CatalogueEntry Entry { get; }

        /// <summary>The pieces in the order they left; none for a try that was given up before its first move.</summary>
        public ReadOnlyArray<PieceId> Order { get; }

        /// <summary>The lot as it stood once this many pieces had left, in a session of its own that keeps no time.</summary>
        internal GameSession After(int pieces)
        {
            var session = new GameSession(Entry);
            for (int index = 0; index < pieces; index++)
            {
                _ = session.Tap(Order[index]);
            }

            return session;
        }

        /// <summary>The try of a record's text; None for no record, and for one that does not play on the lot.</summary>
        internal static Option<WatchedTry> Of(CatalogueEntry entry, Option<string> record) =>
            record.TryGet(out string? text) && RecordJson.Read(text, ExitJson.Instance) is RecordReadResult<Exit>.Read read
                ? Of(entry, read.Record.Actions)
                : Option.None<WatchedTry>();

        /// <summary>The try of a record's actions; None when they do not play on the lot.</summary>
        internal static Option<WatchedTry> Of(CatalogueEntry entry, ReadOnlyArray<RecordAction<Exit>> actions)
        {
            var session = new GameSession(entry);
            return actions.All(action => IsPlayed(session, action))
                ? Option.Some(new WatchedTry(entry, ReadOnlyArray.CopyOf(actions.OfType<RecordAction<Exit>.Move>().Select(move => move.Played.Piece))))
                : Option.None<WatchedTry>();
        }

        /// <summary>Plays the action in the session; returns whether the lot allowed it. A duel has no help, so a record of one holds nothing else.</summary>
        private static bool IsPlayed(GameSession session, RecordAction<Exit> action) => action switch
        {
            RecordAction<Exit>.Move move => session.Tap(move.Played.Piece) is TapFeedback.Moved,
            RecordAction<Exit>.Concede => session.Concede(),
            _ => false,
        };
    }
}

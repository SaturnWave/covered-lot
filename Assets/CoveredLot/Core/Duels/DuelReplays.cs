using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// The two tries of a duel that is over, to be watched. A side has none when its try was not sent, when its player has
    /// deleted their data, and when its record does not play on the lot; neither has one once the server keeps the duel no
    /// more (<see cref="DuelRules.ReplayDays"/>).
    /// </summary>
    public sealed class DuelReplays
    {
        private readonly Option<WatchedTry> _mine;
        private readonly Option<WatchedTry> _theirs;

        private DuelReplays(DuelId duel, Option<WatchedTry> mine, Option<WatchedTry> theirs)
        {
            Duel = duel;
            _mine = mine;
            _theirs = theirs;
        }

        public DuelId Duel { get; }

        public Option<WatchedTry> Of(DuelSide side) => side switch
        {
            DuelSide.Mine => _mine,
            DuelSide.Theirs => _theirs,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "A duel has no such side."),
        };

        /// <summary>What the server gave when it was asked for the duel's tries.</summary>
        internal static DuelReplays Of(DuelId duel, DuelReplaysAnswer answer) =>
            answer is DuelReplaysAnswer.Replays given && DuelLot.EntryOf(new DuelBoard(duel, given.Text, given.Par)).TryGet(out CatalogueEntry? entry)
                ? new DuelReplays(duel, WatchedTry.Of(entry, given.Mine), WatchedTry.Of(entry, given.Theirs))
                : new DuelReplays(duel, Option.None<WatchedTry>(), Option.None<WatchedTry>());

        /// <summary>The tries of the duel that the player's own has just ended: theirs is on the phone, and the opponent's came with the server's answer to it.</summary>
        internal static DuelReplays Of(DuelTry.Ended mine, Option<string> theirs) =>
            new(mine.Duel, WatchedTry.Of(mine.Lot.Entry, mine.Record.Actions), WatchedTry.Of(mine.Lot.Entry, theirs));
    }
}

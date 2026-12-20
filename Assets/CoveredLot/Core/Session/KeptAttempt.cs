using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// An attempt in play as the phone keeps it, to go on with later (<see cref="GameSession.Resumed"/>): the actions it has
    /// applied, and the player's pencil marks, which its record leaves out.
    /// </summary>
    public sealed class KeptAttempt
    {
        public KeptAttempt(ReadOnlyArray<RecordAction<Exit>> actions, ReadOnlyArray<MarkedColours> marks)
        {
            Actions = actions;
            Marks = marks;
        }

        /// <summary>The actions the attempt has applied, in order.</summary>
        public ReadOnlyArray<RecordAction<Exit>> Actions { get; }

        /// <summary>The pencil marks on each vehicle's cover, by its PieceId, one set for every vehicle of the level.</summary>
        public ReadOnlyArray<MarkedColours> Marks { get; }

        /// <summary>An attempt at the level before its first action, with no mark.</summary>
        public static KeptAttempt NotBegun(LotLevel level) =>
            new(ReadOnlyArray.Empty<RecordAction<Exit>>(), ReadOnlyArray.CopyOf(new MarkedColours[level.VehicleCount]));
    }
}

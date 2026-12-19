using CoveredLot.Core.Catalogue;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A duel's board as the module serves it to a player of the duel: the duel's id, the board's level text and its par,
    /// and the level a record of the board names, which is the duel's level (<see cref="DuelLevel"/>) with the fingerprint
    /// of this text.
    /// </summary>
    public sealed class DuelBoard
    {
        /// <summary><see cref="DuelAnswerJson"/> reads the text as a level's before it makes the board.</summary>
        internal DuelBoard(DuelId duel, string text, PeakPar par)
        {
            Duel = duel;
            Text = text;
            Par = par;
            Level = new LevelRef(DuelLevel.PackOf(duel), DuelLevel.LevelOf(duel), LevelFingerprint.OfText(text));
        }

        public DuelId Duel { get; }

        /// <summary>The board's level text, which the phone loads to play it.</summary>
        public string Text { get; }

        public PeakPar Par { get; }

        /// <summary>The level a record of the board names: its pack, its id and its fingerprint.</summary>
        public LevelRef Level { get; }
    }
}

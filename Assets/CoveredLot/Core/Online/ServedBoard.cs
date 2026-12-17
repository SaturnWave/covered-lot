using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The day's board as GetDaily serves it: the day's key, the board's level text and its par, and the level a record of
    /// the board names, which is the day's level (<see cref="DailyLevel"/>) with the fingerprint of this text.
    /// </summary>
    public sealed class ServedBoard
    {
        /// <summary>Throws when the day is no day's key: <see cref="DailyAnswerJson"/> checks it first.</summary>
        internal ServedBoard(string day, string text, PeakPar par)
        {
            PackId pack = DailyLevel.PackOf(day).TryGet(out PackId named)
                ? named
                : throw new ArgumentException("Not a day's key.", nameof(day));
            LevelId level = DailyLevel.LevelOf(pack).TryGet(out LevelId slot)
                ? slot
                : throw new InvalidOperationException("A day's pack has no slot 0.");
            Day = day;
            Text = text;
            Par = par;
            Level = new LevelRef(pack, level, LevelFingerprint.OfText(text));
        }

        /// <summary>The day's key, <c>yyyy-MM-dd</c>: the board's UTC day.</summary>
        public string Day { get; }

        /// <summary>The board's level text, which the phone loads to play it.</summary>
        public string Text { get; }

        public PeakPar Par { get; }

        /// <summary>The level a record of the board names: its pack, its id and its fingerprint.</summary>
        public LevelRef Level { get; }
    }
}

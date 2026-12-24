using System;
using System.Globalization;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The fails the picked design draws its card for (docs/design-q198/pick/fail.html, Q234), for the captures run and the
    /// screens' tests: the drawing's two losing orders on form A's Level 76, and one on Level 10, where a bay is still free. The
    /// engine works the fails' facts out as in the game. What gold is worth, the design's store says (<see cref="ShopSamples"/>).
    /// </summary>
    public static class FailSamples
    {
        private const int LevelDrawn = 76;
        private const int LevelWithAFreeBay = 10;

        private static readonly Gold GoldDrawn = new(230);
        private static readonly Gold TooLittle = new(40);

        /// <summary>One more bay can win, and so can a rewind of up to three moves.</summary>
        private static readonly ReadOnlyArray<byte> BayOrRewind = ReadOnlyArray.Of<byte>(6, 18, 16, 13, 2, 3, 15, 0, 17);

        /// <summary>Only a rewind can win, of up to two moves: the move before them lifted a cover.</summary>
        private static readonly ReadOnlyArray<byte> RewindOnly = ReadOnlyArray.Of<byte>(16, 18, 5, 2, 0, 6, 3, 10, 17);

        private static readonly ReadOnlyArray<byte> OnTheFreeBaysLevel = ReadOnlyArray.Of<byte>(12, 6, 11, 13, 2);

        /// <summary>The save of the design's player with every level before the sample's won, past the first game.</summary>
        public static TestSave SaveOf(FailSample sample) =>
            DailySamples.SaveUpTo(LevelOf(sample) - 1).WithGold(sample == FailSample.TooLittleGold ? TooLittle : GoldDrawn).WithFirstGameOver();

        /// <summary>Opens the level from the owner's home and makes every move of it but the one that loses it.</summary>
        /// <returns>The vehicle whose move loses the level, for the screens to show.</returns>
        public static PieceId PlayUpToTheLastMove(FailSample sample, Navigator navigator)
        {
            // As the game does when it starts; the store then says what gold is worth.
            navigator.ComesToTheFront();
            navigator.Play();
            GameSession session = navigator.Screen.SessionInPlay.TryGet(out GameSession? inPlay)
                ? inPlay
                : throw new InvalidOperationException("The sample's level is not in play.");
            ReadOnlyArray<byte> order = OrderOf(sample);
            for (int move = 0; move < order.Count - 1; move++)
            {
                if (session.Tap(new PieceId(order[move])) is not TapFeedback.Moved)
                {
                    throw new InvalidOperationException("Vehicle " + order[move].ToString(CultureInfo.InvariantCulture) + " of the sample's order does not move.");
                }
            }

            return new PieceId(order[order.Count - 1]);
        }

        private static int LevelOf(FailSample sample) => sample == FailSample.FreeBay ? LevelWithAFreeBay : LevelDrawn;

        private static ReadOnlyArray<byte> OrderOf(FailSample sample) => sample switch
        {
            FailSample.EveryRescue or FailSample.TooLittleGold => BayOrRewind,
            FailSample.RewindAlone or FailSample.EarnedRewind => RewindOnly,
            FailSample.FreeBay => OnTheFreeBaysLevel,
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "There is no losing order for this sample."),
        };
    }
}

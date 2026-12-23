using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Leagues
{
    /// <summary>A sign the player has chosen and the server has not kept yet: one of the signs, or none beside their name.</summary>
    public sealed class SignToSend
    {
        internal SignToSend(Option<PlayerSign> sign) => Sign = sign;

        /// <summary>The sign; None when the player wants none beside their name.</summary>
        public Option<PlayerSign> Sign { get; }
    }
}

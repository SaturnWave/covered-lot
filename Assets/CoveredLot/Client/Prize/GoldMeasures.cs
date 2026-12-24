using UnityEngine;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// The gold on the lower left corner of a prize's board, in units: how wide a coin is and how high the tag, and where the
    /// coins and the tag have their own lower left corners, told from the board's to the right and up.
    /// </summary>
    internal readonly struct GoldMeasures
    {
        /// <remarks>Every call names all four, as two sizes or two places side by side would swap unseen.</remarks>
        public GoldMeasures(float coin, Vector2 coinsAt, float tag, Vector2 tagAt)
        {
            Coin = coin;
            CoinsAt = coinsAt;
            Tag = tag;
            TagAt = tagAt;
        }

        public float Coin { get; }

        public Vector2 CoinsAt { get; }

        public float Tag { get; }

        public Vector2 TagAt { get; }
    }
}

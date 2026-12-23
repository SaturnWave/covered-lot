namespace CoveredLot.Core.Duels
{
    /// <summary>The player's duel rating as it is shown (Q194): a whole number of points, with a "?" while it is still settling.</summary>
    public readonly struct ShownRating
    {
        public ShownRating(int points, bool isProvisional)
        {
            Points = points;
            IsProvisional = isProvisional;
        }

        public int Points { get; }

        /// <summary>Whether the rating is still settling, which few duels leave uncertain.</summary>
        public bool IsProvisional { get; }
    }
}

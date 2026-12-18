namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The reward bands by place (Q168, Q186, Q189), the same for both kinds of league: 1st, 2nd and 3rd, then 4th to 10th,
    /// 11th to 20th, and every later place. A shared place takes its place's band (Q187), so a tie for 2nd gives two players
    /// the second band and the next player the fourth. What each band's reward looks like comes with the user's screens;
    /// rewards are cosmetic (Q101). Closed set.
    /// </summary>
    public enum LeagueBand
    {
        First,

        Second,

        Third,

        /// <summary>4th to 10th.</summary>
        FourthToTenth,

        /// <summary>11th to 20th.</summary>
        EleventhToTwentieth,

        /// <summary>
        /// 21st and every later place: to 30th in a weekly group of about 30 (Q186) and to 100th in a monthly group of about
        /// 100 (Q189), and on when a rush of players makes a group bigger.
        /// </summary>
        TwentyFirstOn,
    }
}

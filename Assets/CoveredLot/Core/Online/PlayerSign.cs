namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The signs a player can stand beside their name in the league, the duels and the rating board (Q101, Q199): preset
    /// pictures with no words, so that nothing a player shows needs a filter or a translation. The phone draws them; the wire
    /// and the store spell them (<see cref="LeagueAnswerJson.NameOf(PlayerSign)"/>). In the order the page of signs shows them.
    /// Closed set.
    /// </summary>
    public enum PlayerSign
    {
        Thumb,

        Wave,

        Flag,

        Cup,

        Moon,

        Hat,

        Snail,

        Heart,
    }
}

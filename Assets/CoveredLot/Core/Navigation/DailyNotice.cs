namespace CoveredLot.Core.Navigation
{
    /// <summary>What the Daily Lot's page says over the day, about the lot it asked the server for. Closed set.</summary>
    public enum DailyNotice
    {
        None,

        /// <summary>The server is being asked for the day's lot.</summary>
        Asking,

        /// <summary>No answer came: the day's lot needs the internet.</summary>
        NoConnection,

        /// <summary>There is no lot today.</summary>
        NoLot,
    }
}

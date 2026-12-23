namespace CoveredLot.Core.Development
{
    /// <summary>How the league stands for the design's player in a sample of its pages (<see cref="LeagueSamples"/>). Closed set.</summary>
    public enum LeagueSample
    {
        /// <summary>This week's table.</summary>
        Week,

        /// <summary>This month's table.</summary>
        Month,

        /// <summary>How the league works, told once.</summary>
        Intro,

        /// <summary>Last week's result: a place among the first twenty.</summary>
        Closed,

        /// <summary>Last week's result: the 1st place.</summary>
        ClosedFirst,

        /// <summary>A week's first day, before the player's first Daily Lot of it.</summary>
        Waiting,

        /// <summary>The choice of the player's sign.</summary>
        Sign,

        /// <summary>The server is being asked for the week's table.</summary>
        Asking,

        /// <summary>No answer came with the week's table.</summary>
        Offline,
    }
}

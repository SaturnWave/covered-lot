namespace CoveredLot.Core.Development
{
    /// <summary>What a picture on the game's page in the store shows (<see cref="StoreSamples"/>), in the page's order. Closed set.</summary>
    public enum StorePicture
    {
        /// <summary>A covered level in the middle of play: pieces wait in the bays, and some of the covers are gone.</summary>
        CoveredLevel,

        /// <summary>The page of the day's lot, solved at its par on the first try, with everyone's first tries.</summary>
        DailyLot,

        /// <summary>A duel won.</summary>
        Duel,

        /// <summary>The week's league.</summary>
        League,

        /// <summary>A level whose pieces have every colour, on a ground that days at the Daily Lot give.</summary>
        Ground,

        /// <summary>The covered level won, and what it gave.</summary>
        Win,

        Home,

        /// <summary>A rival's try at a duel's lot, being watched.</summary>
        Replay,
    }
}

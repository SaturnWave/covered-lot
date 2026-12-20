using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// What a day's Daily Lot has come to for the player (Q103): nothing yet, a first try that did not solve it, or a solve,
    /// on a later try or on the first with the league points it earned (Q184). Closed set, in rising order: a day's mark only
    /// goes up. Each value is its digit in the kept text (<see cref="DailyBookJson"/>), so none ever changes its number.
    /// </summary>
    public enum DailyMark
    {
        /// <summary>No try at the day's lot has ended.</summary>
        NotPlayed = 0,

        /// <summary>The first try did not solve the lot, and no later one has.</summary>
        NotSolved = 1,

        /// <summary>The first try did not solve the lot, and a later one did: the day is solved, with no league points.</summary>
        SolvedLater = 2,

        SolvedForOnePoint = 3,

        SolvedForTwoPoints = 4,

        SolvedForThreePoints = 5,
    }

    /// <summary>What a day's mark says.</summary>
    public static class DailyMarks
    {
        /// <summary>The mark of a day whose first try ended with this result, by its league points: a win earns 1 to 3, any other end none.</summary>
        public static DailyMark Of(DailyResult firstTry) => LeaguePoints.Of(firstTry).Value switch
        {
            0 => DailyMark.NotSolved,
            1 => DailyMark.SolvedForOnePoint,
            2 => DailyMark.SolvedForTwoPoints,
            3 => DailyMark.SolvedForThreePoints,
            var points => throw new ArgumentOutOfRangeException(nameof(firstTry), points, "A day earns at most 3 league points."),
        };

        /// <summary>Whether the day's lot was solved, on the first try or a later one.</summary>
        public static bool IsSolved(DailyMark mark) => mark >= DailyMark.SolvedLater;

        /// <summary>The league points of the day's first try; None while no try has ended.</summary>
        public static Option<LeaguePoints> PointsOf(DailyMark mark) => mark switch
        {
            DailyMark.NotPlayed => Option.None<LeaguePoints>(),
            DailyMark.NotSolved or DailyMark.SolvedLater => Option.Some(new LeaguePoints(0)),
            DailyMark.SolvedForOnePoint => Option.Some(new LeaguePoints(1)),
            DailyMark.SolvedForTwoPoints => Option.Some(new LeaguePoints(2)),
            DailyMark.SolvedForThreePoints => Option.Some(new LeaguePoints(3)),
            _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, "Not a mark of a day."),
        };
    }
}

using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The Daily Lot's ticket on the home screen (Q182), as the design the user picked draws it
    /// (docs/design-q198/pick/home.html): the player's place in this week's league, or the day's number before they have one,
    /// and how they stand with the day's lot.
    /// </summary>
    public sealed class DailyTicketPicture
    {
        private DailyTicketPicture(DailyPage page, Option<LeagueInShort> league)
        {
            LeaguePlace = league.TryGet(out LeagueInShort? standing) && standing is LeagueInShort.Placed placed
                ? Option.Some(new PlacePicture(placed.Place, placed.Size))
                : Option.None<PlacePicture>();
            DayOfMonth = Copy.DailyNumber(CalendarDate.Of(page.Day).DayOfMonth);
            Badge = page.IsNew ? Option.Some(Copy.NewBadge) : Option.None<string>();
            IsCovered = !(page.Standing is DailyStanding.Played);
            (State, Stars) = page.Standing switch
            {
                DailyStanding.NotPlayed => (Copy.TicketNotPlayed, Option.None<StarRating>()),
                DailyStanding.Open => (Copy.TicketTryOpen, Option.None<StarRating>()),
                DailyStanding.Played { Result: { End: DailyEnd.Won } } played => (Copy.DailySolved, played.Best.Stars),
                DailyStanding.Played { BestLater: { HasValue: true } } => (Copy.TicketSolvedLater, Option.None<StarRating>()),
                DailyStanding.Played => (Copy.DailyNotSolved, Option.None<StarRating>()),
                _ => throw new ArgumentOutOfRangeException(nameof(page), "The ticket has no words for this standing."),
            };
        }

        public string Name { get; } = Copy.DailyTitle;

        /// <summary>The day's number: "17".</summary>
        public string DayOfMonth { get; }

        /// <summary>The player's place in this week's league, which stands where the day's number stands without one.</summary>
        public Option<PlacePicture> LeaguePlace { get; }

        /// <summary>"LEAGUE", beside the place.</summary>
        public string League { get; } = Copy.LeagueTitle;

        /// <summary>How the player stands with the day's lot: "NOT PLAYED YET".</summary>
        public string State { get; }

        /// <summary>The most stars of the day's tries, beside the state, when the first try solved the lot; None for any other standing.</summary>
        public Option<StarRating> Stars { get; }

        /// <summary>Whether the day's lot is still to be played: the covered lot stands on the ticket, and the state is red.</summary>
        public bool IsCovered { get; }

        /// <summary>"NEW", until the player has been on the Daily Lot's page; None after.</summary>
        public Option<string> Badge { get; }

        public static DailyTicketPicture Of(DailyPage page, Option<LeagueInShort> league) => new(page, league);
    }
}

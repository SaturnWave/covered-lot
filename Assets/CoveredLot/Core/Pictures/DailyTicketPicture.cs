using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The Daily Lot's ticket on the home screen (Q182), as the design the user picked draws it
    /// (docs/design-q198/pick/home.html): the day's number and how the player stands with its lot. The league's place takes
    /// the number's room once the league's page is in the game.
    /// </summary>
    public sealed class DailyTicketPicture
    {
        private DailyTicketPicture(DailyPage page)
        {
            DayOfMonth = Copy.DailyNumber(CalendarDate.Of(page.Day).DayOfMonth);
            Badge = page.IsNew ? Option.Some(Copy.NewBadge) : Option.None<string>();
            IsCovered = !(page.Standing is DailyStanding.Played);
            (State, Stars) = page.Standing switch
            {
                DailyStanding.NotPlayed => (Copy.TicketNotPlayed, Option.None<StarRating>()),
                DailyStanding.Open => (Copy.TicketTryOpen, Option.None<StarRating>()),
                DailyStanding.Played { Result: { End: DailyEnd.Won } result } => (Copy.DailySolved, Option.Some(Session.Stars.For(result.Peak, result.Par))),
                DailyStanding.Played { IsSolvedLater: true } => (Copy.TicketSolvedLater, Option.None<StarRating>()),
                DailyStanding.Played => (Copy.DailyNotSolved, Option.None<StarRating>()),
                _ => throw new ArgumentOutOfRangeException(nameof(page), "The ticket has no words for this standing."),
            };
        }

        public string Name { get; } = Copy.DailyTitle;

        /// <summary>The day's number: "17".</summary>
        public string DayOfMonth { get; }

        /// <summary>How the player stands with the day's lot: "NOT PLAYED YET".</summary>
        public string State { get; }

        /// <summary>The stars of the first try's win, beside the state; None for any other standing.</summary>
        public Option<StarRating> Stars { get; }

        /// <summary>Whether the day's lot is still to be played: the covered lot stands on the ticket, and the state is red.</summary>
        public bool IsCovered { get; }

        /// <summary>"NEW", until the player has been on the Daily Lot's page; None after.</summary>
        public Option<string> Badge { get; }

        public static DailyTicketPicture Of(DailyPage page) => new(page);
    }
}

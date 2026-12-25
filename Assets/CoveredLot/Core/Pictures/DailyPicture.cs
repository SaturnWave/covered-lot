using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What the Daily Lot's page shows (Q182), as the design the user picked draws it (Q199,
    /// docs/design-q198/pick/daily.html): the day's ticket with its date, what stands on it, everyone's first tries once the
    /// player's has ended, the player's days, the league's plate and the page's own, and the slip that lies over the page when
    /// there is no lot to play. It holds every string the page shows.
    /// </summary>
    public sealed class DailyPicture
    {
        private DailyPicture(DailyPage page, DailyNotice notice, Option<LeagueInShort> league)
        {
            CalendarDate date = CalendarDate.Of(page.Day);
            Weekday = Copy.NameOf(date.Weekday);
            DayOfMonth = Copy.DailyNumber(date.DayOfMonth);
            Month = Copy.NameOf(date.Month);
            Face = DailyFacePicture.Of(page.Standing);
            Shared = page.Standing is DailyStanding.Played { Result: { End: DailyEnd.Won } } solved
                ? Option.Some(new SharedDayPicture(date, new DailyWinPicture(solved.Result)))
                : Option.None<SharedDayPicture>();
            Everyone = page.Standing is DailyStanding.Played played ? Option.Some(EveryonePicture.Of(played)) : Option.None<EveryonePicture>();
            Days = DailyDaysPicture.Of(page);
            League = LeaguePlatePicture.Of(league, page);
            IsAsking = notice == DailyNotice.Asking;
            Plate = page.Standing switch
            {
                DailyStanding.NotPlayed => Copy.DailyPlay,
                DailyStanding.Open => Copy.DailyContinue,
                DailyStanding.Played => Copy.DailyPlayAgain,
                _ => throw new ArgumentOutOfRangeException(nameof(page), "The page's plate has no word for this standing."),
            };
            Slip = notice switch
            {
                DailyNotice.None or DailyNotice.Asking => Option.None<SlipPicture>(),
                DailyNotice.NoConnection => Option.Some(SlipPicture.NoConnection),
                DailyNotice.NoLot => Option.Some(SlipPicture.NoLot),
                _ => throw new ArgumentOutOfRangeException(nameof(notice), notice, "The page has no slip for this notice."),
            };
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.DailyTitle;

        /// <summary>"THURSDAY", over the number.</summary>
        public string Weekday { get; }

        /// <summary>"17", the ticket's largest figure.</summary>
        public string DayOfMonth { get; }

        /// <summary>"DECEMBER", under the number.</summary>
        public string Month { get; }

        /// <summary>What stands on the ticket with its date.</summary>
        public DailyFacePicture Face { get; }

        /// <summary>Everyone's first tries; None until the player's own has ended.</summary>
        public Option<EveryonePicture> Everyone { get; }

        public DailyDaysPicture Days { get; }

        /// <summary>The league's plate over the page's own; None for a player the league shows nothing of.</summary>
        public Option<LeaguePlatePicture> League { get; }

        /// <summary>The page's plate: "PLAY", "CONTINUE" or "PLAY AGAIN".</summary>
        public string Plate { get; }

        /// <summary>
        /// What the plate that shares the day sends, which is what the first try came to, also once a later one has earned more
        /// stars (Q227); None, and no such plate, unless that first try solved the lot.
        /// </summary>
        public Option<SharedDayPicture> Shared { get; }

        /// <summary>"SHARE", the word of that plate.</summary>
        public string SharePlate { get; } = Copy.DailyShare;

        /// <summary>Whether the server is being asked for the lot: the plate stays down and takes no press until it answers.</summary>
        public bool IsAsking { get; }

        /// <summary>The plate's word once the answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        /// <summary>The slip over the page; None when nothing is to be said.</summary>
        public Option<SlipPicture> Slip { get; }

        public static DailyPicture Of(AppScreen.Daily screen) => new(screen.Page, screen.Notice, screen.LeagueInShort);
    }
}

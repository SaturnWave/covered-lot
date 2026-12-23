using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The league's plate on the Daily Lot's page, which opens it (Q199): the player's place and points this week, with what
    /// the page's day has added, or only the league's name before they have a place.
    /// </summary>
    public sealed class LeaguePlatePicture
    {
        private LeaguePlatePicture(LeagueInShort league, DailyPage page)
        {
            Badge = league is LeagueInShort.NotTold ? Option.Some(Copy.NewBadge) : Option.None<string>();
            if (league is LeagueInShort.Placed placed)
            {
                Place = Option.Some(new PlacePicture(placed.Place, placed.Size));
                Points = Copy.LeagueNumber(placed.Points.Value) + " " + Copy.PointsWord(placed.Points);
                Gained = GainedOn(page);
            }
            else
            {
                Place = Option.None<PlacePicture>();
                Points = string.Empty;
                Gained = Option.None<string>();
            }
        }

        public string Title { get; } = Copy.LeagueTitle;

        /// <summary>The player's place; None before they have one, and the plate says only <see cref="Title"/>.</summary>
        public Option<PlacePicture> Place { get; }

        /// <summary>"11 POINTS"; empty without a place.</summary>
        public string Points { get; }

        /// <summary>"+3": what the page's day added, none included; None until the server has counted its first try.</summary>
        public Option<string> Gained { get; }

        /// <summary>"NEW", until the player has been told how the league works; None after.</summary>
        public Option<string> Badge { get; }

        internal static Option<LeaguePlatePicture> Of(Option<LeagueInShort> league, DailyPage page) =>
            league.TryGet(out LeagueInShort? standing) ? Option.Some(new LeaguePlatePicture(standing, page)) : Option.None<LeaguePlatePicture>();

        private static Option<string> GainedOn(DailyPage page) =>
            page.Standing is DailyStanding.Played { Figures: DailyFigures.Given } && DailyMarks.PointsOf(page.Mark).TryGet(out LeaguePoints gained)
                ? Option.Some(Copy.PointsGained(gained))
                : Option.None<string>();
    }
}

using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The player's own ticket of a league period, which stands beside the table on a square or a wide window
    /// (docs/design-q198/pick/league.html, "mine"): their place in the largest print the window has and their points, their
    /// days, and the tags to win. Before their first Daily Lot of the period it has their days to come and, large, how points
    /// come.
    /// </summary>
    internal static class LeagueTicket
    {
        /// <summary>The ticket of a player who has a place.</summary>
        public static TicketPaper Of(Ink ink, LeaguePicture league, LeagueYouPicture you, WindowShape window) => PaperOf(
            ink,
            league,
            window,
            Classed.Box(
                StyleNames.LeagueOwnFirst,
                LeaguePrint.HeadLine(league),
                LeaguePrint.Place(you.Place),
                LeaguePrint.Points(you.Points, you.PointsWord)),
            Classed.Box(
                StyleNames.LeagueOwnPart,
                LeagueDays.Of(ink, league.Days),
                LeaguePrint.BestDays(league),
                LeaguePrint.HowPointsCome(league.Points)));

        /// <summary>The ticket of a player whose place is not known: they have not started, or their table is still to come.</summary>
        public static TicketPaper WithoutAPlace(Ink ink, LeaguePicture league, WindowShape window)
        {
            VisualElement how = LeaguePrint.HowPointsCome(league.Points);
            how.AddToClassList(StyleNames.LeagueHowLarge);
            return PaperOf(
                ink,
                league,
                window,
                Classed.Box(
                    StyleNames.LeagueOwnFirst,
                    LeaguePrint.HeadLine(league),
                    LeagueDays.Of(ink, league.Days),
                    LeaguePrint.BestDays(league)),
                Classed.Box(StyleNames.LeagueOwnRules, how));
        }

        /// <summary>The ticket of these two parts, the tags to win under them.</summary>
        private static TicketPaper PaperOf(Ink ink, LeaguePicture league, WindowShape window, VisualElement first, VisualElement second)
        {
            VisualElement tags = Classed.Box(StyleNames.LeagueOwnPart, LeaguePrint.TagsToWin(league, window));
            var paper = new TicketPaper(ink, PaperCut.Large, StyleNames.LeagueOwn);
            paper.Add(first);
            paper.Add(second);
            paper.Add(tags);
            paper.MakeOf(first, second, tags);
            return paper;
        }
    }
}

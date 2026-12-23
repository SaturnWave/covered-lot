using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>What the league's sheets and tickets print alike: the period, how points come, the tags to win, a place, a sign.</summary>
    internal static class LeaguePrint
    {
        /// <summary>A sign's stroke on its 24-unit square, as the design's SVG gives it.</summary>
        private const float SignStroke = 2.3f;

        /// <summary>What a sheet with no ticket beside it begins with: the period and its days, how many count, and how points come.</summary>
        public static VisualElement[] HeadOfASheet(Ink ink, LeaguePicture league) => new[]
        {
            HeadLine(league),
            LeagueDays.Of(ink, league.Days),
            BestDays(league),
            HowPointsCome(league.Points),
        };

        /// <summary>What a sheet or the player's own ticket ends with: the tags the period's bands win, and when one shows.</summary>
        public static VisualElement[] TagsToWin(LeaguePicture league, WindowShape window) => new[]
        {
            TagsOf(league, window),
            PaperText.Sentence(StyleNames.LeagueTagsShow, league.TagsShow),
        };

        /// <summary>The period at one end of a line, and the day of it at the other.</summary>
        public static VisualElement HeadLine(LeaguePicture league) => Classed.Box(
            StyleNames.LeagueHeadLine,
            PaperText.Print(StyleNames.LeaguePeriod, league.Period),
            PaperText.Caption(league.Day));

        /// <summary>How many of the period's days count.</summary>
        public static Label BestDays(LeaguePicture league) => PaperText.Print(StyleNames.LeagueBest, league.BestDays);

        /// <summary>How points come: each kind of win with its points.</summary>
        public static VisualElement HowPointsCome(ReadOnlyArray<PointsRule> rules)
        {
            VisualElement how = Classed.Element(StyleNames.LeagueHow, PickingMode.Ignore);
            foreach (PointsRule rule in rules)
            {
                how.Add(Classed.Box(
                    StyleNames.LeagueRule,
                    PaperText.Caption(rule.Win),
                    PaperText.Print(StyleNames.LeagueRulePoints, rule.Points)));
            }

            return how;
        }

        /// <summary>A place in large print: its number, and beside it its ending over the size of the group.</summary>
        public static VisualElement Place(PlacePicture place)
        {
            VisualElement row = Classed.Box(
                StyleNames.LeaguePlace,
                Fitted(StyleNames.LeaguePlaceNumber, place.Number),
                Classed.Box(
                    StyleNames.LeaguePlaceAside,
                    PaperText.Print(StyleNames.LeaguePlaceEnd, place.End),
                    PaperText.Print(StyleNames.LeaguePlaceOf, place.Of)));
            row.EnableInClassList(StyleNames.LeaguePlaceLong, place.Number.Length > 1);
            return row;
        }

        /// <summary>The player's points, their word after them.</summary>
        public static VisualElement Points(string points, string word) => Classed.Box(
            StyleNames.LeaguePoints,
            PaperText.Print(StyleNames.LeaguePointsFigure, points),
            PaperText.Caption(word));

        /// <summary>A line that is drawn smaller when what stands beside it leaves it less room than it needs.</summary>
        public static VisualElement Fitted(string className, string line)
        {
            var label = new FittedLabel(className);
            label.Show(line);
            return Classed.Box(StyleNames.LeagueRoom, label);
        }

        /// <summary>A player's sign in its place, which stays empty for a player who has none.</summary>
        public static VisualElement Sign(Option<Icon> sign, float size)
        {
            VisualElement place = Classed.Element(StyleNames.LeagueSign, PickingMode.Ignore);
            if (sign.TryGet(out Icon icon))
            {
                place.Add(SignFigure(icon, size));
            }

            return place;
        }

        public static IconFigure SignFigure(Icon sign, float size) => new(sign, size, SignStroke, IconStroke.Round);

        /// <summary>The bands' tags: the three places' over the three wider bands'.</summary>
        private static VisualElement TagsOf(LeaguePicture league, WindowShape window)
        {
            const int places = 3;
            VisualElement first = Classed.Element(StyleNames.LeagueTagRow, PickingMode.Ignore);
            VisualElement second = Classed.Element(StyleNames.LeagueTagRow, PickingMode.Ignore);
            for (int index = 0; index < league.Tags.Count; index++)
            {
                bool isAPlace = index < places;
                float height = isAPlace ? PlaceTagHeight(window) : BandTagHeight(window, league.Kind);
                (isAPlace ? first : second).Add(new PlaceTag(league.Tags[index], height));
            }

            return Classed.Box(StyleNames.LeagueTags, first, second);
        }

        private static float PlaceTagHeight(WindowShape window) => window.Ticket is TicketForm.Square or TicketForm.Wide ? 32f : 24f;

        /// <summary>The wider bands' tags, a little lower than the places' where the three of them would be wider than the player's own ticket.</summary>
        private static float BandTagHeight(WindowShape window, LeagueKind kind)
        {
            bool isMonth = kind == LeagueKind.Monthly;
            return window.Ticket == TicketForm.Wide ? (isMonth ? 30.5f : 31.5f)
                : window.FoldsAcrossTheMiddle ? (isMonth ? 28f : 29.5f)
                : window.Ticket == TicketForm.Square ? (isMonth ? 25.5f : 27f)
                : 24f;
        }
    }
}

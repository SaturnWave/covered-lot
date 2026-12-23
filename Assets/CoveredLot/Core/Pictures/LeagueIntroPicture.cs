using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The page that tells once how the league works and asks whether the player is in (Q190), as the design the user picked
    /// draws it: one ticket as large as the window, with the tags a week can win hanging on it. Every player reads the same.
    /// </summary>
    public sealed class LeagueIntroPicture
    {
        private LeagueIntroPicture()
        {
        }

        public static LeagueIntroPicture Instance { get; } = new();

        /// <summary>The page's name in large print: "THE LEAGUE" on one line on a phone's or a tall window's ticket, and on two on the wider ones'.</summary>
        public static ReadOnlyArray<string> TitleOn(TicketForm form) => form is TicketForm.Square or TicketForm.Wide
            ? ReadOnlyArray.Of(Copy.LeagueIntroTop, Copy.LeagueIntroBottom)
            : ReadOnlyArray.Of(Copy.LeagueIntroTop + " " + Copy.LeagueIntroBottom);

        /// <summary>"Every week about 30 players play the same seven lots."</summary>
        public string InAWeek { get; } = Copy.LeagueInAWeek();

        /// <summary>How a day's points come.</summary>
        public ReadOnlyArray<PointsRule> Points { get; } = PointsRule.All;

        /// <summary>"The best rewards are tags beside your name."</summary>
        public string Rewards { get; } = Copy.LeagueRewards;

        /// <summary>The tags a week can win, the 1st place's first.</summary>
        public ReadOnlyArray<PlaceTagPicture> Tags { get; } = PlaceTagPicture.AllOf(LeagueKind.Weekly);

        /// <summary>"I AM IN"</summary>
        public string InPlate { get; } = Copy.LeagueIn;

        /// <summary>"STAY OUT"</summary>
        public string OutPlate { get; } = Copy.LeagueOut;

        /// <summary>"You can change this in SETTINGS."</summary>
        public string Foot { get; } = Copy.LeagueInSettings;
    }
}

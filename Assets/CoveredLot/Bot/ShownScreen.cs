namespace CoveredLot.Bot
{
    /// <summary>
    /// What the game shows, as the bot tells screens apart: the navigator's screen, or what covers it (the rules, the play
    /// data's screen, the settings), and on the play screen the card over the lot, if any.
    /// </summary>
    internal enum ShownScreen
    {
        /// <summary>The first launch's code screen.</summary>
        FirstLaunch,

        /// <summary>The play data's screen: the consent question, or Test data.</summary>
        PlayData,

        /// <summary>How to play.</summary>
        Rules,

        /// <summary>The settings, over the owner's level list or a home screen (P12 item 11; Q170).</summary>
        Settings,

        Home,
        LevelList,
        Problems,

        /// <summary>The play screen with no card over the lot.</summary>
        InPlay,

        WinCard,
        FailCard,

        /// <summary>The simulated rewarded ad, over the fail card.</summary>
        AdCard,

        /// <summary>The leave card: Give up, Back, Home.</summary>
        LeaveCard,

        /// <summary>The fail's survey: whose fault was it.</summary>
        SurveyCard,
    }
}

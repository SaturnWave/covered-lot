namespace CoveredLot.Bot
{
    /// <summary>
    /// What the game shows, as the bot tells screens apart: the navigator's screen, or what covers it (the rules, the play
    /// data's screen, the settings), and on the play screen and the home the card over it, if any.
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

        /// <summary>The home with no card over it.</summary>
        Home,

        /// <summary>The card of the lives, over the home: the level the player asked for waits for a life, or one is back.</summary>
        LivesCard,

        LevelList,
        Problems,

        /// <summary>The play screen with no card over the lot.</summary>
        InPlay,

        WinCard,
        FailCard,

        /// <summary>The simulated rewarded ad, over the fail card or in the place of the card of the lives.</summary>
        AdCard,

        /// <summary>The card that teaches Insight, over the lot.</summary>
        InsightCard,

        /// <summary>The card that explains a kind of tag, over the lot.</summary>
        NewTagCard,

        /// <summary>The leave card: Give up, Back, Home.</summary>
        LeaveCard,

        /// <summary>The fail's survey: whose fault was it.</summary>
        SurveyCard,
    }
}

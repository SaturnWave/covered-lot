namespace CoveredLot.Core.Development
{
    /// <summary>How the duels stand for the design's player in a sample of their pages (<see cref="DuelSamples"/>). Closed set.</summary>
    public enum DuelSample
    {
        /// <summary>The duels' page: a settled rating, two results that wait, and past duels, the newest not seen yet.</summary>
        Page,

        /// <summary>The duels' page before the player's first duel.</summary>
        FirstVisit,

        /// <summary>The duels' page with a try left open, and a friend duel among the results that wait, whose code can be sent.</summary>
        TryOpen,

        /// <summary>The duels' page with a try that had no answer.</summary>
        TryNotSent,

        /// <summary>The slip when three results wait and no rival's does.</summary>
        Full,

        /// <summary>The slip when the game has no lot for a new duel.</summary>
        NoLot,

        /// <summary>The slip when no answer came to a player who wants to duel.</summary>
        Offline,

        /// <summary>The page a friend duel starts from.</summary>
        FriendStart,

        /// <summary>The code of a friend duel, to send.</summary>
        CodeToSend,

        /// <summary>A friend's code with three of its characters typed.</summary>
        Typing,

        /// <summary>A friend's code that another player has used.</summary>
        CodeRefused,

        /// <summary>A duel's page while the server is asked to count the player's try.</summary>
        Sending,

        /// <summary>A duel's page after the record had no answer.</summary>
        NotSent,

        /// <summary>A duel's page while the player's result waits for a rival.</summary>
        Waiting,

        /// <summary>The same with a try that did not solve the lot.</summary>
        WaitingNotSolved,

        /// <summary>A friend duel's page once the friend has the lot.</summary>
        FriendPlays,

        Won,

        /// <summary>A player's first duel, won: the largest change a rating makes.</summary>
        FirstWin,

        Lost,

        Drawn,

        /// <summary>A duel drawn because neither try solved the lot.</summary>
        NeitherSolved,

        /// <summary>A friend duel the player won.</summary>
        FriendWon,

        /// <summary>A duel whose rival never sent their try.</summary>
        RivalNotSent,

        /// <summary>A duel nobody took.</summary>
        NoRival,

        /// <summary>A duel whose rival left the game before it ended.</summary>
        CalledOff,

        /// <summary>A duel that ended, and whose opponent left the game since.</summary>
        OpponentLeft,

        /// <summary>The question whether to block the opponent.</summary>
        Blocking,

        /// <summary>The ready-made lines, one of which the player can say to the opponent (Q232).</summary>
        ChoosingALine,

        /// <summary>A duel the player won, once each has said a line to the other.</summary>
        LinesSaid,

        /// <summary>The same for a player who has the lines switched off.</summary>
        LinesOff,

        /// <summary>The rival's try, watched and stopped once its ninth piece has left.</summary>
        Watching,

        /// <summary>The slip when no answer came with a try to watch.</summary>
        ReplayOffline,

        /// <summary>The slip when a try to watch is kept no more.</summary>
        ReplayGone,

        /// <summary>The rating board with the player under its top.</summary>
        Board,

        /// <summary>The rating board with the player in its top.</summary>
        BoardTop,

        /// <summary>The same with the player so far down that their row lies under a narrow window's foot.</summary>
        BoardFarDown,

        /// <summary>The rating board for a player whose rating has not settled.</summary>
        BoardSettling,

        /// <summary>The rating board for a player who has not duelled for a week.</summary>
        BoardInactive,

        /// <summary>The rating board with nobody on it.</summary>
        BoardEmpty,

        /// <summary>The slip when no answer came with the rating board.</summary>
        BoardOffline,
    }
}

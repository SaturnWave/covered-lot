namespace CoveredLot.Core.Accounts
{
    /// <summary>What the servers say to the wish that the phone's account be linked with the player's Google Play Games. Closed set.</summary>
    public enum LinkAnswer
    {
        /// <summary>The phone is signed in to an account that is linked with it.</summary>
        Linked,

        /// <summary>It is linked with an account already, which need not be the phone's. Nothing has changed.</summary>
        LinkedAlready,

        /// <summary>No answer came, or the servers would not do it. When it was the answer that got lost, the link is there all the same.</summary>
        NoAnswer,
    }
}

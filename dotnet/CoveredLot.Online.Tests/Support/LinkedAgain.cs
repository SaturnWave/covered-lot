namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// What Unity's sign-in service answers when an account is linked anew with the player of Google Play Games it is linked with
    /// already. Its pages leave that open, so the tests play all three.
    /// </summary>
    internal enum LinkedAgain
    {
        /// <summary>That the player is linked with an account already, as when it is another one.</summary>
        AlreadyLinked,

        /// <summary>That the account has as many such links as it may have.</summary>
        LimitExceeded,

        /// <summary>That it is done.</summary>
        Done,
    }
}

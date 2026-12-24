namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The ready-made lines, of which a player can say one to their opponent once both have played a duel (Q232). They stand in
    /// place of a chat: nothing that a player writes reaches another. In the order the game offers them in. Closed set, which
    /// the module and the phone share.
    /// </summary>
    public enum DuelLine
    {
        WellPlayed,

        GoodDuel,

        ToughLot,

        ThatWasTight,

        Thanks,

        AgainSoon,
    }
}

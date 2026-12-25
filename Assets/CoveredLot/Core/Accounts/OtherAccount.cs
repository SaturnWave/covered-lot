using System;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// An account of the player's beside the phone's own, as Unity's sign-in service gives it for their Google Play Games
    /// (<see cref="OtherAccountCall"/>). Its key opens it to whoever has it, for an hour: so it is kept in memory alone, for as
    /// long as the two accounts are being settled, and written into no log.
    /// </summary>
    public sealed class OtherAccount
    {
        internal OtherAccount(string id, string key)
        {
            Id = id;
            Key = key;
        }

        /// <summary>The account's id, which names the player's data in every service.</summary>
        public string Id { get; }

        /// <summary>What the servers take a call by as this player's.</summary>
        public string Key { get; }

        public PlayerCode Code => PlayerCode.Of(Id);
    }
}

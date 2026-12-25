using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The players' accounts as Unity's sign-in service keeps them, in memory: which there are, and which of them each player of
    /// Google Play Games is linked with, one at most on either side.
    /// </summary>
    internal sealed class MemoryPlayers
    {
        private readonly SortedSet<string> _accounts = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _linked = new(StringComparer.Ordinal);
        private int _made;

        /// <summary>The accounts there are, in the order they were made.</summary>
        public string[] Accounts => _accounts.ToArray();

        public bool Has(string account) => _accounts.Contains(account);

        /// <summary>A new account: "account-1", "account-2" and so on.</summary>
        public string Make()
        {
            string account = "account-" + (++_made).ToString(CultureInfo.InvariantCulture);
            _ = _accounts.Add(account);
            return account;
        }

        /// <summary>The account that the player of Google Play Games is linked with.</summary>
        public Option<string> OfGoogles(string player) => _linked.TryGetValue(player, out string? account) ? Option.Some(account) : Option.None<string>();

        public void Link(string player, string account) => _linked.Add(player, account);

        /// <summary>The account is gone, and its link with it.</summary>
        public void Delete(string account)
        {
            _ = _accounts.Remove(account);
            foreach (string player in _linked.Where(link => link.Value == account).Select(link => link.Key).ToList())
            {
                _ = _linked.Remove(player);
            }
        }
    }
}

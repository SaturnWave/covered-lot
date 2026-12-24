using System;
using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The account online of the player the picked design is drawn for (docs/design-q198/pick/settings.html, Q234), for the
    /// captures run and the screens' tests: its code is the one the design draws, and its book is kept in memory.
    /// </summary>
    public static class AccountSamples
    {
        /// <summary>The code as the player reads it.</summary>
        public const string ShownCode = "WFGVJ-QQCMP";

        /// <summary>The desk of the player, who is signed in, over these servers.</summary>
        public static AccountDesk DeskOver(IAccountServer servers)
        {
            var desk = new AccountDesk(new Books(), servers, new CallGate());
            desk.SignedIn(PlayerCode.Typed(ShownCode).TryGet(out PlayerCode? code) ? code : throw new InvalidOperationException("The sample's code is none."));

            return desk;
        }

        private sealed class Books : IAccountBooks
        {
            private Option<AccountBook> _book = Option.None<AccountBook>();

            public Option<AccountBook> Read() => _book;

            public void Write(AccountBook book) => _book = Option.Some(book);
        }
    }
}

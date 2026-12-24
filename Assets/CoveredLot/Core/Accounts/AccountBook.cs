using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// What the phone keeps of the player's account online (Q114): its code, by which the game knows that there is one without
    /// a connection. Immutable; the desk turns it over (<see cref="AccountDesk"/>), and <see cref="AccountBookJson"/> writes it.
    /// </summary>
    public sealed class AccountBook
    {
        internal AccountBook(Option<PlayerCode> code) => Code = code;

        /// <summary>A phone's that has no account online.</summary>
        public static AccountBook Empty { get; } = new(Option.None<PlayerCode>());

        /// <summary>The account's code; None while the phone has no account.</summary>
        public Option<PlayerCode> Code { get; }
    }
}

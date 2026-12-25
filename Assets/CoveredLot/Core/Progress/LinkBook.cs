using System;
using PuzzleCore;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// What a phone keeps of its link with the copy of its player's progress (docs/play-games.md): the name it goes by there, and
    /// how far the link has come. The phone keeps its name when the link ends, so that a later one counts nothing twice. No
    /// backup takes the book to another phone, which goes by a name of its own. Immutable; the desk turns it over
    /// (<see cref="ProgressDesk"/>), and <see cref="LinkBookJson"/> writes it.
    /// </summary>
    public sealed class LinkBook
    {
        internal LinkBook(Option<PhoneId> phone, LinkState state)
        {
            if (state != LinkState.NotLinked && !phone.HasValue)
            {
                throw new ArgumentException("A phone that is linked has a name.", nameof(phone));
            }

            Phone = phone;
            State = state;
        }

        /// <summary>The book of a phone that was never linked.</summary>
        public static LinkBook Empty { get; } = new(Option.None<PhoneId>(), LinkState.NotLinked);

        /// <summary>The name the phone goes by; None before its first link.</summary>
        public Option<PhoneId> Phone { get; }

        public LinkState State { get; }

        /// <summary>The phone is linked under this name, and has yet to take in what is kept of the player.</summary>
        internal static LinkBook LinkedAs(PhoneId phone) => new(Option.Some(phone), LinkState.NotMet);

        /// <summary>The phone has taken in what was kept.</summary>
        internal LinkBook WithMet() => new(Phone, LinkState.Met);

        internal LinkBook WithoutLink() => new(Phone, LinkState.NotLinked);
    }
}

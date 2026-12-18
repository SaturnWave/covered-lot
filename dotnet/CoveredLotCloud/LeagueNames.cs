using System;
using System.Security.Cryptography;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// Draws league names (<see cref="LeagueName"/>), each number as likely as another. The module's draws come from the
    /// system's cryptographic generator, as the figures' spread does; System.Random stays out, as design section 10.4 keeps
    /// it out of the game's assemblies. The tests set their own draws.
    /// </summary>
    public sealed class LeagueNames
    {
        private readonly Func<int, int> _below;

        /// <param name="below">Draws a number at random from 0 up to the given bound, which it never reaches.</param>
        public LeagueNames(Func<int, int> below) => _below = below;

        /// <summary>The names on the system's cryptographic generator.</summary>
        public static LeagueNames Shared { get; } = new(RandomNumberGenerator.GetInt32);

        public LeagueName Draw() => new(_below(LeagueName.NumberCount), _below(LeagueName.NumberCount));
    }
}

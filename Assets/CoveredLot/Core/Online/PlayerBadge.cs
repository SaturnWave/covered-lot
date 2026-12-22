using System;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// How a player is shown to the others in the league, the duels and the rating board: their generated name, and the sign
    /// they chose to stand beside it (Q101, Q199). The module keeps it in the player's league record and copies it wherever
    /// another player sees them.
    /// </summary>
    public readonly struct PlayerBadge : IEquatable<PlayerBadge>
    {
        public PlayerBadge(LeagueName name, Option<PlayerSign> sign)
        {
            Name = name;
            Sign = sign;
        }

        /// <summary>The badge of a player who has chosen no sign.</summary>
        public static PlayerBadge Plain(LeagueName name) => new(name, Option.None<PlayerSign>());

        public LeagueName Name { get; }

        /// <summary>The sign beside the name; None when the player stands none there.</summary>
        public Option<PlayerSign> Sign { get; }

        public bool Equals(PlayerBadge other) => Name == other.Name && Sign == other.Sign;

        public override bool Equals(object? obj) => obj is PlayerBadge other && Equals(other);

        public override int GetHashCode() => Name.GetHashCode() ^ (Sign.TryGet(out PlayerSign sign) ? (int)sign + 1 : 0);

        public static bool operator ==(PlayerBadge left, PlayerBadge right) => left.Equals(right);

        public static bool operator !=(PlayerBadge left, PlayerBadge right) => !left.Equals(right);

        /// <summary>The name, and the sign as the wire spells it when there is one, as test messages show them.</summary>
        public override string ToString() => Sign.TryGet(out PlayerSign sign) ? Name + " " + LeagueAnswerJson.NameOf(sign) : Name.ToString();
    }
}

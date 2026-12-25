using System;

namespace CoveredLot.Core.Progress
{
    /// <summary>What was added to a player's gold less what was taken from it: below 0 where more was taken.</summary>
    public readonly struct NetGold : IEquatable<NetGold>
    {
        public NetGold(long value) => Value = value;

        public long Value { get; }

        public static bool operator ==(NetGold left, NetGold right) => left.Equals(right);

        public static bool operator !=(NetGold left, NetGold right) => !left.Equals(right);

        public bool Equals(NetGold other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is NetGold other && Equals(other);

        public override int GetHashCode() => Value.GetHashCode();
    }
}

using System;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A duel's level (docs/duel-server.md, "New public contracts"): the one-level pack <c>duel-{id}</c>, named by the duel's
    /// id, and the pack's slot 0, as a day names the Daily Lot's level (<see cref="DailyLevel"/>). A record of a duel's
    /// attempt names it so, with the fingerprint of the duel's board. The board is not built from the name: the module
    /// serves it from the duel's item, to the duel's players only.
    /// </summary>
    public static class DuelLevel
    {
        /// <summary>What a duel's pack id starts with; the duel's id follows.</summary>
        public const string PackPrefix = "duel-";

        private static readonly LevelIndex OnlySlot = new LevelIndex(0);

        /// <summary>The duel's pack. Its id, the prefix and 32 digits, is always a pack id.</summary>
        public static PackId PackOf(DuelId duel) =>
            PackId.Parse(PackPrefix + duel.Hex).TryGet(out PackId pack)
                ? pack
                : throw new InvalidOperationException("A duel's pack is no pack id.");

        /// <summary>The duel's level: its pack's slot 0.</summary>
        public static LevelId LevelOf(DuelId duel) =>
            LevelId.For(PackOf(duel), OnlySlot).TryGet(out LevelId level)
                ? level
                : throw new InvalidOperationException("A duel's pack has no slot 0.");

        /// <summary>
        /// The duel whose level the reference names: a pack <see cref="PackPrefix"/> and a duel's id, and that pack's slot 0.
        /// None for any other level.
        /// </summary>
        public static Option<DuelId> DuelOf(LevelRef level)
        {
            string pack = level.Pack.ToString();
            if (!pack.StartsWith(PackPrefix, StringComparison.Ordinal)
                || !DuelId.Parse(pack.Substring(PackPrefix.Length)).TryGet(out DuelId? duel))
            {
                return Option.None<DuelId>();
            }

            return LevelOf(duel).Equals(level.Level) ? Option.Some(duel) : Option.None<DuelId>();
        }
    }
}

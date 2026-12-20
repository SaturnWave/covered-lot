using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A duel's id, its level and its items (docs/duel-server.md). An id is 32 digits of 0-9 and a-f, which reads back from
    /// its text, and no other text is one; the ids the module draws are such ids and differ. A duel's level is its one-level
    /// pack's slot 0, which reads back to the duel, and no other level is a duel's. A duel's item is named after its id,
    /// within Cloud Save's rule for a custom id, and reads back to it, and each seat's record has its own key. A player's
    /// item is named after their id in the same way, and is no duel's.
    /// </summary>
    public sealed class DuelIdTests
    {
        private const string Hex = "0123456789abcdef0123456789abcdef";

        [Theory]
        [InlineData(Hex, true)]
        [InlineData("ffffffffffffffffffffffffffffffff", true)]
        [InlineData("00000000000000000000000000000000", true)]
        [InlineData("0123456789ABCDEF0123456789ABCDEF", false)]
        [InlineData("0123456789abcdef0123456789abcde", false)]
        [InlineData("0123456789abcdef0123456789abcdef0", false)]
        [InlineData("0123456789abcdef0123456789abcdeg", false)]
        [InlineData(" 123456789abcdef0123456789abcdef", false)]
        [InlineData("", false)]
        public void An_id_is_32_digits_of_0_9_and_a_f_which_reads_back_from_its_text(string text, bool isId)
        {
            Option<DuelId> parsed = DuelId.Parse(text);

            Assert.Equal(isId, parsed.HasValue);
            Assert.True(!parsed.TryGet(out DuelId? duel) || duel.Hex == text);
        }

        [Fact]
        public void An_id_equals_the_id_of_the_same_text_and_no_other()
        {
            DuelId duel = Id(Hex);

            Assert.Equal(duel, Id(Hex));
            Assert.Equal(duel.GetHashCode(), Id(Hex).GetHashCode());
            Assert.NotEqual(duel, Id(new string('f', DuelId.Length)));
        }

        [Fact]
        public void The_ids_the_module_draws_are_ids_and_differ()
        {
            List<DuelId> drawn = Enumerable.Range(0, 100).Select(_ => DuelIds.New()).ToList();

            Assert.Equal(drawn.Count, drawn.Select(duel => duel.Hex).Distinct().Count());
            Assert.All(drawn, duel => Assert.Equal(duel, Id(duel.Hex)));
        }

        [Fact]
        public void A_duel_s_level_is_its_one_level_pack_s_slot_0_which_reads_back_to_the_duel()
        {
            DuelId duel = Id(Hex);
            LevelFingerprint fingerprint = PoolBoards.Board(1).Fingerprint;

            Assert.Equal("duel-" + Hex, DuelLevel.PackOf(duel).ToString());
            Assert.Equal(duel, Some(DuelLevel.DuelOf(new LevelRef(DuelLevel.PackOf(duel), DuelLevel.LevelOf(duel), fingerprint))));
        }

        [Fact]
        public void No_other_level_is_a_duel_s()
        {
            DuelId duel = Id(Hex);
            LevelFingerprint fingerprint = PoolBoards.Board(1).Fingerprint;
            LevelId slotOne = LevelId.For(DuelLevel.PackOf(duel), new LevelIndex(1)).TryGet(out LevelId level) ? level : throw new XunitException("No slot 1.");
            PackId daily = Some(DailyLevel.PackOf("2026-12-20"));
            PackId otherDuel = Some(PackId.Parse("duel-" + Hex[..31] + "g"));
            LevelRef[] levels =
            {
                new(DuelLevel.PackOf(duel), slotOne, fingerprint),
                new(daily, Some(DailyLevel.LevelOf(daily)), fingerprint),
                new(otherDuel, DuelLevel.LevelOf(duel), fingerprint),
            };

            Assert.All(levels, other => Assert.False(DuelLevel.DuelOf(other).HasValue));
        }

        [Fact]
        public void A_duel_s_item_is_named_after_its_id_within_Cloud_Save_s_rule_and_reads_back_to_it()
        {
            DuelId duel = Id(Hex);

            string item = DuelItems.Of(duel);

            Assert.Equal("test-duel-" + Hex, item);
            Assert.Matches("^[A-Za-z0-9_-]{1,50}$", item);
            Assert.Equal(duel, Some(DuelItems.DuelOf(item)));
            Assert.False(DuelItems.DuelOf("test-duel-" + Hex[..31]).HasValue);
            Assert.False(DuelItems.DuelOf("test-league-week-2026-12-14").HasValue);
            Assert.Equal(new[] { "record-first", "record-second" }, new[] { DuelItems.RecordKeyOf(DuelSeat.First), DuelItems.RecordKeyOf(DuelSeat.Second) });
        }

        [Fact]
        public void A_player_s_item_is_named_after_their_id_within_Cloud_Save_s_rule_reads_back_to_it_and_is_no_duel_s()
        {
            const string player = "Ab0123456789Cd0123456789EfGh";

            string item = DuelItems.OfPlayer(player);

            Assert.Equal("test-duel-player-" + player, item);
            Assert.Matches("^[A-Za-z0-9_-]{1,50}$", item);
            Assert.Equal(player, Some(DuelItems.PlayerOf(item)));
            Assert.False(DuelItems.DuelOf(item).HasValue);
            Assert.All(
                new[] { DuelItems.Of(Id(Hex)), "test-duel-code-7KQ4MXT9", "test-duel-pool-count", player, string.Empty },
                other => Assert.False(DuelItems.PlayerOf(other).HasValue));
        }

        private static DuelId Id(string hex) => DuelId.Parse(hex).TryGet(out DuelId? duel) ? duel : throw new XunitException(hex + " is no duel's id.");

        private static T Some<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}

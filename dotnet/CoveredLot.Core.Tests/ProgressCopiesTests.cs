using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// GetProgress and KeepProgress (Q114, docs/play-games.md) on a Cloud Save kept in memory, their answers read as the phone
    /// reads them. The first copy a phone sends is kept as it is, a later one is joined with it, and either phone gets back what
    /// both come to, with the player's name and sign once they have them. A copy that brings nothing new writes nothing; one that
    /// another call's write beats is joined with what that call wrote, and fails after three. A text that is no copy, one phone too
    /// many and a stored copy that does not read fail the call and leave what is kept as it was, and no fault tells of a player's
    /// data.
    /// </summary>
    public sealed class ProgressCopiesTests
    {
        private const string One = "player-1";
        private const string Two = "player-2";

        private static readonly string OldPhone = SampleCopies.Text(next: 3, stars: "321", unaided: "101", phones: SampleCopies.Share('1', turn: 2, gold: -40));
        private static readonly string NewPhone = SampleCopies.Text(next: 4, stars: "1132", unaided: "0101", phones: SampleCopies.Share('2', turn: 1, gold: 600, spentCents: 199));
        private static readonly string Both = SampleCopies.Text(
            next: 4, stars: "3232", unaided: "1111", phones: SampleCopies.Share('1', turn: 2, gold: -40) + "," + SampleCopies.Share('2', turn: 1, gold: 600, spentCents: 199));

        private readonly MemoryProgressCloud _cloud = new();

        [Fact]
        public async Task A_player_with_neither_a_copy_nor_a_name_gets_an_answer_without_either()
        {
            ProgressAnswer answer = await GetAsync(One);

            Assert.Equal((false, false), (answer.Copy.HasValue, answer.Badge.HasValue));
            Assert.Equal(new[] { "read " + One }, _cloud.Calls);
        }

        [Fact]
        public async Task The_first_copy_is_kept_as_it_was_sent_and_comes_back_with_the_player_s_name()
        {
            _cloud.Name(One, Badges.Of(3, 21, PlayerSign.Snail));

            ProgressAnswer kept = await KeepAsync(One, OldPhone);
            ProgressAnswer asked = await GetAsync(One);

            Assert.Equal((OldPhone, Option.Some(Badges.Of(3, 21, PlayerSign.Snail))), (TextIn(kept), kept.Badge));
            Assert.Equal((OldPhone, kept.Badge), (TextIn(asked), asked.Badge));
            Assert.Equal(new[] { "read " + One, "write " + One, "read " + One }, _cloud.Calls);
        }

        [Fact]
        public async Task A_second_phone_s_copy_is_joined_with_the_first_and_both_phones_get_what_they_come_to()
        {
            _ = await KeepAsync(One, OldPhone);

            string toTheNew = TextIn(await KeepAsync(One, NewPhone));
            string toTheOld = TextIn(await KeepAsync(One, OldPhone));

            Assert.Equal((Both, Both, Option.Some(Both)), (toTheNew, toTheOld, _cloud.CopyOf(One)));
        }

        [Fact]
        public async Task A_copy_that_brings_nothing_new_writes_nothing()
        {
            _ = await KeepAsync(One, Both);
            int before = _cloud.Calls.Count;

            _ = await KeepAsync(One, Both);
            string answered = TextIn(await KeepAsync(One, OldPhone));

            Assert.Equal(Both, answered);
            Assert.Equal(new[] { "read " + One, "read " + One }, _cloud.Calls.Skip(before));
        }

        [Fact]
        public async Task Each_player_has_a_copy_of_their_own()
        {
            _ = await KeepAsync(One, OldPhone);
            _ = await KeepAsync(Two, NewPhone);

            Assert.Equal((Option.Some(OldPhone), Option.Some(NewPhone)), (_cloud.CopyOf(One), _cloud.CopyOf(Two)));
        }

        [Fact]
        public async Task A_copy_that_another_phone_s_write_beats_is_joined_with_what_that_one_wrote()
        {
            _ = await KeepAsync(One, SampleCopies.Text());
            _cloud.BeforeNextWrite(() => _cloud.Keep(One, SampleCopies.Read(NewPhone)));

            string answered = TextIn(await KeepAsync(One, OldPhone));

            Assert.Equal((Both, Option.Some(Both)), (answered, _cloud.CopyOf(One)));
        }

        [Fact]
        public async Task A_copy_beaten_three_times_fails_and_what_the_others_wrote_stays()
        {
            _ = await KeepAsync(One, SampleCopies.Text());
            for (int write = 1; write <= ProgressCopies.WriteAttempts; write++)
            {
                string stars = new('1', write);
                _cloud.BeforeNextWrite(() => _cloud.Keep(One, SampleCopies.Read(SampleCopies.Text(next: stars.Length, stars: stars))));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => KeepAsync(One, OldPhone));

            Assert.Equal(Option.Some(SampleCopies.Text(next: 3, stars: "111")), _cloud.CopyOf(One));
        }

        [Fact]
        public async Task A_text_that_is_no_copy_fails_the_call_before_it_reads_anything_and_the_fault_names_places_alone()
        {
            string forged = OldPhone.Replace("\"stars\":\"321\"", "\"stars\":\"987\"", StringComparison.Ordinal);

            FormatException refused = await Assert.ThrowsAsync<FormatException>(() => KeepAsync(One, forged));

            Assert.Equal("The copy sent does not read at $.stars.", refused.Message);
            Assert.Empty(_cloud.Calls);
        }

        [Fact]
        public async Task One_phone_more_than_a_copy_is_kept_for_fails_the_call_and_leaves_the_copy()
        {
            string full = SampleCopies.Text(phones: string.Join(",", Enumerable.Range(16, PhoneShares.Most)
                .Select(number => number.ToString("x32", CultureInfo.InvariantCulture))
                .Select(name => SampleCopies.Share('0', turn: 1, gold: 1).Replace(SampleCopies.Phone('0'), name, StringComparison.Ordinal))));
            _ = await KeepAsync(One, full);

            await Assert.ThrowsAsync<InvalidOperationException>(() => KeepAsync(One, OldPhone));

            Assert.Equal(Option.Some(full), _cloud.CopyOf(One));
        }

        [Theory]
        [InlineData("{\"v\":2,\"copy\":\"\"}")]
        [InlineData("{\"v\":1,\"copy\":\"{}\"}")]
        [InlineData("{\"v\":1,\"copy\":7}")]
        [InlineData("{\"v\":1}")]
        [InlineData("[]")]
        public async Task A_stored_copy_that_does_not_read_fails_both_calls_and_is_not_written_over(string stored)
        {
            _cloud.Store(One, stored);

            await Assert.ThrowsAsync<FormatException>(() => GetAsync(One));
            await Assert.ThrowsAsync<FormatException>(() => KeepAsync(One, OldPhone));

            Assert.Equal(new[] { "read " + One, "read " + One }, _cloud.Calls);
        }

        private async Task<ProgressAnswer> GetAsync(string player) => Answered(await new ProgressCopies(_cloud, player).GetAsync());

        private async Task<ProgressAnswer> KeepAsync(string player, string copy) => Answered(await new ProgressCopies(_cloud, player).KeepAsync(copy));

        /// <summary>The module's answer as the phone reads it from Cloud Code's reply.</summary>
        private static ProgressAnswer Answered(ProgressCopyAnswer answer) => PhoneLine.Read(ProgressAnswerJson.Read(PhoneLine.Reply(answer)));

        private static string TextIn(ProgressAnswer answer) =>
            answer.Copy.TryGet(out ProgressCopy? copy) ? ProgressCopyJson.Write(copy) : throw new XunitException("The answer holds no copy.");
    }
}

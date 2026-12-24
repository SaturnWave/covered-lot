using System;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// SayLine (Q232, docs/duel-server.md): one of the ready-made lines from a player to the opponent of a duel that both have
    /// played. Each player says one there, the first they said, for as long as their result is kept, and GetDuels tells both.
    /// There is none in a duel that not both have played, to an opponent who deleted their online data, or to one the player
    /// has blocked, whose own line the player is shown no more. An opponent who blocked the player does not hear them, which
    /// the player is not told. The opponent has the line before the player's record says it was said, so that a call that
    /// failed on the way is finished by the next one with the same line.
    /// </summary>
    public sealed class DuelLinesTests : DuelServerTests
    {
        private const string GoodDuel = "good-duel";
        private const string Thanks = "thanks";

        /// <summary>An hour after the duel of <see cref="DuelServerTests.PlayToAnEndAsync"/> ended.</summary>
        private static readonly DateTimeOffset Later = Noon + 3 * Hour;

        [Fact]
        public async Task A_line_stands_in_both_players_results_and_is_the_only_one_its_player_says_there()
        {
            await PlayToAnEndAsync(One, Two, Noon);

            Assert.Equal(Said(GoodDuel), await SayAsync(One, Later, Id(1).Hex, GoodDuel));
            string[] records = { RecordText(One), RecordText(Two) };
            Assert.Equal(Said(GoodDuel), await SayAsync(One, Later + Minute, Id(1).Hex, Thanks));

            Assert.Equal(records, new[] { RecordText(One), RecordText(Two) });
            Assert.Equal((GoodDuel, null, false), await TalkOfAsync(One));
            Assert.Equal((null, GoodDuel, false), await TalkOfAsync(Two));
        }

        [Fact]
        public async Task Both_players_say_one_after_a_friend_s_duel_too()
        {
            _ = await WaitForAFriendAsync(One, Noon, 1);
            _ = await JoinFriendAsync(Two, Noon + Hour, Code(1).Text);
            _ = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1)));

            Assert.Equal(Said(Thanks), await SayAsync(Two, Later, Id(1).Hex, Thanks));
            Assert.Equal(Said(GoodDuel), await SayAsync(One, Later + Minute, Id(1).Hex, GoodDuel));

            Assert.Equal((GoodDuel, Thanks, false), await TalkOfAsync(One));
            Assert.Equal((Thanks, GoodDuel, false), await TalkOfAsync(Two));
        }

        [Fact]
        public async Task No_other_text_and_no_other_player_s_duel_is_a_line_said()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            string[] records = { RecordText(One), RecordText(Two) };

            Assert.Equal(Unknown, await SayAsync(One, Later, "not a duel", GoodDuel));
            Assert.Equal(Unknown, await SayAsync(One, Later, Id(7).Hex, GoodDuel));
            Assert.Equal(Unknown, await SayAsync(Three, Later, Id(1).Hex, GoodDuel));
            Assert.Equal(Unknown, await SayAsync(One, Later, Id(1).Hex, "Good duel"));
            Assert.Equal(Unknown, await SayAsync(One, Later, Id(1).Hex, "see you at the harbour"));
            Assert.Equal(Unknown, await SayAsync(One, Later, Id(1).Hex, string.Empty));

            Assert.Equal(records, new[] { RecordText(One), RecordText(Two) });
        }

        [Fact]
        public async Task A_duel_that_nobody_took_takes_no_line_and_neither_does_one_with_a_try_that_was_never_sent()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await GetAsync(One, Noon + Week);
            _ = await WaitWithAWinAsync(One, Noon + Week, Id(2));
            _ = await StartAsync(Two, Noon + Week + Hour);
            DateTimeOffset due = Noon + Week + Hour + Day;
            _ = await GetAsync(One, due);

            Assert.Equal(Unknown, await SayAsync(One, due + Hour, Id(1).Hex, GoodDuel));
            Assert.Equal(Unknown, await SayAsync(One, due + Hour, Id(2).Hex, GoodDuel));
            Assert.Equal(Unknown, await SayAsync(Two, due + Hour, Id(2).Hex, GoodDuel));
            Assert.Equal(2, Cloud.RecordOf(One).Results.Count);
        }

        [Fact]
        public async Task A_player_says_none_to_an_opponent_they_have_blocked_nor_is_shown_the_one_that_opponent_said()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await SayAsync(Two, Later, Id(1).Hex, Thanks);
            (string?, string?, bool) before = await TalkOfAsync(One);

            _ = await BlockAsync(One, Later + Minute, Id(1).Hex);

            Assert.Equal((null, Thanks, false), before);
            Assert.Equal(Unknown, await SayAsync(One, Later + Hour, Id(1).Hex, GoodDuel));
            Assert.Equal((null, null, true), await TalkOfAsync(One));
            Assert.Equal((Thanks, null, false), await TalkOfAsync(Two));
        }

        [Fact]
        public async Task An_opponent_who_blocked_the_player_does_not_hear_them_which_the_player_is_not_told()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await BlockAsync(Two, Later, Id(1).Hex);
            string theirs = RecordText(Two);

            Assert.Equal(Said(GoodDuel), await SayAsync(One, Later + Minute, Id(1).Hex, GoodDuel));

            Assert.Equal(theirs, RecordText(Two));
            Assert.Equal((GoodDuel, null, false), await TalkOfAsync(One));
        }

        [Fact]
        public async Task A_line_reaches_an_opponent_whose_record_had_not_heard_of_the_duel_s_end()
        {
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            _ = await StartAsync(Two, Noon + Hour);
            BeatEveryWriteAfterTheFirst(One);
            _ = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1)));
            int known = Cloud.RecordOf(One).Results.Count;

            Assert.Equal(Said(Thanks), await SayAsync(Two, Later, Id(1).Hex, Thanks));

            Assert.Equal(0, known);
            Assert.Equal((null, Thanks, false), await TalkOfAsync(One));
        }

        [Fact]
        public async Task A_call_that_failed_after_the_opponent_had_the_line_is_finished_by_the_next_one_with_that_line()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            BeatEveryWriteAfterTheFirst(One);

            await Assert.ThrowsAsync<InvalidOperationException>(() => SayAsync(One, Later, Id(1).Hex, GoodDuel));
            (string?, string?, bool) between = await TalkOfAsync(One);

            Assert.Equal((null, null, false), between);
            Assert.Equal(Said(GoodDuel), await SayAsync(One, Later + Minute, Id(1).Hex, Thanks));
            Assert.Equal((GoodDuel, null, false), await TalkOfAsync(One));
            Assert.Equal((null, GoodDuel, false), await TalkOfAsync(Two));
        }

        [Fact]
        public async Task A_line_the_opponent_s_record_does_not_take_is_not_said()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            string mine = RecordText(One);
            BeatEveryWriteOf(Two);

            await Assert.ThrowsAsync<InvalidOperationException>(() => SayAsync(One, Later, Id(1).Hex, GoodDuel));

            Assert.Equal(mine, RecordText(One));
            Assert.Equal((null, null, false), await TalkOfAsync(Two));
        }

        [Fact]
        public async Task A_line_can_be_said_while_the_result_is_kept_also_once_the_duel_itself_is_cleaned_away()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            DateTimeOffset cleaned = Noon + 40 * Day;
            await CleanAsync(cleaned);

            Assert.Empty(Cloud.Duels);
            Assert.Equal(Said(GoodDuel), await SayAsync(One, cleaned + Hour, Id(1).Hex, GoodDuel));

            Assert.Equal((null, GoodDuel, false), await TalkOfAsync(Two));
        }

        [Fact]
        public async Task An_opponent_without_a_record_gets_none()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            await Cloud.DeleteRecordAsync(Two);

            Assert.Equal(Said(GoodDuel), await SayAsync(One, Later, Id(1).Hex, GoodDuel));

            Assert.False(Cloud.HasRecord(Two));
        }

        [Fact]
        public async Task A_player_who_deletes_their_data_takes_what_was_said_in_their_duels_with_them()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await SayAsync(One, Later, Id(1).Hex, GoodDuel);
            _ = await SayAsync(Two, Later, Id(1).Hex, Thanks);

            await DeleteDataAsync(Two, Later + Hour);

            Assert.Equal((null, null, false), await TalkOfAsync(One));
            Assert.Equal(Unknown, await SayAsync(One, Later + Day, Id(1).Hex, Thanks));
        }

        /// <summary>Has the next call write the other player's record, which comes first, and beats every write of this player's after it.</summary>
        private void BeatEveryWriteAfterTheFirst(string player)
        {
            Cloud.BeforeNextRecordWrite(() => { });
            BeatEveryWriteOf(player);
        }

        private static string Said(string line) => "{\"state\":\"said\",\"line\":\"" + line + "\"}";

        /// <summary>What the player's newest result tells of what was said, as GetDuels answers it a day after the duel.</summary>
        private async Task<(string? Said, string? Heard, bool IsBlocked)> TalkOfAsync(string player)
        {
            JToken result = JObject.Parse(await GetAsync(player, Noon + Day))["results"]![0]!;
            return ((string?)result["said"], (string?)result["heard"], (bool?)result["blocked"] == true);
        }
    }
}

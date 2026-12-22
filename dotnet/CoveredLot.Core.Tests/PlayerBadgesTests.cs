using System;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// ChooseSign, and the badge the duels take (docs/league-server.md section 2, docs/duel-server.md section 8), on a Cloud
    /// Save kept in memory. A sign stands beside the name in the player's league record, which a first choice draws for a
    /// player with none; another sign takes its place, "none" takes it away, and the same choice again writes nothing. A word
    /// that names no sign fails the call before it reads anything. A choice that another call's write beats is read again and
    /// kept beside what that call wrote, and fails after three. The rating board shows a choice at once, and one that failed
    /// before the board is mended by the same choice again. A duel shows each player's sign as it was when their attempt
    /// opened, and its end does not bring that sign back to the board. A player who never duelled gets no duel record.
    /// </summary>
    public sealed class PlayerBadgesTests : DuelServerTests
    {
        [Fact]
        public async Task A_first_choice_names_the_player_and_keeps_the_sign_beside_the_name_and_the_same_choice_again_writes_nothing()
        {
            await ChooseSignAsync(One, "snail");
            string[] first = Cloud.Calls.ToArray();
            await ChooseSignAsync(One, "snail");

            Assert.Equal(Badges.Of(0, 1, PlayerSign.Snail), BadgeOf(One));
            Assert.Equal(new[] { "read league " + One, "write league " + One, "read record " + One }, first);
            Assert.Equal(new[] { "read league " + One, "read record " + One }, Cloud.Calls.Skip(first.Length));
            Assert.False(Cloud.HasRecord(One));
        }

        [Fact]
        public async Task Another_sign_takes_the_first_one_s_place_and_none_takes_it_away_and_leaves_the_name()
        {
            await ChooseSignAsync(One, "cup");
            await ChooseSignAsync(One, "moon");
            PlayerBadge moon = BadgeOf(One);
            await ChooseSignAsync(One, "none");

            Assert.Equal(Badges.Of(0, 1, PlayerSign.Moon), moon);
            Assert.Equal(Badges.Of(0, 1), BadgeOf(One));
        }

        [Theory]
        [InlineData("dog")]
        [InlineData("Snail")]
        [InlineData("")]
        public async Task A_word_that_names_no_sign_fails_the_call_before_it_reads_anything(string choice)
        {
            await Assert.ThrowsAsync<FormatException>(() => ChooseSignAsync(One, choice));

            Assert.Empty(Cloud.Calls);
        }

        [Fact]
        public async Task A_choice_another_call_beats_to_the_league_record_is_kept_beside_what_that_call_wrote_and_fails_after_three()
        {
            var week = new LeagueGroup(LeaguePeriod.Of(LeagueKind.Weekly, DailyDay.Of(Noon)), 4);
            LeagueRecord joined = LeagueRecord.None.Joining(week, new LeagueName(12, 345));
            Cloud.WriteLeagueRecord(One, LeagueRecord.None.Named(new LeagueName(12, 345)));
            Cloud.BeforeNextLeagueRecordWrite(() => Cloud.WriteLeagueRecord(One, joined));

            await ChooseSignAsync(One, "hat");
            LeagueRecord kept = Cloud.LeagueRecordOf(One);
            for (int write = 1; write <= PlayerBadges.WriteAttempts; write++)
            {
                Cloud.BeforeNextLeagueRecordWrite(() => Cloud.WriteLeagueRecord(One, joined));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => ChooseSignAsync(One, "flag"));

            Assert.Equal(Option.Some(Badges.Of(12, 345, PlayerSign.Hat)), kept.Badge);
            Assert.Equal(new[] { week }, kept.Groups);
            Assert.Equal(Badges.Of(12, 345), BadgeOf(One));
        }

        [Fact]
        public async Task The_rating_board_shows_a_choice_at_once_beside_an_unchanged_rating()
        {
            StandOnTheBoard(One);

            await ChooseSignAsync(One, "heart");
            string answer = await BoardAsync(One, Noon);

            Assert.Equal(new BoardRow(Badges.Of(1, 2, PlayerSign.Heart), 1840, Noon - Hour), Some(Cloud.RecordOf(One).BoardRow));
            Assert.Contains("\"top\":[{\"name\":[1,2],\"sign\":\"heart\",\"rating\":1840,\"place\":1,\"you\":true}]", answer, StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_choice_beaten_to_the_duel_record_is_kept_beside_that_write_and_one_that_failed_there_is_mended_by_the_same_choice()
        {
            StandOnTheBoard(One);
            Cloud.BeforeNextRecordWrite(() => Cloud.ChangeRecord(One, record => record.Blocking(Two)));

            await ChooseSignAsync(One, "wave");
            DuelRecord kept = Cloud.RecordOf(One);
            for (int write = 1; write <= PlayerBadges.WriteAttempts; write++)
            {
                Cloud.BeforeNextRecordWrite(() => Cloud.ChangeRecord(One, record => record));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => ChooseSignAsync(One, "thumb"));
            PlayerBadge chosen = BadgeOf(One);
            Option<PlayerBadge> shown = Cloud.RecordOf(One).Badge;
            await ChooseSignAsync(One, "thumb");

            Assert.Equal((Option.Some(Badges.Of(1, 2, PlayerSign.Wave)), true), (kept.Badge, kept.HasBlocked(Two)));
            Assert.Equal((Badges.Of(1, 2, PlayerSign.Thumb), Option.Some(Badges.Of(1, 2, PlayerSign.Wave))), (chosen, shown));
            Assert.Equal(Option.Some(Badges.Of(1, 2, PlayerSign.Thumb)), Cloud.RecordOf(One).Badge);
        }

        [Fact]
        public async Task A_duel_shows_the_sign_a_player_had_when_their_attempt_opened_and_its_end_leaves_their_later_choice_on_the_board()
        {
            await ChooseSignAsync(One, "cup");
            _ = await WaitWithAWinAsync(One, Noon, Id(1));
            await ChooseSignAsync(One, "moon");
            _ = await StartAsync(Two, Noon + Hour);

            string answer = await SubmitAsync(Two, Noon + 2 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1)));
            string won = await GetAsync(One, Noon + 3 * Hour);

            Assert.Contains("\"opponent\":[0,1],\"opponent-sign\":\"cup\",", answer, StringComparison.Ordinal);
            Assert.Contains("\"opponent\":[2,3],\"rating\":", won, StringComparison.Ordinal);
            Assert.Equal(Option.Some(Badges.Of(0, 1, PlayerSign.Moon)), Cloud.RecordOf(One).Badge);
            Assert.Equal(Option.Some(Badges.Of(2, 3)), Cloud.RecordOf(Two).Badge);
        }

        /// <summary>The player with a name and a settled rating whose last duel ended an hour before noon.</summary>
        private void StandOnTheBoard(string player)
        {
            Cloud.WriteLeagueRecord(player, LeagueRecord.None.Named(new LeagueName(1, 2)));
            Cloud.ChangeRecord(player, _ => Rated(1840, Noon - Hour, 60, Badges.Of(1, 2)));
        }
    }
}

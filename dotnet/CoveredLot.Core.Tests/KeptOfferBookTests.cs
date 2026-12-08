using System.Collections.Generic;
using CoveredLot.Core.Data;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The offer book over a keeper's play data (P12 items 5 and 8): it logs play only once the data has a log, which only a
    /// player who chose to send has, and the answer to whose fault a fail was settles what was logged before it, then logs
    /// self_blame with the survey's rate.
    /// </summary>
    public sealed class KeptOfferBookTests
    {
        [Fact]
        public void The_book_logs_the_play_of_a_player_who_chose_to_send()
        {
            Assert.True(BookOver(Begun(Option.Some<PlayDataConsent>(Sending))).LogsPlay);
        }

        [Fact]
        public void The_book_logs_no_play_of_a_player_who_has_not_chosen_to_send()
        {
            Option<PlayDataConsent>[] notSending =
            {
                Option.None<PlayDataConsent>(),
                Option.Some<PlayDataConsent>(new PlayDataConsent.NotSending(Parsed(NoticeVersion.Parse("greybox-1")), At(-100))),
                Option.Some<PlayDataConsent>(new PlayDataConsent.Withdrawn(At(-100))),
            };

            Assert.All(notSending, consent => Assert.False(BookOver(Begun(consent)).LogsPlay));
        }

        [Fact]
        public void The_fault_told_settles_what_was_logged_before_it_then_logs_self_blame_at_the_survey_s_rate()
        {
            PlayData data = Begun(Option.Some<PlayDataConsent>(Sending));
            var happened = new List<string>();
            var book = new KeptOfferBook(() => data, changed => { happened.Add("kept"); data = changed; }, () => At(7), () => happened.Add("settled"));

            book.FaultTold(SelfBlameAnswer.Unfair, new PerMille(250));

            OutboxBatch batch = (data.Log.TryGet(out PlayLog? log) ? log : throw new XunitException("No log.")).Outbox.Batches[0];
            JsonObject blame = batch.Events[^1];
            Assert.Equal(new[] { "settled", "kept" }, happened);
            Assert.Equal("self_blame", Names(batch)[^1]);
            Assert.Equal(new[] { "\"unfair\"", "250" }, new[] { Field(blame, "answer"), Field(blame, "survey_rate") });
        }

        /// <summary>The play data launched with this consent, its log begun when the consent sends.</summary>
        private static PlayData Begun(Option<PlayDataConsent> consent) =>
            PlayData.Launched(Option.None<PlayCounters>(), consent, At(0)).Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(0));

        private static KeptOfferBook BookOver(PlayData data) => new(() => data, _ => { }, () => At(7), () => { });
    }
}

using System;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The play data of a player who shares how they play (Q112): logged from their yes on, under an id made for that choice,
    /// without the attempts' records; ended by their no; and begun anew, under another id, if they share again.
    /// </summary>
    public sealed class PlayDataSharingTests
    {
        private static readonly TesterId Player = Parsed(TesterId.Parse("5a1f0c9e-0000-4000-8000-000000000001"));
        private static readonly TesterId PlayerAgain = Parsed(TesterId.Parse("5a1f0c9e-0000-4000-8000-000000000002"));
        private static readonly NoticeVersion Notice = Parsed(NoticeVersion.Parse("share-1"));

        [Fact]
        public void The_log_begins_with_the_yes_under_the_id_of_that_choice()
        {
            PlayData asked = PlayData.Launched(Option.None<PlayCounters>(), Option.None<PlayDataConsent>(), At(0));

            PlayData sharing = asked.Answered(new PlayDataConsent.Sharing(Player, Notice, At(5)));
            PlayData begun = sharing.Begun(Build, Player, Outbox.Empty, AttemptCounts.None, At(5));

            Assert.False(asked.IsCollected);
            Assert.False(asked.SharedAs.HasValue);
            Assert.True(sharing.IsCollected);
            Assert.True(sharing.AwaitsLog);
            Assert.False(begun.AwaitsLog);
            Assert.Equal(Option.Some(Player), begun.SharedAs);
            Assert.Equal(Player, Log(begun).Header.Tester);
            Assert.Equal(Notice, Log(begun).Header.Notice);
            Assert.Equal(At(5), Log(begun).Header.ConsentGivenAt);
            Assert.Equal(new[] { "session_start" }, Names(Log(begun).Outbox.Batches.Single()));
        }

        [Fact]
        public void An_attempt_is_logged_as_a_testers_but_without_its_record()
        {
            var session = new GameSession(ShippedCatalogue.Listed()[0].Entry, new ManualClock(0), ended: _ => { });
            PlayData testers = PlayData.Launched(Option.None<PlayCounters>(), Option.Some<PlayDataConsent>(Sending), At(0)).Begun(Build, Tester, Outbox.Empty, AttemptCounts.None, At(0));

            OutboxBatch shared = Played(Sharing(), session);
            OutboxBatch sent = Played(testers, session);

            Assert.Equal(Names(sent), Names(shared));
            Assert.Single(sent.Records);
            Assert.Empty(shared.Records);
            Assert.Equal(0, shared.DroppedRecords);
        }

        [Fact]
        public void A_no_ends_the_log_and_a_later_yes_begins_another_under_another_id()
        {
            PlayData sharing = Sharing();

            PlayData stopped = sharing.Answered(new PlayDataConsent.NotSending(Notice, At(9)));
            PlayData again = stopped.Answered(new PlayDataConsent.Sharing(PlayerAgain, Notice, At(20)));
            PlayData begun = again.Begun(Build, PlayerAgain, Log(sharing).Outbox, AttemptCounts.None, At(20));

            Assert.False(stopped.Log.HasValue);
            Assert.False(stopped.IsCollected);
            Assert.False(stopped.AwaitsLog);
            Assert.False(stopped.IsWithdrawn);
            Assert.Equal(Option.Some(PlayerAgain), begun.SharedAs);
            Assert.All(Log(begun).Outbox.Batches, batch => Assert.Equal(PlayerAgain, batch.Header.Tester));
            Assert.Equal(new[] { "session_start" }, Names(Log(begun).Outbox.Batches.Single()));
        }

        [Fact]
        public void Who_shares_already_goes_on_under_their_id()
        {
            PlayData sharing = Sharing();

            Assert.Same(sharing, sharing.Answered(new PlayDataConsent.Sharing(PlayerAgain, Notice, At(9))));
        }

        [Fact]
        public void A_later_launch_goes_on_with_the_players_own_outbox()
        {
            PlayData before = Sharing();

            PlayData launched = PlayData.Launched(Option.Some(before.Counters.Backgrounded(At(60))), before.Consent, At(90))
                .Begun(Build, Player, Log(before).Outbox, Log(before).Attempts, At(90));

            Assert.Same(Log(before).Outbox, Log(launched).Outbox);
        }

        [Fact]
        public void A_testers_withdrawal_stays_final()
        {
            PlayData withdrawn = Sharing().Answered(new PlayDataConsent.Withdrawn(At(9)));

            Assert.Same(withdrawn, withdrawn.Answered(new PlayDataConsent.Sharing(PlayerAgain, Notice, At(20))));
        }

        [Fact]
        public void Whoever_shares_has_an_id_and_was_told_what_it_means()
        {
            Assert.Throws<ArgumentException>(() => new PlayDataConsent.Sharing(default, Notice, At(0)));
            Assert.Throws<ArgumentException>(() => new PlayDataConsent.Sharing(Player, default, At(0)));
        }

        private static PlayData Sharing() =>
            PlayData.Launched(Option.None<PlayCounters>(), Option.Some<PlayDataConsent>(new PlayDataConsent.Sharing(Player, Notice, At(0))), At(0))
                .Begun(Build, Player, Outbox.Empty, AttemptCounts.None, At(0));

        private static OutboxBatch Played(PlayData data, GameSession session) =>
            Log(data.AttemptStarted(session.Entry, At(1)).AttemptEnded(session, EndedBy.Quit, At(2))).Outbox.Batches.Single();

        private static PlayLog Log(PlayData data) => data.Log.TryGet(out PlayLog? log) ? log : throw new XunitException("No log.");
    }
}

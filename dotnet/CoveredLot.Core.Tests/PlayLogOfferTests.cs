using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The fail offer in the play data (P12 item 5, shared §5): a fail screen counts toward the game session and logs
    /// offer_shown for each paid option, its answer offer_result for each; test gold changes log gold_change, a rewarded ad
    /// ad_rewarded with its caps, this ad counted, and an ad between two levels interstitial_shown (P15 item 7); a session's
    /// end adds up the gold its batch moved; an attempt's end
    /// tells its test gold and whether it took the spare; and the answer to whose fault a fail was logs self_blame with the
    /// survey's rate (P12 item 8).
    /// </summary>
    public sealed class PlayLogOfferTests
    {
        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(4));

        private static readonly RewardedAdCapState AdsOpen = new(FirstGame.Completed, new AdCount(0), new AdCount(0), new AdCount(0));

        /// <summary>The prices where the store sells no gold.</summary>
        private static readonly OfferPrices NotSold = new(_ => new RealMoneyLabel.GoldNotSold());

        [Fact]
        public void A_fail_screen_counts_toward_the_session_and_logs_each_option_shown_with_its_test_gold_price()
        {
            PlayData data = Begun();

            PlayData shown = data.FailScreenShown(Screen(), NotSold, new Gold(200), At(5));
            JsonObject[] offers = Events(shown).Skip(1).ToArray();

            Assert.Equal(new OfferCount(1), shown.Counters.FailScreensThisSession);
            Assert.Equal(new[] { "offer_shown", "offer_shown", "offer_shown" }, offers.Select(Name));
            Assert.Equal(new[] { "\"spare_slot\"", "\"rewind\"", "\"ad_spare\"" }, offers.Select(offer => Field(offer, "offer_type")));
            Assert.Equal(new[] { "150", "50" }, offers.Take(2).Select(offer => Field(offer, "price")));
            Assert.Equal("\"gold_not_sold\"", Field(offers[0], "real_money_label"));
            Assert.Null(offers[2].Find("price"));
            Assert.All(offers, offer => Assert.Equal("200", Field(offer, "gold_balance")));
            Assert.All(offers, offer => Assert.Equal("1", Field(offer, "offers_shown_this_session")));
        }

        [Fact]
        public void Where_gold_is_sold_an_offer_and_its_answer_say_what_each_price_is_in_money()
        {
            var sold = new OfferPrices(ShopSamples.Prices.InMoney);

            PlayData shown = Begun().FailScreenShown(Screen(), sold, new Gold(200), At(5));
            PlayData answered = shown.FailScreenAnswered(Screen(), sold, new Gold(200), new OfferCount(1), OfferAnswer.Declined, At(9));
            JsonObject[] offers = Events(answered).Skip(1).ToArray();

            Assert.Equal(6, offers.Length);
            Assert.All(new[] { offers[0], offers[3] }, spare => Assert.Equal("\"USD 50\"", Field(spare, "real_money_label")));
            Assert.All(new[] { offers[1], offers[4] }, rewind => Assert.Equal("\"USD 17\"", Field(rewind, "real_money_label")));
            Assert.All(new[] { offers[2], offers[5] }, ad => Assert.Null(ad.Find("real_money_label")));
        }

        [Fact]
        public void An_answered_screen_logs_each_option_s_result_the_rewind_taken_with_its_length()
        {
            PlayData shown = Begun().FailScreenShown(Screen(), NotSold, new Gold(200), At(5));

            PlayData answered = shown.FailScreenAnswered(Screen(), NotSold, new Gold(200), new OfferCount(1), OfferAnswer.Rewind(PaidOption.RewindForGold, new MoveCount(2)), At(9));
            JsonObject[] results = Events(answered).Skip(4).ToArray();

            Assert.Equal(new[] { "offer_result", "offer_result", "offer_result" }, results.Select(Name));
            Assert.Equal(new[] { "false", "true", "false" }, results.Select(result => Field(result, "accepted")));
            Assert.Equal("2", Field(results[1], "rewind_moves"));
            Assert.Null(results[0].Find("rewind_moves"));
            Assert.All(results, result => Assert.Equal("1", Field(result, "offers_shown_this_session")));
        }

        [Fact]
        public void A_screen_answered_after_its_game_session_ended_keeps_the_screens_it_was_shown_with()
        {
            PlayData shown = Begun().FailScreenShown(Screen(), NotSold, new Gold(200), At(5));
            PlayData later = shown.Backgrounded(At(10)).Foregrounded(At(10 + 3_600));

            PlayData answered = later.FailScreenAnswered(Screen(), NotSold, new Gold(200), shown.Counters.FailScreensThisSession, OfferAnswer.Declined, At(3_700));
            JsonObject result = Log(answered).Outbox.Batches[^1].Events[^1];

            Assert.Equal(new OfferCount(0), later.Counters.FailScreensThisSession);
            Assert.Equal("offer_result", Name(result));
            Assert.Equal("1", Field(result, "offers_shown_this_session"));
        }

        [Theory]
        [InlineData(AdGrant.Spare, 1, "\"spare\"")]
        [InlineData(AdGrant.Life, 0, "\"life\"")]
        public void A_rewarded_ad_counts_toward_the_session_and_the_day_and_logs_its_grant_and_caps(AdGrant grant, int thisAttempt, string word)
        {
            PlayData watched = Begun().AdWatched(grant, FirstGame.Completed, new AdCount(thisAttempt), At(7));
            JsonObject ad = Events(watched)[1];

            Assert.Equal(new AdCount(1), watched.Counters.RewardedAdsThisSession);
            Assert.Equal("ad_rewarded", Name(ad));
            Assert.Equal(word, Field(ad, "grant"));
            Assert.Equal(thisAttempt.ToString(CultureInfo.InvariantCulture), Field(ad, "ads_this_attempt"));
            Assert.Equal(new[] { "1", "1" }, new[] { Field(ad, "ads_this_session"), Field(ad, "ads_this_utc_day") });
        }

        [Fact]
        public void An_ad_between_two_levels_logs_the_level_and_how_often_such_ads_come_and_leaves_the_counts()
        {
            var caps = new InterstitialCapState(
                SinceAccountCreated: Option.None<Duration>(), SinceFirstLaunch: Duration.FromDays(9),
                LastInterstitial: Option.Some(new SinceLastInterstitial(new Duration(301), new WonLevelCount(4))),
                SinceLastPurchase: Option.None<Duration>(), SinceLastRewardedAd: Option.None<Duration>(),
                InterstitialsThisUtcDay: new InterstitialCount(1), RewardedAdsThisUtcDay: new AdCount(2));
            PlayData before = Begun();

            PlayData shown = before.AdShownAfter(Parsed(LevelId.Parse("campaign-jam-0021")), caps, At(7));

            JsonObject told = NewestBatch(shown).Events[1];
            Assert.Equal(
                new[] { "\"interstitial_shown\"", "\"campaign\"", "\"campaign-jam-0021\"", "2", "2", "301", "4" },
                new[] { "event", "mode", "level_id", "interstitials_this_utc_day", "rewarded_ads_this_utc_day", "seconds_since_last", "won_levels_since_last" }
                    .Select(field => Field(told, field)));
            Assert.Same(before.Counters, shown.Counters);
        }

        [Fact]
        public void The_answer_to_whose_fault_a_fail_was_logs_self_blame_with_the_survey_s_rate()
        {
            PlayData told = Begun().FaultTold(SelfBlameAnswer.DidntKnow, new PerMille(1000), At(7));
            JsonObject blame = Assert.Single(Events(told).Skip(1));

            Assert.Equal("self_blame", Name(blame));
            Assert.Equal(new[] { "\"didnt_know\"", "1000" }, new[] { Field(blame, "answer"), Field(blame, "survey_rate") });
        }

        [Fact]
        public void A_session_s_end_adds_up_the_gold_its_batch_earned_and_spent()
        {
            PlayLog log = Log(Begun())
                .GoldChanged(GoldSource.Win, new Gold(25), new Gold(25), At(10))
                .GoldChanged(GoldSource.Win, new Gold(35), new Gold(60), At(20))
                .GoldChanged(GoldSource.Rewind, new Gold(50), new Gold(10), At(30));

            PlayLog next = log.InSession(new GameSessionNumber(2), Option.Some(new SessionEnd(new GameSessionNumber(1), At(40))), At(5_000));
            JsonObject end = next.Outbox.Batches[0].Events[^1];

            Assert.Equal("-50", Field(next.Outbox.Batches[0].Events[3], "amount"));
            Assert.Equal("session_end", Name(end));
            Assert.Equal(new[] { "60", "50" }, new[] { Field(end, "gold_earned"), Field(end, "gold_spent") });
        }

        [Fact]
        public void An_attempt_s_end_tells_its_test_gold_and_whether_it_took_the_spare()
        {
            ListedLevel plain = ShippedCatalogue.Listed().First(level => !level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            var won = new GameSession(plain.Entry, new ManualClock(0), ended: _ => { });
            foreach (Exit exit in ParPathOf(plain.Entry))
            {
                _ = won.Tap(exit.Piece);
            }

            var spared = new GameSession(plain.Entry, new ManualClock(0), ended: _ => { });
            LosingOrders.Play(spared, LosingOrders.For(plain.Entry));
            Assert.True(spared.TakeSpare());
            for (int pass = 0; pass < 100 && spared.Outcome is Outcome.InPlay; pass++)
            {
                foreach (Vehicle vehicle in plain.Entry.Level.Vehicles)
                {
                    _ = spared.Outcome is Outcome.InPlay ? spared.Tap(vehicle.Id) : spared.LastTap;
                }
            }

            JsonObject wonEnd = Events(Log(Begun()).AttemptWon(new WonAttempt(won, new Gold(20)), At(30)))[1];
            JsonObject sparedEnd = Events(Log(Begun()).AttemptWon(new WonAttempt(spared, new Gold(5)), At(30)))[1];

            Assert.Equal("20", Field(wonEnd, "gold_earned"));
            Assert.Equal("false", Field(wonEnd, "spare_used"));
            Assert.Equal("5", Field(sparedEnd, "gold_earned"));
            Assert.Equal("true", Field(sparedEnd, "spare_used"));
        }

        private static ReadOnlyArray<Exit> ParPathOf(CatalogueEntry entry) =>
            Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, new NodeBudget(500_000))).Path;

        private static FailChoices.Screen Screen() =>
            Assert.IsType<FailChoices.Screen>(FailChoices.For(Option.Some(new LevelNumber(12)), NearMissAndRewind, 2, spareUsed: false, new OfferCount(0), AdsOpen, adIsLoaded: true));

        private static PlayLog Log(PlayData data) => data.Log.TryGet(out PlayLog? log) ? log : throw new XunitException("No log.");

        private static JsonObject[] Events(PlayData data) => Log(data).Outbox.Batches[0].Events.ToArray();

        private static JsonObject[] Events(PlayLog log) => log.Outbox.Batches[0].Events.ToArray();

        private static string Name(JsonObject analyticsEvent) => Field(analyticsEvent, AnalyticsEvent.NameMember).Trim('"');
    }
}

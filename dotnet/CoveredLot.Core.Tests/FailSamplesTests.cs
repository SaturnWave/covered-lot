using System;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of a fail's card show what the approved drawing shows (docs/design-q198/pick/fail.html): which
    /// rescues it has, which of them the player's gold pays for, and why they stand there.
    /// </summary>
    public sealed class FailSamplesTests
    {
        [Theory]
        [InlineData(FailSample.EveryRescue, "OneMoreBay Rewind WatchAnAd, 230 GOLD: One more bay or a rewind can still win.")]
        [InlineData(FailSample.TooLittleGold, "(OneMoreBay) (Rewind) WatchAnAd, 40 GOLD: One more bay or a rewind can still win.")]
        [InlineData(FailSample.RewindAlone, "Rewind WatchAnAd, 230 GOLD: A rewind of up to 2 moves can still win.")]
        [InlineData(FailSample.EarnedRewind, "Rewind: A rewind of up to 2 moves can still win.")]
        [InlineData(FailSample.FreeBay, "OneMoreBay: One more bay can still win.")]
        public void The_card_offers_what_the_design_s_does(FailSample sample, string says) => Assert.Equal(says, Summary(CardOf(Lost(sample))));

        [Fact]
        public void The_level_is_still_in_play_before_the_last_move_and_lost_after_it()
        {
            Assert.All(Enum.GetValues<FailSample>(), sample =>
            {
                Navigator navigator = SamplePlayers.BeforeAFail(sample);
                PieceId last = FailSamples.PlayUpToTheLastMove(sample, navigator);
                GameSession session = InPlay(navigator);
                Outcome before = session.Outcome;

                _ = session.Tap(last);

                Assert.IsType<Outcome.InPlay>(before);
                Assert.IsType<Outcome.Failed>(session.Outcome);
            });
        }

        [Fact]
        public void The_prices_say_what_the_gold_is_worth()
        {
            RescuePicture bay = CardOf(Lost(FailSample.EveryRescue)).Rescues[0];

            var terms = Assert.IsType<RescueTerms.ForGold>(Assert.IsType<RescuePicture.OneMoreBay>(bay).Terms);
            Assert.Equal(("150 GOLD", Option.Some("WORTH $0.50")), (terms.Price, terms.Worth));
        }

        /// <summary>The sample's fail with its card shown, and where an ad brings the rewind, with that ad played.</summary>
        private static Navigator Lost(FailSample sample)
        {
            Navigator navigator = SamplePlayers.BeforeAFail(sample);
            PieceId last = FailSamples.PlayUpToTheLastMove(sample, navigator);
            _ = InPlay(navigator).Tap(last);
            navigator.FailCardShown();
            if (sample == FailSample.EarnedRewind)
            {
                _ = navigator.WatchTheAdToItsReward();
            }

            return navigator;
        }

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        private static FailCardPicture CardOf(Navigator navigator) =>
            FailCardPicture.Of(navigator).TryGet(out FailCardPicture? card) ? card : throw new XunitException("No fail shows its card.");

        /// <summary>"(OneMoreBay) (Rewind) WatchAnAd, 40 GOLD: …", what the player cannot take in brackets.</summary>
        private static string Summary(FailCardPicture card) =>
            string.Join(" ", card.Rescues.Select(rescue => rescue.CanTake ? rescue.GetType().Name : "(" + rescue.GetType().Name + ")"))
            + (card.Gold.TryGet(out string? gold) ? ", " + gold + " GOLD" : string.Empty) + ": " + card.Why.Or("nothing");
    }
}

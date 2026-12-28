using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What Android's Back does on a slip (SlipPicture.WayBack): what the slip's plate that changes nothing does. It goes on
    /// with a try, keeps an opponent, pays a store nothing and puts any other slip away. It never gives a try up, leaves one,
    /// blocks somebody or asks a server once more.
    /// </summary>
    public sealed class SlipPictureTests
    {
        [Fact]
        public void Back_over_a_try_goes_on_with_it() =>
            Assert.All(Enum.GetValues<LeavingTheTry>(), leaving => Assert.Equal(SlipAct.KeepPlaying, SlipPicture.Of(leaving).WayBack));

        [Fact]
        public void Back_over_the_test_store_s_window_buys_nothing() =>
            Assert.All(Enum.GetValues<StoreProduct>(), product => Assert.Equal(SlipAct.Back, SlipPicture.OfTheTestStore(product).WayBack));

        [Theory]
        [InlineData(TestAd.BetweenLevels, "A test build has no real ads.")]
        [InlineData(TestAd.BeforeItsReward, "Its reward comes after 5 seconds.")]
        [InlineData(TestAd.RewardDue, "The reward is yours.")]
        public void The_test_ad_says_that_one_would_play_and_closes_by_its_plate_or_by_Back(TestAd ad, string line)
        {
            SlipPicture slip = SlipPicture.Of(ad);

            Assert.Equal(("TEST AD/An ad would+play here./" + line, "Back Main CLOSE"), (DuelWords.Of(slip), DuelWords.PlatesOf(slip)));
            Assert.Empty(PictureStrings.Of(slip).SelectMany(text => CopyRules.BrokenBy(text)));
            Assert.Equal(SlipAct.Back, slip.WayBack);
        }

        [Fact]
        public void Back_over_a_page_s_slip_does_what_its_plate_that_changes_nothing_does()
        {
            var slips = new List<string>();
            foreach (DuelSample sample in Enum.GetValues<DuelSample>())
            {
                Navigator player = SamplePlayers.With(DailySample.Solved, sample);
                DuelSamples.Open(sample, player);
                slips.AddRange(SlipOver(player.Screen).Select(slip => sample + " " + slip.WayBack));
            }

            foreach (ShopSample sample in Enum.GetValues<ShopSample>())
            {
                Navigator player = SamplePlayers.InTheShop(sample);
                ShopSamples.Open(sample, player);
                slips.AddRange(SlipOver(player.Screen).Select(slip => sample + " " + slip.WayBack));
            }

            Assert.Equal(
                new[]
                {
                    "Full Back",
                    "NoLot Back",
                    "Offline Back",
                    "Blocking KeepOpponent",
                    "ReplayOffline Back",
                    "ReplayGone Back",
                    "BoardOffline Back",
                    "Restored Back",
                    "NothingMissing Back",
                    "StoreSilent Back",
                    "PaidLater Back",
                },
                slips);
        }

        /// <summary>The slip over a page of the duels or the shop; nothing where none lies over it.</summary>
        private static IEnumerable<SlipPicture> SlipOver(AppScreen screen)
        {
            Option<SlipPicture> slip = screen switch
            {
                AppScreen.Duels page => DuelsPicture.Of(page).Slip,
                AppScreen.FriendDuel page => FriendDuelPicture.Of(page).Slip,
                AppScreen.TypingCode page => TypingCodePicture.Of(page).Slip,
                AppScreen.DuelEnded page => DuelEndedPicture.Of(page).Slip,
                AppScreen.RatingBoard page => RatingBoardPicture.Of(page).Slip,
                AppScreen.Replay page => ReplayPicture.Of(page).Slip,
                AppScreen.Shop page => ShopPicture.Of(page).Slip,
                AppScreen.CodeToSend or AppScreen.SkinInShop or AppScreen.GroundInShop => Option.None<SlipPicture>(),
                _ => throw new XunitException("No page of the duels or the shop shows, but " + screen.GetType().Name + "."),
            };

            return slip.TryGet(out SlipPicture? shown) ? new[] { shown } : Array.Empty<SlipPicture>();
        }
    }
}

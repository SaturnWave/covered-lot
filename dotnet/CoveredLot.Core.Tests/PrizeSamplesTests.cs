using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of the Daily Lot's prizes show what the picked design's cards show
    /// (docs/design-q198/pick/reward.html): the same words, days and piles of coins for each of the four grounds.
    /// </summary>
    public sealed class PrizeSamplesTests
    {
        [Theory]
        [InlineData(PrizeSample.Week, LotSkin.Cobble, "DAILY LOT, 7 DAYS SOLVED, COBBLE, +100 GOLD, It is yours for good., USE IT, KEEP CONCRETE")]
        [InlineData(PrizeSample.Month, LotSkin.Timber, "DAILY LOT, 30 DAYS SOLVED, TIMBER, +300 GOLD, It is yours for good., USE IT, KEEP CONCRETE")]
        [InlineData(PrizeSample.Hundred, LotSkin.Marble, "DAILY LOT, 100 DAYS SOLVED, MARBLE, +1,000 GOLD, It is yours for good., USE IT, KEEP TIMBER")]
        [InlineData(PrizeSample.Year, LotSkin.Brass, "DAILY LOT, 365 DAYS SOLVED, BRASS, +3,650 GOLD, It is yours for good., USE IT, KEEP MARBLE")]
        public void The_card_says_what_the_design_s_says(PrizeSample sample, LotSkin ground, string says)
        {
            PrizePicture card = CardOf(sample);

            Assert.Equal(says, string.Join(", ", card.Head, card.Total + " " + string.Join(" ", card.TotalWords), card.Name, card.Gold, card.Theirs, card.Use, card.Keep));
            Assert.Equal((ground, card.Total), (card.Skin, DuelWords.Number(card.Days)));
            Assert.Equal("DAYS SOLVED", card.TotalWordsInOneLine);
        }

        [Theory]
        [InlineData(PrizeSample.Week, "4", "4")]
        [InlineData(PrizeSample.Month, "6 4", "6 4")]
        [InlineData(PrizeSample.Hundred, "8 6 4", "9 7 5")]
        [InlineData(PrizeSample.Year, "10 8 6", "13 11 8 6")]
        public void A_larger_prize_has_more_coins_beside_its_tag(PrizeSample sample, string stacks, string onAWideWindow)
        {
            PrizePicture card = CardOf(sample);

            Assert.All(Enum.GetValues<TicketForm>(), form =>
                Assert.Equal(form == TicketForm.Wide ? onAWideWindow : stacks, string.Join(" ", card.StacksOn(form).Select(DuelWords.Number))));
        }

        [Fact]
        public void Every_string_of_the_cards_keeps_the_copy_rules()
        {
            IReadOnlyList<string> strings = PictureStrings.Of(Enum.GetValues<PrizeSample>().Select(sample => (object)CardOf(sample)).ToArray());

            Assert.True(strings.Count > 30, "The walk found only " + DuelWords.Number(strings.Count) + " strings.");
            Assert.Empty(strings.Distinct().SelectMany(text => CopyRules.BrokenBy(text).Select(rule => "'" + text + "' " + rule)));
        }

        private static PrizePicture CardOf(PrizeSample sample)
        {
            Navigator player = SamplePlayers.WithAPrize(sample);
            player.ShowDaily();
            return PrizePicture.Of(Assert.IsType<AppScreen.DailyPrize>(player.Screen));
        }
    }
}

using System;
using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The products' names at the phone's store (StoreProducts), pinned: a name once used there belongs to its product for
    /// ever. Google Play takes small letters, figures, dots and underscores, a letter or a figure first.
    /// </summary>
    public sealed class StoreProductsTests
    {
        [Theory]
        [InlineData(StoreProduct.StarterPack, "starter_pack", true)]
        [InlineData(StoreProduct.SmallGold, "gold_small", false)]
        [InlineData(StoreProduct.MediumGold, "gold_medium", false)]
        [InlineData(StoreProduct.LargeGold, "gold_large", false)]
        [InlineData(StoreProduct.HugeGold, "gold_huge", false)]
        [InlineData(StoreProduct.RemoveAds, "remove_ads", true)]
        public void Each_product_has_its_name_at_the_store_and_the_two_that_bring_more_than_gold_last(StoreProduct product, string name, bool lasts)
        {
            Assert.Equal(name, StoreProducts.NameOf(product));
            Assert.Equal(Option.Some(product), StoreProducts.Named(name));
            Assert.Equal(lasts, StoreProducts.Lasting.Contains(product));
            Assert.Matches("^[a-z0-9][a-z0-9._]*$", name);
        }

        [Fact]
        public void Every_product_is_among_them_once_and_no_other_name_is_known()
        {
            Assert.Equal(Enum.GetValues<StoreProduct>(), StoreProducts.All);
            Assert.All(new[] { string.Empty, "gold", "Gold_Small", "gold_small " }, name => Assert.False(StoreProducts.Named(name).HasValue));
        }
    }
}

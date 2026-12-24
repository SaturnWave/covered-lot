using System.Collections.Generic;
using CoveredLot.Core.Development;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The ads between levels of a development build (TestAds): one is always loaded; it covers the game from the moment it is
    /// asked for until the player closes it; and the game hears of the close once, when nothing covers it any more.
    /// </summary>
    public sealed class TestAdsTests
    {
        private readonly TestAds _ads = new();
        private readonly List<string> _told = new();

        public TestAdsTests() => _ads.Changed = () => Tell("changed");

        [Fact]
        public void One_is_loaded_and_none_shows_at_first()
        {
            Assert.True(_ads.IsLoaded);
            Assert.False(_ads.IsShowing);
        }

        [Fact]
        public void It_covers_the_game_at_once_and_until_it_is_closed()
        {
            Show();
            _ads.Close();

            Assert.Equal(new[] { "opened while showing", "changed while showing", "changed", "closed" }, _told);
        }

        [Fact]
        public void A_close_with_none_in_view_tells_nothing()
        {
            _ads.Close();
            Show();
            _ads.Close();
            _told.Clear();

            _ads.Close();

            Assert.Empty(_told);
        }

        [Fact]
        public void The_next_one_shows_as_the_first_did()
        {
            Show();
            _ads.Close();
            _told.Clear();

            Show();

            Assert.True(_ads.IsShowing);
            Assert.Equal(new[] { "opened while showing", "changed while showing" }, _told);
        }

        private void Show() => _ads.Show(opened: () => Tell("opened"), closed: () => Tell("closed"));

        private void Tell(string what) => _told.Add(_ads.IsShowing ? what + " while showing" : what);
    }
}

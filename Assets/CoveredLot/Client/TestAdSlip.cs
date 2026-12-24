using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Development;
using CoveredLot.Core.Pictures;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>A development build's ad between two levels, on a slip over every screen, where an ad network's would cover the game (<see cref="TestAds"/>).</summary>
    internal sealed class TestAdSlip
    {
        private readonly TestAds _ads;

        public TestAdSlip(TestAds ads, Ink ink)
        {
            _ads = ads;
            View = new SlipView(ink, _ => ads.Close());
            ads.Changed = Show;
        }

        public SlipView View { get; }

        private void Show() => View.Show(_ads.IsShowing ? Option.Some(SlipPicture.OfTheTestAd) : Option.None<SlipPicture>());
    }
}

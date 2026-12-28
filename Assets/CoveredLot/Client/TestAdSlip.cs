using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Development;
using CoveredLot.Core.Pictures;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The test ads on a slip over every screen, where an ad network's would cover the game (<see cref="TestAds"/>). One that the
    /// player chose has its reward once it has shown for its seconds.
    /// </summary>
    internal sealed class TestAdSlip
    {
        private readonly TestAds _ads;
        private readonly MotionClock _clock;

        /// <summary>How many chosen ads have shown, by which a wait knows whether its own still does.</summary>
        private int _chosen;

        /// <param name="ads">The ads to show.</param>
        /// <param name="ink">The colours of the screens.</param>
        /// <param name="clock">The clock by which a chosen ad's seconds pass.</param>
        public TestAdSlip(TestAds ads, Ink ink, MotionClock clock)
        {
            _ads = ads;
            _clock = clock;
            View = new SlipView(ink, _ => ads.Close());
            ads.Changed = Show;
        }

        public SlipView View { get; }

        private void Show()
        {
            if (!_ads.Showing.TryGet(out TestAd ad))
            {
                View.Show(Option.None<SlipPicture>());
                return;
            }

            View.Show(Option.Some(SlipPicture.Of(ad)));
            if (ad == TestAd.BeforeItsReward)
            {
                _chosen++;
                _clock.Start(WaitForTheReward(_chosen));
            }
        }

        private IEnumerator<Cue> WaitForTheReward(int ad)
        {
            yield return _clock.WaitOnTheDevice(TestAds.SecondsToTheReward * 1000f);
            if (ad == _chosen)
            {
                _ads.RewardIsDue();
            }
        }
    }
}

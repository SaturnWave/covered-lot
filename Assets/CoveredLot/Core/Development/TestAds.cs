using System;
using CoveredLot.Core.Ads;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The ads between levels of a development build and of the trial's (U32) until the game has an ad network's (P15 item 5).
    /// One is always loaded, and in its place the game's screens say that an ad would play (<see cref="IsShowing"/>) until the
    /// player closes it. A release build never makes one.
    /// </summary>
    public sealed class TestAds : IAdsBetweenLevels
    {
        private Action _closed = () => { };

        /// <summary>What to do when an ad shows, or is closed. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        public bool IsLoaded => true;

        /// <summary>Whether an ad covers the game.</summary>
        public bool IsShowing { get; private set; }

        public void Show(Action opened, Action closed)
        {
            _closed = closed;
            IsShowing = true;
            opened();
            Changed();
        }

        /// <summary>The player closes the ad. While none shows this changes nothing.</summary>
        public void Close()
        {
            if (!IsShowing)
            {
                return;
            }

            IsShowing = false;
            Changed();
            _closed();
        }
    }
}

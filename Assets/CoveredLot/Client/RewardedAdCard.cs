using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The simulated rewarded ad of the test builds, which have no ads SDK: a card that says so and counts its seconds down.
    /// Whoever shows it takes it away once it has counted.
    /// </summary>
    internal sealed class RewardedAdCard : PlateButton
    {
        private const int Seconds = 5;

        private readonly Label _countdown = Classed.Label(StyleNames.AdCountdown, PickingMode.Ignore);

        public RewardedAdCard()
            : base(chamfer: 12, depth: 0, null)
        {
            SetTone(PlateTone.Panel);
            AddToClassList(StyleNames.Card);
            AddToClassList(StyleNames.FailCard);
            AddToClassList(StyleNames.AdCard);
            Face.Add(Sentence(StyleNames.CardTitle, Copy.AdHeading));
            Face.Add(Sentence(StyleNames.CardLine, Copy.AdLine));
            Face.Add(_countdown);
        }

        /// <summary>Counts the ad's seconds down on this clock.</summary>
        public IEnumerator<Cue> CountDown(MotionClock clock)
        {
            for (int seconds = Seconds; seconds > 0; seconds--)
            {
                _countdown.text = Copy.AdCountdown(seconds);
                yield return clock.WaitOnTheDevice(1000f);
            }
        }

        private static Paragraph Sentence(string className, string text)
        {
            var sentence = new Paragraph(text);
            sentence.AddToClassList(className);
            return sentence;
        }
    }
}

using System.Security.Cryptography;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;

namespace CoveredLot.Client
{
    /// <summary>
    /// A release build's start in Play's closed test (Q200). No invitation hands out tester codes, and this build sends
    /// nothing anywhere (its sink is <see cref="PhoneFolderSink"/>), so a new install passes the first launch's code screen
    /// with a tester code the game makes itself, whose first place picks form A or B at random, and passes the consent
    /// screen with "Play without sending". Its screens (<see cref="ScreenHost"/>'s closed-test screens) show no code,
    /// no consent and no Test data, and put the privacy notice's plate under the settings; its fail screens offer no
    /// rewarded ad (<see cref="CoveredLot.Core.Session.RewardedAds"/>). An install that already has a save or an
    /// answer keeps them. A development build keeps both screens, as the tests and the bots have them.
    /// </summary>
    internal static class ClosedTestStart
    {
        /// <summary>
        /// On the code screen, keeps a tester code the game made as the install's save; then, if no answer to the consent
        /// is kept, answers "Play without sending".
        /// </summary>
        public static void Settle(Navigator navigator, PlayDataKeeper playData)
        {
            if (navigator.Screen is AppScreen.FirstLaunch)
            {
                navigator.EnterCode(NewCode().Text);
            }

            if (!playData.Consent.HasValue)
            {
                playData.PlayWithoutSending();
            }
        }

        /// <summary>
        /// A code drawn anew while it is the owner's, which the code screen reads before a tester's, so that no install of
        /// the closed test gets the owner's mode.
        /// </summary>
        private static TesterCode NewCode()
        {
            TesterCode code;
            do
            {
                code = Drawn();
            }
            while (OwnerCode.Shipped.Matches(code.Text));

            return code;
        }

        /// <summary>
        /// A code of five places drawn by the system's cryptographic generator, which needs no seed: design section 10.4
        /// keeps System.Random and UnityEngine.Random out of every assembly of the game.
        /// </summary>
        private static TesterCode Drawn()
        {
            var places = new int[TesterCode.Length - 1];
            for (int index = 0; index < places.Length; index++)
            {
                places[index] = RandomNumberGenerator.GetInt32(TesterCode.Alphabet.Length);
            }

            return TesterCode.Made(places);
        }
    }
}

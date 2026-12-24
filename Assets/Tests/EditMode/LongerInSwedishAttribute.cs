using System;
using System.Collections;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine.TestTools;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Has the game speak the made-up longer language (<see cref="LongerWords"/>) while the test it marks runs under sv-SE, and
    /// English under tr-TR: a test that a page's print lies whole in every window so sees it both ways, as drawn and as a
    /// translation may print it, and no run is longer for it. Such a test names no word of the page; where it presses a plate
    /// by its words, it asks <see cref="Spoken"/> for them.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class LongerInSwedishAttribute : NUnitAttribute, IOuterUnityTestAction
    {
        private const string Swedish = "sv-SE";

        /// <summary>What a plate that reads so in English reads in the language the game speaks in this run.</summary>
        public static string Spoken(string english) => Copy.Language == Language.English ? english : LongerWords.Instance.TextOf(string.Empty, english);

        public IEnumerator BeforeTest(ITest test)
        {
            if (TestCulture.Required().Name == Swedish)
            {
                Copy.Speak(LongerWords.Instance);
            }

            yield break;
        }

        public IEnumerator AfterTest(ITest test)
        {
            Copy.Speak(EnglishWords.Instance);
            yield break;
        }
    }
}

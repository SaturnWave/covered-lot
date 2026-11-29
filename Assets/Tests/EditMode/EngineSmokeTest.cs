using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// EngineSmokeTest in the editor (P11): the engine's golden records, which Resources holds as the game ships them,
    /// replayed through the engine DLLs on Unity's own runtime, under the culture the run names. Each gives the verdict the
    /// engine's golden replay tests pin and the number of events and final state its replay command gives, read through
    /// the Client's hosts as a development build reads them at start; a development build on the phone repeats it under
    /// IL2CPP and logs the line this test checks too.
    /// </summary>
    [HostileCulture]
    public sealed class EngineSmokeTest
    {
        [Test]
        public void Every_golden_record_replays_inside_Unity_as_the_engine_pins_it()
        {
            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new ResourcesLevelTexts(), new ResourcesGoldenTexts());

            Assert.That(checks.Count, Is.EqualTo(3));
            for (int index = 0; index < checks.Count; index++)
            {
                Assert.That(checks[index].Record, Is.SameAs(GoldenRecord.All[index]));
                Assert.That(checks[index].Failure, Is.EqualTo(Option.None<SmokeFailure>()), checks[index].Record.Name);
            }

            Assert.That(EngineSmoke.AllPassed(checks), Is.True);
            Assert.That(Copy.EngineSmokeLine(checks), Is.EqualTo("EngineSmokeTest: 3 of 3 golden records replay as the engine pins them"));
        }
    }
}

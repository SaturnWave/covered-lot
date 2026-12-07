using System;
using System.Collections.Generic;
using System.Threading;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Play;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The game's fail analyst (P12 item 5): a fail's facts are worked out on a worker thread and handed back at the first
    /// frame after they are done, never inside the call that asked; an analysis that throws hands back None, so the fail
    /// still shows its card, and its exception is rethrown at that frame, once.
    /// </summary>
    [HostileCulture]
    public sealed class FailAnalystOnAWorkerTests
    {
        /// <summary>The most frames a test waits for the worker, five milliseconds apart.</summary>
        private const int MostFrames = 400;

        [Test]
        public void The_facts_come_back_at_a_frame_after_they_are_done_and_never_in_the_call_that_asked()
        {
            var facts = new OfferFacts(new NearMiss.No(), RewindReach.NotWinnable, new MoveCount(4));
            var analyst = new FailAnalystOnAWorker(_ => facts);
            var handed = new List<Option<OfferFacts>>();

            analyst.Analyse(Failed(), handed.Add);
            int handedInTheCall = handed.Count;
            for (int frame = 0; frame < MostFrames && handed.Count == 0; frame++)
            {
                Thread.Sleep(5);
                analyst.EachFrame();
            }

            analyst.EachFrame();

            Assert.That(handedInTheCall, Is.Zero, "the facts handed back inside the call that asked");
            Assert.That(handed.Count, Is.EqualTo(1), "the facts handed back");
            Assert.That(handed[0].TryGet(out OfferFacts? back) ? back : null, Is.SameAs(facts), "the facts");
        }

        [Test]
        public void A_broken_analysis_hands_back_None_then_rethrows_its_exception_once()
        {
            var analyst = new FailAnalystOnAWorker(_ => throw new InvalidOperationException("The analysis broke."));
            var handed = new List<Option<OfferFacts>>();
            var thrown = new List<string>();

            analyst.Analyse(Failed(), handed.Add);
            for (int frame = 0; frame < MostFrames && handed.Count == 0; frame++)
            {
                Thread.Sleep(5);
                thrown.AddRange(FrameThrows(analyst));
            }

            thrown.AddRange(FrameThrows(analyst));

            Assert.That(handed.Count, Is.EqualTo(1), "the answers handed back");
            Assert.That(handed[0].HasValue, Is.False, "whether facts were handed back");
            Assert.That(thrown, Is.EqualTo(new[] { "The analysis broke." }), "the exceptions rethrown");
        }

        /// <summary>The message of the exception the analyst's frame rethrows; none when it throws none.</summary>
        private static IEnumerable<string> FrameThrows(FailAnalystOnAWorker analyst)
        {
            try
            {
                analyst.EachFrame();
            }
            catch (InvalidOperationException broken)
            {
                return new[] { broken.Message };
            }

            return Array.Empty<string>();
        }

        /// <summary>Form A's Level 1 lost to taps that fill its five bays, kept apart for the analysis.</summary>
        private static FailedAttempt Failed()
        {
            CatalogueEntry levelOne = LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A) is CatalogueResult.Ready ready
                ? ready.Entries[1]
                : throw new AssertionException("Form A did not load.");
            var session = new GameSession(levelOne);
            foreach (byte piece in new byte[] { 0, 5, 6, 8, 3 })
            {
                _ = session.Tap(new PieceId(piece));
            }

            return session.FailToAnalyse().TryGet(out FailedAttempt? failed) ? failed : throw new AssertionException("Level 1 was not lost.");
        }
    }
}

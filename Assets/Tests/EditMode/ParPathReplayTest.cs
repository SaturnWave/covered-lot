using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The par-path replay in the editor (P12's gate): every listed level of both greybox forms, which Resources holds as
    /// the game ships them, played along its par path through the game's session on Unity's own runtime, under the culture
    /// the run names, read through the Client's level host as a development build reads it. Each of the 182 is won at its
    /// par; a development build on the phone repeats it under IL2CPP when its launch asks, and logs the line this test
    /// checks too.
    /// </summary>
    [HostileCulture]
    public sealed class ParPathReplayTest
    {
        [Test]
        public void Every_listed_level_of_both_forms_is_won_at_its_par_inside_Unity()
        {
            ParPathReport report = ParPathReplay.Run(new ResourcesLevelTexts());

            var failed = new List<string>();
            foreach (ParPathCheck check in report.Checks)
            {
                if (check.Failure.TryGet(out ParPathFailure failure))
                {
                    failed.Add("form " + check.Form + " Level " + check.Level.Value + ": " + failure);
                }
            }

            Assert.That(report.UnloadedForms, Is.Empty, "the forms whose levels did not load");
            Assert.That(report.Checks.Count, Is.EqualTo(182), "the levels replayed: 91 in each form");
            Assert.That(failed, Is.Empty, "the levels that failed");
            Assert.That(report.AllPassed, Is.True);
            Assert.That(Copy.ParPathLine(report), Is.EqualTo("ParPathReplay: 182 of 182 levels won at their par along their par paths"));
        }
    }
}

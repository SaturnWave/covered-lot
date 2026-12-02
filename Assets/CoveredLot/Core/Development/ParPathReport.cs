using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// What the par-path replay found: a check for each listed level of each form whose levels loaded, form by form in
    /// <see cref="TestForms.All"/>'s order and each form's levels in list order, and the forms whose levels did not load.
    /// </summary>
    public sealed class ParPathReport
    {
        public ParPathReport(ReadOnlyArray<ParPathCheck> checks, ReadOnlyArray<TestForm> unloadedForms)
        {
            Checks = checks;
            UnloadedForms = unloadedForms;
        }

        public ReadOnlyArray<ParPathCheck> Checks { get; }

        /// <summary>The forms whose catalogue did not load, so none of their levels was replayed.</summary>
        public ReadOnlyArray<TestForm> UnloadedForms { get; }

        /// <summary>Whether every form's levels loaded, at least one level was replayed, and every level passed: a replay of no level shows nothing.</summary>
        public bool AllPassed
        {
            get
            {
                if (UnloadedForms.Count > 0 || Checks.Count == 0)
                {
                    return false;
                }

                foreach (ParPathCheck check in Checks)
                {
                    if (!check.Passed)
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }
}

using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>One listed level's par-path replay: its form, its number in the form's list, and how it failed.</summary>
    public sealed class ParPathCheck
    {
        public ParPathCheck(TestForm form, LevelNumber level, Option<ParPathFailure> failure)
        {
            Form = form;
            Level = level;
            Failure = failure;
        }

        public TestForm Form { get; }

        /// <summary>The level's number in its form's list, as its title says it ("Level 40").</summary>
        public LevelNumber Level { get; }

        /// <summary>How the level failed the replay; None when its par path won it at its par.</summary>
        public Option<ParPathFailure> Failure { get; }

        public bool Passed => !Failure.HasValue;
    }
}

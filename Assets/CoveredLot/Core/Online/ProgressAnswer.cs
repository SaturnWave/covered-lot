using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What the server keeps of a player for their linked phones (docs/play-games.md): the copy of their progress, None before a
    /// phone of theirs sent one, and the name and sign that other players know them by, None before anything named them.
    /// </summary>
    public sealed class ProgressAnswer
    {
        public ProgressAnswer(Option<ProgressCopy> copy, Option<PlayerBadge> badge)
        {
            Copy = copy;
            Badge = badge;
        }

        public Option<ProgressCopy> Copy { get; }

        public Option<PlayerBadge> Badge { get; }
    }
}

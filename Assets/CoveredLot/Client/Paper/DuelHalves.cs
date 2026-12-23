using System;
using CoveredLot.Core.Online;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>The two halves of a duel's ticket, as the page's list and the duel's own page print them.</summary>
    internal static class DuelHalves
    {
        /// <summary>The half that lost, whose paper has gone dull; None after a draw, which leaves both bright.</summary>
        public static Option<VisualElement> LostOne(DuelOutcome outcome, VisualElement mine, VisualElement theirs) => outcome switch
        {
            DuelOutcome.Won => Option.Some(theirs),
            DuelOutcome.Lost => Option.Some(mine),
            DuelOutcome.Drawn => Option.None<VisualElement>(),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Neither half has lost by this outcome."),
        };
    }
}

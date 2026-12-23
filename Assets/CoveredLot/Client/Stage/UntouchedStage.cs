using System;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Client.Stage
{
    /// <summary>
    /// The events of a stage that a player only watches, on whose page nothing follows them. The page plays the pieces out
    /// itself, so the stage never asks it to tap one.
    /// </summary>
    internal sealed class UntouchedStage : IStageEvents
    {
        public TapFeedback Tap(PieceId piece) => throw new InvalidOperationException("Nobody plays the lot of a stage that is only watched.");

        public void FreeChanged(int free)
        {
        }

        public void Lifted(PieceId piece, ColourId colour)
        {
        }

        public void Cleared(ColourId colour)
        {
        }

        public void Touched()
        {
        }

        public void Bumped()
        {
        }

        public void Hinted()
        {
        }

        public void MarkWanted(PieceId piece)
        {
        }

        public void PickWanted(PieceId piece)
        {
        }

        public void Ended(bool won)
        {
        }
    }
}

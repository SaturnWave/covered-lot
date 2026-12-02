using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The par-path replay (P12's gate: every level of the greybox pack completed on the phone along its par path): each
    /// listed level of both forms, played along the winning order the engine's peak-par search finds, through the game's
    /// own session, tap by tap, as a player plays. A level passes when, once the path's taps are played, the session is won
    /// with the most bays used at once equal to the level's par. The .NET tests
    /// walk the same paths; the editor's EditMode test runs this on Unity's Mono, and a development build runs it on the
    /// phone, under IL2CPP, when its launch asks for it. The Example is no level of the pack, so it is left out.
    /// </summary>
    public static class ParPathReplay
    {
        /// <summary>Every listed level of both forms, form A first, each in list order.</summary>
        public static ParPathReport Run(ILevelTexts texts)
        {
            var checks = new List<ParPathCheck>();
            var unloadedForms = new List<TestForm>();
            foreach (TestForm form in TestForms.All)
            {
                if (!(LevelCatalogue.Load(texts, form) is CatalogueResult.Ready ready))
                {
                    unloadedForms.Add(form);
                    continue;
                }

                foreach (CatalogueEntry entry in ready.Entries)
                {
                    if (entry.Title is EntryTitle.Numbered numbered)
                    {
                        checks.Add(new ParPathCheck(form, numbered.Number, FailureOf(entry, LotBudgets.PeakPar)));
                    }
                }
            }

            return new ParPathReport(ReadOnlyArray.CopyOf(checks), ReadOnlyArray.CopyOf(unloadedForms));
        }

        /// <summary>
        /// The entry's level replayed along the par path the peak-par search finds within the budget (the run gives it
        /// <see cref="LotBudgets.PeakPar"/>): None when the path wins it at its par; <see cref="ParPathFailure.NoParPath"/>
        /// when the search finds none.
        /// </summary>
        public static Option<ParPathFailure> FailureOf(CatalogueEntry entry, NodeBudget budget) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, budget) is PeakParResult.Found found
                ? FailureAlong(entry, found.Path)
                : Option.Some(ParPathFailure.NoParPath);

        /// <summary>
        /// The entry's level played along the path through a new session, a tap for each exit, whatever each tap does: None
        /// when the session is then won with the most bays used at once equal to its par.
        /// </summary>
        public static Option<ParPathFailure> FailureAlong(CatalogueEntry entry, ReadOnlyArray<Exit> path)
        {
            var session = new GameSession(entry);
            foreach (Exit exit in path)
            {
                _ = session.Tap(exit.Piece);
            }

            if (!(session.Outcome is Outcome.Won))
            {
                return Option.Some(ParPathFailure.NotWon);
            }

            return session.Peak.Bays.Value == entry.PeakPar.Bays.Value
                ? Option.None<ParPathFailure>()
                : Option.Some(ParPathFailure.PeakDiffers);
        }
    }
}

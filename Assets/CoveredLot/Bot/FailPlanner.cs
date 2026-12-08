using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using PuzzleCore.Rules;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The fail a leg plays for, as the fail card's choices hang on it (FailChoices, FailOffer.Eligible): whether one more
    /// bay would win (a near miss, for the free spare and the spare for gold or an ad), and whether a rewind the attempt
    /// allows would (for the rewind for gold or an ad). Closed set.
    /// </summary>
    internal enum WantedFail
    {
        /// <summary>Any fail: the card offers RETRY and leaving, and from Level 12 whatever the fail allows.</summary>
        Any,

        /// <summary>A near miss, whatever a rewind would do: the onboarding's free spare on Levels 5 to 11.</summary>
        NearMiss,

        /// <summary>A fail one more bay would not win: on Levels 5 to 11 the card offers RETRY only.</summary>
        NoNearMiss,

        /// <summary>A near miss that a rewind would win too: a fail screen sells the spare and the rewind, and the ad grants the spare.</summary>
        NearMissAndRewind,

        /// <summary>No near miss, but a rewind would win: a fail screen sells the rewind, and the ad grants the rewind.</summary>
        RewindOnly,
    }

    /// <summary>
    /// Moves that fail a level as a leg wants, from the start of an attempt: a depth-first search over the legal moves, in
    /// an order the attempt's Bot stream shuffles, that stops at the first fail of the wanted kind. Each fail is judged as
    /// the game judges it (FailedAttempt.Offer): the engine's fail analysis, with the level's position solver and Covered
    /// Lot's budgets, on an attempt that plays the moves from the start, so the card shows the choices the leg expects. No
    /// position is searched twice, and the search gives up after <see cref="LineSearch.MostPositions"/> positions.
    /// </summary>
    internal static class FailPlanner
    {
        /// <summary>The moves from the attempt's start that fail as wanted; None when the search finds none within its budget.</summary>
        public static Option<IReadOnlyList<Exit>> Plan(CatalogueEntry entry, PackId pack, BotProfileId profile, int run, LotState start, WantedFail wanted)
        {
            if (!entry.Slot.TryGet(out LevelIndex slot))
            {
                throw new InvalidOperationException("The bot plays listed levels only; the Example has no slot to key its stream.");
            }

            var search = new Search(entry.Level, start, wanted, BotStreams.For(pack, slot, LevelBot.ProfileOf(profile), run));
            return search.From(start) ? Option.Some<IReadOnlyList<Exit>>(search.Line.ToArray()) : Option.None<IReadOnlyList<Exit>>();
        }

        /// <summary>The fail's name in the report.</summary>
        public static string NameOf(WantedFail wanted) => wanted switch
        {
            WantedFail.Any => "any fail",
            WantedFail.NearMiss => "a near miss",
            WantedFail.NoNearMiss => "a fail one more bay does not win",
            WantedFail.NearMissAndRewind => "a near miss a rewind wins too",
            WantedFail.RewindOnly => "a fail only a rewind wins",
            _ => throw new ArgumentOutOfRangeException(nameof(wanted), wanted, "A leg wants no other fail."),
        };

        private sealed class Search
        {
            private readonly JamRules _rules;
            private readonly LotPositionSolver _solver;
            private readonly LotState _start;
            private readonly WantedFail _wanted;
            private readonly Pcg32 _stream;
            private readonly HashSet<LotState> _seen = new();

            public Search(LotLevel level, LotState start, WantedFail wanted, Pcg32 stream)
            {
                _rules = new JamRules(level);
                _solver = new LotPositionSolver(level);
                _start = start;
                _wanted = wanted;
                _stream = stream;
            }

            /// <summary>The moves from the start to the position searched now; the plan once the search has found it.</summary>
            public List<Exit> Line { get; } = new();

            /// <summary>Whether a wanted fail lies at or past the position, the line then leading to it.</summary>
            public bool From(LotState position)
            {
                if (_seen.Count >= LineSearch.MostPositions || !_seen.Add(position))
                {
                    return false;
                }

                return _rules.Evaluate(position) switch
                {
                    Outcome.Failed => IsWanted(),
                    Outcome.Won => false,
                    Outcome.InPlay => AnyMoveLeadsToIt(position),
                    _ => throw new InvalidOperationException("The engine judges a position in no other way."),
                };
            }

            private bool AnyMoveLeadsToIt(LotState position)
            {
                var moves = new List<Exit>();
                _rules.AppendLegalMoves(position, moves);
                LineSearch.Shuffle(moves, _stream);
                foreach (Exit move in moves)
                {
                    if (_rules.TryApply(position, move) is MoveResult<LotState, ExitRejection>.Applied applied)
                    {
                        Line.Add(move);
                        if (From(applied.Next))
                        {
                            return true;
                        }

                        Line.RemoveAt(Line.Count - 1);
                    }
                }

                return false;
            }

            /// <summary>Whether the fail the line reached is the wanted kind, as the game's analysis of the attempt finds it.</summary>
            private bool IsWanted()
            {
                if (_wanted == WantedFail.Any)
                {
                    return true;
                }

                var attempt = new Attempt<LotState, Exit, ExitRejection>(_rules, _start, PlayMode.Campaign);
                foreach (Exit move in Line)
                {
                    attempt.Move(move);
                }

                bool nearMiss = FailAnalysis.NearMissOf(attempt, _solver, LotBudgets.NearMiss) is NearMiss.Yes;
                return _wanted switch
                {
                    WantedFail.NearMiss => nearMiss,
                    WantedFail.NoNearMiss => !nearMiss,
                    WantedFail.NearMissAndRewind => nearMiss && RewindWins(attempt),
                    WantedFail.RewindOnly => !nearMiss && RewindWins(attempt),
                    _ => throw new ArgumentOutOfRangeException(nameof(_wanted), _wanted, "A leg wants no other fail."),
                };
            }

            private bool RewindWins(Attempt<LotState, Exit, ExitRejection> attempt) =>
                FailAnalysis.RewindReachOf(attempt, _solver, LotBudgets.RewindReach) == RewindReach.Winnable;
        }
    }
}

using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Jam;
using PuzzleCore.Randomness;
using PuzzleCore.Rules;

namespace CoveredLot.Bot
{
    /// <summary>
    /// Moves that win a level with the stars a leg wants, from the start of an attempt: a depth-first search over the legal
    /// moves, in the order the attempt's Bot stream shuffles them, that keeps the line's peak as the session keeps it (the
    /// farthest bay a vehicle that left the lot parked in) and stops at the first win whose stars, by the game's own rule
    /// (Stars.For against the level's par), are the wanted ones. A line whose peak is already past what the stars allow is
    /// not followed. A position is searched once for each peak it is reached with, and the search gives up after
    /// <see cref="LineSearch.MostPositions"/> positions.
    /// </summary>
    internal static class WinPlanner
    {
        /// <summary>The moves from the attempt's start that win with the stars; None when the search finds none within its budget.</summary>
        public static Option<IReadOnlyList<Exit>> Plan(CatalogueEntry entry, PackId pack, BotProfileId profile, int run, LotState start, StarRating wanted)
        {
            if (!entry.Slot.TryGet(out LevelIndex slot))
            {
                throw new InvalidOperationException("The bot plays listed levels only; the Example has no slot to key its stream.");
            }

            var search = new Search(entry, wanted, BotStreams.For(pack, slot, LevelBot.ProfileOf(profile), run));
            return search.From(start, peakBays: 0) ? Option.Some<IReadOnlyList<Exit>>(search.Line.ToArray()) : Option.None<IReadOnlyList<Exit>>();
        }

        /// <summary>The win's name in the report.</summary>
        public static string NameOf(StarRating wanted) => wanted switch
        {
            StarRating.One => "a win with one star",
            StarRating.Two => "a win with two stars",
            StarRating.Three => "a win with three stars",
            _ => throw new ArgumentOutOfRangeException(nameof(wanted), wanted, "A win earns one to three stars."),
        };

        private sealed class Search
        {
            private readonly JamRules _rules;
            private readonly PeakPar _par;
            private readonly StarRating _wanted;
            private readonly Pcg32 _stream;
            private readonly HashSet<(LotState Position, int PeakBays)> _seen = new();

            public Search(CatalogueEntry entry, StarRating wanted, Pcg32 stream)
            {
                _rules = new JamRules(entry.Level);
                _par = entry.PeakPar;
                _wanted = wanted;
                _stream = stream;
            }

            /// <summary>The moves from the start to the position searched now; the plan once the search has found it.</summary>
            public List<Exit> Line { get; } = new();

            /// <summary>Whether a wanted win lies at or past the position, reached with the peak, the line then leading to it.</summary>
            public bool From(LotState position, int peakBays)
            {
                if (IsPastTheStars(peakBays) || _seen.Count >= LineSearch.MostPositions || !_seen.Add((position, peakBays)))
                {
                    return false;
                }

                return _rules.Evaluate(position) switch
                {
                    Outcome.Won => StarsOf(peakBays) == _wanted,
                    Outcome.Failed => false,
                    Outcome.InPlay => AnyMoveLeadsToIt(position, peakBays),
                    _ => throw new InvalidOperationException("The engine judges a position in no other way."),
                };
            }

            private bool AnyMoveLeadsToIt(LotState position, int peakBays)
            {
                var moves = new List<Exit>();
                _rules.AppendLegalMoves(position, moves);
                LineSearch.Shuffle(moves, _stream);
                foreach (Exit move in moves)
                {
                    if (_rules.TryApply(position, move) is MoveResult<LotState, ExitRejection>.Applied applied)
                    {
                        Line.Add(move);
                        if (From(applied.Next, PeakAfter(peakBays, applied.Events)))
                        {
                            return true;
                        }

                        Line.RemoveAt(Line.Count - 1);
                    }
                }

                return false;
            }

            /// <summary>Whether the peak already earns fewer stars than wanted: the peak only grows, so no win down the line earns them.</summary>
            private bool IsPastTheStars(int peakBays) => StarsOf(peakBays) < _wanted;

            private StarRating StarsOf(int peakBays) => Stars.For(new Peak(new CapacityCount(peakBays)), _par);

            /// <summary>The peak after a move with these events, as the session finds it: the bay each vehicle that left parked in.</summary>
            private static int PeakAfter(int peakBays, ReadOnlyArray<PuzzleEvent> events)
            {
                int after = peakBays;
                for (int index = 0; index < events.Count; index++)
                {
                    if (events[index] is PuzzleEvent.Exited exited)
                    {
                        after = Math.Max(after, exited.Slot.Value + 1);
                    }
                }

                return after;
            }
        }
    }
}

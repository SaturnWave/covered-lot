using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// Everyone's first tries at the day's lot, which the ticket shows once the player's own has ended. Closed set: the
    /// figures, or why the phone has none.
    /// </summary>
    public abstract class EveryonePicture
    {
        private EveryonePicture()
        {
        }

        /// <summary>The day's figures: the share of the first tries that solved the lot, and a bar for each number of bays a win can use.</summary>
        public sealed class Figures : EveryonePicture
        {
            internal Figures(DailyStanding.Played played, DailyTally tally)
            {
                int unsolved = tally.Failed + tally.Conceded;
                Percent = Copy.Percent(PercentOf(tally.Won, unsolved));

                var wins = new List<(int Bays, int Players)>();
                int most = unsolved;
                for (int bays = played.Result.Par.Bays.Value; bays <= played.Bays.Value; bays++)
                {
                    int players = tally.WinsByPeak.TryGetValue(new CapacityCount(bays), out int won) ? won : 0;
                    wins.Add((bays, players));
                    most = Math.Max(most, players);
                }

                bool isSolved = played.Result.End == DailyEnd.Won;
                var bars = new List<DailyBar>();
                foreach ((int bays, int players) in wins)
                {
                    bars.Add(new DailyBar(
                        players,
                        most,
                        Copy.DailyNumber(bays),
                        isYours: isSolved && bays == played.Result.Peak.Bays.Value,
                        isPar: bays == played.Result.Par.Bays.Value));
                }

                Wins = ReadOnlyArray.CopyOf(bars);
                FlagFliesBack = bars.Count > 1 && bars[1].IsYours;
                UnderTheFlag = FlagFliesBack ? Option.Some(bars[0]) : bars.Count > 1 ? Option.Some(bars[1]) : Option.None<DailyBar>();
                Unsolved = new DailyBar(unsolved, most, Copy.DailyNotSolved, isYours: !isSolved, isPar: false);
            }

            /// <summary>"64%", before <see cref="SolvedIt"/>.</summary>
            public string Percent { get; }

            public string SolvedIt { get; } = Copy.DailySolvedIt;

            /// <summary>A bar for each number of bays a win can have had in use, from par to all the lot's bays.</summary>
            public ReadOnlyArray<DailyBar> Wins { get; }

            /// <summary>The tries that did not solve the lot, which stand apart.</summary>
            public DailyBar Unsolved { get; }

            /// <summary>The word at the player's own bar.</summary>
            public string You { get; } = Copy.DailyYou;

            /// <summary>The word on the flag, whose pole stands after the bar at par, the first of them.</summary>
            public string Par { get; } = Copy.DailyPar;

            /// <summary>
            /// Whether the flag flies back over the bar at par: so it does when the player's own bar is the next one, over which
            /// <see cref="You"/> has its place.
            /// </summary>
            public bool FlagFliesBack { get; }

            /// <summary>The bar the flag flies over, whose count it has to clear; None when par is all the lot's bays, with no bar after it.</summary>
            public Option<DailyBar> UnderTheFlag { get; }
        }

        /// <summary>The server has not counted the player's try yet, and gives the figures only with it.</summary>
        public sealed class Later : EveryonePicture
        {
            internal Later()
            {
            }

            public string Line { get; } = Copy.DailyFiguresLater;
        }

        /// <summary>The server refused the player's try, so there are no figures.</summary>
        public sealed class NotCounted : EveryonePicture
        {
            internal NotCounted()
            {
            }

            public string Line { get; } = Copy.DailyNotCounted;
        }

        /// <summary>The player had their online data deleted, the day's with it, so there are no figures.</summary>
        public sealed class Deleted : EveryonePicture
        {
            internal Deleted()
            {
            }

            public string Line { get; } = Copy.DailyOnlineDataDeleted;
        }

        internal static EveryonePicture Of(DailyStanding.Played played) => played.Figures switch
        {
            DailyFigures.Given given => new Figures(played, given.Tally),
            DailyFigures.Awaited => new Later(),
            DailyFigures.Refused => new NotCounted(),
            DailyFigures.Deleted => new Deleted(),
            _ => throw new ArgumentOutOfRangeException(nameof(played), "The ticket has no stub for these figures."),
        };

        /// <summary>
        /// The share of the finished tries that solved the lot, in whole percent: never 100 while one did not, nor 0 when
        /// one did.
        /// </summary>
        private static int PercentOf(int solved, int unsolved)
        {
            if (solved == 0 || unsolved == 0)
            {
                return solved == 0 ? 0 : 100;
            }

            long finished = (long)solved + unsolved;
            int rounded = (int)(((200L * solved) + finished) / (2 * finished));
            return Math.Min(99, Math.Max(1, rounded));
        }
    }
}

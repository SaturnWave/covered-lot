using System;
using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// One day's shared figures, which "X% solved it unaided" and the histogram of peaks are made from: how many counted
    /// attempts were opened, how many ended won, failed and conceded, and how many wins reached each peak of bays in use.
    /// They are counts only, with no player id (Q116), kept in parts that the day's calls add to (Q185,
    /// <see cref="FiguresParts"/>), and made here by adding the parts up. They add up as the phone reads them: no more
    /// attempts ended than were opened, and the wins at each peak add up to the wins.
    /// </summary>
    public sealed class DailyFigures
    {
        /// <summary>The wins at each peak, in ascending order of the peak; a peak no win reached has no entry.</summary>
        private readonly SortedDictionary<CapacityCount, int> _winsByPeak;

        private DailyFigures(int opened, int won, int failed, int conceded, SortedDictionary<CapacityCount, int> winsByPeak)
        {
            Opened = opened;
            Won = won;
            Failed = failed;
            Conceded = conceded;
            _winsByPeak = winsByPeak;
        }

        /// <summary>Counted attempts opened. Some of them are not finished yet, or never will be.</summary>
        public int Opened { get; }

        public int Won { get; }

        public int Failed { get; }

        public int Conceded { get; }

        /// <summary>The wins at each peak, in ascending order of the peak.</summary>
        public IReadOnlyDictionary<CapacityCount, int> WinsByPeak => _winsByPeak;

        /// <summary>Whether some opened attempt has not ended: only then may a result be counted.</summary>
        public bool HasAnOpenAttempt => (long)Won + Failed + Conceded < Opened;

        /// <summary>
        /// The day's figures: its parts added up. Throws <see cref="FormatException"/> when more attempts ended than were
        /// opened, a defect, since the module counts a result only for an attempt the figures count as opened, and the phone
        /// would not read such figures. Each part's wins at its peaks add up to its wins, so the day's do too.
        /// </summary>
        public static DailyFigures Of(IEnumerable<FiguresPart> parts)
        {
            long opened = 0;
            long won = 0;
            long failed = 0;
            long conceded = 0;
            var winsByPeak = new SortedDictionary<CapacityCount, int>();
            foreach (FiguresPart part in parts)
            {
                opened += part.Opened;
                won += part.Won;
                failed += part.Failed;
                conceded += part.Conceded;
                foreach (KeyValuePair<CapacityCount, int> peak in part.WinsByPeak)
                {
                    winsByPeak[peak.Key] = winsByPeak.TryGetValue(peak.Key, out int wins) ? wins + peak.Value : peak.Value;
                }
            }

            if (won + failed + conceded > opened)
            {
                throw new FormatException("The day's figures do not add up: more attempts ended than were opened.");
            }

            return new DailyFigures((int)opened, (int)won, (int)failed, (int)conceded, winsByPeak);
        }
    }
}

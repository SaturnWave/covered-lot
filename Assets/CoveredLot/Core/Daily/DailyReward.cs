using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// What a total of days solved pays, once, when it is reached (Q103): gold at 7, 30, 100 and 365 days. Nothing is taken
    /// back, and the running count pays nothing. The amounts are the lead's proposal, which P14's gate decides; the skins that
    /// go with them are not made yet, so nothing here names one.
    /// </summary>
    public sealed class DailyReward
    {
        private DailyReward(int daysSolved, Gold gold)
        {
            DaysSolved = daysSolved;
            Gold = gold;
        }

        /// <summary>Every reward, from the lowest total to the highest.</summary>
        public static ReadOnlyArray<DailyReward> All { get; } = ReadOnlyArray.Of(
            new DailyReward(7, new Gold(100)),
            new DailyReward(30, new Gold(300)),
            new DailyReward(100, new Gold(1000)),
            new DailyReward(365, new Gold(3650)));

        /// <summary>The total of days solved that earns it.</summary>
        public int DaysSolved { get; }

        public Gold Gold { get; }

        /// <summary>The reward this very total earns; None for a total without one.</summary>
        public static Option<DailyReward> At(int daysSolved)
        {
            foreach (DailyReward reward in All)
            {
                if (reward.DaysSolved == daysSolved)
                {
                    return Option.Some(reward);
                }
            }

            return Option.None<DailyReward>();
        }

        /// <summary>The next reward after this total; None past the last.</summary>
        public static Option<DailyReward> After(int daysSolved)
        {
            foreach (DailyReward reward in All)
            {
                if (reward.DaysSolved > daysSolved)
                {
                    return Option.Some(reward);
                }
            }

            return Option.None<DailyReward>();
        }
    }
}

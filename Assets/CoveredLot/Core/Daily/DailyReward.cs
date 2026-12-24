using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// What a total of days solved gives, once, when it is reached (Q103, Q222): gold, and a ground for the player's lots that
    /// is never sold, at 7, 30, 100 and 365 days. Nothing is taken back, and the running count gives nothing.
    /// </summary>
    public sealed class DailyReward
    {
        private DailyReward(int daysSolved, Gold gold, LotSkin ground)
        {
            DaysSolved = daysSolved;
            Gold = gold;
            Ground = ground;
        }

        /// <summary>Every reward, from the lowest total to the highest.</summary>
        public static ReadOnlyArray<DailyReward> All { get; } = ReadOnlyArray.Of(
            new DailyReward(7, new Gold(100), LotSkin.Cobble),
            new DailyReward(30, new Gold(300), LotSkin.Timber),
            new DailyReward(100, new Gold(1000), LotSkin.Marble),
            new DailyReward(365, new Gold(3650), LotSkin.Brass));

        /// <summary>The total of days solved that earns it.</summary>
        public int DaysSolved { get; }

        public Gold Gold { get; }

        /// <summary>The skin whose ground the player's lots may have from then on.</summary>
        public LotSkin Ground { get; }

        /// <summary>The reward this ground comes with; None for a skin that the shop sells or every player has.</summary>
        public static Option<DailyReward> Of(LotSkin ground)
        {
            foreach (DailyReward reward in All)
            {
                if (reward.Ground == ground)
                {
                    return Option.Some(reward);
                }
            }

            return Option.None<DailyReward>();
        }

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

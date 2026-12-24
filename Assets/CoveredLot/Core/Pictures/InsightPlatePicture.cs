using System;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// Insight's plate beside the lot of a covered level (Q105, Q229; docs/design-q198/pick/insight.html, "used" and "empty"):
    /// the charges the player holds, and once it can lift no cover, what a press on it answers.
    /// </summary>
    public sealed class InsightPlatePicture
    {
        private InsightPlatePicture(int count, InsightStanding standing)
        {
            Count = Copy.InsightCount(count);
            IsDull = standing != InsightStanding.Ready;
            Reason = standing switch
            {
                InsightStanding.UsedHere => Option.Some(Copy.OneCoverALevel),
                InsightStanding.NoCharge => Option.Some(Copy.HowInsightIsEarned),
                InsightStanding.Ready or InsightStanding.NothingToLift => Option.None<string>(),
                _ => throw new ArgumentOutOfRangeException(nameof(standing), standing, "Insight's plate has no look for this standing."),
            };
        }

        /// <summary>The number on its badge: the charges held, or with no desk to count them "1" until the level has used its Insight.</summary>
        public string Count { get; }

        /// <summary>Whether it can lift no cover now.</summary>
        public bool IsDull { get; }

        /// <summary>Why it can lift none, which a press on it says: "One cover a level." None while it can, and where there is no cover to lift.</summary>
        public Option<string> Reason { get; }

        /// <summary>The plate on the level on screen; None for a player who has no Insight there.</summary>
        public static Option<InsightPlatePicture> Of(Navigator navigator) => navigator.InsightNow.TryGet(out InsightStanding standing)
            ? Option.Some(new InsightPlatePicture(navigator.InsightCharges.Or(standing == InsightStanding.Ready ? 1 : 0), standing))
            : Option.None<InsightPlatePicture>();
    }
}

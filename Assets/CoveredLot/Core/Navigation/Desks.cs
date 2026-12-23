using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The desks a game has beside its levels: the Daily Lot's, the league's, the duels', the shop's, the lives' and
    /// Insight's. A game made without one, as most tests make theirs, shows its player nothing of it, and gives its owner
    /// Insight for nothing. Immutable: each With gives the set with that desk too.
    /// </summary>
    public sealed class Desks
    {
        private Desks(
            Option<DailyDesk> daily, Option<LeagueDesk> league, Option<DuelDesk> duels, Option<ShopDesk> shop, Option<LivesDesk> lives, Option<InsightDesk> insight)
        {
            Daily = daily;
            League = league;
            Duels = duels;
            Shop = shop;
            Lives = lives;
            Insight = insight;
        }

        /// <summary>The set of a game with its levels alone.</summary>
        public static Desks None { get; } = new(
            Option.None<DailyDesk>(), Option.None<LeagueDesk>(), Option.None<DuelDesk>(), Option.None<ShopDesk>(), Option.None<LivesDesk>(),
            Option.None<InsightDesk>());

        public Option<DailyDesk> Daily { get; }

        public Option<LeagueDesk> League { get; }

        public Option<DuelDesk> Duels { get; }

        public Option<ShopDesk> Shop { get; }

        public Option<LivesDesk> Lives { get; }

        public Option<InsightDesk> Insight { get; }

        public Desks With(DailyDesk daily) => new(Option.Some(daily), League, Duels, Shop, Lives, Insight);

        public Desks With(LeagueDesk league) => new(Daily, Option.Some(league), Duels, Shop, Lives, Insight);

        public Desks With(DuelDesk duels) => new(Daily, League, Option.Some(duels), Shop, Lives, Insight);

        public Desks With(ShopDesk shop) => new(Daily, League, Duels, Option.Some(shop), Lives, Insight);

        public Desks With(LivesDesk lives) => new(Daily, League, Duels, Shop, Option.Some(lives), Insight);

        public Desks With(InsightDesk insight) => new(Daily, League, Duels, Shop, Lives, Option.Some(insight));
    }
}

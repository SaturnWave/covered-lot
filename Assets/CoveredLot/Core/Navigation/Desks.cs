using CoveredLot.Core.Accounts;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Surveys;
using CoveredLot.Core.Tags;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The desks a game has beside its levels: the Daily Lot's, the league's, the duels', the shop's, the lives', Insight's, that
    /// of the ads between levels, that of the player's account online, that of the update they may need to play online, that of
    /// the copy of their progress, that which connects Google Play Games, that of the kinds of tags they know, that which draws
    /// the fails they are asked about and that of the languages. A game made without one, as most tests make theirs, shows its
    /// player nothing of it, and gives its owner Insight for nothing.
    /// Immutable: each With gives the set with that desk too.
    /// </summary>
    public sealed class Desks
    {
        private Desks(
            Option<DailyDesk> daily,
            Option<LeagueDesk> league,
            Option<DuelDesk> duels,
            Option<ShopDesk> shop,
            Option<LivesDesk> lives,
            Option<InsightDesk> insight,
            Option<AdDesk> ads,
            Option<AccountDesk> account,
            Option<UpdateDesk> update,
            Option<ProgressDesk> progress,
            Option<ConnectDesk> connect,
            Option<TagDesk> tags,
            Option<SurveyDesk> survey,
            Option<LanguageDesk> languages)
        {
            Daily = daily;
            League = league;
            Duels = duels;
            Shop = shop;
            Lives = lives;
            Insight = insight;
            Ads = ads;
            Account = account;
            Update = update;
            Progress = progress;
            Connect = connect;
            Tags = tags;
            Survey = survey;
            Languages = languages;
        }

        /// <summary>The set of a game with its levels alone.</summary>
        public static Desks None { get; } = new(
            Option.None<DailyDesk>(), Option.None<LeagueDesk>(), Option.None<DuelDesk>(), Option.None<ShopDesk>(), Option.None<LivesDesk>(),
            Option.None<InsightDesk>(), Option.None<AdDesk>(), Option.None<AccountDesk>(), Option.None<UpdateDesk>(), Option.None<ProgressDesk>(),
            Option.None<ConnectDesk>(), Option.None<TagDesk>(), Option.None<SurveyDesk>(), Option.None<LanguageDesk>());

        public Option<DailyDesk> Daily { get; }

        public Option<LeagueDesk> League { get; }

        public Option<DuelDesk> Duels { get; }

        public Option<ShopDesk> Shop { get; }

        public Option<LivesDesk> Lives { get; }

        public Option<InsightDesk> Insight { get; }

        public Option<AdDesk> Ads { get; }

        public Option<AccountDesk> Account { get; }

        public Option<UpdateDesk> Update { get; }

        public Option<ProgressDesk> Progress { get; }

        public Option<ConnectDesk> Connect { get; }

        public Option<TagDesk> Tags { get; }

        public Option<SurveyDesk> Survey { get; }

        public Option<LanguageDesk> Languages { get; }

        public Desks With(DailyDesk daily) =>
            new(Option.Some(daily), League, Duels, Shop, Lives, Insight, Ads, Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(LeagueDesk league) =>
            new(Daily, Option.Some(league), Duels, Shop, Lives, Insight, Ads, Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(DuelDesk duels) =>
            new(Daily, League, Option.Some(duels), Shop, Lives, Insight, Ads, Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(ShopDesk shop) =>
            new(Daily, League, Duels, Option.Some(shop), Lives, Insight, Ads, Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(LivesDesk lives) =>
            new(Daily, League, Duels, Shop, Option.Some(lives), Insight, Ads, Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(InsightDesk insight) =>
            new(Daily, League, Duels, Shop, Lives, Option.Some(insight), Ads, Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(AdDesk ads) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Option.Some(ads), Account, Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(AccountDesk account) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Option.Some(account), Update, Progress, Connect, Tags, Survey, Languages);

        public Desks With(UpdateDesk update) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Account, Option.Some(update), Progress, Connect, Tags, Survey, Languages);

        public Desks With(ProgressDesk progress) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Account, Update, Option.Some(progress), Connect, Tags, Survey, Languages);

        public Desks With(ConnectDesk connect) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Account, Update, Progress, Option.Some(connect), Tags, Survey, Languages);

        public Desks With(TagDesk tags) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Account, Update, Progress, Connect, Option.Some(tags), Survey, Languages);

        public Desks With(SurveyDesk survey) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Account, Update, Progress, Connect, Tags, Option.Some(survey), Languages);

        public Desks With(LanguageDesk languages) =>
            new(Daily, League, Duels, Shop, Lives, Insight, Ads, Account, Update, Progress, Connect, Tags, Survey, Option.Some(languages));
    }
}

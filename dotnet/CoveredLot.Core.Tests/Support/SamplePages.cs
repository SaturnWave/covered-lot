using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Stats;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleCore;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The pictures of the pages, cards and slips a store's player can meet, with the captures' samples: what the words of the
    /// game are looked for in.
    /// </summary>
    internal static class SamplePages
    {
        /// <summary>Every picture with the sample it shows, made anew at each call.</summary>
        public static IEnumerable<(string Sample, object Picture)> All() => OfTheDailyLot()
            .Concat(OfTheLeague())
            .Concat(OfTheDuels())
            .Concat(OfTheShop())
            .Concat(OfThePlayer())
            .Concat(OfTheLevels())
            .Concat(OfTheSettings());

        private static IEnumerable<(string Sample, object Picture)> OfTheDailyLot() => Enum.GetValues<DailySample>().SelectMany(sample =>
        {
            Navigator player = SamplePlayers.With(sample, DuelSample.Won);
            var home = (AppScreen.Home)player.Screen;
            var tickets = new object[] { DailyTicketPicture.Of(Held(home.DailyTicket), home.LeagueInShort), DuelTicketPicture.Of(Held(home.DuelTicket)) };
            player.ShowDaily();
            return tickets.Append(PageOf(player.Screen)).Select(picture => (Named(sample), picture));
        }).Concat(Enum.GetValues<PrizeSample>().Select(sample =>
        {
            Navigator player = SamplePlayers.WithAPrize(sample);
            player.ShowDaily();
            return (Named(sample), PageOf(player.Screen));
        }));

        private static IEnumerable<(string Sample, object Picture)> OfTheLeague() => Enum.GetValues<LeagueSample>().Select(sample =>
        {
            DailyDesk daily = LeagueSamples.DailyOf(sample, new DiskLevelTexts());
            var player = new Navigator(
                new MemorySaves(DailySamples.Save),
                new RecordingCatalogues().Load,
                OwnerCode.Shipped,
                StoppedClock.Instance,
                NoAttemptLog.Instance,
                NoOfferBook.Instance,
                AnalystOnTheSpot.Instance,
                Desks.None.With(daily).With(LeagueSamples.DeskOf(sample, daily)));
            LeagueSamples.Open(sample, player);
            return (Named(sample), PageOf(player.Screen));
        });

        private static IEnumerable<(string Sample, object Picture)> OfTheDuels() => Enum.GetValues<DuelSample>().Select(sample =>
        {
            Navigator player = SamplePlayers.With(DailySample.Solved, sample);
            DuelSamples.Open(sample, player);
            return (Named(sample), PageOf(player.Screen));
        });

        private static IEnumerable<(string Sample, object Picture)> OfTheShop() => Enum.GetValues<ShopSample>().Select(sample =>
        {
            Navigator player = SamplePlayers.InTheShop(sample);
            ShopSamples.Open(sample, player);
            return (Named(sample), PageOf(player.Screen));
        });

        private static IEnumerable<(string Sample, object Picture)> OfThePlayer()
        {
            foreach (LivesSample sample in Enum.GetValues<LivesSample>())
            {
                Navigator player = SamplePlayers.WithLives(sample);
                LivesSamples.Open(sample, player);
                yield return (Named(sample), LivesCountPicture.Of(Held(player.LivesNow())));
                if (player.LivesCardNow().TryGet(out LivesCard? card))
                {
                    yield return (Named(sample), LivesCardPicture.Of(card));
                }
            }

            foreach (InsightSample sample in Enum.GetValues<InsightSample>())
            {
                Navigator player = SamplePlayers.WithInsight(sample);
                InsightSamples.Open(sample, player);
                if (InsightPlatePicture.Of(player).TryGet(out InsightPlatePicture? plate))
                {
                    yield return (Named(sample), plate);
                }
            }

            yield return ("taught", InsightCardPicture.WhenTaught);
            foreach (StatsSample sample in Enum.GetValues<StatsSample>())
            {
                yield return (Named(sample), StatsPicture.Of(Held(SamplePlayers.WithStats(sample).Stats)));
            }
        }

        private static IEnumerable<(string Sample, object Picture)> OfTheLevels()
        {
            foreach (FailSample sample in Enum.GetValues<FailSample>())
            {
                Navigator player = SamplePlayers.BeforeAFail(sample);
                PieceId last = FailSamples.PlayUpToTheLastMove(sample, player);
                _ = ((AppScreen.Playing)player.Screen).Session.Tap(last);
                player.FailCardShown();
                yield return (Named(sample), Held(FailCardPicture.Of(player)));
            }

            foreach (NewTagSample sample in Enum.GetValues<NewTagSample>())
            {
                Navigator player = SamplePlayers.BeforeANewTag(sample);
                player.Play();
                GameSession session = ((AppScreen.Playing)player.Screen).Session;
                foreach (object picture in new object[] { BoardPicture.Of(session), HudPicture.Of(session), CluePicture.Of(session.Entry.Level) })
                {
                    yield return (Named(sample), picture);
                }

                LotPlays.WinAtPar(session);
                yield return (Named(sample), EndPicture.Of(session));
            }
        }

        private static IEnumerable<(string Sample, object Picture)> OfTheSettings() => new (string, object)[]
        {
            ("with an account", SettingsFootPicture.Of("1.0.0", Option.Some(PlayerCode.Of("player-of-the-test")), Option.Some(LanguagesPicture.Of(LanguageRules.All, Copy.Language)), hasAdOptions: true)),
            ("asks", OnlineDataSlipPicture.Asks),
            ("deleted", OnlineDataSlipPicture.Deleted),
            ("not deleted", OnlineDataSlipPicture.NotDeleted),
            ("credits", CreditsPicture.OfTheGame),
            ("the league's introduction", LeagueIntroPicture.Instance),
            ("leaving a try", SlipPicture.Of(LeavingTheTry.IsLost)),
            ("leaving an open try", SlipPicture.Of(LeavingTheTry.StaysOpen)),
        };

        private static object PageOf(AppScreen screen) => screen switch
        {
            AppScreen.Daily daily => DailyPicture.Of(daily),
            AppScreen.DailyPrize prize => PrizePicture.Of(prize),
            AppScreen.League league => LeaguePicture.Of(league),
            AppScreen.LeagueClosed closed => LeagueClosedPicture.Of(closed),
            AppScreen.LeagueIntro => LeagueIntroPicture.Instance,
            AppScreen.Duels duels => DuelsPicture.Of(duels),
            AppScreen.DuelEnded ended => DuelEndedPicture.Of(ended),
            AppScreen.FriendDuel friend => FriendDuelPicture.Of(friend),
            AppScreen.CodeToSend code => CodeToSendPicture.Of(code),
            AppScreen.TypingCode typing => TypingCodePicture.Of(typing),
            AppScreen.RatingBoard board => RatingBoardPicture.Of(board),
            AppScreen.Replay replay => ReplayPicture.Of(replay),
            AppScreen.Shop shop => ShopPicture.Of(shop),
            AppScreen.SkinInShop skin => SkinPicture.Of(skin),
            AppScreen.GroundInShop ground => GroundPicture.Of(ground),
            _ => throw new XunitException("No sample opens this screen: " + screen.GetType().Name),
        };

        private static string Named<TSample>(TSample sample)
            where TSample : struct, Enum => typeof(TSample).Name + "." + sample;

        private static T Held<T>(Option<T> option)
            where T : class => option.TryGet(out T? held) ? held : throw new XunitException("The sample has no " + typeof(T).Name + ".");
    }
}

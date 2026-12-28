using System;
using System.Collections;
using System.Collections.Generic;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;
using static CoveredLot.Client.TicketCaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The captures of what stands around the levels, a development run (DevRun.MetaCaptures, Q229), in the windows of the paper
    /// tickets' (<see cref="TicketCaptureRun"/>): the home of a player whose lives count, and the card over it while a level
    /// waits for one, as each of <see cref="LivesSamples"/> has them; and a covered level with the card that teaches Insight,
    /// with what INSIGHT answers while it can lift no cover, and with what its win gave, as each of
    /// <see cref="InsightSamples"/> has it; the player's stats, as each of <see cref="StatsSamples"/> has them, with the
    /// settings that lead to them; the settings' foot, the slips about the player's online data over it, and the credits, with
    /// the account of <see cref="AccountSamples"/>; the card of each ground the Daily Lot gives, as <see cref="PrizeSamples"/>
    /// has it; the card of
    /// a fail that something can still save, as each of <see cref="FailSamples"/> brings it; and the card for each kind of tag
    /// over the lot that <see cref="NewTagSamples"/> has for it. A release build never runs it.
    /// </summary>
    public static class MetaCaptureRun
    {
        private static readonly (LivesSample Sample, string Name)[] Homes =
        {
            (LivesSample.FourHeld, "home-lives"), (LivesSample.NoneHeld, "home-nolives"), (LivesSample.NoAdLeft, "home-noad"), (LivesSample.OneBack, "home-lifeback"),
        };

        private static readonly (InsightSample Sample, string Name)[] Levels =
        {
            (InsightSample.Due, "insight"), (InsightSample.UsedHere, "insight-used"), (InsightSample.NoCharge, "insight-empty"),
            (InsightSample.OneToEarn, "insight-won"), (InsightSample.EveryChargeHeld, "insight-won-gold"),
        };

        private static readonly (StatsSample Sample, string Name)[] Stats =
        {
            (StatsSample.Player, "stats"), (StatsSample.NewPlayer, "stats-new"), (StatsSample.NoDaySolved, "stats-noday"),
        };

        private static readonly (PrizeSample Sample, string Name)[] Prizes =
        {
            (PrizeSample.Week, "prize-week"), (PrizeSample.Month, "prize"), (PrizeSample.Hundred, "prize-hundred"), (PrizeSample.Year, "prize-year"),
        };

        private static readonly (FailSample Sample, string Name)[] Fails =
        {
            (FailSample.EveryRescue, "fail"), (FailSample.TooLittleGold, "fail-poor"), (FailSample.RewindAlone, "fail-rewind"),
            (FailSample.EarnedRewind, "fail-earned"), (FailSample.FreeBay, "fail-free"),
        };

        private static readonly (NewTagSample Sample, string Name)[] NewTags =
        {
            (NewTagSample.NotAColour, "tag"), (NewTagSample.SameAsAhead, "tag-ahead"), (NewTagSample.DiffersFromAhead, "tag-differs"),
            (NewTagSample.TouchesTwo, "tag-touch"), (NewTagSample.TouchesNone, "tag-touch-none"), (NewTagSample.TouchesOne, "tag-touch-one"),
            (NewTagSample.TouchesThree, "tag-touch-three"),
        };

        public static IEnumerator Run(UIDocument document, string folder) => InEachWindow(document, folder, (shot, window) => All(document, shot, folder, window));

        private static IEnumerator All(UIDocument document, Shooter shot, string folder, Window window)
        {
            yield return HomesWithLives(document, shot, folder, window);
            yield return LevelsWithInsight(document, shot, folder, window);
            yield return PagesOfStats(document, shot, folder, window);
            yield return FootOfTheSettings(document, shot, folder, window);
            yield return CardsOfPrizes(document, shot, folder, window);
            yield return CardsOfFails(document, shot, folder, window);
            yield return CardsOfNewTags(document, shot, folder, window);
        }

        private static IEnumerator HomesWithLives(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((LivesSample sample, string name) in Homes)
            {
                Navigator navigator = PlayerOver(LivesSamples.Save, DesksOfThePlayer().With(LivesSamples.DeskOf(sample)), folder);
                LivesSamples.Open(sample, navigator);
                ScreenHost host = Host(document, navigator, window);
                yield return Wait(0.9f);
                yield return AtRest(host.Home, StyleNames.PlayButton);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        private static IEnumerator LevelsWithInsight(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((InsightSample sample, string name) in Levels)
            {
                Navigator navigator = PlayerOver(InsightSamples.Save, DesksOfThePlayer().With(InsightSamples.DeskOf(sample)), folder);
                InsightSamples.Open(sample, navigator);
                ScreenHost host = Host(document, navigator, window);
                yield return Settled(host);
                yield return BringAbout(sample, host);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>The stats of each sample's player, reached as a player reaches them; and on the first one's way the settings.</summary>
        private static IEnumerator PagesOfStats(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((StatsSample sample, string name) in Stats)
            {
                Desks desks = StatsSamples.DesksOf(sample, new ResourcesLevelTexts());
                ScreenHost host = Host(document, PlayerOver(StatsSamples.SaveOf(sample), desks, folder), window);
                yield return Settled(host);
                PressAll(host.Home, StyleNames.HomeSettings, 0);
                yield return Settled(host);
                if (sample == StatsSample.Player)
                {
                    yield return shot.Take(window.Name + "-settings");
                }

                PressAll(host.SettingsView, StyleNames.SettingsStats, 0);
                yield return Settled(host);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>
        /// The settings' foot as a release build has it in Europe, whose privacy policy has an address; the slips over it, as they come when
        /// a deletion is asked for, finds no answer, is tried again and is done; the credits; and the languages.
        /// </summary>
        private static IEnumerator FootOfTheSettings(UIDocument document, Shooter shot, string folder, Window window)
        {
            var servers = new SampleAccountServer();
            Desks desks = DesksOfThePlayer().With(AccountSamples.DeskOver(servers)).With(LanguageSamples.Desk()).With(AdSamples.DeskAsking(new SampleAdConsent { HasOptions = true }));
            Navigator navigator = PlayerOver(StatsSamples.SaveOf(StatsSample.Player), desks, folder);
            ScreenHost host = ReleaseHost(document, navigator, window);
            yield return Settled(host);
            PressAll(host.Home, StyleNames.HomeSettings, 0);
            yield return Settled(host);
            LeagueCaptureRun.ScrollToTheEnd(host.SettingsView.Q<ScrollView>());
            yield return Settled(host);
            yield return shot.Take(window.Name + "-settings-foot");

            PressAll(host.SettingsView, StyleNames.SettingsDelete, 0);
            yield return Settled(host);
            yield return shot.Take(window.Name + "-settings-delete");
            PressAll(host.SettingsView, StyleNames.SlipOther, 0);
            servers.Answer(isGone: false);
            yield return Settled(host);
            yield return shot.Take(window.Name + "-settings-offline");
            PressAll(host.SettingsView, StyleNames.ToneAccent, 0);
            servers.Answer(isGone: true);
            yield return Settled(host);
            yield return shot.Take(window.Name + "-settings-deleted");

            PressAll(host.SettingsView, StyleNames.ToneAccent, 0);
            PressAll(host.SettingsView, StyleNames.SettingsCredits, 0);
            yield return Settled(host);
            yield return shot.Take(window.Name + "-credits");

            host.Back();
            yield return Settled(host);
            PressAll(host.SettingsView, StyleNames.SettingsOpening, 0);
            yield return Settled(host);
            yield return shot.Take(window.Name + "-settings-language");
        }

        private static IEnumerator CardsOfPrizes(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((PrizeSample sample, string name) in Prizes)
            {
                Navigator navigator = PlayerOver(DailySamples.Save, PrizeSamples.DesksOf(sample, new ResourcesLevelTexts()), folder);
                navigator.ShowDaily();
                yield return Settled(Host(document, navigator, window));
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>The card of each sample's fail, brought by the level's last move.</summary>
        private static IEnumerator CardsOfFails(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((FailSample sample, string name) in Fails)
            {
                Desks desks = DesksOfThePlayer().With(InsightSamples.DeskOf(InsightSample.EveryChargeHeld));
                Navigator navigator = PlayerOver(FailSamples.SaveOf(sample), desks, folder);
                PieceId last = FailSamples.PlayUpToTheLastMove(sample, navigator);
                ScreenHost host = Host(document, navigator, window);
                yield return Settled(host);
                host.Play.Scene.ScriptSlide(last);
                yield return PlayedOut(host);
                if (sample == FailSample.EarnedRewind)
                {
                    PressAll(host.Play, StyleNames.RescueAd, 0);
                    yield return PlayedOut(host);
                }

                yield return Settled(host);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>The card of each sample's tag, over the level that brings it.</summary>
        private static IEnumerator CardsOfNewTags(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((NewTagSample sample, string name) in NewTags)
            {
                Desks desks = DesksOfThePlayer().With(InsightSamples.DeskOf(InsightSample.EveryChargeHeld)).With(NewTagSamples.DeskOf(sample));
                Navigator navigator = PlayerOver(NewTagSamples.SaveOf(sample), desks, folder);
                navigator.Play();
                ScreenHost host = Host(document, navigator, window);
                yield return Settled(host);
                yield return AFrameOfTheGame(host);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>What the game does in each of its frames, which brings a card over a lot that lies still: a run's screens are not the game's.</summary>
        private static IEnumerator AFrameOfTheGame(ScreenHost host)
        {
            host.EachFrame();
            yield return Settled(host);
        }

        /// <summary>Brings about what the sample shows on its level.</summary>
        private static IEnumerator BringAbout(InsightSample sample, ScreenHost host)
        {
            switch (sample)
            {
                case InsightSample.Due:
                    yield return AFrameOfTheGame(host);
                    break;
                case InsightSample.UsedHere:
                case InsightSample.NoCharge:
                    PressAll(host.Play, StyleNames.Booster, 0);
                    yield return Wait(0.6f);
                    break;
                case InsightSample.OneToEarn:
                case InsightSample.EveryChargeHeld:
                    yield return Win(host);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(sample), sample, "The run has no picture of this sample.");
            }
        }

        /// <summary>Plays the level on screen to its win, faster than the game shows it, and its win card to the end.</summary>
        private static IEnumerator Win(ScreenHost host)
        {
            if (!host.Navigator.Screen.SessionInPlay.TryGet(out GameSession? session))
            {
                yield break;
            }

            yield return SlideOut(host, InsightSamples.WinningOrder(session));
        }

        /// <summary>
        /// Slides these pieces out of the level on screen, one after the other and faster than the game shows it, and waits
        /// until all lies still. It waits for the lot to have dropped in first, as no piece takes a press before.
        /// </summary>
        internal static IEnumerator SlideOut(ScreenHost host, IEnumerable<PieceId> pieces)
        {
            yield return PlayedOut(host);
            foreach (PieceId piece in pieces)
            {
                host.Play.Scene.ScriptSlide(piece);
                yield return PlayedOut(host);
            }

            yield return Settled(host);
        }

        /// <summary>Waits until the screens lie still, faster than the game shows it.</summary>
        private static IEnumerator PlayedOut(ScreenHost host)
        {
            while (!host.IsIdle)
            {
                host.Advance(100f);
                yield return null;
            }
        }

        /// <summary>What the design's player has beside their lives and their Insight: the day's lot still to play, and a duel's result new.</summary>
        private static Desks DesksOfThePlayer()
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(DailySample.NotPlayed, texts);

            return Desks.None.With(daily)
                .With(LeagueSamples.DeskBeside(DailySample.NotPlayed, daily))
                .With(DuelSamples.DeskOf(DuelSample.Page, texts))
                .With(ShopSamples.DeskOf(ShopSample.Page));
        }
    }
}

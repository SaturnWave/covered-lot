using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The screens that every player comes to first, the home, a level and the settings, in the windows the design was drawn in
    /// and in others: their words and plates lie whole in each, and nothing to press lies on a fold. The pages of paper have the
    /// same test beside their own.
    /// </summary>
    [HostileCulture]
    public sealed class EveryWindowTests : PaperScreensFixture
    {
        [Test]
        [LongerInSwedish]
        public void The_home_lies_whole_in_every_window([Values] ShopSample sample) =>
            CheckInEveryWindow(() => AtHome(sample), host => host.Home);

        [Test]
        [LongerInSwedish]
        public void The_home_with_the_day_s_ticket_alone_lies_whole_in_every_window([Values] DailySample sample) =>
            CheckInEveryWindow(() => PlayerWith(sample), host => host.Home);

        [Test]
        [LongerInSwedish]
        public void A_level_lies_whole_in_every_window([Values(1, 7, 12, 20, 28, 44, 60, 90)] int level) =>
            CheckInEveryWindow(() => InPlay(level), host => host.Play);

        /// <summary>The campaign's levels have numbers of up to four digits, and past the last one its home has a note (P15 item 9).</summary>
        [Test]
        [LongerInSwedish]
        public void The_home_at_the_end_of_the_campaign_lies_whole_in_every_window([Values(1083, 1084)] int next) =>
            CheckInEveryWindow(() => OnTheCampaign(next), host => host.Home);

        [Test]
        [LongerInSwedish]
        public void The_campaign_s_last_level_lies_whole_in_every_window()
        {
            CheckInEveryWindow(() => OnTheCampaign(1083), host =>
            {
                host.Navigator.Play();
                host.Repaint();
                Settle(simulate, host);

                return host.Play;
            });
        }

        [Test]
        [LongerInSwedish]
        public void The_settings_lie_whole_in_every_window()
        {
            CheckInEveryWindow(() => PlayerWith(DailySample.Solved), host =>
            {
                Click(simulate, host, host.Home, StyleNames.HomeSettings);

                return host.SettingsView;
            });
        }

        /// <summary>A player of the store's version at this level, with every level before it won.</summary>
        private static Navigator OnTheCampaign(int next) => PlayerOver(
            Enumerable.Range(1, next - 1).Aggregate(
                TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(next)), (save, level) => save.WithLevelWon(new LevelNumber(level), StarRating.Three)),
            Desks.None);

        private static Navigator InPlay(int level)
        {
            Navigator navigator = PlayerWith(DailySample.Solved);
            navigator.ShowLevelList();
            navigator.Open(level);

            return navigator;
        }

        private void CheckInEveryWindow(Func<Navigator> player, Func<ScreenHost, VisualElement> open)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(player(), window);
                faults.AddRange(FaultsOf(open(host), window).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }
    }
}

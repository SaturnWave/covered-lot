using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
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
        public void The_home_lies_whole_in_every_window([Values] ShopSample sample) =>
            CheckInEveryWindow(() => AtHome(sample), host => host.Home);

        [Test]
        public void The_home_with_the_day_s_ticket_alone_lies_whole_in_every_window([Values] DailySample sample) =>
            CheckInEveryWindow(() => PlayerWith(sample), host => host.Home);

        [Test]
        public void A_level_lies_whole_in_every_window([Values(1, 7, 12, 20, 28, 44, 60, 90)] int level) =>
            CheckInEveryWindow(() => InPlay(level), host => host.Play);

        [Test]
        public void The_settings_lie_whole_in_every_window()
        {
            CheckInEveryWindow(() => PlayerWith(DailySample.Solved), host =>
            {
                Click(simulate, host, host.Home, StyleNames.HomeSettings);

                return host.SettingsView;
            });
        }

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

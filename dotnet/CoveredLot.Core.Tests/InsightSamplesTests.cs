using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of Insight show what the approved drawings show (docs/design-q198/STATES-Q228.md, 2.2, and
    /// pick/insight.html): the card that teaches it, its plate with what a press on it says, and what a win gave.
    /// </summary>
    public sealed class InsightSamplesTests
    {
        [Fact]
        public void The_level_teaches_Insight_as_it_begins_to_the_player_who_has_not_got_it()
        {
            Navigator navigator = Opened(InsightSample.Due);

            Assert.Equal(28, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
            Assert.True(navigator.IsInsightDue);
            Assert.False(InsightPlatePicture.Of(navigator).HasValue);
            Assert.All(Enum.GetValues<InsightSample>().Where(sample => sample != InsightSample.Due), sample => Assert.False(Opened(sample).IsInsightDue));
        }

        [Fact]
        public void The_card_says_what_the_design_s_says()
        {
            InsightCardPicture card = InsightCardPicture.WhenTaught;

            Assert.Equal("INSIGHT / Look under one cover. / Once a level. You have 3. / Win covered levels to earn more.", string.Join(" / ", card.Lines.Prepend(card.Sentence).Prepend(card.Heading)));
            Assert.Equal("LiftACover Main TRY IT, Back Plain NOT NOW", DuelWords.PlatesOf(card.Plates));
        }

        [Fact]
        public void The_plate_has_the_charges_of_the_card_once_the_player_is_taught()
        {
            Navigator navigator = Opened(InsightSample.Due);
            navigator.InsightTaught();

            Assert.Equal("3", PlateOf(navigator));
        }

        [Theory]
        [InlineData(InsightSample.UsedHere, "2, dull: One cover a level.")]
        [InlineData(InsightSample.NoCharge, "0, dull: Win covered levels to earn more.")]
        [InlineData(InsightSample.OneToEarn, "1")]
        [InlineData(InsightSample.EveryChargeHeld, "3")]
        public void The_plate_counts_the_charges_and_says_why_it_lifts_no_cover(InsightSample sample, string says) => Assert.Equal(says, PlateOf(Opened(sample)));

        [Fact]
        public void Where_no_cover_is_left_to_lift_the_plate_is_dull_and_a_press_on_it_says_nothing()
        {
            Navigator navigator = Opened(InsightSample.EveryChargeHeld);

            LotPlays.WinAtPar(InPlay(navigator));

            Assert.Equal("3, dull: nothing", PlateOf(navigator));
        }

        [Fact]
        public void Where_no_desk_counts_charges_the_plate_counts_the_level_s_one_Insight()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A));
            navigator.Open(12);
            string unused = PlateOf(navigator);
            GameSession session = InPlay(navigator);
            _ = navigator.UseInsight(session.Entry.Level.Vehicles.First(vehicle => session.IsShownCovered(vehicle.Id)).Id);

            Assert.Equal(("1", "0, dull: One cover a level."), (unused, PlateOf(navigator)));
        }

        [Theory]
        [InlineData(InsightSample.OneToEarn, "+35 GOLD, +1 INSIGHT")]
        [InlineData(InsightSample.EveryChargeHeld, "+35 GOLD")]
        public void The_win_s_ticket_says_what_it_gave(InsightSample sample, string says)
        {
            Navigator navigator = Opened(sample);
            GameSession session = InPlay(navigator);
            string before = EarnedIn(navigator);
            foreach (PieceId piece in InsightSamples.WinningOrder(session))
            {
                _ = session.Tap(piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(("nothing", says), (before, EarnedIn(navigator)));
        }

        [Fact]
        public void A_win_that_pays_nothing_has_no_ticket()
        {
            Navigator navigator = Opened(InsightSample.EveryChargeHeld);
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.Again();
            LotPlays.WinAtPar(InPlay(navigator));

            Assert.True(navigator.WinOnScreen.HasValue);
            Assert.Equal("nothing", EarnedIn(navigator));
        }

        [Fact]
        public void Every_word_of_Insight_keeps_the_rules_of_the_game_s_text()
        {
            Navigator won = Opened(InsightSample.OneToEarn);
            LotPlays.WinAtPar(InPlay(won));
            object[] pictures = Enum.GetValues<InsightSample>().Select(Opened).Select(navigator => InsightPlatePicture.Of(navigator))
                .Where(plate => plate.HasValue).Cast<object>().Append(EarnedPicture.Of(won)).Append(InsightCardPicture.WhenTaught).ToArray();

            Assert.All(PictureStrings.Of(pictures), text => Assert.Empty(CopyRules.BrokenBy(text)));
        }

        private static Navigator Opened(InsightSample sample)
        {
            Navigator navigator = SamplePlayers.WithInsight(sample);
            InsightSamples.Open(sample, navigator);
            return navigator;
        }

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        /// <summary>"0, dull: Win covered levels to earn more."</summary>
        private static string PlateOf(Navigator navigator) => InsightPlatePicture.Of(navigator).TryGet(out InsightPlatePicture? plate)
            ? plate.Count + (plate.IsDull ? ", dull: " + plate.Reason.Or("nothing") : string.Empty)
            : throw new XunitException("The level shows no plate of Insight.");

        private static string EarnedIn(Navigator navigator) => EarnedPicture.Of(navigator).TryGet(out EarnedPicture? earned)
            ? earned.Gold + " " + earned.GoldWord + (earned.Charge.TryGet(out string? charge) ? ", " + charge + " " + earned.ChargeWord : string.Empty)
            : "nothing";
    }
}

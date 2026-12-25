using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Stats;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A player's progress on two linked phones (ProgressDesk, ProgressHere and NavigatorProgress; Q114, docs/play-games.md): the
    /// game on each over the phone's own files, and the module's own code between them. What was reached, bought or spent on one
    /// phone is there on the other once the player comes to it, at home and never under their hands. A phone calls when the
    /// player comes and when they leave, after a purchase and now and then while they play on, and says nothing twice. Whatever
    /// stops on the way, a call, an answer or the phone itself, the player keeps their levels and loses no gold.
    /// </summary>
    public sealed class NavigatorProgressTests
    {
        private const string Get = "GetProgress";
        private const string Keep = "KeepProgress";

        /// <summary>The stars of the player's first 24 levels.</summary>
        private const string Stars = "333323331333323333333323";

        /// <summary>A covered level among them.</summary>
        private const string CoveredLevel = "campaign-jam-0011";

        /// <summary>The pay of a win with three stars: of a plain level, and of a covered one.</summary>
        private static readonly int[] WinsPay = { 25, 35 };

        private readonly MemoryProgressCloud _cloud = new();

        /// <summary>What both phones' clocks read, in seconds.</summary>
        private long _now = 1_798_027_200;

        [Fact]
        public void A_phone_that_is_not_linked_tells_the_server_nothing()
        {
            CampaignPhone phone = Phone("1");
            phone.WinTheNext();
            phone.GetSkin(LotSkin.Brick);
            phone.Game.GoesToTheBackground();
            phone.StartAgain();

            Assert.False(phone.Progress.IsLinked);
            Assert.Empty(phone.Calls);
            Assert.DoesNotContain("link", phone.Folder.Written);
        }

        [Fact]
        public void The_first_phone_to_be_linked_sends_its_progress_at_once()
        {
            CampaignPhone phone = Phone("1");
            phone.WinTheNext();

            phone.Link();

            Assert.Equal(new[] { Get, Keep }, phone.Calls);
            Assert.Equal(
                Option.Some(SampleCopies.Text(next: 1, stars: "3", unaided: "1", isFirstGameOver: true, phones: SampleCopies.Share('1', turn: 1, gold: 0))),
                _cloud.CopyOf(ModuleProgressServer.Player));
            Assert.Equal((2, 25), (phone.Next, phone.Game.Gold.Value));
        }

        [Fact]
        public void A_second_phone_goes_on_where_the_first_one_is_with_all_the_player_has()
        {
            CampaignPhone old = Phone(
                "1",
                CampaignPhone.SaveOf(Stars, gold: 2450),
                ("daily", KeptDailyBooks.Days("2026-12-17", "502135").ToString()),
                ("shop", ShopWith("\"skins\":[\"brick\"],\"skinInUse\":\"brick\"")),
                ("insight", InsightWithACoverOn(CoveredLevel)),
                ("tags", "{\"explained\":[\"not\",\"touches\"],\"format\":\"covered-lot-tags\",\"formatVersion\":1}"));
            old.Link();
            CampaignPhone young = Phone("2");
            young.WinTheNext();

            young.Link();

            Assert.Equal((25, 2450), (young.Next, young.Game.Gold.Value));
            Assert.Equal(StarsOn(old), StarsOn(young));
            Assert.Equal((4, 2), DaysOn(young));
            Assert.Equal((SkinHold.Theirs, LotSkin.Concrete), (HoldOn(young, LotSkin.Brick), young.Game.SkinInUse));
            Assert.Equal(old.Folder.TextOf("tags"), young.Folder.TextOf("tags"));
            Assert.Equal(CoveredOn(old), CoveredOn(young));
            Assert.True(CoveredOn(young) is var (levels, withoutInsight) && levels == withoutInsight + 1);
            Assert.Equal(Option.Some(InsightStock.WhenTaught.Charges), ChargesOn(young));
        }

        [Fact]
        public void What_was_won_on_one_phone_is_there_once_the_player_comes_to_the_other()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;

            young.Game.ComesToTheFront();

            Assert.Equal((26, 26), (old.Next, young.Next));
            Assert.Contains(young.Game.Gold.Value - 2450, WinsPay);
            Assert.Equal(old.Game.Gold, young.Game.Gold);
        }

        [Fact]
        public void Home_says_that_it_has_changed_only_when_something_came()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            int linked = young.Changes;
            _now += 3600;
            young.Game.ComesToTheFront();
            int nothingCame = young.Changes;
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;
            young.Game.ComesToTheFront();

            Assert.Equal((linked, linked + 1), (nothingCame, young.Changes));
        }

        [Fact]
        public void What_comes_while_a_level_is_in_play_waits_until_the_player_is_home()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;
            young.Game.Play();

            young.Game.ComesToTheFront();
            (bool isInPlay, int gold) = (young.Game.Screen is AppScreen.Playing, young.Game.Gold.Value);
            young.Game.BackToList();

            Assert.Equal((true, 2450), (isInPlay, gold));
            Assert.Equal((26, old.Game.Gold), (young.Next, young.Game.Gold));
        }

        /// <summary>Both phones win Level 25, whose gold counts once, and this one wins Level 26 too before it hears of the other's.</summary>
        [Fact]
        public void What_the_player_wins_while_an_answer_is_on_its_way_is_not_lost_to_it()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;
            young.Server.Line.HoldsAnswers = true;
            young.Game.ComesToTheFront();
            young.WinTheNext();
            young.WinTheNext();
            int gold = young.Game.Gold.Value;

            young.Server.Line.LetOneAnswerCome();

            Assert.Equal((27, gold), (young.Next, young.Game.Gold.Value));
        }

        [Fact]
        public void What_came_from_the_other_phone_is_not_sent_back()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;
            young.Game.ComesToTheFront();
            young.Calls.Clear();

            young.Game.GoesToTheBackground();

            Assert.Equal(26, young.Next);
            Assert.Empty(young.Calls);
        }

        /// <summary>
        /// The other phone has an update with more levels. They are not this one's to play, and the wins there are not lost to it
        /// either, whatever it keeps after that.
        /// </summary>
        [Fact]
        public void Wins_of_levels_that_only_a_newer_version_has_are_kept_for_it()
        {
            _cloud.Keep(ModuleProgressServer.Player, SampleCopies.Read(SampleCopies.Text(next: 1200, stars: new string('3', 1200))));
            CampaignPhone phone = Phone("1");
            phone.Link();
            Option<LevelNumber> next = phone.Home.Next;
            phone.Game.ChangeSettings(phone.Game.Settings.WithSlideBy(SlideBy.Tap));
            _cloud.Delete(ModuleProgressServer.Player);

            phone.StartAgain();

            Assert.Equal(Option.None<LevelNumber>(), next);
            Assert.Equal((1200, 1200), (Kept().Levels.Next.Value, Kept().Levels.WonBefore));
        }

        /// <summary>The other phone stands at a level that this version has no more.</summary>
        [Fact]
        public void A_place_without_a_level_here_leads_on_to_the_next_level_there_is()
        {
            int gap = Array.IndexOf(ShippedCampaign.Index.Slots.ToArray(), SlotKind.Empty);
            _cloud.Keep(ModuleProgressServer.Player, SampleCopies.Read(SampleCopies.Text(next: gap, stars: new string('3', gap))));
            CampaignPhone phone = Phone("1");

            phone.Link();

            // The slots before the first gap are the levels from 1 on.
            Assert.Equal(gap + 1, phone.Next);
        }

        [Fact]
        public void Gold_spent_on_one_phone_is_spent_on_the_other_and_what_it_bought_is_there_too()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.GetSkin(LotSkin.Brick);
            old.Game.GoesToTheBackground();
            _now += 3600;

            young.Game.ComesToTheFront();

            Assert.Equal((350, 350), (old.Game.Gold.Value, young.Game.Gold.Value));
            Assert.Equal(SkinHold.Theirs, HoldOn(young, LotSkin.Brick));
        }

        [Fact]
        public void The_same_gold_spent_on_both_phones_leaves_none_and_no_debt()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.GetSkin(LotSkin.Brick);
            young.GetSkin(LotSkin.Asphalt);

            foreach (CampaignPhone phone in new[] { old, young, old, young })
            {
                phone.Game.GoesToTheBackground();
                _now += 3600;
                phone.Game.ComesToTheFront();
            }

            Assert.Equal((0, 0), (old.Game.Gold.Value, young.Game.Gold.Value));
            Assert.Equal((SkinHold.InUse, SkinHold.Theirs), (HoldOn(old, LotSkin.Brick), HoldOn(old, LotSkin.Asphalt)));
            Assert.Equal((SkinHold.Theirs, SkinHold.InUse), (HoldOn(young, LotSkin.Brick), HoldOn(young, LotSkin.Asphalt)));
            young.WinTheNext();
            Assert.Contains(young.Game.Gold.Value, WinsPay);
        }

        [Fact]
        public void While_the_player_plays_on_what_they_win_is_sent_every_half_hour_as_they_come_home()
        {
            CampaignPhone phone = Linked();
            phone.WinTheNext();
            _now += (30 * 60) - 1;
            phone.WinTheNext();
            int before = phone.Calls.Count;
            _now += 1;
            phone.WinTheNext();
            int then = phone.Calls.Count;
            phone.WinTheNext();

            Assert.Equal((0, 1, 1), (before, then, phone.Calls.Count));
        }

        [Fact]
        public void A_player_who_comes_home_with_nothing_new_sends_nothing_however_long_ago_the_last_call_was()
        {
            CampaignPhone phone = Linked();
            _now += 30 * 60;

            phone.Game.ShowShop();
            phone.Game.LeaveShop();

            Assert.Empty(phone.Calls);
        }

        [Fact]
        public void As_the_player_leaves_the_game_what_has_changed_is_sent_and_nothing_is_said_twice()
        {
            CampaignPhone phone = Linked();
            phone.Game.GoesToTheBackground();
            int unchanged = phone.Calls.Count;
            phone.WinTheNext();
            phone.Game.GoesToTheBackground();
            phone.Game.GoesToTheBackground();

            Assert.Equal((0, 1), (unchanged, phone.Calls.Count));
        }

        /// <summary>The answer to what the phone sent came in the level, where nothing is taken in yet.</summary>
        [Fact]
        public void A_player_who_leaves_from_a_level_says_nothing_again_that_the_server_has()
        {
            CampaignPhone phone = Linked();
            phone.WinTheNext();
            phone.Server.Line.HoldsAnswers = true;
            phone.Game.GoesToTheBackground();
            phone.Game.Play();
            phone.Server.Line.LetOneAnswerCome();

            phone.Game.GoesToTheBackground();

            Assert.Equal(new[] { Keep }, phone.Calls);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData((30 * 60) - 1, 0)]
        [InlineData(30 * 60, 1)]
        [InlineData(-60, 1)]
        public void A_player_who_comes_back_after_half_an_hour_is_asked_after_at_the_server(int secondsLater, int calls)
        {
            CampaignPhone phone = Linked();
            _now += secondsLater;

            phone.Game.ComesToTheFront();

            Assert.Equal(calls, phone.Calls.Count);
        }

        [Fact]
        public void A_game_that_starts_always_asks_and_goes_on_with_its_link()
        {
            CampaignPhone phone = Linked();

            phone.StartAgain();

            Assert.True(phone.Progress.IsLinked);
            Assert.Equal(new[] { Keep }, phone.Calls);
        }

        [Fact]
        public void What_the_player_has_paid_for_is_sent_at_once()
        {
            CampaignPhone phone = Linked();
            phone.Game.ShowShop();

            phone.Game.Buy(StoreProduct.SmallGold);

            PhoneShare share = ShareOf('1');
            Assert.Equal(new[] { Keep }, phone.Calls);
            Assert.Equal((2, 199L), (share.Turn, share.Spent.MinorUnits));
            Assert.Equal(3050, phone.Game.Gold.Value);
        }

        [Fact]
        public void What_they_paid_for_while_a_call_was_under_way_is_sent_as_soon_as_they_are_home()
        {
            CampaignPhone phone = Linked();
            phone.Server.Line.HoldsAnswers = true;
            _now += 3600;
            phone.Game.ComesToTheFront();
            phone.Game.ShowShop();
            phone.Game.Buy(StoreProduct.SmallGold);
            phone.Server.Line.LetOneAnswerCome();
            int inTheShop = phone.Calls.Count;

            phone.Game.LeaveShop();

            Assert.Equal((1, 2), (inTheShop, phone.Calls.Count));
            Assert.Equal(199L, ShareOf('1').Spent.MinorUnits);
        }

        /// <summary>K24: the ads end by themselves once the player's purchases come to the price of Remove Ads, on whichever phones they were made.</summary>
        [Fact]
        public void What_was_paid_on_both_phones_together_ends_the_ads_on_both()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            Buy(old, StoreProduct.SmallGold);
            Buy(young, StoreProduct.SmallGold);
            bool before = AreAdsGone(old) || AreAdsGone(young);
            Buy(young, StoreProduct.SmallGold);
            _now += 3600;

            old.Game.ComesToTheFront();

            Assert.False(before);
            Assert.Equal((true, true), (AreAdsGone(old), AreAdsGone(young)));
            Assert.Equal((4250, 4250), (old.Game.Gold.Value, young.Game.Gold.Value));
        }

        /// <summary>Neither phone has come to the price by itself, and neither knew of the other's purchases as it made its own.</summary>
        [Fact]
        public void What_was_paid_on_both_phones_without_a_connection_ends_the_ads_once_one_hears_of_the_other()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.Server.Line.IsOffline = true;
            Buy(old, StoreProduct.SmallGold);
            Buy(young, StoreProduct.SmallGold);
            Buy(young, StoreProduct.SmallGold);
            bool before = AreAdsGone(old) || AreAdsGone(young);
            old.Server.Line.IsOffline = false;
            _now += 3600;

            old.Game.ComesToTheFront();

            Assert.False(before);
            Assert.True(AreAdsGone(old));
        }

        /// <summary>One phone's purchases had come to the price that Remove Ads had then, $2.99. Both together are short of today's, $4.99.</summary>
        [Fact]
        public void Ads_that_have_ended_on_a_phone_stay_away_when_gold_bought_on_another_comes()
        {
            CampaignPhone old = Phone("1", CampaignPhone.SaveOf(Stars, gold: 2450),
                ("shop", ShopWith("\"skins\":[],\"skinInUse\":\"concrete\",\"adsRemovedBySpend\":true,\"spentCents\":299")));
            old.Link();
            CampaignPhone young = Phone("2");
            young.Link();
            Buy(young, StoreProduct.SmallGold);
            _now += 3600;

            old.Game.ComesToTheFront();

            Assert.Equal(2450 + 600, old.Game.Gold.Value);
            Assert.Equal((true, true), (AreAdsGone(old), AreAdsGone(young)));
        }

        /// <summary>The store brings the starter pack and Remove Ads to each of the player's phones by itself, so no phone tells of them. The pack's gold came once.</summary>
        [Fact]
        public void What_was_bought_to_last_comes_to_the_other_phone_from_the_store_alone()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            long before = ShareOf('1').Gold.Value;
            Buy(old, StoreProduct.StarterPack);
            Buy(old, StoreProduct.RemoveAds);
            _now += 3600;

            young.Game.ComesToTheFront();

            PhoneShare share = ShareOf('1');
            Assert.Equal((before + 1200, 0L, AdEntitlement.Standard), (share.Gold.Value, share.Spent.MinorUnits, share.Ads));
            Assert.Equal((2450 + 1200, true, false), (young.Game.Gold.Value, AreAdsGone(old), AreAdsGone(young)));
        }

        [Fact]
        public void A_call_that_does_not_get_through_is_made_again()
        {
            CampaignPhone phone = Linked();
            phone.WinTheNext();
            phone.Server.Line.IsOffline = true;
            phone.Game.GoesToTheBackground();
            phone.Server.Line.IsOffline = false;

            phone.Game.ComesToTheFront();

            Assert.Equal(new[] { Keep, Keep }, phone.Calls);
            Assert.Equal(25, Kept().Levels.Next.Value);
        }

        [Fact]
        public void An_answer_that_is_lost_on_its_way_counts_nothing_twice()
        {
            CampaignPhone phone = Linked();
            phone.GetSkin(LotSkin.Brick);
            phone.Server.Line.LosesAnswers = true;
            phone.Game.GoesToTheBackground();
            int turn = ShareOf('1').Turn;
            phone.Server.Line.LosesAnswers = false;

            phone.Game.ComesToTheFront();

            Assert.Equal((2, 2), (turn, ShareOf('1').Turn));
            Assert.Equal(350, phone.Game.Gold.Value);
        }

        /// <summary>
        /// A backup brings an older save back, or the last write never reached the phone's memory: the server knows more of the
        /// phone than it does itself. The gold that the lost save had spent is there again, as it was in the save that came back.
        /// </summary>
        [Fact]
        public void A_phone_whose_save_is_older_than_what_it_sent_goes_on_under_a_new_name_and_takes_no_gold()
        {
            CampaignPhone phone = Phone("12", CampaignPhone.SaveOf(Stars, gold: 2450));
            phone.Link();
            string older = phone.Folder.TextOf("save").Or(string.Empty);
            phone.WinTheNext();
            phone.GetSkin(LotSkin.Brick);
            phone.Game.GoesToTheBackground();
            phone.Folder.Put("save", older);

            phone.StartAgain();
            phone.Game.GoesToTheBackground();

            Assert.Equal((26, SkinHold.InUse), (phone.Next, HoldOn(phone, LotSkin.Brick)));
            Assert.Equal(2450, phone.Game.Gold.Value);
            Assert.Equal(new[] { CampaignPhone.IdOf('1'), CampaignPhone.IdOf('2') }, Kept().Phones.All.Select(share => share.Phone));
        }

        /// <summary>
        /// The phone's battery runs out at the first write of taking the other's progress in, at the second, and so on. Started
        /// again, it comes to all that is the player's, and to no less gold, and so does the other phone.
        /// </summary>
        [Fact]
        public void A_phone_that_stops_at_any_write_of_what_it_takes_in_comes_to_the_same_and_takes_no_gold()
        {
            (string[] writes, int gold) = LinkAfterTheOther(stopAfter: Option.None<int>());
            Assert.Equal(new[] { "link", "save", "daily", "shop", "insight", "tags", "link" }, writes.Take(7));

            // The old phone's gold and the pay of the three days that only the new one has solved, and what the new one had beyond
            // the pay of its two levels and four days.
            Assert.Equal(2450 + 90 + (700 - 50 - 100), gold);
            Assert.All(Enumerable.Range(0, writes.Length), write => Assert.True(LinkAfterTheOther(Option.Some(write)).Gold >= gold));
        }

        [Fact]
        public void Once_their_online_data_is_deleted_a_phone_keeps_what_it_has_and_sends_nothing_more()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.GetSkin(LotSkin.Brick);
            _cloud.Delete(ModuleProgressServer.Player);
            old.Calls.Clear();

            old.Game.DeleteOnlineData(_ => { });
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            old.StartAgain();

            Assert.False(old.Progress.IsLinked);
            Assert.Empty(old.Calls);
            Assert.Equal((26, SkinHold.InUse), (old.Next, HoldOn(old, LotSkin.Brick)));
            Assert.Contains(old.Game.Gold.Value - 350, WinsPay);
            Assert.False(_cloud.CopyOf(ModuleProgressServer.Player).HasValue);
            Assert.True(young.Progress.IsLinked);
        }

        /// <summary>The player has their data deleted while the phone waits for an answer, which then speaks of a link that is no more.</summary>
        [Fact]
        public void An_answer_that_comes_once_the_link_has_ended_changes_nothing()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;
            young.Server.Line.HoldsAnswers = true;
            young.Game.ComesToTheFront();
            young.Game.DeleteOnlineData(_ => { });

            young.Server.Line.LetOneAnswerCome();

            Assert.Equal((false, 25, 2450), (young.Progress.IsLinked, young.Next, young.Game.Gold.Value));
        }

        [Fact]
        public void A_later_link_does_not_wait_for_an_answer_to_a_call_of_the_one_before()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            old.WinTheNext();
            old.Game.GoesToTheBackground();
            _now += 3600;
            young.Server.Line.HoldsAnswers = true;
            young.Game.ComesToTheFront();
            young.Game.DeleteOnlineData(_ => { });
            young.Calls.Clear();

            young.Link();
            young.Server.Line.LetOneAnswerCome();
            int afterTheOldAnswer = young.Next;
            young.Server.Line.LetOneAnswerCome();

            Assert.Equal((Get, 25, 26), (Assert.Single(young.Calls.Take(1)), afterTheOldAnswer, young.Next));
        }

        /// <summary>A charge spent on one phone is not spent on the other, nor given back by it.</summary>
        [Fact]
        public void The_charges_of_Insight_stay_each_phone_s_own()
        {
            CampaignPhone old = Phone("1", CampaignPhone.SaveOf(Stars, gold: 2450), ("insight", InsightWithACoverOn(CoveredLevel)));
            old.Link();
            CampaignPhone young = Phone("2");
            young.Link();
            young.WinTheNext();
            young.Game.GoesToTheBackground();
            _now += 3600;

            old.Game.ComesToTheFront();

            Assert.Equal(26, old.Next);
            Assert.Equal((Option.Some(1), Option.Some(InsightStock.WhenTaught.Charges)), (ChargesOn(old), ChargesOn(young)));
        }

        [Fact]
        public void A_later_link_counts_nothing_twice()
        {
            (CampaignPhone old, CampaignPhone young) = TwoPhones();
            _cloud.Delete(ModuleProgressServer.Player);
            old.Game.DeleteOnlineData(_ => { });
            young.Game.DeleteOnlineData(_ => { });
            young.GetSkin(LotSkin.Brick);

            young.Link();
            old.Link();

            Assert.Equal((350, 350), (young.Game.Gold.Value, old.Game.Gold.Value));
            Assert.Equal(2, Kept().Phones.All.Count);
        }

        [Fact]
        public void A_phone_that_is_one_too_many_for_the_copy_stays_as_it_is()
        {
            string share = SampleCopies.Share('0', turn: 1, gold: 0);
            string[] shares = Enumerable.Range(0, PhoneShares.Most)
                .Select(number => share.Replace(SampleCopies.Phone('0'), number.ToString("x32", CultureInfo.InvariantCulture), StringComparison.Ordinal))
                .ToArray();
            _cloud.Keep(ModuleProgressServer.Player, SampleCopies.Read(SampleCopies.Text(next: 30, stars: "3", phones: string.Join(",", shares))));
            CampaignPhone phone = Phone("f", CampaignPhone.SaveOf(Stars, gold: 2450));

            phone.Link();
            phone.Game.GoesToTheBackground();

            Assert.Equal((25, 2450), (phone.Next, phone.Game.Gold.Value));
            Assert.All(phone.Calls, call => Assert.Equal(Get, call));
            Assert.Equal(PhoneShares.Most, Kept().Phones.All.Count);
        }

        /// <summary>The greybox test's saves are of other packs, and the owner's stars of levels picked out of their order.</summary>
        [Fact]
        public void Only_a_player_of_the_campaign_has_a_copy_kept()
        {
            var server = new ModuleProgressServer(_cloud);
            var folder = new PhoneFolder();
            folder.Put("link", "{\"format\":\"covered-lot-link\",\"formatVersion\":1,\"link\":\"met\",\"phone\":\"" + SampleCopies.Phone('1') + "\"}");
            var owner = new Navigator(
                new MemorySaves(TestSave.Of(new TestPlayer.Owner(ShippedPack.Campaign), new LevelNumber(25))),
                pack => LevelCatalogue.Load(new DiskLevelTexts(), pack),
                new OwnerCode(OwnerCode.Sha256Of("TESTOWNER2345678")),
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(),
                new LaterAnalyst(),
                Desks.None.With(DeskOver(folder, server, FakeLevelTexts.Shipped())));

            owner.ComesToTheFront();
            owner.GoesToTheBackground();

            Assert.Empty(server.Line.Calls);
        }

        [Fact]
        public void A_game_whose_campaign_does_not_read_sends_nothing()
        {
            var server = new ModuleProgressServer(_cloud);
            ProgressDesk desk = DeskOver(new PhoneFolder(), server, FakeLevelTexts.Shipped().WithoutCampaignFile("campaign-jam/index.json"));
            TestSave save = TestSave.Start(new TestPlayer.StorePlayer());

            desk.Linked(save);
            desk.ComesToTheFront(save);
            desk.GoesToTheBackground(save);
            desk.ComesHome(save);

            Assert.Empty(server.Line.Calls);
            Assert.False(desk.TakeIn(save).HasValue);
        }

        private CampaignPhone Phone(string names, params (string File, string Text)[] files) => new(_cloud, () => new UtcInstant(_now), names, files);

        /// <summary>A player's one phone, at Level 25 with 2,450 gold, linked and up to date, with its calls forgotten.</summary>
        private CampaignPhone Linked()
        {
            CampaignPhone phone = Phone("1", CampaignPhone.SaveOf(Stars, gold: 2450));
            phone.Link();
            phone.Calls.Clear();
            return phone;
        }

        /// <summary>The same player's phone and a new one, both linked: Level 25 and 2,450 gold on each.</summary>
        private (CampaignPhone Old, CampaignPhone Young) TwoPhones()
        {
            CampaignPhone old = Linked();
            CampaignPhone young = Phone("2");
            young.Link();
            Assert.Equal((25, 2450), (young.Next, young.Game.Gold.Value));
            return (old, young);
        }

        /// <summary>
        /// Links a phone, on which the player has won, bought and solved things of its own, after another of theirs, and has it
        /// stop after so many writes, or not at all. Whichever it is, both phones come to all that either had. Returns the files
        /// that the phone wrote, and the player's gold.
        /// </summary>
        private static (string[] Written, int Gold) LinkAfterTheOther(Option<int> stopAfter)
        {
            var cloud = new MemoryProgressCloud();
            long now = 1_798_027_200;
            CampaignPhone old = new(
                cloud,
                () => new UtcInstant(now),
                "1",
                CampaignPhone.SaveOf(Stars, gold: 2450),
                ("daily", KeptDailyBooks.Days("2026-12-17", "555").ToString()),
                ("shop", ShopWith("\"skins\":[\"brick\"],\"skinInUse\":\"concrete\"")),
                ("insight", InsightWithACoverOn(CoveredLevel)),
                ("tags", "{\"explained\":[\"not\"],\"format\":\"covered-lot-tags\",\"formatVersion\":1}"));
            old.Link();
            CampaignPhone young = new(
                cloud,
                () => new UtcInstant(now),
                "23",
                CampaignPhone.SaveOf("33", gold: 700),
                ("daily", KeptDailyBooks.Days("2026-12-19", "3555").ToString()),
                ("shop", ShopWith("\"skins\":[\"asphalt\"],\"skinInUse\":\"concrete\"")));
            if (stopAfter.TryGet(out int writes))
            {
                young.Folder.StopAfter(writes);
                _ = Assert.IsType<OperationCanceledException>(Record.Exception(young.Link));
                young.StartAgain();
                if (!young.Progress.IsLinked)
                {
                    young.Link();
                }
            }
            else
            {
                young.Link();
            }

            young.Game.GoesToTheBackground();
            now += 3600;
            old.Game.ComesToTheFront();

            Assert.All(new[] { old, young }, phone =>
            {
                Assert.Equal((25, 6), (phone.Next, DaysOn(phone).Solved));
                Assert.Equal(StarsOn(old), StarsOn(phone));
                Assert.Equal((SkinHold.Theirs, SkinHold.Theirs), (HoldOn(phone, LotSkin.Brick), HoldOn(phone, LotSkin.Asphalt)));
                Assert.Equal(CoveredOn(old), CoveredOn(phone));
                Assert.Equal(old.Folder.TextOf("tags"), phone.Folder.TextOf("tags"));
            });
            Assert.Equal(old.Game.Gold, young.Game.Gold);
            return (young.Folder.Written.ToArray(), young.Game.Gold.Value);
        }

        private static ProgressDesk DeskOver(PhoneFolder folder, IProgressServer server, ILevelTexts texts)
        {
            var noon = new UtcInstant(1_798_027_200);
            return new ProgressDesk(
                folder.Link,
                server,
                new ProgressHere(
                    new CampaignSaves(folder.Save, texts),
                    KeptDailyBooks.DeskOfAPlayerNewToIt(),
                    new ShopDesk(folder.Shop, new ScriptedStore(), () => noon),
                    new InsightDesk(folder.Insight),
                    new TagDesk(folder.Tags)),
                () => noon,
                () => CampaignPhone.IdOf('1'));
        }

        private static string ShopWith(string skins) =>
            "{\"format\":\"covered-lot-shop\",\"formatVersion\":1," + skins + ",\"starterPack\":\"seen\",\"adsRemoved\":false}";

        /// <summary>The Insight of a player who was taught it, holds one charge, and had it lift a cover on the level before they had won it.</summary>
        private static string InsightWithACoverOn(string level) =>
            "{\"format\":\"covered-lot-insight\",\"formatVersion\":1,\"stock\":{\"charges\":1,\"winsTowardNext\":0},\"covers\":[{\"level\":\"" + level
            + "\",\"board\":\"" + new string('a', 64) + "\",\"vehicle\":0}]}";

        private static void Buy(CampaignPhone phone, StoreProduct product)
        {
            phone.Game.ShowShop();
            phone.Game.Buy(product);
            phone.Game.CloseShopNotice();
            phone.Game.LeaveShop();
        }

        private static ShopPage ShopOn(CampaignPhone phone)
        {
            phone.Game.ShowShop();
            ShopPage page = Assert.IsType<AppScreen.Shop>(phone.Game.Screen).Page;
            phone.Game.LeaveShop();
            return page;
        }

        private static SkinHold HoldOn(CampaignPhone phone, LotSkin skin) =>
            ShopOn(phone).HoldOf(skin).TryGet(out SkinHold hold) ? hold : throw new XunitException("The skin is not in the shop.");

        private static bool AreAdsGone(CampaignPhone phone) => ShopOn(phone).AdsRemoved;

        private static string StarsOn(CampaignPhone phone) => string.Concat(Enumerable.Range(1, phone.Next - 1)
            .Select(level => phone.Home.Stars.Of(new LevelNumber(level)).TryGet(out StarRating stars) ? (char)('0' + (int)stars) : '0'));

        private static PlayerStats StatsOn(CampaignPhone phone) =>
            phone.Game.Stats.TryGet(out PlayerStats? stats) ? stats : throw new XunitException("The phone has no stats.");

        /// <summary>The days the player has solved, and how many of them in a row up to today or yesterday.</summary>
        private static (int Solved, int Running) DaysOn(CampaignPhone phone)
        {
            DailyCounts counts = Assert.IsType<DailyStats.Totals>(StatsOn(phone).Daily).Counts;
            return (counts.Solved, counts.Running);
        }

        /// <summary>The covered levels won, and how many of them without Insight.</summary>
        private static (int Levels, int WithoutInsight) CoveredOn(CampaignPhone phone) =>
            StatsOn(phone).Covered.TryGet(out CoveredWins? wins) ? (wins.Levels, wins.WithoutInsight) : (0, 0);

        private static Option<int> ChargesOn(CampaignPhone phone) => new InsightDesk(phone.Folder.Insight).Charges;

        private ProgressCopy Kept() => SampleCopies.Read(_cloud.CopyOf(ModuleProgressServer.Player).Or(string.Empty));

        private PhoneShare ShareOf(char phone) =>
            Kept().Phones.Of(CampaignPhone.IdOf(phone)).TryGet(out PhoneShare? share) ? share : throw new XunitException("The copy has no share of the phone.");
    }
}

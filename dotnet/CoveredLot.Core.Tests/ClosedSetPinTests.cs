using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Data;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Sounds;
using CoveredLot.Core.Stats;
using CoveredLot.Core.Tags;
using PuzzleCore.Jam;
using PuzzleCore.Packs;
using PuzzleCore.Play;
using PuzzleCore.Rules;
using PuzzleCore.Search;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The closed sets Core switches over or makes (design section 8.4), pinned case by case, so that a case the engine
    /// adds at a later sync fails here, by name, instead of reaching a discard arm on a phone: the engine's results and
    /// events that the catalogue, the session and the pictures switch over, the values their cases carry (FailKind,
    /// InvalidReason), the sets that the pictures and the copy switch over (Facing, AheadRelation, LotClue, and the
    /// debug overlay's DeductionRung and FailCause), and Core's own. The enums are pinned with their values, the
    /// engine's of which grow only at the end, and Core's own TileMark, Refusal, DailyRefusal, DailyEnd, DailyMark,
    /// DailyNotice, StreakSwitch, LeavingTheTry, RowDayPlace, DayHole, SlipAct, SlipPlateLook, ServersStub, LeagueKind, LeagueBand,
    /// LeagueMembership, LeagueSwitch, LeagueWayBack, DuelNotice, OpponentBlock, DuelLine, LinesSwitch, DuelSide, DuelWay, DuelEndedAct,
    /// ReplayMoveState, LotSkin, StoreProduct, PurchaseState, StarterPackMark, StarterPackOffer, SkinHold,
    /// ShopNotice, Swatch, SlotKind, Language, AdKind, RewardedAdEnd, TestAd, DevCulture, SmokeFailure, DevRun, DailySample, LeagueSample, DuelSample,
    /// ShopSample, LivesSample, InsightStanding, InsightSample, StatsSample, PrizeSample, FailSample, NewTagSample, TagKind, ParPathFailure,
    /// SlideBy, Motion, SoundSwitch, MusicSwitch, MusicLevel, WindowForm, WindowOrientation, TicketForm, FailCardForm,
    /// ScreenLayout, StatisticsAnswer, AttemptRecords, LinkState, LinkAnswer, PlayGamesLink and GameModule too; the engine's result
    /// hierarchies by every type of its assembly that derives from them, a generic one through its generic definition; Core's
    /// own hierarchies also by their private constructors, which keep any other assembly from adding a case, and by the cases'
    /// constructors, none of them public, since only Core makes them.
    /// </summary>
    public sealed class ClosedSetPinTests
    {
        private const BindingFlags AnyInstanceConstructor = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Fact]
        public void FailKind_has_exactly_these_two_values_in_this_order()
        {
            AssertValues<FailKind>("NoLegalMove", "SlotsFull");
        }

        [Fact]
        public void InvalidReason_has_exactly_these_nine_values_in_this_order()
        {
            AssertValues<InvalidReason>(
                "IllegalMove", "SpareOutsideFail", "SecondSpare", "RewindOutsideFail", "RewindOutOfRange", "BoosterInCompetitiveMode",
                "InsightLimit", "ActionAfterEnd", "InsightUnavailable");
        }

        [Fact]
        public void Facing_has_exactly_these_four_values_in_this_order()
        {
            AssertValues<Facing>("North", "East", "South", "West");
        }

        [Fact]
        public void AheadRelation_has_exactly_these_two_values_in_this_order()
        {
            AssertValues<AheadRelation>("Same", "Differs");
        }

        [Fact]
        public void DeductionRung_has_exactly_the_values_D1_D2_and_D3_in_this_order()
        {
            AssertValues<DeductionRung>("D1", "D2", "D3");
        }

        [Fact]
        public void FailCause_has_exactly_the_cases_Capacity_Deduction_and_Unknown()
        {
            AssertEngineCases(typeof(FailCause), "Capacity", "Deduction", "Unknown");
        }

        [Fact]
        public void StepResult_of_ExitRejection_has_exactly_the_cases_Done_Illegal_and_Refused()
        {
            AssertGenericEngineCases(typeof(StepResult<ExitRejection>), "Done", "Illegal", "Refused");
        }

        [Fact]
        public void ExitRejection_has_exactly_the_cases_NotInLot_NotInPlay_and_Blocked()
        {
            AssertEngineCases(typeof(ExitRejection), "Blocked", "NotInLot", "NotInPlay");
        }

        [Fact]
        public void Blocker_has_exactly_the_cases_Piece_and_Pillar()
        {
            AssertEngineCases(typeof(Blocker), "Piece", "Pillar");
        }

        [Fact]
        public void Outcome_has_exactly_the_cases_InPlay_Won_and_Failed()
        {
            AssertEngineCases(typeof(Outcome), "Failed", "InPlay", "Won");
        }

        [Fact]
        public void PuzzleEvent_has_exactly_its_seven_cases()
        {
            AssertEngineCases(typeof(PuzzleEvent), "CoverLifted", "Exited", "Failed", "Rewound", "SetCleared", "SpareAdded", "Won");
        }

        [Fact]
        public void LotClue_has_exactly_the_cases_Not_Ahead_and_Touch()
        {
            AssertEngineCases(typeof(LotClue), "Ahead", "Not", "Touch");
        }

        [Fact]
        public void TapFeedback_is_closed_with_exactly_the_cases_None_Moved_Bumped_and_Ignored()
        {
            AssertCoreCases(typeof(TapFeedback), "Bumped", "Ignored", "Moved", "None");
        }

        [Fact]
        public void LotTextProblem_has_exactly_these_ten_values_in_this_order()
        {
            AssertValues<LotTextProblem>(
                "WrongHeader", "UnsupportedRulesVersion", "MissingOrMisplacedLine", "BadNumber", "BadSize", "BadVehicle", "BadColour",
                "BadCover", "BadClue", "TrailingText");
        }

        [Fact]
        public void LoadProblem_has_exactly_these_thirteen_values_in_this_order()
        {
            AssertValues<LoadProblem>(
                "BlockingCycle", "PillarBlocksPath", "AheadWithoutBlocker", "ColourTotalNotMultipleOfThree", "BayCountOutOfRange",
                "PieceOutOfLot", "PiecesOverlap", "SizeOutOfRange", "VehicleCountOutOfRange", "PiecesNotInAnchorOrder",
                "PillarOutOfLot", "UnknownPiece", "ClueOnOpenVehicle");
        }

        [Fact]
        public void LotTextResult_has_exactly_the_cases_Read_and_Malformed()
        {
            AssertEngineCases(typeof(LotTextResult), "Malformed", "Read");
        }

        [Fact]
        public void LoadResult_has_exactly_the_cases_Loaded_and_Rejected()
        {
            AssertEngineCases(typeof(LoadResult), "Loaded", "Rejected");
        }

        [Fact]
        public void PresentationReadResult_has_exactly_the_cases_Read_UnsupportedVersion_and_Invalid()
        {
            AssertEngineCases(typeof(PresentationReadResult), "Invalid", "Read", "UnsupportedVersion");
        }

        [Fact]
        public void PeakParResult_has_exactly_the_cases_Found_Unsolvable_and_BudgetExceeded()
        {
            AssertEngineCases(typeof(PeakParResult), "BudgetExceeded", "Found", "Unsolvable");
        }

        [Fact]
        public void EntryTitle_is_closed_with_exactly_the_cases_Daily_Duel_Example_and_Numbered()
        {
            AssertCoreCases(typeof(EntryTitle), "Daily", "Duel", "Example", "Numbered");
        }

        [Fact]
        public void CatalogueProblem_is_closed_with_exactly_its_nine_cases()
        {
            AssertCoreCases(typeof(CatalogueProblem),
                "AnotherPack", "ExamplePeakParNotFound", "IndexUnreadable", "LevelRejected", "LevelTextMalformed", "LevelTextMissing", "NotAJamPack",
                "PeakParMissing", "PresentationUnreadable");
        }

        [Fact]
        public void TestForm_has_exactly_A_and_B_with_their_pack_ids()
        {
            Assert.Equal(new[] { "A", "B" }, Enum.GetNames<TestForm>());
            Assert.Equal(new[] { TestForm.A, TestForm.B }, TestForms.All);
            Assert.Equal(new[] { "greybox-jam-1-a", "greybox-jam-1-b" }, TestForms.All.Select(form => TestForms.PackOf(form).Value));
            Assert.Throws<ArgumentOutOfRangeException>(() => TestForms.PackOf((TestForm)2));
        }

        [Fact]
        public void ShippedPack_has_exactly_the_two_forms_and_the_campaign_with_their_ids_and_the_last_leads_to_the_first()
        {
            AssertValues<ShippedPack>("FormA", "FormB", "Campaign");
            Assert.Equal(Enum.GetValues<ShippedPack>(), ShippedPacks.All);
            Assert.Equal(new[] { "greybox-jam-1-a", "greybox-jam-1-b", "campaign-jam" }, ShippedPacks.All.Select(pack => ShippedPacks.IdOf(pack).Value));
            Assert.Equal(new[] { ShippedPack.FormA, ShippedPack.FormB }, TestForms.All.Select(ShippedPacks.Of));
            Assert.Equal(new[] { ShippedPack.FormB, ShippedPack.Campaign, ShippedPack.FormA }, ShippedPacks.All.Select(ShippedPacks.After));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShippedPacks.IdOf((ShippedPack)3));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShippedPacks.Of((TestForm)2));
        }

        [Fact]
        public void CatalogueResult_is_closed_with_exactly_the_cases_Ready_InParts_and_Broken()
        {
            AssertCoreCases(typeof(CatalogueResult), "Broken", "InParts", "Ready");
        }

        [Fact]
        public void LevelSource_is_closed_with_exactly_the_cases_Example_and_Listed()
        {
            AssertCoreCases(typeof(LevelSource), "Example", "Listed");
        }

        [Fact]
        public void LevelTextName_is_closed_with_exactly_its_seven_cases()
        {
            AssertCoreCases(typeof(LevelTextName), "Example", "Index", "Level", "Map", "PartGrades", "PartLevels", "Presentation");
        }

        [Fact]
        public void SlotKind_has_exactly_these_three_values_in_this_order()
        {
            AssertValues<SlotKind>("Empty", "Plain", "Covered");
        }

        [Fact]
        public void TileFace_is_closed_with_exactly_the_cases_Open_and_Covered()
        {
            AssertCoreCases(typeof(TileFace), "Covered", "Open");
        }

        [Fact]
        public void BayPicture_is_closed_with_exactly_the_cases_Empty_and_Filled()
        {
            AssertCoreCases(typeof(BayPicture), "Empty", "Filled");
        }

        [Fact]
        public void EndPicture_is_closed_with_exactly_the_cases_Playing_Cleared_BaysFull_and_NoMoveLeft()
        {
            AssertCoreCases(typeof(EndPicture), "BaysFull", "Cleared", "NoMoveLeft", "Playing");
        }

        [Fact]
        public void AppScreen_is_closed_with_exactly_its_twenty_two_screens()
        {
            AssertCoreCases(
                typeof(AppScreen),
                "CodeToSend", "Daily", "DailyPrize", "DuelEnded", "Duels", "FirstLaunch", "FriendDuel", "GroundInShop", "Home", "League", "LeagueClosed", "LeagueIntro",
                "LevelList", "Playing", "PlayingDaily", "PlayingDuel", "Problems", "RatingBoard", "Replay", "Shop", "SkinInShop", "TypingCode");
        }

        [Fact]
        public void MoneyGoods_is_closed_with_exactly_the_cases_Asked_NoAnswer_and_OnSale()
        {
            AssertCoreCases(typeof(MoneyGoods), "Asked", "NoAnswer", "OnSale");
        }

        [Fact]
        public void ShopGoodsPicture_is_closed_with_exactly_the_cases_Awaited_Missing_and_OnSale()
        {
            AssertCoreCases(typeof(ShopGoodsPicture), "Awaited", "Missing", "OnSale");
        }

        [Fact]
        public void RemoveAdsPicture_is_closed_with_exactly_the_cases_Plate_and_Tile()
        {
            AssertCoreCases(typeof(RemoveAdsPicture), "Plate", "Tile");
        }

        [Fact]
        public void SkinTermsPicture_is_closed_with_exactly_the_cases_ForDays_ForGold_InUse_and_Theirs()
        {
            AssertCoreCases(typeof(SkinTermsPicture), "ForDays", "ForGold", "InUse", "Theirs");
        }

        [Fact]
        public void GroundStubPicture_is_closed_with_exactly_the_cases_Earned_and_StillToCome()
        {
            AssertCoreCases(typeof(GroundStubPicture), "Earned", "StillToCome");
        }

        [Fact]
        public void DuelAsk_is_closed_with_exactly_the_cases_CodeRefused_Full_NoAnswer_NoLot_and_Open()
        {
            AssertCoreCases(typeof(DuelAsk), "CodeRefused", "Full", "NoAnswer", "NoLot", "Open");
        }

        [Fact]
        public void DuelStanding_is_closed_with_exactly_the_cases_Over_Sending_Unknown_Unsent_and_Waiting()
        {
            AssertCoreCases(typeof(DuelStanding), "Over", "Sending", "Unknown", "Unsent", "Waiting");
        }

        [Fact]
        public void DuelTry_is_closed_with_exactly_the_cases_Ended_and_Open()
        {
            AssertCoreCases(typeof(DuelTry), "Ended", "Open");
        }

        [Fact]
        public void RatingBoardState_is_closed_with_exactly_the_cases_Asked_Given_and_NoAnswer()
        {
            AssertCoreCases(typeof(RatingBoardState), "Asked", "Given", "NoAnswer");
        }

        [Fact]
        public void LineStep_is_closed_with_exactly_the_cases_Choosing_NoConnection_and_Sending()
        {
            AssertCoreCases(typeof(LineStep), "Choosing", "NoConnection", "Sending");
        }

        [Fact]
        public void ReplayState_is_closed_with_exactly_the_cases_Asked_Given_Gone_and_NoAnswer()
        {
            AssertCoreCases(typeof(ReplayState), "Asked", "Given", "Gone", "NoAnswer");
        }

        [Fact]
        public void ReplayBodyPicture_is_closed_with_exactly_the_cases_Asking_Blank_and_Shown()
        {
            AssertCoreCases(typeof(ReplayBodyPicture), "Asking", "Blank", "Shown");
        }

        [Fact]
        public void LevelPlate_is_closed_with_exactly_the_cases_Dated_Duel_Named_and_Numbered()
        {
            AssertCoreCases(typeof(LevelPlate), "Dated", "Duel", "Named", "Numbered");
        }

        [Fact]
        public void DailyStanding_is_closed_with_exactly_the_cases_NotPlayed_Open_and_Played()
        {
            AssertCoreCases(typeof(DailyStanding), "NotPlayed", "Open", "Played");
        }

        [Fact]
        public void DailyFigures_is_closed_with_exactly_the_cases_Awaited_Deleted_Given_and_Refused()
        {
            AssertCoreCases(typeof(DailyFigures), "Awaited", "Deleted", "Given", "Refused");
        }

        [Fact]
        public void DailyTry_is_closed_with_exactly_the_cases_Counted_Deleted_Ended_Open_and_Refused()
        {
            AssertCoreCases(typeof(DailyTry), "Counted", "Deleted", "Ended", "Open", "Refused");
        }

        [Fact]
        public void DailyAsk_is_closed_with_exactly_the_cases_NoAnswer_NoLot_Open_and_Played()
        {
            AssertCoreCases(typeof(DailyAsk), "NoAnswer", "NoLot", "Open", "Played");
        }

        [Fact]
        public void DailyFacePicture_is_closed_with_exactly_its_five_faces()
        {
            AssertCoreCases(typeof(DailyFacePicture), "Covered", "NotSolved", "Solved", "SolvedLater", "TryOpen");
        }

        [Fact]
        public void LivesCard_is_closed_with_exactly_the_cases_NoneHeld_and_SomeHeld()
        {
            AssertCoreCases(typeof(LivesCard), "NoneHeld", "SomeHeld");
        }

        [Fact]
        public void DailyStats_is_closed_with_exactly_the_cases_NoneSolved_NotOpen_and_Totals()
        {
            AssertCoreCases(typeof(DailyStats), "NoneSolved", "NotOpen", "Totals");
        }

        [Fact]
        public void StatsDailyPicture_is_closed_with_exactly_the_cases_StillToCome_and_Totals()
        {
            AssertCoreCases(typeof(StatsDailyPicture), "StillToCome", "Totals");
        }

        [Fact]
        public void EveryonePicture_is_closed_with_exactly_the_cases_Deleted_Figures_Later_and_NotCounted()
        {
            AssertCoreCases(typeof(EveryonePicture), "Deleted", "Figures", "Later", "NotCounted");
        }

        [Fact]
        public void DailyDaysPicture_is_closed_with_exactly_the_cases_FirstDay_Running_and_Totals()
        {
            AssertCoreCases(typeof(DailyDaysPicture), "FirstDay", "Running", "Totals");
        }

        [Fact]
        public void CodeEntry_is_closed_with_exactly_its_cases()
        {
            AssertCoreCases(typeof(CoveredLot.Core.Testing.CodeEntry), "NotACode", "Owner", "Tester");
        }

        [Fact]
        public void WinAnswer_is_closed_with_exactly_the_cases_Accepted_and_Refused()
        {
            AssertCoreCases(typeof(WinAnswer), "Accepted", "Refused");
        }

        [Fact]
        public void DailyAnswer_is_closed_with_exactly_the_cases_Counted_NoBoard_and_Open()
        {
            AssertCoreCases(typeof(DailyAnswer), "Counted", "NoBoard", "Open");
        }

        [Fact]
        public void DailyRecordAnswer_is_closed_with_exactly_the_cases_Counted_and_Refused()
        {
            AssertCoreCases(typeof(DailyRecordAnswer), "Counted", "Refused");
        }

        [Fact]
        public void LeagueTable_is_closed_with_exactly_the_cases_NotStarted_and_Standings()
        {
            AssertCoreCases(typeof(LeagueTable), "NotStarted", "Standings");
        }

        [Fact]
        public void LeagueStanding_is_closed_with_exactly_the_cases_Asked_NoAnswer_NotStarted_and_Ranked()
        {
            AssertCoreCases(typeof(LeagueStanding), "Asked", "NoAnswer", "NotStarted", "Ranked");
        }

        [Fact]
        public void LeagueInShort_is_closed_with_exactly_the_cases_NoPlaceYet_NotTold_and_Placed()
        {
            AssertCoreCases(typeof(LeagueInShort), "NoPlaceYet", "NotTold", "Placed");
        }

        [Fact]
        public void TryPicture_is_closed_with_exactly_the_cases_Bays_and_Words()
        {
            AssertCoreCases(typeof(TryPicture), "Bays", "Words");
        }

        [Fact]
        public void WaitingPlacePicture_is_closed_with_exactly_the_cases_Free_Half_and_WithCode()
        {
            AssertCoreCases(typeof(WaitingPlacePicture), "Free", "Half", "WithCode");
        }

        [Fact]
        public void DuelRowPicture_is_closed_with_exactly_the_cases_Played_and_WithoutResult()
        {
            AssertCoreCases(typeof(DuelRowPicture), "Played", "WithoutResult");
        }

        [Fact]
        public void OtherHalfPicture_is_closed_with_exactly_the_cases_Asked_Free_Theirs_and_TornOff()
        {
            AssertCoreCases(typeof(OtherHalfPicture), "Asked", "Free", "Theirs", "TornOff");
        }

        [Fact]
        public void DuelFootPicture_is_closed_with_exactly_the_cases_Bare_Headline_RatingChanged_and_RatingKept()
        {
            AssertCoreCases(typeof(DuelFootPicture), "Bare", "Headline", "RatingChanged", "RatingKept");
        }

        [Fact]
        public void RatingBoardBodyPicture_is_closed_with_exactly_the_cases_Asking_Blank_InTheTop_UnderTheTop_and_WithoutThePlayer()
        {
            AssertCoreCases(typeof(RatingBoardBodyPicture), "Asking", "Blank", "InTheTop", "UnderTheTop", "WithoutThePlayer");
        }

        [Fact]
        public void LeagueBodyPicture_is_closed_with_exactly_the_cases_Asking_Empty_Start_and_Table()
        {
            AssertCoreCases(typeof(LeagueBodyPicture), "Asking", "Empty", "Start", "Table");
        }

        [Fact]
        public void RatingBoardStanding_is_closed_with_exactly_the_cases_Below_InTop_Inactive_and_Unsettled()
        {
            AssertCoreCases(typeof(RatingBoardStanding), "Below", "InTop", "Inactive", "Unsettled");
        }

        /// <summary>A player is a value anyone may make (a save names one), so only its cases are pinned, not who makes them.</summary>
        [Fact]
        public void TestPlayer_is_closed_with_exactly_the_cases_Owner_StorePlayer_and_Tester()
        {
            AssertEngineCases(typeof(CoveredLot.Core.Testing.TestPlayer), "Owner", "StorePlayer", "Tester");
            Assert.All(typeof(CoveredLot.Core.Testing.TestPlayer).GetConstructors(AnyInstanceConstructor), constructor => Assert.True(constructor.IsPrivate));
        }

        [Fact]
        public void TileMark_has_exactly_the_values_Plain_and_Blocker_in_this_order()
        {
            AssertValues<TileMark>("Plain", "Blocker");
        }

        [Fact]
        public void AdKind_has_exactly_the_values_BetweenLevels_and_Rewarded_in_this_order()
        {
            AssertValues<AdKind>("BetweenLevels", "Rewarded");
        }

        [Fact]
        public void GoogleAdsAnswer_is_closed_with_exactly_the_cases_Closed_Consent_Earned_Loaded_NoneLoaded_and_Opened()
        {
            AssertCoreCases(typeof(GoogleAdsAnswer), "Closed", "Consent", "Earned", "Loaded", "NoneLoaded", "Opened");
        }

        [Fact]
        public void RewardedAdEnd_has_exactly_the_values_Earned_and_NotEarned_in_this_order()
        {
            AssertValues<RewardedAdEnd>("Earned", "NotEarned");
        }

        [Fact]
        public void TestAd_has_exactly_the_values_BetweenLevels_BeforeItsReward_and_RewardDue_in_this_order()
        {
            AssertValues<TestAd>("BetweenLevels", "BeforeItsReward", "RewardDue");
        }

        [Fact]
        public void DevCulture_has_exactly_the_values_Device_Turkish_and_Swedish_in_this_order()
        {
            AssertValues<DevCulture>("Device", "Turkish", "Swedish");
        }

        [Fact]
        public void DailyRefusal_has_exactly_its_nine_values_in_the_order_the_module_checks_them()
        {
            AssertValues<DailyRefusal>(
                "Malformed", "UnsupportedVersion", "NotDaily", "TooLate", "UnknownBoard", "NotOpened", "AlreadyCounted", "InvalidReplay", "NotFinished");
        }

        [Fact]
        public void DailyEnd_has_exactly_the_values_Won_Failed_and_Conceded_in_this_order()
        {
            AssertValues<DailyEnd>("Won", "Failed", "Conceded");
        }

        /// <summary>The phone keeps each day's mark as its value's digit, so a value never changes its place.</summary>
        [Fact]
        public void DailyMark_has_exactly_its_six_values_in_the_order_the_phone_keeps_them()
        {
            AssertValues<DailyMark>("NotPlayed", "NotSolved", "SolvedLater", "SolvedForOnePoint", "SolvedForTwoPoints", "SolvedForThreePoints");
        }

        [Fact]
        public void DailyNotice_has_exactly_the_values_None_Asking_NoConnection_and_NoLot()
        {
            AssertValues<DailyNotice>("None", "Asking", "NoConnection", "NoLot");
        }

        [Fact]
        public void DuelNotice_has_exactly_the_values_None_Asking_NoConnection_Full_NoLot_and_NotCounted()
        {
            AssertValues<DuelNotice>("None", "Asking", "NoConnection", "Full", "NoLot", "NotCounted");
        }

        [Fact]
        public void ShopNotice_has_exactly_the_values_None_AtTheStore_Restored_NothingMissing_StoreSilent_and_PaidLater()
        {
            AssertValues<ShopNotice>("None", "AtTheStore", "Restored", "NothingMissing", "StoreSilent", "PaidLater");
        }

        /// <summary>The skins, in the shop's order.</summary>
        [Fact]
        public void LotSkin_has_exactly_the_shop_s_five_and_the_Daily_Lot_s_four()
        {
            AssertValues<LotSkin>("Concrete", "Slate", "Asphalt", "Sandstone", "Brick", "Cobble", "Timber", "Marble", "Brass");
        }

        [Fact]
        public void StoreProduct_has_exactly_the_starter_pack_four_packs_of_gold_and_Remove_Ads()
        {
            AssertValues<StoreProduct>("StarterPack", "SmallGold", "MediumGold", "LargeGold", "HugeGold", "RemoveAds");
        }

        [Fact]
        public void PurchaseState_has_exactly_the_values_ToBePaid_Paid_and_Settled()
        {
            AssertValues<PurchaseState>("ToBePaid", "Paid", "Settled");
        }

        [Fact]
        public void LinkState_has_exactly_the_values_NotLinked_NotMet_and_Met()
        {
            AssertValues<LinkState>("NotLinked", "NotMet", "Met");
        }

        [Fact]
        public void LinkAnswer_has_exactly_the_values_Linked_LinkedAlready_and_NoAnswer()
        {
            AssertValues<LinkAnswer>("Linked", "LinkedAlready", "NoAnswer");
        }

        [Fact]
        public void PlayGamesLink_has_exactly_the_values_NotConnected_OnItsWay_and_Connected()
        {
            AssertValues<PlayGamesLink>("NotConnected", "OnItsWay", "Connected");
        }

        [Fact]
        public void ConnectEnd_is_closed_with_exactly_the_cases_Connected_NoAnswer_NotSignedIn_and_TwoNames()
        {
            AssertCoreCases(typeof(ConnectEnd), "Connected", "NoAnswer", "NotSignedIn", "TwoNames");
        }

        [Fact]
        public void FailChoices_is_closed_with_exactly_the_cases_EarnedRewind_FreeSpare_RetryOnly_and_Screen()
        {
            AssertCoreCases(typeof(FailChoices), "EarnedRewind", "FreeSpare", "RetryOnly", "Screen");
        }

        [Fact]
        public void RescuePicture_is_closed_with_exactly_the_cases_OneMoreBay_Rewind_and_WatchAnAd()
        {
            AssertCoreCases(typeof(RescuePicture), "OneMoreBay", "Rewind", "WatchAnAd");
        }

        [Fact]
        public void RescueTerms_is_closed_with_exactly_the_cases_ForGold_and_Free()
        {
            AssertCoreCases(typeof(RescueTerms), "ForGold", "Free");
        }

        /// <summary>Whoever stands for a phone's store makes the cases, so only they are pinned, not who makes them.</summary>
        [Fact]
        public void PurchaseEnd_is_closed_with_exactly_the_cases_Bought_NotBought_PaidLater_and_TheirsAlready()
        {
            AssertEngineCases(typeof(PurchaseEnd), "Bought", "NotBought", "PaidLater", "TheirsAlready");
            Assert.All(typeof(PurchaseEnd).GetConstructors(AnyInstanceConstructor), constructor => Assert.True(constructor.IsPrivate));
        }

        [Fact]
        public void GooglePlayAnswer_is_closed_with_exactly_the_cases_Closed_News_Prices_Purchases_Silence_and_TheirsAlready()
        {
            AssertCoreCases(typeof(GooglePlayAnswer), "Closed", "News", "Prices", "Purchases", "Silence", "TheirsAlready");
        }

        [Fact]
        public void StarterPackMark_has_exactly_the_values_NotSeen_Seen_and_Bought()
        {
            AssertValues<StarterPackMark>("NotSeen", "Seen", "Bought");
        }

        [Fact]
        public void StarterPackOffer_has_exactly_the_values_None_New_and_Open()
        {
            AssertValues<StarterPackOffer>("None", "New", "Open");
        }

        [Fact]
        public void SkinHold_has_exactly_the_values_ForGold_Theirs_InUse_and_ForDays()
        {
            AssertValues<SkinHold>("ForGold", "Theirs", "InUse", "ForDays");
        }

        [Fact]
        public void OpponentBlock_has_exactly_the_values_None_Asks_Sending_and_NoConnection()
        {
            AssertValues<OpponentBlock>("None", "Asks", "Sending", "NoConnection");
        }

        [Fact]
        public void DuelWay_has_exactly_the_values_PlayAFriend_EnterACode_and_RatingBoard()
        {
            AssertValues<DuelWay>("PlayAFriend", "EnterACode", "RatingBoard");
        }

        [Fact]
        public void DuelSide_has_exactly_the_values_Mine_and_Theirs()
        {
            AssertValues<DuelSide>("Mine", "Theirs");
        }

        [Fact]
        public void ReplayMoveState_has_exactly_the_values_Left_Latest_and_ToCome()
        {
            AssertValues<ReplayMoveState>("Left", "Latest", "ToCome");
        }

        [Fact]
        public void DuelEndedAct_has_exactly_the_values_StartADuel_and_SendAgain()
        {
            AssertValues<DuelEndedAct>("StartADuel", "SendAgain");
        }

        [Fact]
        public void LeavingTheTry_has_exactly_the_values_StaysOpen_IsLost_and_DuelStaysOpen()
        {
            AssertValues<LeavingTheTry>("StaysOpen", "IsLost", "DuelStaysOpen");
        }

        [Fact]
        public void StreakSwitch_has_exactly_the_values_Off_and_On()
        {
            AssertValues<StreakSwitch>("Off", "On");
        }

        [Fact]
        public void StatisticsAnswer_has_exactly_the_values_Taken_NotUnderstood_Refused_and_NoAnswer()
        {
            AssertValues<StatisticsAnswer>("Taken", "NotUnderstood", "Refused", "NoAnswer");
        }

        [Fact]
        public void AttemptRecords_has_exactly_the_values_Kept_and_LeftOut()
        {
            AssertValues<AttemptRecords>("Kept", "LeftOut");
        }

        [Fact]
        public void SoundSwitch_and_MusicSwitch_have_exactly_the_values_Off_and_On()
        {
            AssertValues<SoundSwitch>("Off", "On");
            AssertValues<MusicSwitch>("Off", "On");
        }

        [Fact]
        public void MusicLevel_has_exactly_the_values_Silent_Low_and_Full_from_the_softest_up()
        {
            AssertValues<MusicLevel>("Silent", "Low", "Full");
        }

        [Fact]
        public void RowDayPlace_has_exactly_the_values_Past_Today_and_ToCome()
        {
            AssertValues<RowDayPlace>("Past", "Today", "ToCome");
        }

        [Fact]
        public void DayHole_has_exactly_the_values_None_Ring_and_Punched()
        {
            AssertValues<DayHole>("None", "Ring", "Punched");
        }

        [Fact]
        public void SlipAct_has_exactly_these_sixteen_values_in_this_order()
        {
            AssertValues<SlipAct>(
                "TryAgain", "Back", "KeepPlaying", "Leave", "GiveUp", "EnterCode", "BlockOpponent", "KeepOpponent", "SayTheLine", "SayNothing", "Buy",
                "WatchForALife", "GoToTheDailyLot", "PlayTheLevel", "LiftACover", "DeleteOnlineData");
        }

        [Fact]
        public void SlipPlateLook_has_exactly_the_values_Main_Plain_and_Quiet()
        {
            AssertValues<SlipPlateLook>("Main", "Plain", "Quiet");
        }

        [Fact]
        public void ServersStub_has_exactly_the_values_LeansAway_IsGone_and_IsWhole()
        {
            AssertValues<ServersStub>("LeansAway", "IsGone", "IsWhole");
        }

        [Fact]
        public void LeagueKind_has_exactly_the_values_Weekly_and_Monthly_in_this_order()
        {
            AssertValues<LeagueKind>("Weekly", "Monthly");
        }

        [Fact]
        public void LeagueBand_has_exactly_its_six_bands_in_the_order_of_their_places()
        {
            AssertValues<LeagueBand>("First", "Second", "Third", "FourthToTenth", "EleventhToTwentieth", "TwentyFirstOn");
        }

        [Fact]
        public void GameModule_has_exactly_the_tests_module_and_the_players()
        {
            AssertValues<GameModule>("Tests", "Players");
        }

        [Fact]
        public void DuelLine_has_exactly_the_six_ready_made_lines_in_the_order_the_game_offers_them()
        {
            AssertValues<DuelLine>("WellPlayed", "GoodDuel", "ToughLot", "ThatWasTight", "Thanks", "AgainSoon");
        }

        [Fact]
        public void LeagueMembership_has_exactly_the_values_NotAsked_In_Leaving_and_Out()
        {
            AssertValues<LeagueMembership>("NotAsked", "In", "Leaving", "Out");
        }

        [Fact]
        public void LinesSwitch_has_exactly_the_values_Off_and_On()
        {
            AssertValues<LinesSwitch>("Off", "On");
        }

        [Fact]
        public void LeagueSwitch_has_exactly_the_values_Off_and_On()
        {
            AssertValues<LeagueSwitch>("Off", "On");
        }

        [Fact]
        public void LeagueWayBack_has_exactly_the_values_DailyPage_and_Home()
        {
            AssertValues<LeagueWayBack>("DailyPage", "Home");
        }

        [Fact]
        public void Refusal_has_exactly_the_values_Malformed_UnsupportedVersion_UnknownLevel_NotCampaign_InvalidReplay_and_NotWon_in_this_order()
        {
            AssertValues<Refusal>("Malformed", "UnsupportedVersion", "UnknownLevel", "NotCampaign", "InvalidReplay", "NotWon");
        }

        [Fact]
        public void SlideBy_has_exactly_the_values_Drag_and_Tap_in_this_order()
        {
            AssertValues<SlideBy>("Drag", "Tap");
        }

        [Fact]
        public void Motion_has_exactly_the_values_Full_and_Reduced_in_this_order()
        {
            AssertValues<Motion>("Full", "Reduced");
        }

        [Fact]
        public void WindowForm_has_exactly_the_values_Phone_Tall_Square_and_Wide_in_this_order()
        {
            AssertValues<WindowForm>("Phone", "Tall", "Square", "Wide");
        }

        [Fact]
        public void WindowOrientation_has_exactly_the_values_Upright_and_Sideways_in_this_order()
        {
            AssertValues<WindowOrientation>("Upright", "Sideways");
        }

        [Fact]
        public void TicketForm_has_exactly_these_five_values_in_this_order()
        {
            AssertValues<TicketForm>("Phone", "Split", "Tall", "Square", "Wide");
        }

        [Fact]
        public void FailCardForm_has_exactly_these_six_values_in_this_order()
        {
            AssertValues<FailCardForm>("Phone", "Split", "Tall", "Upright", "Sideways", "Wide");
        }

        [Fact]
        public void ScreenLayout_has_exactly_the_values_Column_Square_and_Wide_in_this_order()
        {
            AssertValues<ScreenLayout>("Column", "Square", "Wide");
        }

        [Fact]
        public void SmokeFailure_has_exactly_these_seven_values_in_the_order_EngineSmoke_checks()
        {
            AssertValues<SmokeFailure>("ExampleNotLoaded", "RecordMissing", "RecordUnreadable", "OtherLevel", "VerdictDiffers", "EventsDiffer", "FinalStateDiffers");
        }

        [Fact]
        public void DevRun_has_exactly_these_ten_values_in_this_order()
        {
            AssertValues<DevRun>(
                "ParPaths", "Captures", "FailTimings", "TicketCaptures", "LeagueCaptures", "DuelCaptures", "ShopCaptures", "MetaCaptures", "StoreCaptures", "Bot");
        }

        [Fact]
        public void DailySample_has_exactly_these_eight_values()
        {
            AssertValues<DailySample>("FirstDay", "NotPlayed", "TryOpen", "Solved", "SolvedOverPar", "NotSolved", "SolvedLater", "Offline");
        }

        [Fact]
        public void LeagueSample_has_exactly_these_nine_values()
        {
            AssertValues<LeagueSample>("Week", "Month", "Intro", "Closed", "ClosedFirst", "Waiting", "Sign", "Asking", "Offline");
        }

        [Fact]
        public void DuelSample_has_exactly_these_forty_values()
        {
            AssertValues<DuelSample>(
                "Page", "FirstVisit", "TryOpen", "TryNotSent", "Full", "NoLot", "Offline", "FriendStart", "CodeToSend", "Typing", "CodeRefused", "Sending",
                "NotSent", "Waiting", "WaitingNotSolved", "FriendPlays", "Won", "FirstWin", "Lost", "Drawn", "NeitherSolved", "FriendWon", "RivalNotSent",
                "NoRival", "CalledOff", "OpponentLeft", "Blocking", "ChoosingALine", "LinesSaid", "LinesOff", "Watching", "ReplayOffline", "ReplayGone",
                "Board", "BoardTop", "BoardFarDown", "BoardSettling", "BoardInactive", "BoardEmpty", "BoardOffline");
        }

        [Fact]
        public void ShopSample_has_exactly_these_twenty_four_values()
        {
            AssertValues<ShopSample>(
                "Page", "BeforeTheStarterPack", "PackBought", "AdsRemoved", "Owned", "LongPrices", "Asking", "NoAnswer", "AtTheStore",
                "Restored", "NothingMissing", "StoreSilent", "PaidLater", "Skin", "SkinInReach", "SkinAtLongPrices", "SkinGot", "Ground", "GroundOfAHundred",
                "GroundOfAYear", "GroundEarned", "GroundOfAMonthEarned", "GroundOfAYearEarned", "GroundInUse");
        }

        [Fact]
        public void FailSample_has_exactly_these_five_values()
        {
            AssertValues<FailSample>("EveryRescue", "TooLittleGold", "RewindAlone", "EarnedRewind", "FreeBay");
        }

        [Fact]
        public void NewTagSample_has_exactly_these_seven_values()
        {
            AssertValues<NewTagSample>("NotAColour", "SameAsAhead", "DiffersFromAhead", "TouchesTwo", "TouchesOne", "TouchesNone", "TouchesThree");
        }

        [Fact]
        public void TagKind_has_exactly_these_four_values_in_this_order()
        {
            AssertValues<TagKind>("NotAColour", "SameAsAhead", "DiffersFromAhead", "TouchesAColour");
        }

        [Fact]
        public void LivesSample_has_exactly_these_four_values()
        {
            AssertValues<LivesSample>("FourHeld", "NoneHeld", "NoAdLeft", "OneBack");
        }

        [Fact]
        public void InsightStanding_has_exactly_these_four_values()
        {
            AssertValues<InsightStanding>("Ready", "UsedHere", "NoCharge", "NothingToLift");
        }

        [Fact]
        public void InsightSample_has_exactly_these_five_values()
        {
            AssertValues<InsightSample>("Due", "UsedHere", "NoCharge", "OneToEarn", "EveryChargeHeld");
        }

        [Fact]
        public void StatsSample_has_exactly_these_three_values()
        {
            AssertValues<StatsSample>("Player", "NewPlayer", "NoDaySolved");
        }

        [Fact]
        public void StorePicture_has_exactly_these_eight_values_in_the_page_s_order()
        {
            AssertValues<StorePicture>("CoveredLevel", "DailyLot", "Duel", "League", "Ground", "Win", "Home", "Replay");
        }

        [Fact]
        public void PrizeSample_has_exactly_these_four_values()
        {
            AssertValues<PrizeSample>("Week", "Month", "Hundred", "Year");
        }

        [Fact]
        public void ParPathFailure_has_exactly_these_three_values_in_the_order_the_replay_finds_them()
        {
            AssertValues<ParPathFailure>("NoParPath", "NotWon", "PeakDiffers");
        }

        /// <summary>The swatches follow the colour ids 1 to 6, so each value is its colour id less one.</summary>
        [Fact]
        public void Swatch_has_exactly_these_six_values_in_the_order_of_the_colour_ids()
        {
            AssertValues<Swatch>("Red", "Blue", "Yellow", "Green", "Pink", "Orange");
        }

        /// <summary>The languages of Q117: a language more needs its rules and its words first.</summary>
        [Fact]
        public void Language_has_exactly_these_eight_values_in_this_order()
        {
            AssertValues<Language>("English", "French", "German", "Italian", "Spanish", "BrazilianPortuguese", "Japanese", "Korean");
        }

        /// <summary>The enum's names in value order, and its values 0 to n-1, so each value's place is pinned too.</summary>
        private static void AssertValues<TEnum>(params string[] names)
            where TEnum : struct, Enum
        {
            TEnum[] values = Enum.GetValues<TEnum>();

            Assert.Equal(names, values.Select(value => value.ToString()));
            Assert.Equal(Enumerable.Range(0, names.Length), values.Select(value => Convert.ToInt32(value, CultureInfo.InvariantCulture)));
        }

        /// <summary>Every type of the set's assembly that derives from it, by name in ordinal order: each sealed and nested in the set.</summary>
        private static void AssertEngineCases(Type closedSet, params string[] cases)
        {
            IReadOnlyList<Type> derived = closedSet.Assembly.GetTypes().Where(type => type.IsSubclassOf(closedSet)).ToList();

            Assert.True(closedSet.IsAbstract, closedSet.FullName + " is not abstract.");
            Assert.Equal(cases, derived.Select(type => type.DeclaringType == closedSet ? type.Name : type.FullName).Order(StringComparer.Ordinal));
            Assert.All(derived, type => Assert.True(type.IsSealed, type.FullName + " is not sealed."));
        }

        /// <summary>
        /// The engine's checks for a generic set such as StepResult&lt;ExitRejection&gt;: its cases are nested in the generic
        /// definition and derive from it over their own type parameter, so no type of the assembly derives from the set
        /// itself. The cases are found by the definition their base type is made from, and each, made over the set's type
        /// arguments, derives from the set.
        /// </summary>
        private static void AssertGenericEngineCases(Type closedSet, params string[] cases)
        {
            Type definition = closedSet.GetGenericTypeDefinition();
            IReadOnlyList<Type> derived = definition.Assembly.GetTypes().Where(IsMadeFromTheDefinition).ToList();

            Assert.True(definition.IsAbstract, definition.FullName + " is not abstract.");
            Assert.Equal(cases, derived.Select(type => type.DeclaringType == definition ? type.Name : type.FullName).Order(StringComparer.Ordinal));
            Assert.All(derived, type => Assert.True(type.IsSealed, type.FullName + " is not sealed."));
            Assert.All(derived, type => Assert.True(type.MakeGenericType(closedSet.GetGenericArguments()).IsSubclassOf(closedSet),
                type.FullName + " over " + string.Join(", ", closedSet.GetGenericArguments().Select(argument => argument.Name)) + " does not derive from the set."));

            // Whether a base type of the type, at any depth, is made from the set's generic definition. A local function,
            // so that the definition is read from this scope and cannot change places with the type at a call.
            bool IsMadeFromTheDefinition(Type type)
            {
                for (Type? baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
                {
                    if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == definition)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>The engine's checks, and: every constructor of the set is private, and no case has a public constructor.</summary>
        private static void AssertCoreCases(Type closedSet, params string[] cases)
        {
            AssertEngineCases(closedSet, cases);

            ConstructorInfo[] constructors = closedSet.GetConstructors(AnyInstanceConstructor);
            Assert.NotEmpty(constructors);
            Assert.All(constructors, constructor => Assert.True(constructor.IsPrivate, closedSet.FullName + " has a constructor that is not private."));
            Assert.All(closedSet.GetNestedTypes().Where(type => type.IsSubclassOf(closedSet)),
                type => Assert.Empty(type.GetConstructors(BindingFlags.Instance | BindingFlags.Public)));
        }
    }
}

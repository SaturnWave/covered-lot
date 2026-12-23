using System;
using System.Collections.Generic;
using CoveredLot.PlayDataCheck;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The schema test of the play data's events (dotnet/CoveredLot.PlayDataCheck, P12's gate): an event written as shared
    /// §5 says passes, and each kind of departure from §5 is refused at its field. The events are Covered Lot's, in a batch
    /// whose envelope names the game jam; they are written with single quotes for double ones.
    /// </summary>
    public sealed class EventSchemaTests
    {
        [Theory]
        [InlineData("{'event':'session_start','client_time_s':1796000000}")]
        [InlineData("{'event':'session_end','client_time_s':1796000000,'gold_earned':40,'gold_spent':0}")]
        [InlineData("{'event':'level_start','client_time_s':1796000000,'game':'jam','mode':'campaign','level_id':'greybox-jam-1-b-0007',"
            + "'seed':'18446744073709551615','attempt_index':1,'set':'clue','kind':'think',"
            + "'plan_grade':{'par':12,'dead_end_permille':350,'spare_need':0,'min_free_capacity':1,'peak_par':3},'deduction_grade':{'rung':'D2','steps':4}}")]
        [InlineData("{'event':'level_start','client_time_s':1796000000,'game':'jam','mode':'campaign','level_id':'greybox-jam-1-a-0002',"
            + "'seed':'42','attempt_index':3,'set':'plain','kind':'plan',"
            + "'plan_grade':{'par':9,'dead_end_permille':0,'spare_need':1,'min_free_capacity':0,'peak_par':2}}")]
        [InlineData("{'event':'level_end','client_time_s':1,'result':'win','ended_by':'won','moves':14,'time_ms':52000,'par_stars':3,'spare_used':false,'gold_earned':20}")]
        [InlineData("{'event':'level_end','client_time_s':1,'result':'fail','ended_by':'slots_full','moves':9,'time_ms':30000,'par_stars':0,'spare_used':true,'gold_earned':0}")]
        [InlineData("{'event':'level_end','client_time_s':1,'result':'abandoned','ended_by':'quit','moves':0,'time_ms':0,'par_stars':0,'spare_used':false,'gold_earned':0}")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'yes','moves_from_win':2,'rewind_reach':'winnable','fail_kind':'slots_full',"
            + "'fail_cause':'capacity','losing_move_back':3,'cleared_permille':640}")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'no','rewind_reach':'unknown','fail_kind':'no_legal_move','cleared_permille':0}")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'spare_unavailable','rewind_reach':'not_winnable','fail_kind':'slots_full',"
            + "'fail_cause':'unknown','cleared_permille':1000}")]
        [InlineData("{'event':'stall','client_time_s':1}")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'spare_slot','price':30,'real_money_label':'gold_not_sold','gold_balance':120,'offers_shown_this_session':1}")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'ad_rewind','gold_balance':0,'offers_shown_this_session':4}")]
        [InlineData("{'event':'offer_result','client_time_s':1,'offer_type':'rewind','price':20,'real_money_label':'USD 50','gold_balance':100,"
            + "'offers_shown_this_session':2,'accepted':true,'rewind_moves':3}")]
        [InlineData("{'event':'offer_result','client_time_s':1,'offer_type':'spare_slot','price':30,'real_money_label':'gold_not_sold','gold_balance':10,"
            + "'offers_shown_this_session':1,'accepted':false}")]
        [InlineData("{'event':'offer_result','client_time_s':1,'offer_type':'ad_spare','gold_balance':10,'offers_shown_this_session':1,'accepted':true}")]
        [InlineData("{'event':'self_blame','client_time_s':1,'answer':'didnt_know','survey_rate':1000}")]
        [InlineData("{'event':'pencil_marks','client_time_s':1,'count':5}")]
        [InlineData("{'event':'insight_used','client_time_s':1,'count':1}")]
        [InlineData("{'event':'gold_change','client_time_s':1,'source':'win','amount':20,'balance':140}")]
        [InlineData("{'event':'gold_change','client_time_s':1,'source':'spare','amount':-30,'balance':90}")]
        [InlineData("{'event':'gold_change','client_time_s':1,'source':'skin','amount':-1500,'balance':90}")]
        [InlineData("{'event':'ad_rewarded','client_time_s':1,'grant':'rewind','first_game':'completed','ads_this_attempt':1,'ads_this_session':1,'ads_this_utc_day':3}")]
        [InlineData("{'event':'ad_rewarded','client_time_s':1,'grant':'life','first_game':'completed','ads_this_attempt':0,'ads_this_session':1,'ads_this_utc_day':3}")]
        public void An_event_as_shared_section_5_writes_it_passes(string json) => Assert.Empty(Problems(json));

        [Theory]
        [InlineData("{'event':'proof_result','client_time_s':1,'solved':true,'attempts':1,'counted':true,'time_ms':5}", "proof_result.event")]
        [InlineData("{'event':'stall'}", "stall.client_time_s")]
        [InlineData("{'event':'session_end','client_time_s':1,'gold_earned':40,'gold_spent':null}", "session_end.gold_spent")]
        [InlineData("{'event':'session_end','client_time_s':1,'gold_earned':40,'gold_spent':0,'coins':1}", "session_end.coins")]
        [InlineData("{'event':'level_start','client_time_s':1,'game':'sort','mode':'campaign','level_id':'a','seed':'1','attempt_index':1,'set':'clue',"
            + "'kind':'plan','plan_grade':{'par':1,'dead_end_permille':0,'spare_need':0,'min_free_capacity':0,'peak_par':1}}", "level_start.game")]
        [InlineData("{'event':'level_start','client_time_s':1,'game':'jam','mode':'campaign','level_id':'a','seed':1,'attempt_index':1,'set':'clue',"
            + "'kind':'plan','plan_grade':{'par':1,'dead_end_permille':0,'spare_need':0,'min_free_capacity':0,'peak_par':1}}", "level_start.seed")]
        [InlineData("{'event':'level_start','client_time_s':1,'game':'jam','mode':'campaign','level_id':'a','seed':'1','attempt_index':1,'set':'clue',"
            + "'kind':'plan','plan_grade':{'par':1,'dead_end_permille':0,'spare_need':0,'min_free_capacity':0}}", "level_start.plan_grade.peak_par")]
        [InlineData("{'event':'level_start','client_time_s':1,'game':'jam','mode':'campaign','level_id':'a','seed':'1','attempt_index':1,'set':'clue',"
            + "'kind':'plan','plan_grade':{'par':1,'dead_end_permille':0,'spare_need':0,'min_free_capacity':0,'peak_par':1},"
            + "'deduction_grade':{'rung':'D1','steps':1}}", "level_start.deduction_grade")]
        [InlineData("{'event':'level_start','client_time_s':1,'game':'jam','mode':'campaign','level_id':'a','seed':'1','attempt_index':1,'set':'plain',"
            + "'kind':'think','plan_grade':{'par':1,'dead_end_permille':0,'spare_need':0,'min_free_capacity':0,'peak_par':1},"
            + "'deduction_grade':{'rung':'D1','steps':1}}", "level_start.kind")]
        [InlineData("{'event':'level_end','client_time_s':1,'result':'win','ended_by':'won','moves':1,'time_ms':1,'par_stars':0,'spare_used':false,'gold_earned':0}",
            "level_end.par_stars")]
        [InlineData("{'event':'level_end','client_time_s':1,'result':'fail','ended_by':'retry','moves':1,'time_ms':1,'par_stars':0,'spare_used':false,'gold_earned':0}",
            "level_end.result")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'no','moves_from_win':1,'rewind_reach':'unknown','fail_kind':'slots_full','cleared_permille':0}",
            "fail_detail.moves_from_win")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'no','rewind_reach':'unknown','fail_kind':'slots_full','fail_cause':'unknown',"
            + "'losing_move_back':1,'cleared_permille':0}", "fail_detail.losing_move_back")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'no','rewind_reach':'unknown','fail_kind':'slots_full','fail_cause':'deduction',"
            + "'cleared_permille':0}", "fail_detail.losing_move_back")]
        [InlineData("{'event':'fail_detail','client_time_s':1,'near_miss':'no','rewind_reach':'unknown','fail_kind':'slots_full','cleared_permille':1001}",
            "fail_detail.cleared_permille")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'ad_spare','price':30,'gold_balance':0,'offers_shown_this_session':1}", "offer_shown.price")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'spare_vial','price':30,'real_money_label':'gold_not_sold','gold_balance':0,"
            + "'offers_shown_this_session':1}", "offer_shown.offer_type")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'spare_slot','price':30,'real_money_label':'usd 50','gold_balance':0,"
            + "'offers_shown_this_session':1}", "offer_shown.real_money_label")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'ad_spare','gold_balance':0,'offers_shown_this_session':0}", "offer_shown.offers_shown_this_session")]
        [InlineData("{'event':'offer_shown','client_time_s':1,'offer_type':'ad_spare','gold_balance':0,'offers_shown_this_session':1,'accepted':true}", "offer_shown.accepted")]
        [InlineData("{'event':'offer_result','client_time_s':1,'offer_type':'rewind','price':20,'real_money_label':'gold_not_sold','gold_balance':0,"
            + "'offers_shown_this_session':1,'accepted':true}", "offer_result.rewind_moves")]
        [InlineData("{'event':'offer_result','client_time_s':1,'offer_type':'ad_rewind','gold_balance':0,'offers_shown_this_session':1,'accepted':true,"
            + "'rewind_moves':6}", "offer_result.rewind_moves")]
        [InlineData("{'event':'offer_result','client_time_s':1,'offer_type':'ad_rewind','gold_balance':0,'offers_shown_this_session':1,'accepted':false,"
            + "'rewind_moves':2}", "offer_result.rewind_moves")]
        [InlineData("{'event':'self_blame','client_time_s':1,'answer':'my_mistake','survey_rate':0}", "self_blame.survey_rate")]
        [InlineData("{'event':'insight_used','client_time_s':1,'count':2}", "insight_used.count")]
        [InlineData("{'event':'gold_change','client_time_s':1,'source':'rewind','amount':20,'balance':0}", "gold_change.amount")]
        [InlineData("{'event':'gold_change','client_time_s':1,'source':'skin','amount':1500,'balance':0}", "gold_change.amount")]
        [InlineData("{'event':'gold_change','client_time_s':1,'source':'test_grant','amount':-5,'balance':0}", "gold_change.amount")]
        [InlineData("{'event':'ad_rewarded','client_time_s':1,'grant':'spare','first_game':'in_progress','ads_this_attempt':1,'ads_this_session':1,"
            + "'ads_this_utc_day':1}", "ad_rewarded.first_game")]
        [InlineData("{'event':'ad_rewarded','client_time_s':1,'grant':'spare','first_game':'completed','ads_this_attempt':0,'ads_this_session':1,"
            + "'ads_this_utc_day':1}", "ad_rewarded.ads_this_attempt")]
        [InlineData("{'event':'ad_rewarded','client_time_s':1,'grant':'life','first_game':'completed','ads_this_attempt':1,'ads_this_session':1,"
            + "'ads_this_utc_day':1}", "ad_rewarded.ads_this_attempt")]
        [InlineData("{'event':'ad_rewarded','client_time_s':1,'grant':'gold','first_game':'completed','ads_this_attempt':1,'ads_this_session':1,"
            + "'ads_this_utc_day':1}", "ad_rewarded.grant")]
        public void An_event_that_departs_from_section_5_is_refused_at_its_field(string json, string field) =>
            Assert.Contains(Problems(json), problem => problem.StartsWith(field + ":", StringComparison.Ordinal));

        private static IReadOnlyList<string> Problems(string json) =>
            JsonReader.Parse(json.Replace('\'', '"')) is JsonParseResult.Parsed { Value: JsonObject analyticsEvent }
                ? EventSchema.ProblemsOf(analyticsEvent, "jam")
                : throw new ArgumentException("Not a JSON object: " + json, nameof(json));
    }
}

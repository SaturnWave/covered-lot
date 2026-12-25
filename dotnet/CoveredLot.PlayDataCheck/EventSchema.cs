using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.PlayDataCheck
{
    /// <summary>What an envelope says that its events have to agree with: the game and the build.</summary>
    internal sealed record EnvelopeFacts(string Game, string Build);

    /// <summary>
    /// The schema test of the play data's events (P12's gate, Q160): each event against shared-design.md §5 as the engine
    /// commit the game synced has it (its events table and "the events as the shared client package writes them"), with
    /// §2's play modes in §5's words. It is written from that text, not from the package's code, so that a mistake of the
    /// package shows. An event is one flat object: its name under event, the phone's clock under client_time_s (whole
    /// seconds), then the fields §5 gives it, each of the kind and the values §5 gives, there when §5's rules say and absent
    /// otherwise, never null. The events §5 lists without saying how the package writes them (proof_result and
    /// share_card_tap), for which the game has no part, are refused. Where in a game session an event comes, and how many come,
    /// are not checked here.
    /// </summary>
    internal static class EventSchema
    {
        private static readonly IReadOnlyDictionary<string, Written> WrittenEvents = new Dictionary<string, Written>(StringComparer.Ordinal)
        {
            ["session_start"] = Written.SessionStart,
            ["session_end"] = Written.SessionEnd,
            ["level_start"] = Written.LevelStart,
            ["level_end"] = Written.LevelEnd,
            ["fail_detail"] = Written.FailDetail,
            ["stall"] = Written.Stall,
            ["offer_shown"] = Written.OfferShown,
            ["offer_result"] = Written.OfferResult,
            ["self_blame"] = Written.SelfBlame,
            ["pencil_marks"] = Written.PencilMarks,
            ["insight_used"] = Written.InsightUsed,
            ["gold_change"] = Written.GoldChange,
            ["ad_rewarded"] = Written.AdRewarded,
            ["iap_purchase"] = Written.IapPurchase,
            ["interstitial_shown"] = Written.InterstitialShown,
            ["remove_ads_purchased"] = Written.RemoveAdsPurchased,
            ["game_error"] = Written.GameError,
        };

        private static readonly string[] Games = { "sort", "jam" };
        private static readonly string[] Modes = { "campaign", "daily_proof", "competitive", "casebook", "weekly_twist", "siege" };
        private static readonly string[] Sets = { "clue", "plain" };
        private static readonly string[] Kinds = { "think", "plan" };
        private static readonly string[] Rungs = { "D1", "D2", "D3" };
        private static readonly string[] Results = { "win", "fail", "abandoned" };
        private static readonly string[] Ends = { "won", "no_legal_move", "slots_full", "retry", "concede", "quit" };
        private static readonly string[] NearMisses = { "yes", "no", "spare_unavailable", "unknown" };
        private static readonly string[] Reaches = { "winnable", "not_winnable", "unknown" };
        private static readonly string[] FailKinds = { "no_legal_move", "slots_full" };
        private static readonly string[] Causes = { "capacity", "deduction", "unknown" };
        private static readonly string[] OfferTypes = { "spare_vial", "spare_slot", "rewind", "ad_spare", "ad_rewind" };
        private static readonly string[] Answers = { "my_mistake", "unfair", "didnt_know" };
        private static readonly string[] Sources = { "win", "daily", "spare", "rewind", "purchase", "test_grant", "skin" };
        private static readonly string[] Grants = { "spare", "rewind", "life" };
        private static readonly string[] FirstGames = { "completed" };

        /// <summary>The events §5 says how the package writes.</summary>
        private enum Written
        {
            SessionStart,
            SessionEnd,
            LevelStart,
            LevelEnd,
            FailDetail,
            Stall,
            OfferShown,
            OfferResult,
            SelfBlame,
            PencilMarks,
            InsightUsed,
            GoldChange,
            AdRewarded,
            IapPurchase,
            InterstitialShown,
            RemoveAdsPurchased,
            GameError,
        }

        /// <summary>What is wrong with an event that came in this envelope: nothing when it is as §5 writes it.</summary>
        public static IReadOnlyList<string> ProblemsOf(JsonObject analyticsEvent, EnvelopeFacts envelope)
        {
            var problems = new List<string>();
            var fields = new EventFields(analyticsEvent, analyticsEvent.Find("event") is JsonString named ? named.Value : "event", problems);
            if (!fields.Word("event", WrittenEvents.Keys).TryGet(out string? name))
            {
                return problems;
            }

            fields.Whole("client_time_s", 0);
            FieldsOf(WrittenEvents[name], fields, envelope);
            fields.NoOthers();
            return problems;
        }

        private static void FieldsOf(Written written, EventFields fields, EnvelopeFacts envelope)
        {
            switch (written)
            {
                case Written.SessionStart:
                case Written.Stall:
                    return;
                case Written.SessionEnd:
                    fields.Whole("gold_earned", 0);
                    fields.Whole("gold_spent", 0);
                    return;
                case Written.LevelStart:
                    LevelStart(fields, envelope.Game);
                    return;
                case Written.LevelEnd:
                    LevelEnd(fields);
                    return;
                case Written.FailDetail:
                    FailDetail(fields);
                    return;
                case Written.OfferShown:
                    Offer(fields, envelope.Game);
                    fields.Absent("accepted", "only offer_result says whether the option was taken");
                    fields.Absent("rewind_moves", "only a rewind taken, on offer_result, has a length");
                    return;
                case Written.OfferResult:
                    OfferResult(fields, Offer(fields, envelope.Game));
                    return;
                case Written.SelfBlame:
                    fields.Word("answer", Answers);
                    fields.Whole("survey_rate", 1, 1000);
                    return;
                case Written.PencilMarks:
                    fields.Whole("count", 0);
                    return;
                case Written.InsightUsed:
                    fields.Whole("count", 0, 1);
                    return;
                case Written.GoldChange:
                    GoldChange(fields);
                    return;
                case Written.AdRewarded:
                    AdRewarded(fields);
                    return;
                case Written.IapPurchase:
                    fields.Text("product");
                    fields.Money("real_money_price");
                    return;
                case Written.InterstitialShown:
                    InterstitialShown(fields);
                    return;
                case Written.RemoveAdsPurchased:
                    fields.Money("real_money_price");
                    return;
                case Written.GameError:
                    GameError(fields, envelope.Build);
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(written), written, "Unknown written event.");
            }
        }

        /// <summary>
        /// level_start: the game (the envelope's), the mode, the level's id, its pack's version from 1 and its pack's seed in
        /// decimal digits, the attempt from 1, the set and the kind, plan_grade, and deduction_grade on a think level only, which
        /// is never a plain one.
        /// </summary>
        private static void LevelStart(EventFields fields, string game)
        {
            if (fields.Word("game", Games).TryGet(out string? named) && named != game)
            {
                fields.Report("game", named + ", but the batch's envelope is of " + game);
            }

            fields.Word("mode", Modes);
            fields.Text("level_id");
            fields.Whole("pack_version", 1);
            fields.Digits("seed");
            fields.Whole("attempt_index", 1);
            Option<string> set = fields.Word("set", Sets);
            Option<string> kind = fields.Word("kind", Kinds);
            if (fields.Object("plan_grade").TryGet(out EventFields? plan))
            {
                PlanGrade(plan, game);
            }

            if (!kind.HasValue)
            {
                fields.Skip("deduction_grade");
            }
            else if (kind == Option.Some("think"))
            {
                DeductionGrade(fields);
                if (set == Option.Some("plain"))
                {
                    fields.Report("kind", "think on a plain level: section 5 grades no plain level think");
                }
            }
            else
            {
                fields.Absent("deduction_grade", "section 5 gives it on a think level only");
            }
        }

        /// <summary>plan_grade: par, dead_end_permille, spare_need, min_free_capacity, and peak_par on Jam.</summary>
        private static void PlanGrade(EventFields plan, string game)
        {
            plan.Whole("par", 0);
            plan.Whole("dead_end_permille", 0, 1000);
            plan.Whole("spare_need", 0);
            plan.Whole("min_free_capacity", 0);
            if (game == "jam")
            {
                plan.Whole("peak_par", 0);
            }
            else
            {
                plan.Absent("peak_par", "section 5 gives it on Jam only");
            }

            plan.NoOthers();
        }

        /// <summary>deduction_grade: the rung under its contract name, D1 to D3, and the steps.</summary>
        private static void DeductionGrade(EventFields fields)
        {
            if (fields.Object("deduction_grade").TryGet(out EventFields? deduction))
            {
                deduction.Word("rung", Rungs);
                deduction.Whole("steps", 0);
                deduction.NoOthers();
            }
        }

        /// <summary>
        /// level_end: the result, which follows from ended_by; the moves and the time in milliseconds; the par stars, 1 to 3
        /// on a win and 0 otherwise; whether the spare was used; and the gold earned.
        /// </summary>
        private static void LevelEnd(EventFields fields)
        {
            Option<string> result = fields.Word("result", Results);
            Option<string> endedBy = fields.Word("ended_by", Ends);
            if (endedBy.TryGet(out string? end) && result.TryGet(out string? said) && said != ResultOf(end))
            {
                fields.Report("result", said + ", but ended_by " + end + " makes it " + ResultOf(end));
            }

            fields.Whole("moves", 0);
            fields.Whole("time_ms", 0);
            if (!endedBy.HasValue)
            {
                fields.Skip("par_stars");
            }
            else if (endedBy == Option.Some("won"))
            {
                fields.Whole("par_stars", 1, 3);
            }
            else
            {
                fields.Whole("par_stars", 0, 0);
            }

            fields.Flag("spare_used");
            fields.Whole("gold_earned", 0);
        }

        private static string ResultOf(string endedBy) => endedBy switch
        {
            "won" => "win",
            "no_legal_move" => "fail",
            "slots_full" => "fail",
            "retry" => "abandoned",
            "concede" => "abandoned",
            "quit" => "abandoned",
            _ => throw new ArgumentOutOfRangeException(nameof(endedBy), endedBy, "Unknown end of an attempt."),
        };

        /// <summary>
        /// fail_detail: the near miss, with moves_from_win on yes only; the rewind reach; the fail kind; the fail cause when
        /// the game worked it out, with losing_move_back (1 = the last move) beside capacity or deduction only; and the share
        /// cleared, in per mille.
        /// </summary>
        private static void FailDetail(EventFields fields)
        {
            Option<string> nearMiss = fields.Word("near_miss", NearMisses);
            if (!nearMiss.HasValue)
            {
                fields.Skip("moves_from_win");
            }
            else if (nearMiss == Option.Some("yes"))
            {
                fields.Whole("moves_from_win", 0);
            }
            else
            {
                fields.Absent("moves_from_win", "section 5 gives it on a near miss of yes only");
            }

            fields.Word("rewind_reach", Reaches);
            fields.Word("fail_kind", FailKinds);
            if (!fields.Has("fail_cause"))
            {
                fields.Absent("losing_move_back", "section 5 gives it beside a fail cause of capacity or deduction only");
            }
            else if (!fields.Word("fail_cause", Causes).TryGet(out string? cause))
            {
                fields.Skip("losing_move_back");
            }
            else if (cause == "unknown")
            {
                fields.Absent("losing_move_back", "section 5 gives it beside a fail cause of capacity or deduction only");
            }
            else
            {
                fields.Whole("losing_move_back", 1);
            }

            fields.Whole("cleared_permille", 0, 1000);
        }

        /// <summary>
        /// The fields offer_shown and offer_result share: the offer type, the spare's being the game's; the price and the
        /// real-money label on a gold option only; the wallet; and the fail screens of the session, this one counted. Gives
        /// the offer type when it is one.
        /// </summary>
        private static Option<string> Offer(EventFields fields, string game)
        {
            Option<string> type = fields.Word("offer_type", OfferTypes);
            if (!type.TryGet(out string? offer))
            {
                fields.Skip("price");
                fields.Skip("real_money_label");
            }
            else
            {
                Priced(fields, offer, game);
            }

            fields.Whole("gold_balance", 0);
            fields.Whole("offers_shown_this_session", 1);
            return type;
        }

        /// <summary>An offer type's own rules: a spare is the game's, and only a gold option has a price and a real-money label.</summary>
        private static void Priced(EventFields fields, string offer, string game)
        {
            if (IsSpare(offer) && offer != SpareOf(game))
            {
                fields.Report("offer_type", offer + ", but the spare of " + game + " is " + SpareOf(game));
            }

            if (IsForGold(offer))
            {
                fields.Whole("price", 0);
                fields.MoneyLabel("real_money_label");
            }
            else
            {
                fields.Absent("price", "an ad's option has no price");
                fields.Absent("real_money_label", "an ad's option has no real-money label");
            }
        }

        /// <summary>offer_result's own fields: whether the option was taken, and the length of a rewind taken, 1 to 5.</summary>
        private static void OfferResult(EventFields fields, Option<string> type)
        {
            Option<bool> accepted = fields.Flag("accepted");
            if (!accepted.TryGet(out bool isTaken) || !type.TryGet(out string? offer))
            {
                fields.Skip("rewind_moves");
            }
            else if (isTaken && GrantsRewind(offer))
            {
                fields.Whole("rewind_moves", 1, 5);
            }
            else
            {
                fields.Absent("rewind_moves", "section 5 gives it on a rewind taken only");
            }
        }

        /// <summary>gold_change: the source, the amount (below zero where gold is spent), and the balance after it.</summary>
        private static void GoldChange(EventFields fields)
        {
            Option<string> source = fields.Word("source", Sources);
            if (!source.TryGet(out string? from))
            {
                fields.Skip("amount");
            }
            else if (SpendsGold(from))
            {
                fields.Negative("amount");
            }
            else
            {
                fields.Whole("amount", 0);
            }

            fields.Whole("balance", 0);
        }

        /// <summary>
        /// ad_rewarded: what the ad granted, the first game completed, and the ads of the attempt, of the game session and of
        /// the UTC day, this one counted; a life belongs to no attempt, so its ads of the attempt are 0.
        /// </summary>
        private static void AdRewarded(EventFields fields)
        {
            Option<string> grant = fields.Word("grant", Grants);
            fields.Word("first_game", FirstGames);
            if (!grant.HasValue)
            {
                fields.Skip("ads_this_attempt");
            }
            else if (grant == Option.Some("life"))
            {
                fields.Whole("ads_this_attempt", 0, 0);
            }
            else
            {
                fields.Whole("ads_this_attempt", 1);
            }

            fields.Whole("ads_this_session", 1);
            fields.Whole("ads_this_utc_day", 1);
        }

        /// <summary>
        /// interstitial_shown: the mode and the level, the interstitials of the UTC day with this one counted, the rewarded ads of
        /// that day and, unless it is the player's first, both the seconds and the won levels since the one before.
        /// </summary>
        private static void InterstitialShown(EventFields fields)
        {
            fields.Word("mode", Modes);
            fields.Text("level_id");
            fields.Whole("interstitials_this_utc_day", 1);
            fields.Whole("rewarded_ads_this_utc_day", 0);
            if (fields.Has("seconds_since_last") || fields.Has("won_levels_since_last"))
            {
                fields.Whole("seconds_since_last", 0);
                fields.Whole("won_levels_since_last", 0);
            }
        }

        /// <summary>game_error: the exception's type by its name, the hash of its stack trace, and the envelope's build.</summary>
        private static void GameError(EventFields fields, string build)
        {
            fields.TypeName("error_type");
            fields.Hash("stack_hash");
            if (fields.Text("build").TryGet(out string? named) && named != build)
            {
                fields.Report("build", named + ", but the batch's envelope is of " + build);
            }
        }

        private static bool SpendsGold(string source) => source == "spare" || source == "rewind" || source == "skin";

        private static bool IsSpare(string offerType) => offerType == "spare_vial" || offerType == "spare_slot";

        private static bool IsForGold(string offerType) => offerType switch
        {
            "spare_vial" => true,
            "spare_slot" => true,
            "rewind" => true,
            "ad_spare" => false,
            "ad_rewind" => false,
            _ => throw new ArgumentOutOfRangeException(nameof(offerType), offerType, "Unknown offer type."),
        };

        private static bool GrantsRewind(string offerType) => offerType switch
        {
            "spare_vial" => false,
            "spare_slot" => false,
            "rewind" => true,
            "ad_spare" => false,
            "ad_rewind" => true,
            _ => throw new ArgumentOutOfRangeException(nameof(offerType), offerType, "Unknown offer type."),
        };

        /// <summary>The game's spare: Sort's vial, Jam's slot.</summary>
        private static string SpareOf(string game) => game switch
        {
            "sort" => "spare_vial",
            "jam" => "spare_slot",
            _ => throw new ArgumentOutOfRangeException(nameof(game), game, "Unknown game."),
        };
    }
}

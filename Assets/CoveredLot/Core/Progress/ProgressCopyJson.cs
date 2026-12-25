using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using SharedClient;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// The copy of a player's progress (<see cref="ProgressCopy"/>) as the phone sends it and the server keeps it, in canonical
    /// JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-progress", "formatVersion": 1,
    ///   "pack": "campaign-jam", "next": 5, "stars": "33021", "unaided": "11001",
    ///   "firstGameOver": true, "freeSpares": 1, "tags": ["not"], "insightTaught": true,
    ///   "days": { "first": "2026-12-17", "marks": "5013" }, "skins": ["brick", "cobble"],
    ///   "phones": [{ "id": "0123456789abcdef0123456789abcdef", "turn": 4, "gold": -350, "spentCents": 597, "adsRemovedBySpend": true }]
    /// }
    /// </code>
    /// The levels go by the campaign's slots. "stars" has a digit for each slot from slot 0 to the last won: the most stars its
    /// wins earned, or 0; "unaided" a 1 for each whose level was won without Insight. The days are written as in the phone's
    /// book of them (<see cref="DailyDaysJson"/>), and the phones as in its save (<see cref="PhoneSharesJson"/>).
    /// "firstGameOver" and "insightTaught" are there, as true, or not at all. Reading is strict: a text that holds anything
    /// else, or is longer than any copy, is none.
    /// </summary>
    public static class ProgressCopyJson
    {
        public const string Format = "covered-lot-progress";
        public const int FormatVersion = 1;

        /// <summary>The most characters a copy's text has: more than one with every slot, every day and every phone.</summary>
        public const int MostCharacters = 100_000;

        private const string PackMember = "pack";
        private const string NextMember = "next";
        private const string StarsMember = "stars";
        private const string UnaidedMember = "unaided";
        private const string FirstGameOverMember = "firstGameOver";
        private const string FreeSparesMember = "freeSpares";
        private const string TagsMember = "tags";
        private const string InsightTaughtMember = "insightTaught";
        private const string SkinsMember = "skins";
        private const string PhonesMember = "phones";
        private const string IsNoMark = "is there without being true";

        /// <summary>The days a copy tells of: none before the first lot there was, and none so late that the days between take much room.</summary>
        private static readonly (string First, string Last) DaysOfLots = ("2026-12-01", "2099-12-31");

        public static string Write(ProgressCopy copy) => JsonWriter.Canonical(JsonOf(copy));

        /// <summary>The copy's fingerprint: two copies have the same when they say the same.</summary>
        public static string Fingerprint(ProgressCopy copy) => JsonWriter.Fingerprint(JsonOf(copy));

        /// <summary>The copy the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<ProgressCopy> Read(string text) =>
            text.Length <= MostCharacters
                ? BookJson.Read<ProgressCopy>(text, Format, FormatVersion, CopyOf)
                : new FileLoadResult<ProgressCopy>.Invalid(new[] { new FileProblem("$", "is longer than any copy") });

        private static JsonObject JsonOf(ProgressCopy copy)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(PackMember, new JsonString(ShippedPacks.IdOf(ShippedPack.Campaign).Value)));
            members.Add(new JsonMember(NextMember, new JsonInteger(copy.Levels.Next.Value)));
            members.Add(new JsonMember(StarsMember, new JsonString(copy.Levels.Stars.Text)));
            members.Add(new JsonMember(UnaidedMember, new JsonString(copy.Levels.Unaided.Text)));
            BookJson.AddMark(members, FirstGameOverMember, copy.FirstSteps.FirstGame == FirstGame.Completed);
            members.Add(new JsonMember(FreeSparesMember, new JsonInteger(copy.FirstSteps.FreeSpares)));
            members.Add(new JsonMember(TagsMember, TagBookJson.JsonOf(copy.FirstSteps.Tags)));
            BookJson.AddMark(members, InsightTaughtMember, copy.FirstSteps.IsTaughtInsight);
            DailyDaysJson.AddTo(members, copy.Days);
            members.Add(new JsonMember(SkinsMember, SkinNames.JsonOf(copy.Skins)));
            members.Add(new JsonMember(PhonesMember, PhoneSharesJson.JsonOf(copy.Phones)));
            return new JsonObject(members);
        }

        private static ProgressCopy? CopyOf(JsonFields root, List<FileProblem> problems)
        {
            LevelsReached? levels = LevelsIn(root);
            FirstSteps? firstSteps = FirstStepsIn(root);
            DailyDays? days = DaysIn(root, problems);
            Option<ReadOnlyArray<LotSkin>> skins = SkinsIn(root);
            PhoneShares? phones = PhoneSharesJson.In(root, PhonesMember, problems);
            return levels != null && firstSteps != null && days != null && skins.TryGet(out ReadOnlyArray<LotSkin> kept) && phones != null
                ? new ProgressCopy(levels, firstSteps, days, kept, phones)
                : null;
        }

        private static LevelsReached? LevelsIn(JsonFields root)
        {
            string? pack = root.RequiredString(PackMember);
            if (pack != null && pack != ShippedPacks.IdOf(ShippedPack.Campaign).Value)
            {
                root.Report(PackMember, "is not the campaign");
            }

            long? next = root.RequiredInteger(NextMember, 0, LevelsReached.MostSlots);
            Option<SlotDigits> stars = DigitsIn(root, StarsMember, LevelsReached.MostStars);
            Option<SlotDigits> unaided = DigitsIn(root, UnaidedMember, 1);
            if (next == null || !stars.TryGet(out SlotDigits? won) || !unaided.TryGet(out SlotDigits? alone))
            {
                return null;
            }

            if (won.Count > next.Value)
            {
                root.Report(NextMember, "is not past every level won");
                return null;
            }

            if (!alone.AreWithin(won))
            {
                root.Report(UnaidedMember, "names a level that was not won");
                return null;
            }

            return new LevelsReached(new LevelIndex((int)next.Value), won, alone);
        }

        /// <summary>The digits the member writes; None after reporting why they do not read.</summary>
        private static Option<SlotDigits> DigitsIn(JsonFields root, string member, int highest)
        {
            string? text = root.RequiredString(member);
            if (text == null)
            {
                return Option.None<SlotDigits>();
            }

            Option<SlotDigits> digits = SlotDigits.Kept(text, highest);
            if (!digits.HasValue)
            {
                root.Report(member, "is not a digit for each slot, the last one other than 0");
            }

            return digits;
        }

        private static FirstSteps? FirstStepsIn(JsonFields root)
        {
            bool? firstGameOver = AnswerFields.MarkIn(root, FirstGameOverMember, IsNoMark);
            long? freeSpares = root.RequiredInteger(FreeSparesMember, 0, Onboarding.FreeSpares);
            TagBook? tags = TagBookJson.In(root, TagsMember);
            bool? insightTaught = AnswerFields.MarkIn(root, InsightTaughtMember, IsNoMark);
            return firstGameOver != null && freeSpares != null && tags != null && insightTaught != null
                ? new FirstSteps(firstGameOver.Value ? FirstGame.Completed : FirstGame.InProgress, (int)freeSpares.Value, tags, insightTaught.Value)
                : null;
        }

        private static DailyDays? DaysIn(JsonFields root, List<FileProblem> problems)
        {
            DailyDays? days = DailyDaysJson.In(root, problems);
            if (days == null || !days.First.TryGet(out UtcDay first) || !days.Last.TryGet(out UtcDay last))
            {
                return days;
            }

            bool areOfLots = string.CompareOrdinal(DailyLevel.KeyOf(first), DaysOfLots.First) >= 0
                && string.CompareOrdinal(DailyLevel.KeyOf(last), DaysOfLots.Last) <= 0;
            if (!areOfLots)
            {
                root.Report(DailyDaysJson.DaysMember, "are not all days that had a lot");
                return null;
            }

            return days;
        }

        private static Option<ReadOnlyArray<LotSkin>> SkinsIn(JsonFields root)
        {
            Option<ReadOnlyArray<LotSkin>> skins = SkinNames.In(root, SkinsMember, ProgressCopy.IsKept, "are not skins that gold buys or the Daily Lot gives, each once");
            if (skins.TryGet(out ReadOnlyArray<LotSkin> kept) && !kept.SequenceEqual(ProgressCopy.InOrder(kept)))
            {
                root.Report(SkinsMember, "are not in the shop's order");
                return Option.None<ReadOnlyArray<LotSkin>>();
            }

            return skins;
        }
    }
}

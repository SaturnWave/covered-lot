using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// A player's days with the Daily Lot in what the game keeps, the phone's book of it and the copy of a player's progress
    /// online: a member "days", <c>{ "first": "2026-12-17", "marks": "5013" }</c>, with a digit for each day from the first
    /// (<see cref="DailyMark"/>), which is left out while no day has been played.
    /// </summary>
    internal static class DailyDaysJson
    {
        internal const string DaysMember = "days";

        private const string FirstMember = "first";
        private const string MarksMember = "marks";

        internal static void AddTo(List<JsonMember> members, DailyDays days)
        {
            if (days.First.TryGet(out UtcDay first))
            {
                members.Add(new JsonMember(DaysMember, new JsonObject(new[]
                {
                    new JsonMember(FirstMember, new JsonString(DailyLevel.KeyOf(first))),
                    new JsonMember(MarksMember, new JsonString(days.Digits)),
                })));
            }
        }

        /// <summary>The days the object holds, none when it has no member for them; null after reporting why not.</summary>
        internal static DailyDays? In(JsonFields root, List<FileProblem> problems)
        {
            JsonValue? value = root.Optional(DaysMember);
            if (value == null)
            {
                return DailyDays.None;
            }

            JsonFields? days = JsonFields.Of(value, root.PathOf(DaysMember), problems);
            string? first = days?.RequiredString(FirstMember);
            string? marks = days?.RequiredString(MarksMember);
            if (days == null || first == null || marks == null)
            {
                return null;
            }

            days.RejectUnknownFields();
            if (DailyLevel.DayOf(first).TryGet(out UtcDay day) && DailyDays.Kept(day, marks).TryGet(out DailyDays? kept))
            {
                return kept;
            }

            days.Report(MarksMember, "are not the marks of the days from a first day played");
            return null;
        }
    }
}

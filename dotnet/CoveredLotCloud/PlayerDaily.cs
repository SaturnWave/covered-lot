using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player's Daily Lot record, the Protected Cloud Save item <see cref="Key"/>, which the player can read and only a
    /// server can write: for each day they opened a counted attempt on, "opened" or the attempt's result
    /// (<see cref="DailyAttempt"/>). <c>{"v":1,"days":{"2026-12-16":{"state":"won","peak":5,"par":4},"2026-12-17":{"state":"opened"}}}</c>,
    /// the days by their key. About 40 bytes a day; DeleteMyData deletes it with the player's other items. Only the module
    /// writes it, so a stored value of another shape, or a win below its par, is a defect and does not read.
    /// </summary>
    public sealed class PlayerDaily
    {
        /// <summary>The Protected Cloud Save key. "test-" because only test players and bots play the daily before the release (U30).</summary>
        public const string Key = "test-daily";

        private const int Version = 1;
        private const string VersionField = "v";
        private const string DaysField = "days";
        private const string StateField = "state";
        private const string PeakField = "peak";
        private const string ParField = "par";
        private const string OpenedState = "opened";
        private const string WonState = "won";
        private const string FailedState = "failed";
        private const string ConcededState = "conceded";

        /// <summary>Each day's attempt, by day, so that the stored text does not depend on the order of the calls.</summary>
        private readonly SortedDictionary<DailyDay, DailyAttempt> _days;

        private PlayerDaily(SortedDictionary<DailyDay, DailyAttempt> days) => _days = days;

        /// <summary>A player who never opened a counted attempt.</summary>
        public static PlayerDaily None { get; } = new(new SortedDictionary<DailyDay, DailyAttempt>());

        /// <summary>The player's counted attempt of the day, when they opened one.</summary>
        public Option<DailyAttempt> On(DailyDay day) =>
            _days.TryGetValue(day, out DailyAttempt? attempt) ? Option.Some(attempt) : Option.None<DailyAttempt>();

        /// <summary>This record with the day's counted attempt opened. Throws when the player opened it already.</summary>
        public PlayerDaily Opening(DailyDay day)
        {
            if (_days.ContainsKey(day))
            {
                throw new InvalidOperationException("The player opened the day's counted attempt already.");
            }

            return new PlayerDaily(new SortedDictionary<DailyDay, DailyAttempt>(_days) { [day] = new DailyAttempt.Opened() });
        }

        /// <summary>This record with the day's counted attempt counted, with its result. Throws unless the attempt is open.</summary>
        public PlayerDaily Counting(DailyDay day, DailyResult result)
        {
            if (!(On(day).TryGet(out DailyAttempt? attempt) && attempt is DailyAttempt.Opened))
            {
                throw new InvalidOperationException("Only an open counted attempt is counted.");
            }

            return new PlayerDaily(new SortedDictionary<DailyDay, DailyAttempt>(_days) { [day] = new DailyAttempt.Counted(result) });
        }

        /// <summary>
        /// The player's points in a league period (Q184, Q189): the points of their counted results of its days, of which
        /// the period counts its best days (<see cref="LeagueRules.TotalOf"/>). An attempt opened and never counted scores
        /// nothing, as a day not played does.
        /// </summary>
        public LeaguePoints PointsIn(LeaguePeriod period) =>
            LeagueRules.TotalOf(period.Kind, _days
                .Where(day => period.Contains(day.Key))
                .Select(day => day.Value)
                .OfType<DailyAttempt.Counted>()
                .Select(counted => LeaguePoints.Of(counted.Result)));

        /// <summary>
        /// Whether the player has a counted result of a day of the period, of any end: their first one joins them to the
        /// period (Q188, Q190). An attempt opened and never counted does not.
        /// </summary>
        public bool HasCountedDayIn(LeaguePeriod period) =>
            _days.Any(day => period.Contains(day.Key) && day.Value is DailyAttempt.Counted);

        public JObject ToJson()
        {
            var days = new JObject();
            foreach (KeyValuePair<DailyDay, DailyAttempt> day in _days)
            {
                days.Add(day.Key.Key, EntryOf(day.Value));
            }

            return new JObject { [VersionField] = Version, [DaysField] = days };
        }

        /// <summary>
        /// Reads a stored value. Throws <see cref="FormatException"/> when it is not the record's shape: v 1 and the days, each
        /// a day's key with "opened", or with an end, a peak and a par.
        /// </summary>
        public static PlayerDaily FromJson(JToken value)
        {
            if (!(value is JObject record) || record.Count != 2
                || !(record[VersionField] is JValue { Type: JTokenType.Integer, Value: long version }) || version != Version
                || !(record[DaysField] is JObject days))
            {
                throw new FormatException("The player's daily record is not an object of v 1 and the days.");
            }

            var read = new SortedDictionary<DailyDay, DailyAttempt>();
            foreach (JProperty day in days.Properties())
            {
                if (!DailyDay.Parse(day.Name).TryGet(out DailyDay parsed))
                {
                    throw new FormatException("The player's daily record holds a day that is not a day's key.");
                }

                read.Add(parsed, AttemptOf(day.Value));
            }

            return new PlayerDaily(read);
        }

        private static JObject EntryOf(DailyAttempt attempt) => attempt switch
        {
            DailyAttempt.Opened => new JObject { [StateField] = OpenedState },
            DailyAttempt.Counted counted => new JObject
            {
                [StateField] = StateOf(counted.Result.End),
                [PeakField] = counted.Result.Peak.Bays.Value,
                [ParField] = counted.Result.Par.Bays.Value,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(attempt), attempt, "Not a state of a counted attempt."),
        };

        private static DailyAttempt AttemptOf(JToken value)
        {
            if (!(value is JObject entry) || !(entry[StateField] is JValue { Type: JTokenType.String, Value: string state }))
            {
                throw new FormatException("A day of the player's daily record is not an object with a state.");
            }

            if (state == OpenedState && entry.Count == 1)
            {
                return new DailyAttempt.Opened();
            }

            if (!EndNamed(state).TryGet(out DailyEnd end) || entry.Count != 3)
            {
                throw new FormatException("A day of the player's daily record is neither opened nor a result with a peak and a par.");
            }

            CapacityCount peak = BaysIn(entry, PeakField);
            CapacityCount par = BaysIn(entry, ParField);
            if (end == DailyEnd.Won && peak.Value < par.Value)
            {
                throw new FormatException("A win in the player's daily record has a peak below its par, which no win reaches.");
            }

            return new DailyAttempt.Counted(new DailyResult(end, new Peak(peak), new PeakPar(par)));
        }

        private static string StateOf(DailyEnd end) => end switch
        {
            DailyEnd.Won => WonState,
            DailyEnd.Failed => FailedState,
            DailyEnd.Conceded => ConcededState,
            _ => throw new ArgumentOutOfRangeException(nameof(end), end, "Not an end of a counted attempt."),
        };

        private static Option<DailyEnd> EndNamed(string state) => state switch
        {
            WonState => Option.Some(DailyEnd.Won),
            FailedState => Option.Some(DailyEnd.Failed),
            ConcededState => Option.Some(DailyEnd.Conceded),
            _ => Option.None<DailyEnd>(),
        };

        /// <summary>The named field's value as a count of bays. Throws <see cref="FormatException"/> otherwise.</summary>
        private static CapacityCount BaysIn(JObject entry, string field) =>
            entry[field] is JValue { Type: JTokenType.Integer, Value: long bays } && bays >= 0 && bays <= int.MaxValue
                ? new CapacityCount((int)bays)
                : throw new FormatException("A result in the player's daily record has a peak or a par that is not a count of bays.");
    }
}

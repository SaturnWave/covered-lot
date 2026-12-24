using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The parts the duels' stored values share (<see cref="DuelState"/>, <see cref="DuelRecord"/>), beside the league's
    /// (<see cref="StoredJson"/>): a rating, <c>{"value":1500.0,"deviation":500.0,"volatility":0.09}</c>; a play, as the
    /// answers write one (<see cref="DuelAnswerJson"/>); a moment, as its Unix seconds (<see cref="MomentJson"/>), which a
    /// <see cref="DeletionRequest"/> holds too; and a duel's id. Only the module and its tools write them, so the readers throw
    /// <see cref="FormatException"/>, with the text given, for any other shape. A rating's numbers read as whole numbers too,
    /// since a whole number may come back from Cloud Save without its ".0" (<see cref="SameAsWritten"/>).
    /// </summary>
    internal static class DuelJson
    {
        public const string ValueField = "value";
        public const string DeviationField = "deviation";
        public const string VolatilityField = "volatility";
        private const int RatingFieldCount = 3;
        private const int CountedPlayFieldCount = 3;
        private static readonly long LastSecond = DateTimeOffset.MaxValue.ToUnixTimeSeconds();

        public static JObject RatingJson(DuelRating rating) => new()
        {
            [ValueField] = rating.Value.Points,
            [DeviationField] = rating.Deviation.Points,
            [VolatilityField] = rating.Volatility.Value,
        };

        /// <summary>The field as a rating: a value, and a deviation and a volatility above zero.</summary>
        public static DuelRating RatingIn(JObject owner, string field, string what)
        {
            if (!(owner[field] is JObject rating) || rating.Count != RatingFieldCount)
            {
                throw new FormatException(what + " has no " + field + " of a value, a deviation and a volatility.");
            }

            double value = NumberIn(rating, ValueField, what);
            double deviation = NumberIn(rating, DeviationField, what);
            double volatility = NumberIn(rating, VolatilityField, what);
            if (deviation <= 0 || volatility <= 0)
            {
                throw new FormatException(what + " has a rating whose deviation or volatility is not above zero.");
            }

            return new DuelRating(new RatingValue(value), new RatingDeviation(deviation), new RatingVolatility(volatility));
        }

        public static JObject PlayJson(DuelPlay play) => play switch
        {
            DuelPlay.Counted counted => new JObject
            {
                [DuelAnswerJson.EndMember] = DailyAnswerJson.NameOf(counted.Result.End),
                [DuelAnswerJson.PeakMember] = counted.Result.Peak.Bays.Value,
                [DuelAnswerJson.ParMember] = counted.Result.Par.Bays.Value,
            },
            DuelPlay.Unsent => new JObject { [DuelAnswerJson.EndMember] = DuelAnswerJson.UnsentEnd },
            _ => throw new ArgumentOutOfRangeException(nameof(play), play, "Not a play of a duel."),
        };

        /// <summary>The field as a play: an attempt not sent, or a counted one, whose peak is never below the par for a win.</summary>
        public static DuelPlay PlayIn(JObject owner, string field, string what)
        {
            if (!(owner[field] is JObject play))
            {
                throw new FormatException(what + " has no " + field + " play.");
            }

            if (StoredJson.TextIn(play, DuelAnswerJson.EndMember, what) == DuelAnswerJson.UnsentEnd)
            {
                return play.Count == 1 ? new DuelPlay.Unsent() : throw new FormatException(what + " has an unsent play with more than its end.");
            }

            DailyEnd end = StoredJson.NamedIn(play, DuelAnswerJson.EndMember, DailyAnswerJson.EndNamed, what);
            int peak = StoredJson.CountIn(play, DuelAnswerJson.PeakMember, int.MaxValue, what);
            int par = StoredJson.CountIn(play, DuelAnswerJson.ParMember, int.MaxValue, what);
            if (play.Count != CountedPlayFieldCount || (end == DailyEnd.Won && peak < par))
            {
                throw new FormatException(what + " has a counted play of other fields than its end, peak and par, or a win below its par.");
            }

            return new DuelPlay.Counted(new DailyResult(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par))));
        }

        /// <summary>
        /// A moment as the duels store it: its Unix seconds, not its text. The module's Cloud Save SDK reads a stored value
        /// with Newtonsoft's defaults, which read a text that looks like a date and a time as a date, so a moment stored as
        /// <c>yyyy-MM-ddTHH:mm:ssZ</c> would not read back as the text written.
        /// </summary>
        public static long MomentJson(DateTimeOffset moment) => moment.ToUnixTimeSeconds();

        /// <summary>The field as a moment: whole Unix seconds, from 1970 up to the last second .NET can hold.</summary>
        public static DateTimeOffset MomentIn(JObject owner, string field, string what) =>
            owner[field] is JValue { Type: JTokenType.Integer, Value: long seconds } && seconds >= 0 && seconds <= LastSecond
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : throw new FormatException(what + " has no " + field + " of Unix seconds.");

        public static DuelId DuelIn(JObject owner, string field, string what) =>
            DuelId.Parse(StoredJson.TextIn(owner, field, what)).TryGet(out DuelId? duel)
                ? duel
                : throw new FormatException(what + " has a " + field + " that is no duel's id.");

        /// <summary>
        /// Whether the stored value is the one written, member by member: Cloud Save may give a whole number back without its
        /// ".0", so two numbers are the same when their values are. The readers take a stored value only when writing what
        /// they read gives the same value, so that a field they do not know is never kept silently.
        /// </summary>
        public static bool SameAsWritten(JToken written, JToken stored) => (written, stored) switch
        {
            (JObject writtenObject, JObject storedObject) => writtenObject.Count == storedObject.Count
                && writtenObject.Properties().All(member =>
                    storedObject.TryGetValue(member.Name, StringComparison.Ordinal, out JToken? value) && SameAsWritten(member.Value, value)),
            (JArray writtenArray, JArray storedArray) => writtenArray.Count == storedArray.Count
                && writtenArray.Zip(storedArray).All(pair => SameAsWritten(pair.First, pair.Second)),
            (JValue { Type: JTokenType.Float or JTokenType.Integer } writtenNumber, JValue { Type: JTokenType.Float or JTokenType.Integer } storedNumber) =>
                (double)writtenNumber == (double)storedNumber,
            _ => JToken.DeepEquals(written, stored),
        };

        /// <summary>The field as a finite number, whole or not.</summary>
        private static double NumberIn(JObject owner, string field, string what) =>
            owner[field] is JValue { Type: JTokenType.Float or JTokenType.Integer } number && double.IsFinite((double)number)
                ? (double)number
                : throw new FormatException(what + " has no finite " + field + ".");
    }
}

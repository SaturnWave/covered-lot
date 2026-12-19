using System;
using System.Globalization;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' moments as the module answers them: UTC to the whole second, written <c>yyyy-MM-ddTHH:mm:ssZ</c>
    /// (<see cref="DuelAnswerJson.IsTime"/>). A call reads the server's clock once, to the whole second (<see cref="Now"/>), so
    /// that every moment it stores, as its Unix seconds (<see cref="DuelJson.MomentJson"/>), reads back as it was.
    /// </summary>
    public static class DuelTimes
    {
        private const string Format = "yyyy-MM-dd'T'HH:mm:ss'Z'";

        /// <summary>The clock's moment, to the whole second below it.</summary>
        public static DateTimeOffset Now(TimeProvider clock) => DateTimeOffset.FromUnixTimeSeconds(clock.GetUtcNow().ToUnixTimeSeconds());

        public static string Text(DateTimeOffset moment) => moment.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture);
    }
}

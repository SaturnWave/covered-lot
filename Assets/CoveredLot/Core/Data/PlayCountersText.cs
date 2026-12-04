using System.Text;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The game-session counts as text (P12 item 8), kept in a file whatever the player chose, as the fail offer reads them
    /// (shared §7, Q44): the format line "covered-lot-greybox-counters 1", then one line for each count, each ending with LF:
    /// "session 3", "background 1796000000" or "background none" (since when the app has been in the background),
    /// "last-event 1796000000", "fail-screens 0", "ads-session 0" and "ads-day 20787 0" (the UTC day's number and its
    /// rewarded ads); moments are whole seconds since 1970 UTC. Read is strict: anything else gives None, and the game
    /// counts afresh.
    /// </summary>
    public static class PlayCountersText
    {
        private const string FormatLine = "covered-lot-greybox-counters 1";
        private const string Session = "session";
        private const string Background = "background";
        private const string LastEvent = "last-event";
        private const string FailScreens = "fail-screens";
        private const string AdsSession = "ads-session";
        private const string AdsDay = "ads-day";
        private const string NoMoment = "none";

        /// <summary>The format line and the six counts' lines, and the empty part after the last LF.</summary>
        private const int Parts = 8;

        /// <summary>The latest game session the text holds: one short of an int's end, so the next session has a number.</summary>
        public const int MostSessions = int.MaxValue - 1;

        public static string Write(PlayCounters counters)
        {
            string background = counters.BackgroundSince.TryGet(out UtcInstant since) ? PlainDigits.Write(since.UnixSeconds) : NoMoment;
            return new StringBuilder(FormatLine).Append('\n')
                .Append(Session).Append(' ').Append(PlainDigits.Write(counters.Session.Value)).Append('\n')
                .Append(Background).Append(' ').Append(background).Append('\n')
                .Append(LastEvent).Append(' ').Append(PlainDigits.Write(counters.LastEventAt.UnixSeconds)).Append('\n')
                .Append(FailScreens).Append(' ').Append(PlainDigits.Write(counters.FailScreensThisSession.Value)).Append('\n')
                .Append(AdsSession).Append(' ').Append(PlainDigits.Write(counters.RewardedAdsThisSession.Value)).Append('\n')
                .Append(AdsDay).Append(' ').Append(PlainDigits.Write(counters.RewardedAdsOfDay.Day.Number))
                .Append(' ').Append(PlainDigits.Write(counters.RewardedAdsOfDay.Ads.Value)).Append('\n')
                .ToString();
        }

        /// <summary>The counts the text holds; None for anything but the form <see cref="Write"/> writes.</summary>
        public static Option<PlayCounters> Read(string text)
        {
            string[] lines = text.Split('\n');
            if (!(lines.Length == Parts && lines[0] == FormatLine && lines[Parts - 1].Length == 0
                && Number(lines[1], Session, MostSessions).TryGet(out long session) && session >= 1
                && TryBackground(lines[2], out Option<UtcInstant> background)
                && Number(lines[3], LastEvent, long.MaxValue).TryGet(out long lastEvent)
                && Number(lines[4], FailScreens, int.MaxValue).TryGet(out long failScreens)
                && Number(lines[5], AdsSession, int.MaxValue).TryGet(out long adsSession)
                && TryDayAds(lines[6], out DayAdCount dayAds)))
            {
                return Option.None<PlayCounters>();
            }

            return Option.Some(PlayCounters.Restore(
                new GameSessionNumber((int)session),
                background,
                new UtcInstant(lastEvent),
                new OfferCount((int)failScreens),
                new AdCount((int)adsSession),
                dayAds));
        }

        /// <summary>The number of a line "name digits", at most <paramref name="most"/>; None for another line.</summary>
        private static Option<long> Number(string line, string name, long most)
        {
            string[] words = line.Split(' ');
            return words.Length == 2 && words[0] == name ? PlainDigits.Read(words[1], most) : Option.None<long>();
        }

        /// <summary>Reads a line "background none" or "background digits"; false for another line.</summary>
        private static bool TryBackground(string line, out Option<UtcInstant> since)
        {
            since = Option.None<UtcInstant>();
            string[] words = line.Split(' ');
            if (words.Length != 2 || words[0] != Background)
            {
                return false;
            }

            if (words[1] == NoMoment)
            {
                return true;
            }

            if (!PlainDigits.Read(words[1], long.MaxValue).TryGet(out long seconds))
            {
                return false;
            }

            since = Option.Some(new UtcInstant(seconds));
            return true;
        }

        /// <summary>Reads a line "ads-day day ads"; false for another line.</summary>
        private static bool TryDayAds(string line, out DayAdCount dayAds)
        {
            dayAds = default;
            string[] words = line.Split(' ');
            if (!(words.Length == 3 && words[0] == AdsDay
                && PlainDigits.Read(words[1], long.MaxValue).TryGet(out long day)
                && PlainDigits.Read(words[2], int.MaxValue).TryGet(out long ads)))
            {
                return false;
            }

            dayAds = new DayAdCount(new UtcDay(day), new AdCount((int)ads));
            return true;
        }
    }
}

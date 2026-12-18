using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The week's close as the kept test players meet it (docs/league-server.md section 8), once their week is final, from
    /// the Tuesday after it at 00:00 UTC. One after another, each is signed in again with its session token, and GetLeague
    /// must show it its week's result as its standings gave it at the end of the bots' run: its place, the group's size,
    /// its points and the place's band. The first member back closes the group within that call, unless the hourly cleanup
    /// closed it first (section 3): the run shows how long each call that closed a group took, and how long the calls
    /// took in all, each within Cloud Code's 15 seconds. Each record
    /// must then hold the result, seen, and no longer list the week's group. A result already seen before the call, after a
    /// run that broke off, is checked in the record alone. A sign-in that gives a new session token is kept in the close
    /// file at once, so that a run again can sign the player in.
    /// </summary>
    public sealed class LeagueCloseCheck
    {
        /// <summary>Cloud Code's limit on a call, in milliseconds.</summary>
        private const double CloudCodeLimit = 15_000;

        private readonly UgsRest _ugs;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;
        private readonly TimedCalls _getLeague = new(ModuleCall.GetLeagueFunction);

        public LeagueCloseCheck(UgsRest ugs, TestPlayers players, CheckReport report)
        {
            _ugs = ugs;
            _players = players;
            _report = report;
        }

        /// <summary>
        /// The close's run on the players the close file keeps, as read from it, every one of whom the run must sign in
        /// before the caller deletes any: a run that breaks off deletes none, so that the next run finds each record as the
        /// close left it, its result marked seen where an answer showed it. Breaks off before any sign-in when the week is
        /// not final yet.
        /// </summary>
        public async Task RunAsync(string closeFile, KeptPlayers kept)
        {
            if (DateTimeOffset.UtcNow < kept.Week.FinalAt)
            {
                throw new CheckBrokeOffException("The week " + kept.Week.Key + " is not final until "
                    + kept.Week.FinalAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC; run the close then.");
            }

            foreach (KeptPlayer player in kept.Players)
            {
                TestPlayer signedIn = await _players.SignInAsync(player);
                if (signedIn.Session != player.Session)
                {
                    kept = kept.WithSession(player.Id, signedIn.Session);
                    Write(closeFile, kept);
                }

                await ExpectResultAsync(signedIn, player.Expected, kept.Week);
            }

            Console.WriteLine(_getLeague);
            _report.Expect(_getLeague.LongestMilliseconds < CloudCodeLimit,
                "every GetLeague of the close answered within Cloud Code's 15 seconds, the first one back closing its group unless the cleanup had",
                "the longest took " + TimedCalls.Shown(_getLeague.LongestMilliseconds));
        }

        /// <summary>The players the close file keeps; breaks off when the file is not one a bots' run wrote.</summary>
        public static KeptPlayers Read(string closeFile)
        {
            try
            {
                return KeptPlayers.FromJson(JToken.Parse(File.ReadAllText(closeFile)));
            }
            catch (FileNotFoundException)
            {
                throw new CheckBrokeOffException("No close file: a bots' run kept no test player for a week's close.");
            }
            catch (JsonReaderException unread)
            {
                throw new CheckBrokeOffException("The close file is not JSON: " + unread.Message);
            }
            catch (FormatException refused)
            {
                throw new CheckBrokeOffException("The close file is not one a bots' run wrote: " + refused.Message);
            }
        }

        /// <summary>
        /// Writes the players to the close file, which only the run that kept them and the close's run write: to a new file
        /// first, then moved into its place, so that a write that fails leaves the close file as it was, never half written.
        /// </summary>
        public static void Write(string closeFile, KeptPlayers kept)
        {
            string written = closeFile + ".new";
            File.WriteAllText(written, kept.ToJson().ToString(Formatting.None) + "\n");
            File.Move(written, closeFile, overwrite: true);
        }

        /// <summary>
        /// The player's GetLeague shows it the week's result once, as expected, unless its record held the result seen
        /// already; then its record holds the result, seen, and lists the week's group no more.
        /// </summary>
        private async Task ExpectResultAsync(TestPlayer player, LeagueResult expected, LeaguePeriod week)
        {
            RecordRead before = await RecordOfAsync(player);
            List<KeptResult> resultsBefore = before.Record.TryGet(out LeagueRecord? earlier)
                ? earlier.Results.Where(kept => IsOfTheWeek(kept.Result, week)).ToList()
                : new List<KeptResult>();
            bool seenBefore = resultsBefore.Any(kept => kept.Seen);

            (Reply reply, double milliseconds) = await _getLeague.TimedAsync(() =>
                _ugs.CallAsync(player, ModuleCall.GetLeagueFunction, new JObject { [ModuleCall.MonthParameter] = false }));
            if (resultsBefore.Count == 0)
            {
                Console.WriteLine("the GetLeague of " + player + " closed its group of " + week.Key + " in " + TimedCalls.Shown(milliseconds));
            }

            if (!LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? answer))
            {
                _report.Expect(false, "GetLeague answers " + player + " as the phone reads it, once its week is final", reply);
                return;
            }

            List<LeagueResult> shown = answer.Results.Where(result => IsOfTheWeek(result, week)).ToList();
            if (seenBefore)
            {
                _report.Expect(shown.Count == 0, "GetLeague shows " + player + " its result of " + week.Key + " no more, as an earlier run's answer showed it", reply);
            }
            else
            {
                _report.Expect(shown.Count == 1 && Same(shown[0], expected),
                    "GetLeague shows " + player + " its result of " + week.Key + " once, as its standings gave it: " + Describe(expected),
                    string.Join(" | ", shown.Select(Describe)) + " (" + reply.Describe() + ")");
            }

            RecordRead after = await RecordOfAsync(player);
            bool recorded = after.Record.TryGet(out LeagueRecord? read)
                && read.Results.Count(result => IsOfTheWeek(result.Result, week)) == 1
                && read.Results.Single(result => IsOfTheWeek(result.Result, week)) is { Seen: true } keptResult && Same(keptResult.Result, expected)
                && !read.GroupIn(week).HasValue;
            _report.Expect(recorded, "the record of " + player + " holds its result of " + week.Key + ", seen, and lists the week's group no more", after.Seen);
        }

        private async Task<RecordRead> RecordOfAsync(TestPlayer player) => RecordRead.In(await _ugs.ItemsAsync(player, "protected/"));

        private static bool IsOfTheWeek(LeagueResult result, LeaguePeriod week) => result.Kind == LeagueKind.Weekly && result.Period == week.Key;

        /// <summary>Whether the two results are of one period, at one place, of one group's size, with the same points and band.</summary>
        public static bool Same(LeagueResult left, LeagueResult right) =>
            left.Kind == right.Kind && left.Period == right.Period && left.Place == right.Place && left.Size == right.Size
            && left.Points == right.Points && left.Band == right.Band;

        /// <summary>The result in words, such as "place 3 of 31, 3 points, third".</summary>
        public static string Describe(LeagueResult result) =>
            "place " + result.Place + " of " + result.Size.ToString(CultureInfo.InvariantCulture) + ", " + result.Points + " points, "
            + LeagueAnswerJson.NameOf(result.Band);
    }
}

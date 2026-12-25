extern alias live;
extern alias livepool;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Check;
using Xunit;
using Live = live::CoveredLotCloud;
using LivePool = livepool::CoveredLotCloud.Pool;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The players' module, CoveredLotLive, beside the tests', CoveredLotCloud (docs/live-server.md). It is built from the same
    /// files but SubmitWin's, with the same packages and references, so what the tests hold the one to holds for the other. It
    /// stores under names of its own, each the tests' name with "live-" in front, so that the two meet nowhere; its pool tool and
    /// the scripts reach the same names.
    /// </summary>
    public sealed class PlayersModuleTests
    {
        /// <summary>The files of the tests' module that the players' is built without: the endpoint SubmitWin and what only it needs.</summary>
        private static readonly string[] SubmitWinsOwn =
        {
            "BestStars.cs", "CoveredLotCloudModule.Wins.cs", "EmbeddedLevelTexts.cs", "ProgressStore.cs", "ServerLevels.cs", "SubmitWinAnswer.cs",
            "WinCheck.cs", "WinVerdict.cs",
        };

        /// <summary>A name of either module's in a line of code.</summary>
        private static readonly Regex WrittenOut = new("\"(test|live)-", RegexOptions.CultureInvariant);

        [Fact]
        public void The_players_module_stores_everything_under_a_name_of_its_own()
        {
            IReadOnlyDictionary<string, string> tests = TextsOf(typeof(StoredNames).Assembly);
            IReadOnlyDictionary<string, string> players = TextsOf(typeof(Live.StoredNames).Assembly);

            Assert.Equal(
                new[]
                {
                    "DailyPoolItem.CustomId: test-daily-pool, live-daily-pool",
                    "DeletionRequest.Item: test-deletions, live-deletions",
                    "DeletionRequest.OtherItem: live-deletions, test-deletions",
                    "DuelItems.CodePrefix: test-duel-code-, live-duel-code-",
                    "DuelItems.DueKey: due, live-due",
                    "DuelItems.LastDuelKey: last-duel, live-last-duel",
                    "DuelItems.PlayerPrefix: test-duel-player-, live-duel-player-",
                    "DuelItems.Prefix: test-duel-, live-duel-",
                    "DuelItems.RatingKey: rating, live-rating",
                    "DuelItems.WaitingKey: waiting, live-waiting",
                    "DuelPoolItems.Count: test-duel-pool-count, live-duel-pool-count",
                    "DuelPoolItems.SlotItemStart: test-duel-pool-, live-duel-pool-",
                    "FiguresParts.CustomIdStart: test-daily-figures-, live-daily-figures-",
                    "LeagueItems.Start: test-league-, live-league-",
                    "LeagueRecord.Key: test-league, live-league",
                    "PlayerDaily.Key: test-daily, live-daily",
                    "StoredCopy.Key: test-progress, live-progress",
                    "StoredNames.IndexedStart: , live-",
                    "StoredNames.OtherStart: live-, test-",
                    "StoredNames.Start: test-, live-",
                },
                players.Where(text => tests[text.Key] != text.Value)
                    .Select(text => text.Key + ": " + tests[text.Key] + ", " + text.Value)
                    .Order(StringComparer.Ordinal));
        }

        /// <summary>One written out elsewhere would be the same in both modules.</summary>
        [Fact]
        public void No_file_of_the_module_but_StoredNames_writes_out_how_a_name_begins()
        {
            IEnumerable<string> found = SourcesOf("dotnet/CoveredLotCloud")
                .Where(path => Path.GetFileName(path) != "StoredNames.cs")
                .SelectMany(path => File.ReadLines(path)
                    .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && WrittenOut.IsMatch(line))
                    .Select(line => Path.GetFileName(path) + ": " + line.Trim()));

            Assert.Empty(found);
        }

        [Fact]
        public void It_is_built_from_every_file_of_the_tests_module_but_SubmitWin_s()
        {
            string[] files = SourcesOf("dotnet/CoveredLotCloud").Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal).ToArray();
            XElement project = ProjectAt("dotnet/CoveredLotLive/CoveredLotLive.csproj");

            XElement compiled = Assert.Single(project.Descendants("Compile"));
            IEnumerable<string> without = project.Descendants("SubmitWinsOwn").SelectMany(item => ((string)item.Attribute("Include")!).Split(';'));

            Assert.Equal(@"..\CoveredLotCloud\*.cs", (string?)compiled.Attribute("Include"));
            Assert.Equal("@(SubmitWinsOwn)", (string?)compiled.Attribute("Exclude"));
            Assert.Equal(SubmitWinsOwn, without.Select(path => path.Replace(@"..\CoveredLotCloud\", string.Empty, StringComparison.Ordinal)).Order(StringComparer.Ordinal));
            Assert.All(SubmitWinsOwn, file => Assert.Contains(file, files));
            Assert.Empty(SourcesOf("dotnet/CoveredLotLive"));
            Assert.Equal(
                new[] { "BestStars", "EmbeddedLevelTexts", "ProgressStore", "ServerLevels", "SubmitWinAnswer", "WinCheck", "WinVerdict" },
                TypesOf(typeof(StoredNames).Assembly).Except(TypesOf(typeof(Live.StoredNames).Assembly), StringComparer.Ordinal).Order(StringComparer.Ordinal));
        }

        [Theory]
        [InlineData("dotnet/CoveredLotCloud/CoveredLotCloud.csproj", "dotnet/CoveredLotLive/CoveredLotLive.csproj")]
        [InlineData("dotnet/CoveredLotCloud.Pool/CoveredLotCloud.Pool.csproj", "dotnet/CoveredLotLive.Pool/CoveredLotLive.Pool.csproj")]
        public void Its_projects_name_the_same_packages_and_references(string tests, string players)
        {
            string[] ofTests = ReferencesOf(tests);

            Assert.NotEmpty(ofTests);
            Assert.Equal(ofTests.Select(reference => reference.Replace("CoveredLotCloud", "CoveredLotLive", StringComparison.Ordinal)), ReferencesOf(players));
        }

        [Fact]
        public void Its_pool_tool_is_the_tests_one_and_fills_the_players_pool()
        {
            XElement compiled = Assert.Single(ProjectAt("dotnet/CoveredLotLive.Pool/CoveredLotLive.Pool.csproj").Descendants("Compile"));

            Assert.Equal(@"..\CoveredLotCloud.Pool\*.cs", (string?)compiled.Attribute("Include"));
            Assert.Null(compiled.Attribute("Exclude"));
            Assert.Empty(SourcesOf("dotnet/CoveredLotLive.Pool"));
            Assert.Equal(new[] { "live-duel-pool-0000" }, LivePool.DuelPoolState.SlotItems(new Live.DuelPoolMade(1)));
        }

        /// <summary>An index goes over every item of the project, so each module's searches have keys, and indexes, of their own.</summary>
        [Fact]
        public void The_indexes_script_makes_the_indexes_that_each_module_searches()
        {
            string script = File.ReadAllText(RepositoryLayout.FullPath("tools/cloud-indexes.sh"));

            Assert.All(
                new[] { DuelItems.WaitingKey, DuelItems.DueKey, Live.DuelItems.WaitingKey, Live.DuelItems.DueKey },
                key => Assert.Contains("\nensure_index " + key + " '[{\"key\":\"" + key + "\",\"asc\":true}]'\n", script, StringComparison.Ordinal));
            Assert.All(
                new[] { (DuelItems.RatingKey, DuelItems.LastDuelKey), (Live.DuelItems.RatingKey, Live.DuelItems.LastDuelKey) },
                ((string Rating, string LastDuel) keys) => Assert.Contains(
                    "\nensure_index " + keys.Rating + " '[{\"key\":\"" + keys.Rating + "\",\"asc\":false},{\"key\":\"" + keys.LastDuel + "\",\"asc\":false}]'\n",
                    script, StringComparison.Ordinal));
        }

        [Fact]
        public void The_scripts_look_for_a_player_s_duel_record_in_each_module_s_items()
        {
            string script = File.ReadAllText(RepositoryLayout.FullPath("tools/cloud-test-player.sh"));

            Assert.Contains(
                "\nreadonly DUEL_PLAYER_ITEMS=(" + DuelItems.PlayerPrefix + " " + Live.DuelItems.PlayerPrefix + ")\n", script, StringComparison.Ordinal);
        }

        [Fact]
        public void The_check_of_the_players_module_looks_for_the_copy_where_that_module_keeps_it()
        {
            Assert.Equal(Live.StoredCopy.Key, PlayersModuleCheck.PlayersCopyKey);
        }

        /// <summary>The constant texts of the assembly's types, each under its type and its name.</summary>
        private static IReadOnlyDictionary<string, string> TextsOf(Assembly assembly) =>
            assembly.GetTypes()
                .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .ToDictionary(field => field.DeclaringType!.Name + "." + field.Name, field => (string)field.GetRawConstantValue()!, StringComparer.Ordinal);

        /// <summary>The names of the assembly's own types, those inside another type left out.</summary>
        private static IEnumerable<string> TypesOf(Assembly assembly) =>
            assembly.GetTypes().Where(type => !type.IsNested && type.Namespace == nameof(CoveredLotCloud)).Select(type => type.Name);

        /// <summary>The C# files at the top of the folder, as the projects compile them.</summary>
        private static IEnumerable<string> SourcesOf(string folder) => Directory.EnumerateFiles(RepositoryLayout.FullPath(folder), "*.cs");

        private static XElement ProjectAt(string path) =>
            XDocument.Load(RepositoryLayout.FullPath(path)).Root ?? throw new InvalidDataException(path + " is empty.");

        /// <summary>The packages, projects and libraries the project names, each with its kind.</summary>
        private static string[] ReferencesOf(string path) =>
            ProjectAt(path).Descendants()
                .Where(item => item.Name.LocalName is "PackageReference" or "ProjectReference" or "Reference")
                .Select(item => item.Name.LocalName + " " + (string?)item.Attribute("Include") + " " + (string?)item.Element("HintPath"))
                .Order(StringComparer.Ordinal)
                .ToArray();
    }
}

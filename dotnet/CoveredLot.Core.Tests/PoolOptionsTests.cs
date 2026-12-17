using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLotCloud.Pool;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The pool tool's command line, as tools/daily-pool.sh gives it: every named option once, in any order, with --dry-run
    /// or without; a count of days from 1 to the most keys a custom item holds; and any other command line is refused.
    /// </summary>
    public sealed class PoolOptionsTests
    {
        private static readonly string[] Full =
        {
            "--engine-cli", "cli.dll", "--plan", "plan.json", "--pool-dir", "pool", "--days", "60", "--ugs", "ugs.exe",
            "--project-id", "project", "--environment", "production",
        };

        [Fact]
        public void Every_option_is_read_into_its_setting()
        {
            PoolOptions options = Parse(Full);

            Assert.Equal("cli.dll", options.EngineCli);
            Assert.Equal("plan.json", options.Plan);
            Assert.Equal("pool", options.PoolDirectory);
            Assert.Equal(60, options.Days);
            Assert.Equal("ugs.exe", options.Ugs);
            Assert.Equal("project", options.ProjectId);
            Assert.Equal("production", options.Environment);
            Assert.False(options.DryRun);
        }

        [Fact]
        public void The_options_may_come_in_any_order_and_dry_run_anywhere()
        {
            var reordered = new List<string> { "--dry-run" };
            for (int pair = Full.Length - 2; pair >= 0; pair -= 2)
            {
                reordered.Add(Full[pair]);
                reordered.Add(Full[pair + 1]);
            }

            PoolOptions options = Parse(reordered);

            Assert.True(options.DryRun);
            Assert.Equal("cli.dll", options.EngineCli);
            Assert.Equal("production", options.Environment);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("2000")]
        public void A_count_of_days_from_one_to_the_most_keys_is_taken(string days) =>
            Assert.Equal(int.Parse(days, CultureInfo.InvariantCulture), Parse(WithDays(days)).Days);

        [Theory]
        [InlineData("0")]
        [InlineData("2001")]
        [InlineData("-5")]
        [InlineData("+5")]
        [InlineData(" 5")]
        [InlineData("5.0")]
        [InlineData("1e3")]
        [InlineData("sixty")]
        [InlineData("99999999999")]
        public void Any_other_count_of_days_is_refused(string days) => Assert.False(PoolOptions.Parse(WithDays(days)).TryGet(out _));

        [Fact]
        public void A_missing_repeated_unknown_or_empty_option_is_refused()
        {
            Assert.False(PoolOptions.Parse(Full.Take(Full.Length - 2).ToList()).TryGet(out _));
            Assert.False(PoolOptions.Parse(Full.Concat(new[] { "--plan", "other.json" }).ToList()).TryGet(out _));
            Assert.False(PoolOptions.Parse(Full.Concat(new[] { "--seed", "1" }).ToList()).TryGet(out _));
            Assert.False(PoolOptions.Parse(Full.Concat(new[] { "--dry-run", "--dry-run" }).ToList()).TryGet(out _));
            Assert.False(PoolOptions.Parse(Full.Take(Full.Length - 1).ToList()).TryGet(out _));
            Assert.False(PoolOptions.Parse(Full.Select(argument => argument == "pool" ? string.Empty : argument).ToList()).TryGet(out _));
            Assert.False(PoolOptions.Parse(new List<string>()).TryGet(out _));
        }

        private static IReadOnlyList<string> WithDays(string days) => Full.Select(argument => argument == "60" ? days : argument).ToList();

        private static PoolOptions Parse(IReadOnlyList<string> arguments) =>
            PoolOptions.Parse(arguments).TryGet(out PoolOptions? options) ? options : throw new XunitException("The command line is refused.");
    }
}

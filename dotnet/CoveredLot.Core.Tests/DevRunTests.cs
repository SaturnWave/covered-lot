using CoveredLot.Core.Development;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// How a launch names a development run: "par-paths" is the par-path replay, "captures" the design's captures,
    /// "fail-timings" P13's timing run, "ticket-captures" the paper tickets' captures, "league-captures" the league's,
    /// "duel-captures" the duels', "shop-captures" the shop's, "meta-captures" those of what goes on around the levels and
    /// "bot" the game bot, under the key "covered-lot-run"; any other name, a different case, a stray space or an empty name
    /// is none. On a command line the run is the argument after the first "-covered-lot-run": none when nothing follows it,
    /// when it is missing or when it names no run. The bot's settings line comes the same way under "covered-lot-bot", as it
    /// stands.
    /// </summary>
    public sealed class DevRunTests
    {
        [Fact]
        public void The_name_par_paths_is_the_par_path_replay_under_the_key_covered_lot_run()
        {
            Assert.Equal("covered-lot-run", DevRuns.Key);
            Assert.Equal(Option.Some(DevRun.ParPaths), DevRuns.Named("par-paths"));
        }

        [Fact]
        public void The_name_captures_is_the_design_s_captures_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.Captures), DevRuns.Named("captures"));
            Assert.Equal(Option.Some(DevRun.Captures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-batchmode", "-covered-lot-run", "captures", "-logFile", "captures.log" }));
        }

        [Fact]
        public void The_name_fail_timings_is_P13_s_timing_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.FailTimings), DevRuns.Named("fail-timings"));
            Assert.Equal(Option.Some(DevRun.FailTimings), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "fail-timings" }));
        }

        [Fact]
        public void The_name_ticket_captures_is_the_paper_tickets_captures_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.TicketCaptures), DevRuns.Named("ticket-captures"));
            Assert.Equal(Option.Some(DevRun.TicketCaptures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "ticket-captures" }));
        }

        [Fact]
        public void The_name_league_captures_is_the_league_s_captures_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.LeagueCaptures), DevRuns.Named("league-captures"));
            Assert.Equal(Option.Some(DevRun.LeagueCaptures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "league-captures" }));
        }

        [Fact]
        public void The_name_duel_captures_is_the_duels_captures_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.DuelCaptures), DevRuns.Named("duel-captures"));
            Assert.Equal(Option.Some(DevRun.DuelCaptures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "duel-captures" }));
        }

        [Fact]
        public void The_name_shop_captures_is_the_shop_s_captures_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.ShopCaptures), DevRuns.Named("shop-captures"));
            Assert.Equal(Option.Some(DevRun.ShopCaptures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "shop-captures" }));
        }

        [Fact]
        public void The_name_meta_captures_is_the_captures_run_of_the_lives_and_what_comes_after_them_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.MetaCaptures), DevRuns.Named("meta-captures"));
            Assert.Equal(Option.Some(DevRun.MetaCaptures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "meta-captures" }));
        }

        [Fact]
        public void The_name_store_captures_is_the_run_for_the_store_s_pictures_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.StoreCaptures), DevRuns.Named("store-captures"));
            Assert.Equal(Option.Some(DevRun.StoreCaptures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "store-captures" }));
        }

        [Fact]
        public void The_name_bot_is_the_game_bot_whose_settings_come_under_the_key_covered_lot_bot()
        {
            Assert.Equal("covered-lot-bot", DevRuns.BotKey);
            Assert.Equal(Option.Some(DevRun.Bot), DevRuns.Named("bot"));
            string[] line = { "Covered Lot.exe", "-covered-lot-run", "bot", "-covered-lot-bot", "seed=1,bot=planner3,legs=level-one" };
            Assert.Equal(Option.Some(DevRun.Bot), DevRuns.OnCommandLine(line));
            Assert.Equal(Option.Some("seed=1,bot=planner3,legs=level-one"), DevRuns.ArgumentAfter(line, DevRuns.BotKey));
        }

        [Fact]
        public void A_command_line_gives_under_a_key_the_argument_after_its_first_flag_as_it_stands()
        {
            Assert.Equal(Option.Some("Seed=1 "), DevRuns.ArgumentAfter(new[] { "-covered-lot-bot", "Seed=1 ", "-covered-lot-bot", "seed=2" }, DevRuns.BotKey));
            Assert.Equal(Option.None<string>(), DevRuns.ArgumentAfter(new[] { "Covered Lot.exe", "-covered-lot-bot" }, DevRuns.BotKey));
            Assert.Equal(Option.None<string>(), DevRuns.ArgumentAfter(new[] { "covered-lot-bot", "seed=1" }, DevRuns.BotKey));
            Assert.Equal(Option.None<string>(), DevRuns.ArgumentAfter(System.Array.Empty<string>(), DevRuns.BotKey));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Par-Paths")]
        [InlineData("par-paths ")]
        [InlineData("par_paths")]
        [InlineData("Captures")]
        [InlineData("capture")]
        [InlineData("fail-screens")]
        [InlineData("fail-timing")]
        [InlineData("Fail-Timings")]
        [InlineData("fail_timings")]
        [InlineData("Bot")]
        [InlineData("bots")]
        [InlineData("bot ")]
        [InlineData("game-bot")]
        public void Any_other_name_is_no_run(string name)
        {
            Assert.Equal(Option.None<DevRun>(), DevRuns.Named(name));
        }

        [Fact]
        public void On_a_command_line_the_run_is_the_argument_after_the_first_flag()
        {
            Assert.Equal(Option.Some(DevRun.ParPaths), DevRuns.OnCommandLine(new[] { "Covered Lot.exe", "-covered-lot-run", "par-paths" }));
            Assert.Equal(Option.Some(DevRun.ParPaths), DevRuns.OnCommandLine(new[] { "-batchmode", "-covered-lot-run", "par-paths", "-covered-lot-run", "other" }));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "-covered-lot-run", "other", "-covered-lot-run", "par-paths" }));
        }

        [Fact]
        public void A_command_line_with_no_name_after_the_flag_or_no_flag_names_no_run()
        {
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "Covered Lot.exe", "-covered-lot-run" }));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "Covered Lot.exe", "par-paths" }));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(System.Array.Empty<string>()));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "-Covered-Lot-Run", "par-paths" }));
        }
    }
}

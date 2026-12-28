using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// A run a development build makes at start when its launch names one (P12's gate, and P13's checks after it). Closed
    /// set; <see cref="DevRuns.Named"/> reads the names.
    /// </summary>
    public enum DevRun
    {
        /// <summary>Every listed level of both forms replayed along its par path (<see cref="ParPathReplay"/>).</summary>
        ParPaths,

        /// <summary>
        /// The design's captures (Covered Lot v2): the screens driven through the states the prototype's captures show,
        /// each saved as a picture, so the game can be laid beside the prototype (docs/design-v2/compare).
        /// </summary>
        Captures,

        /// <summary>
        /// P13's timing run (non-design item 15): the staged fail positions replayed and each one's fail screen and cause
        /// timed (<see cref="FailTiming"/>), the rows written beside the save for adb to pull.
        /// </summary>
        FailTimings,

        /// <summary>
        /// The paper tickets' captures (Q199): the home's ticket to the Daily Lot, the day's page and the slip over a try in
        /// each of their states, in each window the picked design was drawn in, to be laid beside it (docs/design-q198).
        /// </summary>
        TicketCaptures,

        /// <summary>
        /// The league's captures (Q199): its table by the week and by the month, how it works, the player's sign, a closed
        /// week and the pages without a table, in the tickets' windows, to be laid beside the design in the same way.
        /// </summary>
        LeagueCaptures,

        /// <summary>
        /// The duels' captures (Q199): the home with its two tickets, each page of the duels in each of its states and a
        /// duel's try on the play screen, in the tickets' windows, to be laid beside the design in the same way.
        /// </summary>
        DuelCaptures,

        /// <summary>
        /// The shop's captures (Q199): the home with its gold plate, the shop and the page of a skin in each of their states, in
        /// the tickets' windows, to be laid beside the design in the same way.
        /// </summary>
        ShopCaptures,

        /// <summary>
        /// The captures of what goes on around the levels (Q229): the home with the player's lives and their card in each of its
        /// states, and the player's Insight on a level, in the tickets' windows, to be laid beside the design in the same way.
        /// </summary>
        MetaCaptures,

        /// <summary>
        /// The pictures of the game for its page in the store (P15 item 10): what a player of the store's version sees, in the
        /// two shapes Google Play takes.
        /// </summary>
        StoreCaptures,

        /// <summary>
        /// The game bot (Q160): the game plays itself through its own screens with a virtual finger, checks itself after
        /// every move and writes a report, by the settings the launch gives under <see cref="DevRuns.BotKey"/>. Only a
        /// build that holds the bot makes it: a development build, or the editor.
        /// </summary>
        Bot,
    }

    /// <summary>
    /// How a launch names a development run: on Android the launch's extra under <see cref="Key"/>, which adb sets
    /// ("adb shell am start -S -W -n &lt;package&gt;/&lt;activity&gt; -e covered-lot-run par-paths": -S stops the app
    /// first, since an app already running only comes to the front and makes no new start); elsewhere the command line's
    /// "-covered-lot-run par-paths". Android keeps the extra on the task, so a launch from Recents after the app was
    /// stopped makes the run again; a launch from the home screen makes none. The bot run takes its settings the same way,
    /// under <see cref="BotKey"/>: "-e covered-lot-run bot -e covered-lot-bot seed=1,bot=planner3,legs=level-one".
    /// </summary>
    public static class DevRuns
    {
        /// <summary>The key a launch gives a development run's name under.</summary>
        public const string Key = "covered-lot-run";

        /// <summary>The key a launch gives the bot run's settings line under, beside the run's name "bot".</summary>
        public const string BotKey = "covered-lot-bot";

        /// <summary>The run of this name: "par-paths", "captures", "fail-timings", "ticket-captures", "league-captures", "duel-captures", "shop-captures", "meta-captures", "store-captures" or "bot"; None for any other name.</summary>
        public static Option<DevRun> Named(string name) => name switch
        {
            "par-paths" => Option.Some(DevRun.ParPaths),
            "captures" => Option.Some(DevRun.Captures),
            "fail-timings" => Option.Some(DevRun.FailTimings),
            "ticket-captures" => Option.Some(DevRun.TicketCaptures),
            "league-captures" => Option.Some(DevRun.LeagueCaptures),
            "duel-captures" => Option.Some(DevRun.DuelCaptures),
            "shop-captures" => Option.Some(DevRun.ShopCaptures),
            "meta-captures" => Option.Some(DevRun.MetaCaptures),
            "store-captures" => Option.Some(DevRun.StoreCaptures),
            "bot" => Option.Some(DevRun.Bot),
            _ => Option.None<DevRun>(),
        };

        /// <summary>
        /// The run a command line names: the argument after the first "-covered-lot-run", by <see cref="Named"/>; None when
        /// no argument follows it, when it is missing, or when the name is none of the runs.
        /// </summary>
        public static Option<DevRun> OnCommandLine(IReadOnlyList<string> arguments) =>
            ArgumentAfter(arguments, Key).TryGet(out string? name) ? Named(name) : Option.None<DevRun>();

        /// <summary>
        /// What a command line gives under the key: the argument after the first "-" and the key, as it stands; None when
        /// no argument follows it or it is missing.
        /// </summary>
        public static Option<string> ArgumentAfter(IReadOnlyList<string> arguments, string key)
        {
            for (int index = 0; index + 1 < arguments.Count; index++)
            {
                if (arguments[index] == "-" + key)
                {
                    return Option.Some(arguments[index + 1]);
                }
            }

            return Option.None<string>();
        }
    }
}

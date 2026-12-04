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
    }

    /// <summary>
    /// How a launch names a development run: on Android the launch's extra under <see cref="Key"/>, which adb sets
    /// ("adb shell am start -S -W -n &lt;package&gt;/&lt;activity&gt; -e covered-lot-run par-paths": -S stops the app
    /// first, since an app already running only comes to the front and makes no new start); elsewhere the command line's
    /// "-covered-lot-run par-paths". Android keeps the extra on the task, so a launch from Recents after the app was
    /// stopped makes the run again; a launch from the home screen makes none.
    /// </summary>
    public static class DevRuns
    {
        /// <summary>The key a launch gives a development run's name under.</summary>
        public const string Key = "covered-lot-run";

        /// <summary>The run of this name: "par-paths", "captures" or "fail-timings"; None for any other name.</summary>
        public static Option<DevRun> Named(string name) => name switch
        {
            "par-paths" => Option.Some(DevRun.ParPaths),
            "captures" => Option.Some(DevRun.Captures),
            "fail-timings" => Option.Some(DevRun.FailTimings),
            _ => Option.None<DevRun>(),
        };

        /// <summary>
        /// The run a command line names: the argument after the first "-covered-lot-run", by <see cref="Named"/>; None when
        /// no argument follows it, when it is missing, or when the name is none of the runs.
        /// </summary>
        public static Option<DevRun> OnCommandLine(IReadOnlyList<string> arguments)
        {
            for (int index = 0; index + 1 < arguments.Count; index++)
            {
                if (arguments[index] == "-" + Key)
                {
                    return Named(arguments[index + 1]);
                }
            }

            return Option.None<DevRun>();
        }
    }
}

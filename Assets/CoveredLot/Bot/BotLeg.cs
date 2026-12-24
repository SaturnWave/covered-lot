using System;
using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Bot
{
    /// <summary>
    /// One leg of a bot run: a stretch of the game played from a save of its own, in a folder of its own, from a fresh
    /// load of the Main scene, so each leg runs alone or after any other.
    /// </summary>
    internal enum BotLeg
    {
        /// <summary>A fresh install: the code screen, the play data's question, the rules, then Levels 1 to 3 played to wins.</summary>
        FirstLaunch,

        /// <summary>A tester who has entered the code and answered the play data's question plays Level 1 to a win.</summary>
        LevelOne,

        /// <summary>The tester at Level 5 plays for each card of the onboarding's fails: the free spare, RETRY, the leave card's BACK and GIVE UP.</summary>
        Fails,

        /// <summary>The tester at Level 5 who sends play data replies to the survey with each answer and with SKIP, after RETRY, the free spare and the leave card's HOME.</summary>
        Survey,

        /// <summary>The tester gives Level 5 up in play, and leaves a fail of Level 6 for later (P12 item 6's checks 3 and 4).</summary>
        Concede,

        /// <summary>The tester at Level 12 with gold takes each option of the fail screen: the spare and the rewind for gold and for the ad.</summary>
        Offers,

        /// <summary>The owner wins Level 1 with two stars, three, then two again: the save keeps the most.</summary>
        Stars,

        /// <summary>
        /// The owner changes each setting on the settings screen, which shows each change at once while the save keeps it,
        /// wins Level 1 so, and finds the settings applied after the app starts again; then puts them back (P12 item 11).
        /// </summary>
        Settings,

        /// <summary>
        /// The owner at Level 21 plays until no life is left, and goes on by the ad that gives one and by the time that
        /// brings one back; on the way the game teaches them Insight, which lifts a cover (Q102, Q104, Q105).
        /// </summary>
        Lives,

        /// <summary>
        /// A tester who sends play data plays their form's levels in turn, from Level 1 or the run's from= level to the
        /// form's last, each until the bot wins it; home and the save then keep every level played.
        /// </summary>
        LongRun,
    }

    /// <summary>The legs' names on the command line and in the report.</summary>
    internal static class BotLegs
    {
        /// <summary>Every leg, in the order a run that names none plays them.</summary>
        public static IReadOnlyList<BotLeg> All { get; } = Array.AsReadOnly(new[] { BotLeg.FirstLaunch, BotLeg.LevelOne, BotLeg.Fails, BotLeg.Survey, BotLeg.Concede, BotLeg.Offers, BotLeg.Stars, BotLeg.Settings, BotLeg.Lives, BotLeg.LongRun });

        public static string NameOf(BotLeg leg) => leg switch
        {
            BotLeg.FirstLaunch => "first-launch",
            BotLeg.LevelOne => "level-one",
            BotLeg.Fails => "fails",
            BotLeg.Survey => "survey",
            BotLeg.Concede => "concede",
            BotLeg.Offers => "offers",
            BotLeg.Stars => "stars",
            BotLeg.Settings => "settings",
            BotLeg.Lives => "lives",
            BotLeg.LongRun => "long-run",
            _ => throw new ArgumentOutOfRangeException(nameof(leg), leg, "The bot has no leg of this kind."),
        };

        /// <summary>The leg the name names; None for a name of no leg.</summary>
        public static Option<BotLeg> Named(string name) => name switch
        {
            "first-launch" => Option.Some(BotLeg.FirstLaunch),
            "level-one" => Option.Some(BotLeg.LevelOne),
            "fails" => Option.Some(BotLeg.Fails),
            "survey" => Option.Some(BotLeg.Survey),
            "concede" => Option.Some(BotLeg.Concede),
            "offers" => Option.Some(BotLeg.Offers),
            "stars" => Option.Some(BotLeg.Stars),
            "settings" => Option.Some(BotLeg.Settings),
            "lives" => Option.Some(BotLeg.Lives),
            "long-run" => Option.Some(BotLeg.LongRun),
            _ => Option.None<BotLeg>(),
        };
    }
}

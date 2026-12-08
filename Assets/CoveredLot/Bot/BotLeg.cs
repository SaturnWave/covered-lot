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
        /// <summary>A tester who has entered the code and answered the play data's question plays Level 1 to a win.</summary>
        LevelOne,
    }

    /// <summary>The legs' names on the command line and in the report.</summary>
    internal static class BotLegs
    {
        /// <summary>Every leg, in the order a run that names none plays them.</summary>
        public static IReadOnlyList<BotLeg> All { get; } = Array.AsReadOnly(new[] { BotLeg.LevelOne });

        public static string NameOf(BotLeg leg) => leg switch
        {
            BotLeg.LevelOne => "level-one",
            _ => throw new ArgumentOutOfRangeException(nameof(leg), leg, "The bot has no leg of this kind."),
        };

        /// <summary>The leg the name names; None for a name of no leg.</summary>
        public static Option<BotLeg> Named(string name) => name switch
        {
            "level-one" => Option.Some(BotLeg.LevelOne),
            _ => Option.None<BotLeg>(),
        };
    }
}

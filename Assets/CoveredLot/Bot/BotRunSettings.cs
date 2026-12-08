using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Settings;
using PuzzleCore;
using PuzzleCore.Bot;

namespace CoveredLot.Bot
{
    /// <summary>
    /// What a run of the game bot plays: its seed, the engine's bot that chooses the moves, its legs in order, the play
    /// screen's control mode the finger slides pieces in, and the level the long run starts from, which plays on to the
    /// form's last. A run is asked for with one line of settings, the same in a PlayMode test and in a development build's
    /// launch: "seed=7,bot=planner3,legs=level-one+fails,slide=tap,from=30", each part at most once, in any order, each
    /// optional. Without a seed the run's is 1, without a bot it is Planner3, without legs it plays every leg in turn,
    /// without a slide it drags, the game's default, and without from the long run plays the whole form from Level 1. The
    /// line holds no space, so adb passes it as one word.
    /// </summary>
    internal sealed class BotRunSettings
    {
        public const int DefaultSeed = 1;

        public const BotProfileId DefaultBot = BotProfileId.Planner3;

        public const SlideBy DefaultSlide = SlideBy.Drag;

        /// <summary>The level the long run starts from by default: Level 1, so it plays the whole form.</summary>
        public static readonly LevelNumber DefaultFrom = new(1);

        private BotRunSettings(int seed, BotProfileId bot, IReadOnlyList<BotLeg> legs, SlideBy slide, LevelNumber from)
        {
            Seed = seed;
            Bot = bot;
            Legs = legs;
            Slide = slide;
            From = from;
        }

        public int Seed { get; }

        public BotProfileId Bot { get; }

        public IReadOnlyList<BotLeg> Legs { get; }

        /// <summary>
        /// The play screen's control mode for the run: Drag, the default, or Tap. The game has no setting for it yet, so the
        /// bot sets the play screen's mode as a setting would, at each load of the Main scene.
        /// </summary>
        public SlideBy Slide { get; }

        /// <summary>The level the long run starts from, as a tester at it who has won every level before; it plays on to the form's last.</summary>
        public LevelNumber From { get; }

        /// <summary>The run the line asks for, or why the line asks for none: a part that is no setting, a setting given twice, or a value that names nothing.</summary>
        public static BotRunRequest Read(string line)
        {
            Option<int> seed = Option.None<int>();
            Option<BotProfileId> bot = Option.None<BotProfileId>();
            Option<IReadOnlyList<BotLeg>> legs = Option.None<IReadOnlyList<BotLeg>>();
            Option<SlideBy> slide = Option.None<SlideBy>();
            Option<LevelNumber> from = Option.None<LevelNumber>();
            foreach (string part in line.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int equals = part.IndexOf('=');
                string key = equals < 0 ? part : part.Substring(0, equals);
                string value = equals < 0 ? string.Empty : part.Substring(equals + 1);
                switch (key)
                {
                    case "seed" when !seed.HasValue && SeedOf(value).TryGet(out int number):
                        seed = Option.Some(number);
                        break;
                    case "bot" when !bot.HasValue && BotNamed(value).TryGet(out BotProfileId profile):
                        bot = Option.Some(profile);
                        break;
                    case "legs" when !legs.HasValue && LegsNamed(value).TryGet(out IReadOnlyList<BotLeg>? named):
                        legs = Option.Some(named);
                        break;
                    case "slide" when !slide.HasValue && SlideNamed(value).TryGet(out SlideBy mode):
                        slide = Option.Some(mode);
                        break;
                    case "from" when !from.HasValue && LevelOf(value).TryGet(out LevelNumber level):
                        from = Option.Some(level);
                        break;
                    default:
                        return new BotRunRequest.Invalid("\"" + part + "\" is no setting of a bot run, or repeats one: the line is seed=<number>,bot=<greedy|planner1|planner3|expert>,legs=<leg>+<leg>,slide=<drag|tap>,from=<level from 1>, with legs from " + string.Join(", ", BotLegs.All.Select(BotLegs.NameOf)));
                }
            }

            return new BotRunRequest.Valid(new BotRunSettings(seed.Or(DefaultSeed), bot.Or(DefaultBot), legs.Or(BotLegs.All), slide.Or(DefaultSlide), from.Or(DefaultFrom)));
        }

        /// <summary>The settings line that asks for this run, as <see cref="Read"/> reads it, for the report.</summary>
        public string Line() =>
            "seed=" + Seed.ToString(CultureInfo.InvariantCulture) + ",bot=" + NameOf(Bot) + ",legs=" + string.Join("+", Legs.Select(BotLegs.NameOf)) + ",slide=" + NameOf(Slide)
            + ",from=" + From.Value.ToString(CultureInfo.InvariantCulture);

        private static Option<int> SeedOf(string value) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int seed) ? Option.Some(seed) : Option.None<int>();

        private static Option<LevelNumber> LevelOf(string value) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int level) && level >= 1 ? Option.Some(new LevelNumber(level)) : Option.None<LevelNumber>();

        private static Option<BotProfileId> BotNamed(string name) => name switch
        {
            "greedy" => Option.Some(BotProfileId.Greedy),
            "planner1" => Option.Some(BotProfileId.Planner1),
            "planner3" => Option.Some(BotProfileId.Planner3),
            "expert" => Option.Some(BotProfileId.Expert),
            _ => Option.None<BotProfileId>(),
        };

        private static string NameOf(BotProfileId bot) => bot switch
        {
            BotProfileId.Greedy => "greedy",
            BotProfileId.Planner1 => "planner1",
            BotProfileId.Planner3 => "planner3",
            BotProfileId.Expert => "expert",
            _ => throw new ArgumentOutOfRangeException(nameof(bot), bot, "Covered Lot has no bot of this profile."),
        };

        private static Option<SlideBy> SlideNamed(string name) => name switch
        {
            "drag" => Option.Some(SlideBy.Drag),
            "tap" => Option.Some(SlideBy.Tap),
            _ => Option.None<SlideBy>(),
        };

        private static string NameOf(SlideBy slide) => slide switch
        {
            SlideBy.Drag => "drag",
            SlideBy.Tap => "tap",
            _ => throw new ArgumentOutOfRangeException(nameof(slide), slide, "The play screen has no control mode of this kind."),
        };

        private static Option<IReadOnlyList<BotLeg>> LegsNamed(string names)
        {
            var legs = new List<BotLeg>();
            foreach (string name in names.Split('+'))
            {
                if (!BotLegs.Named(name).TryGet(out BotLeg leg))
                {
                    return Option.None<IReadOnlyList<BotLeg>>();
                }

                legs.Add(leg);
            }

            return Option.Some<IReadOnlyList<BotLeg>>(legs);
        }
    }

    /// <summary>A line of bot-run settings, read: the run it asks for, or why it asks for none. Closed set.</summary>
    internal abstract class BotRunRequest
    {
        private BotRunRequest()
        {
        }

        public sealed class Valid : BotRunRequest
        {
            public Valid(BotRunSettings settings) => Settings = settings;

            public BotRunSettings Settings { get; }
        }

        public sealed class Invalid : BotRunRequest
        {
            public Invalid(string reason) => Reason = reason;

            public string Reason { get; }
        }
    }
}

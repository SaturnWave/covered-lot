using System;
using System.Collections;
using System.IO;

namespace CoveredLot.Bot
{
    /// <summary>
    /// A run of the game bot: its legs, one after another, played by one bot at the game, each from a folder of its own
    /// under the run's folder; a picture of the screens where a leg stopped, beside the leg's folder; and the report,
    /// written to the run's folder as <see cref="ReportName"/> once the last leg has ended. The bot's finger is on the game
    /// from the run's making until it is disposed, which also gives the game its own save folder back.
    /// </summary>
    internal sealed class GameBot : IDisposable
    {
        public const string ReportName = "bot-report.txt";

        private readonly BotPlayer _bot;
        private readonly string _folder;

        public GameBot(string folder, BotRunSettings settings)
        {
            _folder = folder;
            Report = new BotReport(settings);
            _bot = BotPlayer.Start(settings.Seed, settings.Bot, settings.Slide);
        }

        public BotReport Report { get; }

        public IEnumerator Play()
        {
            Directory.CreateDirectory(_folder);
            foreach (BotLeg leg in Report.Settings.Legs)
            {
                string name = BotLegs.NameOf(leg);
                yield return LegOf(leg, Path.Combine(_folder, name));
                if (_bot.Stopped && _bot.LoadedGame.TryGet(out GameOnScreen? game))
                {
                    string picture = Path.Combine(_folder, name + "-stop.png");
                    yield return BotPicture.Take(game, picture);
                    _bot.Leg.PictureTheStop(picture);
                }

                Report.Add(_bot.EndLeg());
            }

            File.WriteAllText(Path.Combine(_folder, ReportName), Report.Text());
        }

        public void Dispose() => _bot.Dispose();

        private IEnumerator LegOf(BotLeg leg, string folder) => leg switch
        {
            BotLeg.FirstLaunch => FirstLaunchLeg.Play(_bot, folder),
            BotLeg.LevelOne => LevelOneLeg.Play(_bot, folder),
            BotLeg.Fails => FailsLeg.Play(_bot, folder),
            BotLeg.Concede => ConcedeLeg.Play(_bot, folder),
            BotLeg.Offers => OffersLeg.Play(_bot, folder),
            BotLeg.Stars => StarsLeg.Play(_bot, folder),
            BotLeg.LongRun => LongRunLeg.Play(_bot, folder, Report.Settings.Levels),
            _ => throw new ArgumentOutOfRangeException(nameof(leg), leg, "The bot has no leg of this kind."),
        };
    }
}

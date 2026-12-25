using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore.Json;
using SharedClient;
using SharedClient.Analytics;
using UnityEngine;
using UnityEngine.TestTools;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The play data of a player who shares how they play (Q112), in a folder of each test's own, on a clock the tests set by
    /// hand and with statistics that write down what they are sent. Nothing goes before the yes. From then on what happened
    /// goes while the game is in front: at once, at a launch, on coming back and as an attempt starts. An exception that nothing
    /// caught goes along once, however often it comes back. A no deletes it all on the phone and asks the statistics to delete
    /// theirs, again until they did, and a later yes sends nothing before that.
    /// </summary>
    [HostileCulture]
    public sealed class SharedPlayDataTests
    {
        private const long Start = 1_796_000_000;

        private readonly List<string> _ids = new List<string>();
        private string _folder = string.Empty;
        private long _seconds;
        private Statistics _statistics = new Statistics();

        [SetUp]
        public void MakeAFolderOfItsOwn()
        {
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-shared-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _ids.Clear();
            _seconds = Start;
            _statistics = new Statistics();
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void Nothing_goes_before_the_player_shares_and_then_it_goes_at_once()
        {
            PlayDataKeeper keeper = Open();
            keeper.Ended(Play(keeper), EndedBy.Quit);
            keeper.Paused(true);
            keeper.Paused(false);
            int before = _statistics.Sent.Count;

            keeper.Share();

            Assert.That(before, Is.EqualTo(0), "the requests before the yes");
            Assert.That(_statistics.Sent, Is.EqualTo(new[] { "player-1: newPlayer gameStarted clientDevice" }), "the requests after it");
        }

        [Test]
        public void What_happened_goes_as_the_next_attempt_starts_and_once_only()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            GameSession first = Play(keeper);
            keeper.Ended(first, EndedBy.Quit);
            int afterTheEnd = _statistics.Sent.Count;

            _ = Play(keeper);
            keeper.Paused(true);
            keeper.Paused(false);

            Assert.That(afterTheEnd, Is.EqualTo(2), "the requests once the first attempt ended: none for its end");
            Assert.That(_statistics.Sent.Skip(1), Is.EqualTo(new[] { "player-1: level_start", "player-1: level_end pencil_marks insight_used level_start" }), "the requests after the yes");
        }

        [Test]
        public void An_exception_that_comes_back_every_frame_goes_once()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            for (int frame = 0; frame < 3; frame++)
            {
                keeper.Erred("NullReferenceException: Object reference not set to an instance of an object", "Lot.Draw ()");
                keeper.EachFrame();
            }

            keeper.Paused(true);

            Assert.That(_statistics.Sent.Skip(1), Is.EqualTo(new[] { "player-1: game_error" }), "the requests after the yes");
        }

        [Test]
        public void An_exception_from_right_before_the_background_goes_with_it()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();

            keeper.Erred("NullReferenceException: Object reference not set to an instance of an object", "Lot.Draw ()");
            keeper.Paused(true);

            Assert.That(_statistics.Sent.Skip(1), Is.EqualTo(new[] { "player-1: game_error" }), "the requests after the yes");
        }

        [Test]
        public void An_exception_that_came_up_on_the_way_to_the_background_keeps_its_time()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            _statistics.Answer = StatisticsAnswer.NoAnswer;
            keeper.Paused(true);
            keeper.Erred("NullReferenceException: Object reference not set to an instance of an object", "Lot.Draw ()");

            _seconds += 3_600;
            keeper.Paused(false);

            string outbox = File.ReadAllText(Path.Combine(_folder, PlayDataKeeper.OutboxFileName));
            Assert.That(outbox, Does.Contain("\"client_time_s\":1796000000,\"error_type\":\"NullReferenceException\""), "the outbox's file an hour later");
        }

        [Test]
        public void What_an_offline_phone_kept_goes_at_the_next_launch()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            _statistics.Answer = StatisticsAnswer.NoAnswer;
            keeper.Ended(Play(keeper), EndedBy.Quit);
            keeper.Paused(true);
            _statistics.Sent.Clear();
            _statistics.Answer = StatisticsAnswer.Taken;

            _seconds += 60;
            _ = Open();

            Assert.That(_statistics.Sent, Is.EqualTo(new[] { "player-1: level_start level_end pencil_marks insight_used" }), "the requests at the launch");
        }

        [Test]
        public void A_no_deletes_the_play_data_on_the_phone_and_at_the_statistics_and_nothing_goes_after()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            _ = Play(keeper);
            _statistics.Sent.Clear();

            keeper.DoNotShare();
            keeper.Ended(Play(keeper), EndedBy.Quit);
            keeper.Paused(true);
            _ = Open();

            Assert.That(_statistics.Sent, Is.EqualTo(new[] { "player-1: ddnaForgetMe" }), "the requests from the no on");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.OutboxFileName)), Is.False, "whether the outbox's file is left");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.AttemptsFileName)), Is.False, "whether the attempt counts' file is left");
            Assert.That(File.Exists(PathOf(PlayDataKeeper.EraseFileName)), Is.False, "whether an erase is still owed");
        }

        /// <summary>With the player's online data goes what they shared (Q115), and they share no more; of one who did not, nothing is asked.</summary>
        [Test]
        public void The_deletion_of_the_online_data_takes_what_was_shared_with_it()
        {
            PlayDataKeeper keeper = Open();
            keeper.EndSharing();
            bool saidNothingYet = !keeper.Data.Consent.HasValue;
            keeper.Share();
            _statistics.Sent.Clear();

            keeper.EndSharing();
            keeper.EndSharing();

            Assert.That(saidNothingYet, Is.True, "whether a player who has not chosen is still to be asked");
            Assert.That(_statistics.Sent, Is.EqualTo(new[] { "player-1: ddnaForgetMe" }), "the requests of the deletion");
            Assert.That(keeper.Data.SharedAs.HasValue, Is.False, "whether the player still shares");
        }

        [Test]
        public void A_later_yes_goes_under_another_id_and_only_once_the_first_ones_play_data_is_deleted()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            _statistics.Answer = StatisticsAnswer.NoAnswer;
            LogAssert.Expect(LogType.Warning, new Regex("could not all be deleted yet"));
            keeper.DoNotShare();
            _statistics.Sent.Clear();

            LogAssert.Expect(LogType.Warning, new Regex("could not all be deleted yet"));
            keeper.Share();
            string[] offline = _statistics.Sent.ToArray();
            _statistics.Sent.Clear();
            _statistics.Answer = StatisticsAnswer.Taken;
            keeper.Paused(false);

            Assert.That(offline, Is.EqualTo(new[] { "player-1: ddnaForgetMe" }), "the requests of the second yes without a connection");
            Assert.That(_statistics.Sent, Is.EqualTo(new[] { "player-1: ddnaForgetMe", "player-2: newPlayer gameStarted clientDevice" }), "the requests with one again");
        }

        [Test]
        public void What_waits_for_a_deletion_goes_as_soon_as_the_statistics_have_taken_that_in()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            _statistics.Sent.Clear();
            _statistics.HoldsAnswers = true;

            keeper.DoNotShare();
            keeper.Share();
            string[] beforeTheAnswer = _statistics.Sent.ToArray();
            _statistics.LetTheAnswerCome();

            Assert.That(beforeTheAnswer, Is.EqualTo(new[] { "player-1: ddnaForgetMe" }), "the requests while the deletion is out");
            Assert.That(_statistics.Sent.Skip(1), Is.EqualTo(new[] { "player-2: newPlayer gameStarted clientDevice" }), "the requests once it is taken in");
        }

        [Test]
        public void A_yes_from_who_shares_already_changes_nothing()
        {
            PlayDataKeeper keeper = Open();
            keeper.Share();
            string consent = File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName));

            keeper.Share();

            Assert.That(File.ReadAllText(PathOf(PlayDataKeeper.ConsentFileName)), Is.EqualTo(consent), "the answer kept");
            Assert.That(_statistics.Sent.Count, Is.EqualTo(1), "the requests");
        }

        [Test]
        public void Play_data_that_nobody_shares_any_more_is_deleted_even_if_the_note_of_it_was_lost()
        {
            Open().Share();
            File.Delete(PathOf(PlayDataKeeper.ConsentFileName));
            _statistics.Sent.Clear();

            _ = Open();

            Assert.That(_statistics.Sent, Is.EqualTo(new[] { "player-1: ddnaForgetMe" }), "the requests at the launch");
        }

        private static CatalogueEntry LevelOne() => LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A) is CatalogueResult.Ready ready
            ? ready.Entries[1]
            : throw new AssertionException("Form A did not load.");

        /// <summary>An attempt at form A's Level 1, on the keeper's play clock, which the keeper is told has started.</summary>
        private static GameSession Play(PlayDataKeeper keeper)
        {
            var session = new GameSession(LevelOne(), keeper.Clock, ended: _ => { });
            keeper.Started(session);
            return session;
        }

        private string PathOf(string file) => Path.Combine(_folder, file);

        /// <summary>The next id that is given to a player who shares: player-1, player-2 and on.</summary>
        private TesterId NextPlayer()
        {
            _ids.Add("player-" + (_ids.Count + 1).ToString(CultureInfo.InvariantCulture));
            return TesterId.Parse(_ids[_ids.Count - 1]).TryGet(out TesterId player) ? player : throw new AssertionException("No id.");
        }

        private PlayDataKeeper Open() => new PlayDataKeeper(
            _folder,
            BuildName.Parse("1.0.0"),
            new FrontPlayClock(() => 0),
            PlayDataRoute.ToTheStatistics(new StatisticsSink(_statistics, new FileStatisticsBooks(_folder), "1.0.0", Now), NextPlayer),
            Now,
            failed => Task.FromResult(failed.Analyse()));

        private UtcInstant Now() => new UtcInstant(_seconds);

        /// <summary>Statistics that write down whose events they are sent, and which, and answer each request at once or when the test lets them.</summary>
        private sealed class Statistics : IStatisticsServer
        {
            private Action _heldAnswer = () => { };

            /// <summary>Each request: the player's id, then its events' names.</summary>
            public List<string> Sent { get; } = new List<string>();

            public StatisticsAnswer Answer { get; set; } = StatisticsAnswer.Taken;

            /// <summary>Whether an answer waits for <see cref="LetTheAnswerCome"/>.</summary>
            public bool HoldsAnswers { get; set; }

            public void LetTheAnswerCome() => _heldAnswer();

            public void Post(string body, Action<StatisticsAnswer> answered)
            {
                var root = (JsonObject)((JsonParseResult.Parsed)JsonReader.Parse(body)).Value;
                JsonObject[] events = ((JsonArray)root.Members[0].Value).Items.Cast<JsonObject>().ToArray();
                Sent.Add(Text(events[0], "userID") + ": " + string.Join(" ", events.Select(sent => Text(sent, "eventName")).ToArray()));
                if (HoldsAnswers)
                {
                    _heldAnswer = () => answered(Answer);
                }
                else
                {
                    answered(Answer);
                }
            }

            private static string Text(JsonObject sent, string member) => sent.Find(member) is JsonString text ? text.Value : "?";
        }
    }
}

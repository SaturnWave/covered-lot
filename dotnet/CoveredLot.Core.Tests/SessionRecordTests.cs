using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The attempt's record a session keeps (P12 item 8): each vehicle that left and the Insight, with the play time since
    /// the action before, from the play clock the session was made with; never a bump or an ignored tap; the level named by
    /// its form's pack, its id and its fingerprint; and a record the engine replays to what the session played. The
    /// Example makes none.
    /// </summary>
    public sealed class SessionRecordTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>Level 1 (the warm-up's first, the same in both forms): the yellow 3 is blocked at the start, by the reds 5 and 6.</summary>
        private const byte BlockedAtTheStart = 3;

        [Fact]
        public void A_session_records_each_vehicle_that_left_with_the_play_time_since_the_action_before()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Listed()[0].Entry;
            var clock = new ManualClock(1_000);
            var session = new GameSession(levelOne, clock, won: () => { });
            ReadOnlyArray<Exit> path = ParPathOf(levelOne);

            clock.Ms = 3_500;
            _ = session.Tap(path[0].Piece);
            clock.Ms = 3_900;
            _ = session.Tap(path[0].Piece);
            clock.Ms = 4_000;
            _ = session.Tap(new PieceId(BlockedAtTheStart));
            clock.Ms = 4_500;
            _ = session.Tap(path[1].Piece);

            Assert.Equal(
                new RecordAction<Exit>[]
                {
                    new RecordAction<Exit>.Move(path[0], new ElapsedMs(2_500)),
                    new RecordAction<Exit>.Move(path[1], new ElapsedMs(1_000)),
                },
                RecordOf(session).Actions);
        }

        [Fact]
        public void A_bump_at_the_start_is_not_recorded()
        {
            var session = new GameSession(ShippedCatalogue.Listed()[0].Entry, new ManualClock(0), won: () => { });

            Assert.IsType<TapFeedback.Bumped>(session.Tap(new PieceId(BlockedAtTheStart)));
            Assert.Empty(RecordOf(session).Actions);
        }

        [Fact]
        public void The_record_names_the_level_by_its_forms_pack_its_id_and_the_fingerprint_of_its_text()
        {
            foreach (TestForm form in TestForms.All)
            {
                ListedLevel twelve = ShippedCatalogue.Listed(form)[11];
                PackId pack = TestForms.PackOf(form);
                string text = ShippedLevels.Text(twelve.Presentation.Level.Value);

                ActionRecord<Exit> record = RecordOf(new GameSession(twelve.Entry));

                Assert.Equal(new LevelRef(pack, twelve.Presentation.Level, LevelFingerprint.OfText(text)), record.Level);
                Assert.Equal(Option.Some(record.Level), twelve.Entry.Reference);
                Assert.Equal(Option.Some(twelve.Presentation.Grade), twelve.Entry.Grade);
                Assert.Equal(GameKind.Jam, record.Game);
                Assert.Equal(PlayMode.Campaign, record.Mode);
                Assert.Equal(LotText.RulesVersion, record.RulesVersion);
            }
        }

        [Fact]
        public void A_won_attempts_record_replays_in_the_engine_to_the_same_win_after_its_text_is_read_back()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Listed()[0].Entry;
            var clock = new ManualClock(0);
            var session = new GameSession(levelOne, clock, won: () => { });
            ReadOnlyArray<Exit> path = ParPathOf(levelOne);
            foreach (Exit exit in path)
            {
                clock.Ms += 1_250;
                _ = session.Tap(exit.Piece);
            }

            string json = RecordJson.Write(RecordOf(session), ExitJson.Instance);
            ActionRecord<Exit> read = Assert.IsType<RecordReadResult<Exit>.Read>(RecordJson.Read(json, ExitJson.Instance)).Record;
            var rules = new JamRules(levelOne.Level);
            ReplayReport report = Replay.Run(rules, rules.Start, read.Mode, read.Actions);

            Assert.Equal(new Outcome.Won(), session.Outcome);
            Assert.Equal(RecordOf(session), read);
            Assert.Equal(new ReplayVerdict.Valid(new Outcome.Won(), new MoveCount(path.Count), false), report.Verdict);
            Assert.All(read.Actions, action => Assert.Equal(new ElapsedMs(1_250), action.SincePrevious));
        }

        [Fact]
        public void The_Insight_is_recorded_and_the_engine_replays_it()
        {
            ListedLevel covered = ShippedCatalogue.Listed().First(level => AnyShownCovered(new GameSession(level.Entry)));
            var clock = new ManualClock(500);
            var session = new GameSession(covered.Entry, clock, won: () => { });
            PieceId cover = covered.Entry.Level.Vehicles.Select(vehicle => vehicle.Id).First(session.IsShownCovered);
            clock.Ms = 9_500;

            Assert.True(session.UseInsight(cover));
            Assert.False(session.UseInsight(cover));
            ActionRecord<Exit> record = RecordOf(session);
            var rules = new JamRules(covered.Entry.Level);

            Assert.Equal(new RecordAction<Exit>[] { new RecordAction<Exit>.UseInsight(new HiddenCell(cover.Value), new ElapsedMs(9_000)) }, record.Actions);
            Assert.IsType<ReplayVerdict.Valid>(Replay.Run(rules, rules.Start, record.Mode, record.Actions).Verdict);
        }

        [Fact]
        public void An_attempt_at_the_Example_makes_no_record()
        {
            var session = new GameSession(ShippedCatalogue.Example(), new ManualClock(0), won: () => { });
            _ = session.Tap(new PieceId(0));

            Assert.False(session.Record.HasValue);
            Assert.False(ShippedCatalogue.Example().Reference.HasValue);
            Assert.False(ShippedCatalogue.Example().Grade.HasValue);
        }

        [Fact]
        public void A_clock_read_earlier_than_the_action_before_counts_no_time()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Listed()[0].Entry;
            var clock = new ManualClock(5_000);
            var session = new GameSession(levelOne, clock, won: () => { });

            clock.Ms = 4_000;
            _ = session.Tap(ParPathOf(levelOne)[0].Piece);

            Assert.Equal(new ElapsedMs(0), RecordOf(session).Actions[0].SincePrevious);
        }

        [Fact]
        public void The_navigator_gives_each_session_its_play_clock_and_a_navigator_over_a_catalogue_a_stopped_one()
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new XunitException("no code");
            var clock = new ManualClock(100);
            var navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(1))), form => LevelCatalogue.Load(new DiskLevelTexts(), form), TestOwner, clock);
            navigator.Play();
            GameSession session = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
            clock.Ms = 2_100;
            _ = session.Tap(ParPathOf(session.Entry)[0].Piece);
            var free = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A));
            free.Open(1);
            GameSession freeSession = Assert.IsType<AppScreen.Playing>(free.Screen).Session;
            _ = freeSession.Tap(ParPathOf(freeSession.Entry)[0].Piece);

            Assert.Equal(new ElapsedMs(2_000), RecordOf(session).Actions[0].SincePrevious);
            Assert.Equal(new ElapsedMs(0), RecordOf(freeSession).Actions[0].SincePrevious);
        }

        private static ActionRecord<Exit> RecordOf(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record) ? record : throw new XunitException("The session made no record.");

        private static ReadOnlyArray<Exit> ParPathOf(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path for " + CatalogueDescriptions.Entry(entry) + ".");

        private static bool AnyShownCovered(GameSession session) => session.Entry.Level.Vehicles.Any(vehicle => session.IsShownCovered(vehicle.Id));

        /// <summary>A play clock the test sets by hand.</summary>
        private sealed class ManualClock : IPlayClock
        {
            public ManualClock(long ms) => Ms = ms;

            public long Ms { get; set; }

            public ElapsedMs Elapsed => new ElapsedMs(Ms);
        }
    }
}

using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Validation;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The module's judge of a record (Q171). Each form's Level 1 won along its par path is accepted with the session's
    /// own peak and three stars. A win after a fail and a rewind is accepted with the session's peak, which counts the moves
    /// taken back (Q123), and the stars the phone gives that peak; the replay's events folded as the phone folds them give
    /// the session's peak through fails, the spare and a rewind. Each refusal is the first check the record fails: text that
    /// is no record, or is longer than the validator reads, is malformed; another rules version is unsupported; a level no
    /// form lists, or a level named with another level's fingerprint, is unknown; another mode than Campaign is refused before the outcome is
    /// looked at; a vehicle that leaves twice makes the replay invalid; and a lost attempt, like a par path cut short of its
    /// last exit, is not won.
    /// </summary>
    public sealed class WinCheckTests
    {
        /// <summary>The losing order of form A's Level 1 that SessionContinueTests uses: these five vehicles fill its five bays.</summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        private static readonly Lazy<ServerLevels> Levels = new(() => ServerLevels.Load(new EmbeddedLevelTexts()));

        private static WinCheck Check => new(Levels.Value);

        [Theory]
        [InlineData(TestForm.A)]
        [InlineData(TestForm.B)]
        public void Level_1_won_along_its_par_path_is_accepted_with_the_session_s_peak_and_three_stars(TestForm form)
        {
            CatalogueEntry levelOne = ShippedCatalogue.Entries(form)[1];
            GameSession session = PlayedAlong(levelOne, ParPath(levelOne));

            WinVerdict verdict = Check.Judge(Json(session));

            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(new WinVerdict.Accepted(Reference(levelOne), session.Peak, StarRating.Three), verdict);
        }

        [Fact]
        public void A_win_after_a_fail_and_a_rewind_is_accepted_with_the_session_s_peak_and_stars()
        {
            CatalogueEntry levelOne = LevelOne();
            GameSession session = FailedLevelOne();
            Assert.True(session.Rewind(new MoveCount(LevelOneLosingOrder.Length)));
            foreach (Exit exit in ParPath(levelOne))
            {
                _ = session.Tap(exit.Piece);
            }

            WinVerdict verdict = Check.Judge(Json(session));

            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(new WinVerdict.Accepted(Reference(levelOne), session.Peak, Stars.For(session.Peak, levelOne.PeakPar)), verdict);
        }

        [Fact]
        public void The_replay_s_events_folded_as_the_phone_folds_them_give_the_session_s_peak_through_fails_the_spare_and_a_rewind()
        {
            GameSession session = FailedLevelOne();
            Assert.True(session.Rewind(new MoveCount(2)));
            foreach (byte piece in LevelOneLosingOrder.Skip(LevelOneLosingOrder.Length - 2))
            {
                _ = session.Tap(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            Assert.True(session.TakeSpare());

            LotCheck check = Levels.Value.Validator.Check(Json(session));

            LotCheck.Replayed replayed = Assert.IsType<LotCheck.Replayed>(check);
            Assert.Equal(session.Peak, default(Peak).After(replayed.Report.Events));
        }

        [Fact]
        public void Text_that_is_no_record_is_refused_as_malformed()
        {
            Assert.Equal(Refused(Refusal.Malformed), Check.Judge("{\"not\":\"a record\"}"));
            Assert.Equal(Refused(Refusal.Malformed), Check.Judge(""));
        }

        [Fact]
        public void A_win_longer_than_the_validator_reads_is_refused_as_malformed()
        {
            string won = Json(WonLevelOne());

            string padded = won + new string(' ', LotReplayValidator.MaxRecordLength);

            Assert.IsType<WinVerdict.Accepted>(Check.Judge(won));
            Assert.Equal(Refused(Refusal.Malformed), Check.Judge(padded));
        }

        [Fact]
        public void A_win_under_another_rules_version_is_refused_as_an_unsupported_version()
        {
            ActionRecord<Exit> won = RecordOf(WonLevelOne());

            Assert.Equal(Refused(Refusal.UnsupportedVersion), Check.Judge(Json(won with { RulesVersion = won.RulesVersion + 1 })));
        }

        [Fact]
        public void A_win_of_a_level_no_form_lists_is_refused_as_an_unknown_level()
        {
            ActionRecord<Exit> won = RecordOf(WonLevelOne());
            LevelId unlisted = LevelId.For(won.Level.Pack, new LevelIndex(9999)).TryGet(out LevelId id) ? id : throw new XunitException("No slot 9999.");

            Assert.Equal(Refused(Refusal.UnknownLevel), Check.Judge(Json(won with { Level = won.Level with { Level = unlisted } })));
        }

        [Fact]
        public void A_win_naming_its_level_with_another_fingerprint_is_refused_as_an_unknown_level()
        {
            ActionRecord<Exit> won = RecordOf(WonLevelOne());
            LevelFingerprint levelTwo = Reference(ShippedCatalogue.Entries(TestForm.A)[2]).Fingerprint;

            Assert.NotEqual(won.Level.Fingerprint, levelTwo);
            Assert.Equal(Refused(Refusal.UnknownLevel), Check.Judge(Json(won with { Level = won.Level with { Fingerprint = levelTwo } })));
        }

        [Fact]
        public void A_win_in_another_mode_than_Campaign_is_refused_as_not_Campaign_before_its_outcome_is_looked_at()
        {
            ActionRecord<Exit> won = RecordOf(WonLevelOne());
            ActionRecord<Exit> cutShort = RecordOf(PlayedAlong(LevelOne(), CutShort(ParPath(LevelOne()))));

            Assert.Equal(Refused(Refusal.NotCampaign), Check.Judge(Json(won with { Mode = PlayMode.DailyProof })));
            Assert.Equal(Refused(Refusal.NotCampaign), Check.Judge(Json(cutShort with { Mode = PlayMode.DailyProof })));
        }

        [Fact]
        public void A_record_whose_first_vehicle_leaves_twice_is_refused_as_an_invalid_replay()
        {
            ActionRecord<Exit> won = RecordOf(WonLevelOne());

            ActionRecord<Exit> twice = won with { Actions = ReadOnlyArray.CopyOf(won.Actions.Take(1).Concat(won.Actions)) };

            Assert.Equal(Refused(Refusal.InvalidReplay), Check.Judge(Json(twice)));
        }

        [Fact]
        public void A_lost_attempt_is_refused_as_not_won()
        {
            Assert.Equal(Refused(Refusal.NotWon), Check.Judge(Json(FailedLevelOne())));
        }

        [Fact]
        public void A_par_path_cut_short_of_its_last_exit_is_refused_as_not_won()
        {
            GameSession cutShort = PlayedAlong(LevelOne(), CutShort(ParPath(LevelOne())));

            Assert.IsType<Outcome.InPlay>(cutShort.Outcome);
            Assert.Equal(Refused(Refusal.NotWon), Check.Judge(Json(cutShort)));
        }

        private static CatalogueEntry LevelOne() => ShippedCatalogue.Entries(TestForm.A)[1];

        private static GameSession WonLevelOne() => PlayedAlong(LevelOne(), ParPath(LevelOne()));

        /// <summary>Form A's Level 1 lost along its losing order.</summary>
        private static GameSession FailedLevelOne()
        {
            var session = new GameSession(LevelOne());
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        private static GameSession PlayedAlong(CatalogueEntry entry, ReadOnlyArray<Exit> path)
        {
            var session = new GameSession(entry);
            foreach (Exit exit in path)
            {
                _ = session.Tap(exit.Piece);
            }

            return session;
        }

        private static ReadOnlyArray<Exit> ParPath(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path through " + CatalogueDescriptions.Entry(entry) + ".");

        private static ReadOnlyArray<Exit> CutShort(ReadOnlyArray<Exit> path) => ReadOnlyArray.CopyOf(path.Take(path.Count - 1));

        private static LevelRef Reference(CatalogueEntry entry) =>
            entry.Listing.TryGet(out LevelListing? listing)
                ? listing.Reference
                : throw new XunitException(CatalogueDescriptions.Entry(entry) + " is not listed.");

        private static ActionRecord<Exit> RecordOf(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record)
                ? record
                : throw new XunitException(CatalogueDescriptions.Entry(session.Entry) + " makes no record.");

        private static string Json(GameSession session) => Json(RecordOf(session));

        private static string Json(ActionRecord<Exit> record) => RecordJson.Write(record, ExitJson.Instance);

        private static WinVerdict Refused(Refusal reason) => new WinVerdict.Refused(reason);
    }
}

using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Stats;
using PuzzleCore;
using PuzzleCore.Records;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's Insight (P12 item 4; Q28, Q42, Q93, Q105, Q124): it lifts one cover of a campaign level, once a level,
    /// and the level keeps that cover open in its every new session. The desk counts the player's charges
    /// (<see cref="InsightDesk"/>), which they have once they are taught Insight; without the desk, as the greybox plays, the
    /// owner has it on every level for nothing. A tester has none, and no one has it in a try at the Daily Lot or in a duel.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>From this level on, the first covered level the player begins teaches Insight (Q105): it is the first D2 level.</summary>
        private static readonly LevelNumber InsightIsTaughtFrom = new(27);

        /// <summary>The player's charges and the covers they lifted; None for a navigator made without them.</summary>
        private readonly Option<InsightDesk> _insight;

        /// <summary>
        /// The cover each level's Insight showed where no desk keeps them, by the level's index in the list of the catalogue
        /// open. At most one for each entry; a new catalogue starts with none.
        /// </summary>
        private readonly Dictionary<int, PieceId> _coversShown = new Dictionary<int, PieceId>();

        /// <summary>Whether the player has failed on a covered level since the game started, which makes the teaching due.</summary>
        private bool _failedUnderCovers;

        /// <summary>The player's Insight charges and covers, where they count: in the test build for the owner alone (Q93).</summary>
        private Option<InsightDesk> OpenInsight => IsOwner ? _insight : Option.None<InsightDesk>();

        /// <summary>
        /// Whether the player has Insight at all: once they have been taught it, or with no desk the owner, as the debug grant,
        /// and a navigator made over a catalogue; testers get none (Q93). No one has it in a try at the Daily Lot or in a
        /// duel, where nothing helps the player (K7).
        /// </summary>
        public bool HasInsight => !PlaysInOrder && !PlaysATry && (!OpenInsight.TryGet(out InsightDesk? desk) || desk.Charges.HasValue);

        /// <summary>The charges the player holds, 0 to 3; None before they are taught Insight, and with no desk to count them.</summary>
        public Option<int> InsightCharges => OpenInsight.TryGet(out InsightDesk? desk) ? desk.Charges : Option.None<int>();

        /// <summary>
        /// How Insight stands on the campaign level on screen. None for a player who has none (<see cref="HasInsight"/>), and
        /// on the Example where charges are counted, as it is in no pack and so has no Insight there.
        /// </summary>
        public Option<InsightStanding> InsightNow =>
            Screen is AppScreen.Playing playing && HasInsight && (!OpenInsight.HasValue || playing.Session.Entry.Reference.HasValue)
                ? Option.Some(StandingOn(playing))
                : Option.None<InsightStanding>();

        /// <summary>
        /// Whether the level in play can still use its Insight: the player has Insight and a charge for it; once per level
        /// (Q28); and only while the level is in play with a vehicle shown covered.
        /// </summary>
        public bool CanUseInsight => InsightNow.TryGet(out InsightStanding now) && now == InsightStanding.Ready;

        /// <summary>
        /// Whether it is time to teach the player Insight (Q105, Q124) on the campaign level on screen, which is in play with a
        /// cover still to lift, so that they can use it at once: they have stalled on it (<see cref="GameSession.IsStalled"/>),
        /// or failed on a covered level before, or it is Level 27 or a later one. The Client asks each frame, shows what
        /// Insight does, and tells that it has (<see cref="InsightTaught"/>).
        /// </summary>
        public bool IsInsightDue =>
            OpenInsight.TryGet(out InsightDesk? desk)
            && !desk.Charges.HasValue
            && Screen is AppScreen.Playing playing
            && LevelNumberOf(playing.Index).TryGet(out LevelNumber level)
            && playing.Session.Outcome is Outcome.InPlay
            && AnyShownCovered(playing.Session)
            && (_failedUnderCovers || playing.Session.IsStalled || level.Value >= InsightIsTaughtFrom.Value);

        /// <summary>The player has been shown what Insight does: its first charges are theirs, once.</summary>
        public void InsightTaught()
        {
            if (OpenInsight.TryGet(out InsightDesk? desk))
            {
                desk.Taught();
            }
        }

        /// <summary>
        /// Uses the level's Insight on the vehicle when <see cref="CanUseInsight"/> and the engine shows its colour: a charge
        /// goes, where they are counted, and the level keeps that cover for its every new session. Otherwise nothing changes.
        /// Returns whether the colour was shown.
        /// </summary>
        public bool UseInsight(PieceId piece)
        {
            if (!CanUseInsight || !(Screen is AppScreen.Playing playing) || !playing.Session.UseInsight(piece))
            {
                return false;
            }

            if (OpenInsight.TryGet(out InsightDesk? desk) && playing.Session.Entry.Reference.TryGet(out LevelRef? reference))
            {
                desk.Lifted(reference.Level, piece, afterAWin: !NotWonAt(playing.Index).HasValue);
            }
            else
            {
                _coversShown[playing.Index] = piece;
            }

            return true;
        }

        /// <summary>The covered levels of the list the player has won, for their stats. None while there is none, and where no desk keeps the covers.</summary>
        private Option<CoveredWins> CoveredLevelsWon()
        {
            if (!OpenInsight.TryGet(out InsightDesk? desk))
            {
                return Option.None<CoveredWins>();
            }

            int levels = 0;
            int helped = 0;
            for (int index = 1; index < Entries.Count; index++)
            {
                if (Entries[index].HasCovers && !NotWonAt(index).HasValue)
                {
                    levels++;
                    helped += HelpedToWin(desk, Entries[index]) ? 1 : 0;
                }
            }

            return levels > 0 ? Option.Some(new CoveredWins(levels, withoutInsight: levels - helped)) : Option.None<CoveredWins>();
        }

        private static bool HelpedToWin(InsightDesk desk, CatalogueEntry entry) =>
            entry.Reference.TryGet(out LevelRef? reference) && desk.CoverOn(reference.Level).TryGet(out LiftedCover? cover) && !cover.AfterAWin;

        private InsightStanding StandingOn(AppScreen.Playing playing)
        {
            bool isInPlay = playing.Session.Outcome is Outcome.InPlay;
            if (isInPlay && CoverLiftedOn(playing.Index).HasValue)
            {
                return InsightStanding.UsedHere;
            }

            if (!isInPlay || !AnyShownCovered(playing.Session))
            {
                return InsightStanding.NothingToLift;
            }

            // With no desk to count charges, each level's one Insight costs nothing.
            return OpenInsight.TryGet(out InsightDesk? desk) && desk.Charges.Or(0) == 0 ? InsightStanding.NoCharge : InsightStanding.Ready;
        }

        /// <summary>The vehicle whose cover the Insight of the entry at the index has lifted; None while it is unused.</summary>
        private Option<PieceId> CoverLiftedOn(int index)
        {
            if (!OpenInsight.TryGet(out InsightDesk? desk))
            {
                return _coversShown.TryGetValue(index, out PieceId shown) ? Option.Some(shown) : Option.None<PieceId>();
            }

            return Entries[index].Reference.TryGet(out LevelRef? reference) && desk.CoverOn(reference.Level).TryGet(out LiftedCover? cover)
                ? Option.Some(cover.Vehicle)
                : Option.None<PieceId>();
        }

        /// <summary>The attempt at the entry at this index has failed: on a covered level of the campaign, that makes the teaching due.</summary>
        private void FailedOn(int index) => _failedUnderCovers |= LevelNumberOf(index).HasValue && Entries[index].HasCovers;

        /// <summary>The player has won a level they had not won before: a covered one counts toward their next charge. Returns whether it earned one.</summary>
        private bool WonForTheFirstTime(CatalogueEntry entry) =>
            entry.HasCovers && OpenInsight.TryGet(out InsightDesk? desk) && desk.CoveredLevelWon();

        /// <summary>The day's lot is solved by the try that pays: a charge comes with the gold, and a ground with some totals of days.</summary>
        private void SolvedADaily()
        {
            if (OpenInsight.TryGet(out InsightDesk? desk))
            {
                desk.DailySolved();
            }

            if (OpenShop.TryGet(out ShopDesk? shop) && DaysSolved.TryGet(out int days))
            {
                shop.DaySolved(days);
            }
        }
    }
}

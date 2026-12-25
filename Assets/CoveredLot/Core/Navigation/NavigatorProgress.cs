using CoveredLot.Core.Progress;
using CoveredLot.Core.Testing;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The copy of the player's progress that their phones share (Q114, docs/play-games.md). The navigator tells the desk when
    /// they come to the game, when they leave it and when they have bought something, and once they are home it plays on from
    /// what came from their other phones: the levels, the gold and all else (<see cref="ProgressDesk"/>). None of these calls is
    /// a step the player asked for, so none makes an account (<see cref="Unasked"/>).
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The copy of the player's progress; None for a navigator made without one.</summary>
        private readonly Option<ProgressDesk> _progress;

        /// <summary>The same for a player of the campaign: the testers' and the owner's saves are of other packs, or of levels picked out of their order.</summary>
        private Option<ProgressDesk> OpenProgress =>
            _player.TryGet(out TestPlayer? player) && player is TestPlayer.StorePlayer ? _progress : Option.None<ProgressDesk>();

        private void Follow(ProgressDesk desk) => desk.Answered = () =>
        {
            if (TakesInTheOthers())
            {
                ScreenUpdated();
            }
        };

        /// <summary>
        /// At home, plays on from what came from the player's other phones, and home shows it; elsewhere it waits for them there.
        /// Then what has changed here may go out. Returns whether anything came.
        /// </summary>
        private bool TakesInTheOthers()
        {
            if (!(Screen is AppScreen.Home) || !OpenProgress.TryGet(out ProgressDesk? desk) || !SaveNow.TryGet(out TestSave? save))
            {
                return false;
            }

            bool hasCome = desk.TakeIn(save).TryGet(out TestSave? joined);
            if (joined is not null)
            {
                Keep(joined);
                _next = joined.Next;
                Show(HomeScreen(), EndedBy.Quit);
            }

            Unasked(() => desk.ComesHome(joined ?? save));
            return hasCome;
        }

        /// <summary>The player comes to the game.</summary>
        private void ComesToTheProgress()
        {
            if (OpenProgress.TryGet(out ProgressDesk? desk) && SaveNow.TryGet(out TestSave? save))
            {
                Unasked(() => desk.ComesToTheFront(save));
            }
        }

        /// <summary>The player leaves the game.</summary>
        private void LeavesTheProgress()
        {
            if (OpenProgress.TryGet(out ProgressDesk? desk) && SaveNow.TryGet(out TestSave? save))
            {
                Unasked(() => desk.GoesToTheBackground(save));
            }
        }

        /// <summary>The player has what they paid for, and the save has its gold.</summary>
        private void PaidForTheProgress()
        {
            if (OpenProgress.TryGet(out ProgressDesk? desk) && SaveNow.TryGet(out TestSave? save))
            {
                Unasked(() => desk.Paid(save));
            }
        }

        /// <summary>The save as the navigator stands now; None before anybody plays.</summary>
        private Option<TestSave> SaveNow => _player.TryGet(out TestPlayer? player) ? Option.Some(SaveOf(player, _next)) : Option.None<TestSave>();
    }
}

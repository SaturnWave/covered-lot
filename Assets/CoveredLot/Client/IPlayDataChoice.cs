using CoveredLot.Core.Data;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The play data's consent as the screens ask for it and show it (P12 item 8; consent.md and withdrawal.md): the answer
    /// the install keeps, and the player's three answers. <see cref="PlayDataKeeper"/> in the game, which gives each answer
    /// the phone's moment and the notice the consent screen shows.
    /// </summary>
    public interface IPlayDataChoice
    {
        /// <summary>The answer the install keeps; None while the player has not answered.</summary>
        Option<PlayDataConsent> Consent { get; }

        /// <summary>"Send my play data": the play data starts.</summary>
        void SendMyPlayData();

        /// <summary>"Play without sending": nothing starts.</summary>
        void PlayWithoutSending();

        /// <summary>"Stop and delete": the withdrawal, final on this install.</summary>
        void StopAndDelete();
    }
}

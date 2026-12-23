using CoveredLot.Client.Paper;

namespace CoveredLot.Client
{
    /// <summary>
    /// What passes between the game and the phone: the text the player copies in the one and pastes in the other, and the
    /// texts and the picture they share.
    /// </summary>
    public interface IPhoneSharing
    {
        /// <summary>The text copied last, in the game or outside it; empty when there is none.</summary>
        string Copied { get; }

        /// <summary>Copies the text.</summary>
        void Copy(string text);

        /// <summary>Hands the text to the phone's own sheet, on which the player picks where it goes.</summary>
        /// <param name="title">The sheet's title, on the phones that show one.</param>
        /// <param name="text">What is sent.</param>
        void Share(string title, string text);

        /// <summary>
        /// Prints the card as a picture and hands that to the same sheet, which opens a moment later. Until then the player's
        /// presses for another one do nothing.
        /// </summary>
        /// <param name="title">The sheet's title, on the phones that show one.</param>
        /// <param name="card">What the picture shows, which stands on no screen.</param>
        void Share(string title, SharedDayCard card);
    }
}

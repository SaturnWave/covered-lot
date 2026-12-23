namespace CoveredLot.Client
{
    /// <summary>The texts that pass between the game and the phone: what the player copies in the one and pastes in the other, and what they share.</summary>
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
    }
}

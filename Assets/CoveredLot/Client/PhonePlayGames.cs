using System;
using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's piece that asks Google Play Games who plays, as the game calls it (P15 item 7, Q114): Java, in a library that
    /// only a build that is asked to hold it has (Plugins/Android/GooglePlayGames.androidlib). It answers each question once, so
    /// the game asks the next one only after that, as <see cref="ConnectDesk"/> does.
    /// </summary>
    internal sealed class PhonePlayGames : IPlayGames
    {
        private const string JavaClass = "com.saturnwave.deduce.games.GooglePlayGames";

        private readonly JavaPiece<PlayGamesAnswer> _piece;
        private Action<Option<PlayGamesCode>> _answered = _ => { };

        /// <summary>Makes the piece, from the game's thread. Google hears nothing of it before the game asks.</summary>
        /// <param name="ids">What Google knows the game by there.</param>
        public PhonePlayGames(PlayGamesIds ids) =>
            _piece = new JavaPiece<PlayGamesAnswer>(JavaClass, PlayGamesAnswerJson.Read, answer => _answered(answer.Code), ids.Server);

        public void SignIn(Action<Option<PlayGamesCode>> answered)
        {
            _answered = answered;
            _piece.Call("signIn");
        }
    }
}

using CoveredLot.Core.Online;

namespace CoveredLot.Core.Accounts
{
    /// <summary>What the player's wish to connect Google Play Games came to. Closed hierarchy.</summary>
    public abstract class ConnectEnd
    {
        private ConnectEnd()
        {
        }

        /// <summary>It is connected: the phone is signed in to the account that is linked with it.</summary>
        public sealed class Connected : ConnectEnd
        {
            internal Connected()
            {
            }
        }

        /// <summary>
        /// Google Play Games is linked with an account from an earlier phone, and other players know the player by a name in both
        /// that one and the phone's own. They say which of the two they go on as. Nothing has changed yet.
        /// </summary>
        public sealed class TwoNames : ConnectEnd
        {
            internal TwoNames(PlayerBadge here, PlayerBadge there)
            {
                Here = here;
                There = there;
            }

            /// <summary>Their name on this phone.</summary>
            public PlayerBadge Here { get; }

            /// <summary>The name they had before.</summary>
            public PlayerBadge There { get; }
        }

        /// <summary>Google Play Games did not sign them in: they closed its window, or it did not answer.</summary>
        public sealed class NotSignedIn : ConnectEnd
        {
            internal NotSignedIn()
            {
            }
        }

        /// <summary>The game's servers did not answer to all of it. Another press goes on from there.</summary>
        public sealed class NoAnswer : ConnectEnd
        {
            internal NoAnswer()
            {
            }
        }
    }
}

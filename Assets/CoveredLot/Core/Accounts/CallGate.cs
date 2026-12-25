using System;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The gate by which every call to the game's servers goes out, so that the player's data is deleted there while no other
    /// call is on its way (<see cref="AccountDesk.Delete"/>): one that came after it would write of the player again. While
    /// the gate is shut no call goes out, and whoever made it hears what they hear without a connection. The gate also tells
    /// a call that the game makes by itself from one that a step of the player's asked for (<see cref="IsUnasked"/>).
    /// </summary>
    public sealed class CallGate
    {
        /// <summary>The calls that went out and have not come back.</summary>
        private int _outside;

        private bool _isShut;

        /// <summary>What waits, the gate shut, for the last call to come back; None when nothing does.</summary>
        private Option<Action> _onceAllAreBack = Option.None<Action>();

        /// <summary>
        /// Whether the calls that go out now are the game's own, which no step of the player's asked for. Such a call makes no
        /// account for the player; whoever sends it reads this as it goes out.
        /// </summary>
        public bool IsUnasked { get; private set; }

        /// <summary>Whether a call may go out. One that may is out from now on, and has to say when it is back (<see cref="CameBack"/>).</summary>
        public bool LetsOut()
        {
            if (_isShut)
            {
                return false;
            }

            _outside++;
            return true;
        }

        /// <summary>A call that went out is back: its answer, or that it had none, has been heard.</summary>
        public void CameBack()
        {
            _outside--;
            if (_outside == 0 && _onceAllAreBack.TryGet(out Action? next))
            {
                _onceAllAreBack = Option.None<Action>();
                next();
            }
        }

        /// <summary>Shuts the gate, and does this once every call that is out has come back: at once when none is.</summary>
        internal void Shut(Action onceAllAreBack)
        {
            _isShut = true;
            if (_outside == 0)
            {
                onceAllAreBack();
            }
            else
            {
                _onceAllAreBack = Option.Some(onceAllAreBack);
            }
        }

        internal void Open() => _isShut = false;

        /// <summary>
        /// Makes these calls as the game's own (<see cref="IsUnasked"/>). The answer to such a call is heard by it too, so that a
        /// further call it leads to is the game's own as well.
        /// </summary>
        public void Unasked(Action calls)
        {
            bool isWithinAnother = IsUnasked;
            IsUnasked = true;
            try
            {
                calls();
            }
            finally
            {
                IsUnasked = isWithinAnother;
            }
        }
    }
}

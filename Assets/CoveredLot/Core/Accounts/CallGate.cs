using System;
using System.Collections.Generic;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The gate by which every call to the game's servers goes out, so that whoever has to be alone with them can be
    /// (<see cref="Alone"/>): the deletion of the player's data, as a call that came after it would write of the player again
    /// (<see cref="AccountDesk.Delete"/>), and the link of their account, as it settles which account the phone goes on with
    /// (<see cref="ConnectDesk"/>). While the gate is shut no call goes out, and whoever made it hears what they hear without a
    /// connection. The gate also tells a call that the game makes by itself from one that a step of the player's asked for
    /// (<see cref="IsUnasked"/>).
    /// </summary>
    public sealed class CallGate
    {
        /// <summary>Those who wait to be alone with the servers, in the order they came. As long as there are any, the gate is shut.</summary>
        private readonly Queue<Action<Action>> _waiting = new();

        /// <summary>The calls that went out and have not come back.</summary>
        private int _outside;

        /// <summary>Whether somebody is alone with the servers now.</summary>
        private bool _isTaken;

        /// <summary>
        /// Whether the calls that go out now are the game's own, which no step of the player's asked for. Such a call makes no
        /// account for the player; whoever sends it reads this as it goes out.
        /// </summary>
        public bool IsUnasked { get; private set; }

        /// <summary>Whether a call may go out. One that may is out from now on, and has to say when it is back (<see cref="CameBack"/>).</summary>
        public bool LetsOut()
        {
            if (_isTaken || _waiting.Count > 0)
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
            LetTheNextIn();
        }

        /// <summary>
        /// Shuts the gate, and does this once every call that is out has come back and those who asked for it before are done: at
        /// once when there is nothing to wait for.
        /// </summary>
        /// <param name="work">What to do. It is given what to call once it is over, whatever became of it: the gate opens then, or lets the next in.</param>
        internal void Alone(Action<Action> work)
        {
            _waiting.Enqueue(work);
            LetTheNextIn();
        }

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

        private void LetTheNextIn()
        {
            if (_isTaken || _outside > 0 || _waiting.Count == 0)
            {
                return;
            }

            _isTaken = true;
            _waiting.Dequeue()(() =>
            {
                _isTaken = false;
                LetTheNextIn();
            });
        }
    }
}

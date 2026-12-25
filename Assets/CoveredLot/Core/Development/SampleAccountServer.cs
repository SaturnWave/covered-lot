using System;
using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The game's servers for a sample's account (<see cref="AccountSamples"/>), which is always there: a deletion waits until
    /// the run or the test gives its answer, and the account itself is then gone at once.
    /// </summary>
    public sealed class SampleAccountServer : IAccountServer
    {
        private Option<Action<bool>> _waiting = Option.None<Action<bool>>();

        /// <summary>How many deletions have been asked for.</summary>
        public int TimesAsked { get; private set; }

        public void SignIn()
        {
        }

        public void DeleteData(Action<bool> answered)
        {
            TimesAsked++;
            _waiting = Option.Some(answered);
        }

        public void DeleteAccount(Action<bool> answered) => answered(true);

        /// <summary>The answer to the deletion that waits: whether the data is gone.</summary>
        public void Answer(bool isGone)
        {
            if (!_waiting.TryGet(out Action<bool>? answered))
            {
                throw new InvalidOperationException("No deletion waits for an answer.");
            }

            _waiting = Option.None<Action<bool>>();
            answered(isGone);
        }
    }
}

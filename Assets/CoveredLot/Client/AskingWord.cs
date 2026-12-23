using System;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The word with which a page says that the server is being asked, once the answer takes a while: one that comes sooner
    /// needs no word, which would only flash by.
    /// </summary>
    internal sealed class AskingWord
    {
        private const long AfterMs = 800;

        private readonly VisualElement _page;
        private Option<IVisualElementScheduledItem> _waiting;

        /// <param name="page">The page that says it, whose own time the wait runs in.</param>
        public AskingWord(VisualElement page) => _page = page;

        /// <summary>Says it after a while, unless it is stopped before; the word that still waited is not said.</summary>
        public void SayLater(Action say)
        {
            Stop();
            _waiting = Option.Some(_page.schedule.Execute(say).StartingIn(AfterMs));
        }

        /// <summary>The answer has come, or the page is left.</summary>
        public void Stop()
        {
            if (_waiting.TryGet(out IVisualElementScheduledItem? waiting))
            {
                waiting.Pause();
                _waiting = Option.None<IVisualElementScheduledItem>();
            }
        }
    }
}

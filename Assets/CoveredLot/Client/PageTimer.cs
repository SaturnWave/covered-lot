using System;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>What a page says a while later, unless it is called off before, or something else is to be said later instead.</summary>
    internal sealed class PageTimer
    {
        private readonly VisualElement _page;
        private readonly long _afterMs;
        private Option<IVisualElementScheduledItem> _waiting;

        /// <param name="page">The page that says it, whose own time the wait runs in.</param>
        private PageTimer(VisualElement page, long afterMs)
        {
            _page = page;
            _afterMs = afterMs;
        }

        /// <summary>
        /// For the word that says the server is being asked: it comes once the answer takes a while, as one that is there sooner
        /// needs no word, which would only flash by.
        /// </summary>
        public static PageTimer ForTheAskingWord(VisualElement page) => new(page, 800);

        /// <summary>For the word COPIED, which gives its place back to COPY once it has been read.</summary>
        public static PageTimer ForTheWordCopied(VisualElement page) => new(page, 2000);

        /// <summary>Says this after the while; what still waited is not said.</summary>
        public void SayLater(Action say)
        {
            Stop();
            _waiting = Option.Some(_page.schedule.Execute(say).StartingIn(_afterMs));
        }

        /// <summary>Calls off what waits, if anything does: the answer has come, or the page is left.</summary>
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

using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Lives
{
    /// <summary>
    /// The player's lives on the phone (Q102, Q104, Q123, Q223), from the moment they count. The navigator asks it before a
    /// level begins and tells it what happened. Each change is in the book (<see cref="LivesBook"/>) before anything follows
    /// from it, so a game closed at a fail has lost the life all the same.
    /// <list type="bullet">
    /// <item><description>Lives pace how many new levels a player begins, never how often they try one: only a level they
    /// have not begun waits, and only while they hold no life.</description></item>
    /// <item><description>The time is the phone's own, as lives count with no connection too. A clock put forward gives them
    /// back early, which is accepted: they are never sold, and they touch no other player.</description></item>
    /// </list>
    /// </summary>
    public sealed class LivesDesk
    {
        /// <summary>The most ads a UTC day that give a life (Q104), inside the caps that every rewarded ad shares.</summary>
        public const int AdsPerUtcDay = 3;

        private readonly ILivesBooks _books;
        private readonly Func<UtcInstant> _now;

        private LivesBook _book;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="now">The phone's clock.</param>
        public LivesDesk(ILivesBooks books, Func<UtcInstant> now)
        {
            _books = books;
            _now = now;
            _book = books.Read().TryGet(out LivesBook? kept) ? kept : LivesBook.Empty;
        }

        /// <summary>The player's lives now.</summary>
        public LivesInShort InShort()
        {
            UtcInstant now = _now();
            LifeCounter lives = LivesAt(now);
            return new LivesInShort(
                lives.Held, lives.NextAt.TryGet(out UtcInstant next) ? Option.Some((int)(next.UnixSeconds - now.UnixSeconds)) : Option.None<int>());
        }

        /// <summary>Whether an ad may give a life now: the player holds none, and fewer than <see cref="AdsPerUtcDay"/> ads gave one today.</summary>
        public bool MayGiveOneForAnAd()
        {
            UtcInstant now = _now();
            return LivesAt(now).Held == 0 && _book.AdsOn(now.Day).Value < AdsPerUtcDay;
        }

        /// <summary>Whether the level, one the player has not won, waits for a life: they hold none, and it is not the one they began last.</summary>
        public bool MakesWait(LevelNumber level) => _book.Begun != Option.Some(level) && LivesAt(_now()).Held == 0;

        /// <summary>The player begins the level, which they have not won.</summary>
        public void Begun(LevelNumber level)
        {
            if (_book.Begun != Option.Some(level))
            {
                Keep(_book.WithBegun(level));
            }
        }

        /// <summary>An attempt at a level the player has not won failed for the first time: a life goes, if they hold one.</summary>
        public void TakeOne()
        {
            LifeCounter after = _book.Lives.OneLost(_now());
            if (!ReferenceEquals(after, _book.Lives))
            {
                Keep(_book.WithLives(after));
            }
        }

        /// <summary>The player has watched an ad for a life to its end: the life is theirs, whatever the clock has brought meanwhile.</summary>
        public void GiveOneForAnAd()
        {
            UtcInstant now = _now();
            Keep(_book.WithLives(_book.Lives.OneGiven(now)).WithAdOn(now.Day));
        }

        /// <summary>
        /// The lives at this moment, kept when the time has changed them: a life the player has seen come back is theirs even
        /// if the phone's clock is put back later, and a clock put back moves the next life's time once.
        /// </summary>
        private LifeCounter LivesAt(UtcInstant now)
        {
            LifeCounter lives = _book.Lives.At(now);
            if (!ReferenceEquals(lives, _book.Lives))
            {
                Keep(_book.WithLives(lives));
            }

            return lives;
        }

        private void Keep(LivesBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}

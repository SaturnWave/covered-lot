using System;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Lives;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's lives (Q102, Q104, Q123, Q223), which the desk counts (<see cref="LivesDesk"/>). An attempt at a level
    /// not won yet takes one at its first fail, however it goes on; and while the player holds none, a level they have not
    /// begun waits (<see cref="WaitsForALife"/>): Play, its cell on the home screen and Next then open the home screen's card
    /// of the lives (<see cref="LivesCardNow"/>) in place of the level. Retries, restarts, giving up, leaving, the levels
    /// passed and every other mode are free. The owner's level list opens any level at once, whatever lives they hold, and so
    /// does Next on a level opened from it.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The player's lives; None for a navigator made without them.</summary>
        private readonly Option<LivesDesk> _lives;

        /// <summary>How many ads of an attempt an ad for a life is, which belongs to none.</summary>
        private static readonly AdCount AdsOfNoAttempt = new(0);

        private const int SecondsAMinute = 60;

        /// <summary>Whether the attempt on screen has failed before: only an attempt's first fail takes a life (Q123).</summary>
        private bool _failedThisAttempt;

        /// <summary>The level the player asked for while it waited for a life, which the home screen's card is about; None with no card open.</summary>
        private Option<LevelNumber> _waiting;

        /// <summary>
        /// The player's lives once they count: from level 20's win on. A tester has none, as they have no Daily Lot, which is
        /// one of the ways out for a player who holds none.
        /// </summary>
        private Option<LivesDesk> OpenLives => HasMoreThanLevels && IsPastLevel20 ? _lives : Option.None<LivesDesk>();

        /// <summary>The player's lives now; None before they count.</summary>
        public Option<LivesInShort> LivesNow() => OpenLives.TryGet(out LivesDesk? desk) ? Option.Some(desk.InShort()) : Option.None<LivesInShort>();

        /// <summary>Whether the level waits for a life: the player holds none, has not won it, and it is not the one they began last.</summary>
        public bool WaitsForALife(LevelNumber level) =>
            OpenLives.TryGet(out LivesDesk? desk) && !_stars.Of(level).HasValue && desk.MakesWait(Entries.IdOf(level));

        /// <summary>
        /// The card of the lives over the home screen, as it stands now: the player holds none, or one is back since the card
        /// opened. None while no card is open, which opens when the player asks for a level that waits and goes when they put
        /// it away or leave the home screen.
        /// </summary>
        public Option<LivesCard> LivesCardNow()
        {
            if (!_waiting.TryGet(out LevelNumber level) || !OpenLives.TryGet(out LivesDesk? desk))
            {
                return Option.None<LivesCard>();
            }

            LivesInShort lives = desk.InShort();
            return lives.Held == 0 && lives.SecondsToNext.TryGet(out int seconds)
                ? Option.Some<LivesCard>(new LivesCard.NoneHeld((seconds + SecondsAMinute - 1) / SecondsAMinute, CanWatchForALife()))
                : Option.Some<LivesCard>(new LivesCard.SomeHeld(lives.Held, level));
        }

        /// <summary>The player puts the card of the lives away.</summary>
        public void PutTheLivesCardAway() => _waiting = Option.None<LevelNumber>();

        /// <summary>Plays the level the card of the lives is about, once a life is back; while it waits, or with no card open, it changes nothing.</summary>
        public void PlayTheLevelThatWaited()
        {
            if (_waiting.TryGet(out LevelNumber level))
            {
                PlayOrWait(level);
            }
        }

        /// <summary>
        /// Whether an ad for a life may be offered (Q104): to a player who holds none, three a UTC day at most, inside the
        /// caps of every rewarded ad: none in the first game, two a game session and five a UTC day.
        /// </summary>
        public bool CanWatchForALife() =>
            RewardedAdIsLoaded
            && OpenLives.TryGet(out LivesDesk? desk)
            && desk.MayGiveOneForAnAd()
            && _book.AdCap(_firstGame, AdsOfNoAttempt).AllowsOneMore;

        /// <summary>
        /// Shows the ad for a life that the card of the lives offers (<see cref="CanWatchForALife"/>). Watched for as long as its
        /// reward asks, it brings the life, and the book counts it for the game session and the UTC day; an ad that the player
        /// closed sooner, or that did not open, changes nothing. While none may be offered, nothing shows.
        /// </summary>
        /// <param name="ended">Told once the game shows again.</param>
        public void WatchForALife(Action ended)
        {
            if (!CanWatchForALife() || !_rewardedAds.TryGet(out IRewardedAds? ads))
            {
                ended();
                return;
            }

            ads.Show(end =>
            {
                if (end == RewardedAdEnd.Earned && OpenLives.TryGet(out LivesDesk? desk))
                {
                    desk.GiveOneForAnAd();
                    RewardedAdWatched(AdGrant.Life, AdsOfNoAttempt);
                }

                LookAheadForAds();
                ended();
            });
        }

        /// <summary>Plays the level the player asked for on the home screen, or opens the card that says it waits for a life.</summary>
        private void PlayOrWait(LevelNumber level)
        {
            if (WaitsForALife(level))
            {
                _waiting = Option.Some(level);
                return;
            }

            Show(PlayingAt(level.Value), EndedBy.Quit);
        }

        /// <summary>An attempt at the level at this index begins.</summary>
        private void AttemptBegins(int index)
        {
            _failedThisAttempt = false;
            if (NotWonAt(index).TryGet(out LevelNumber level) && OpenLives.TryGet(out LivesDesk? desk))
            {
                desk.Begun(Entries.IdOf(level));
            }
        }

        /// <summary>The attempt on screen, at the level at this index, has failed: the first time, a level not won yet takes a life.</summary>
        private void AttemptFailed(int index)
        {
            if (!_failedThisAttempt && NotWonAt(index).HasValue && OpenLives.TryGet(out LivesDesk? desk))
            {
                desk.TakeOne();
            }

            _failedThisAttempt = true;
        }

        /// <summary>The number of the level at the index while the player has not won it; None for a passed level, and for the Example.</summary>
        private Option<LevelNumber> NotWonAt(int index) =>
            LevelNumberOf(index).TryGet(out LevelNumber level) && !_stars.Of(level).HasValue ? Option.Some(level) : Option.None<LevelNumber>();
    }
}

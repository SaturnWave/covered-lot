using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The game's screen flow (design section 7; P12).
    /// <list type="bullet">
    /// <item><description>Launch: the game's navigator starts from the install's save: with one, on the home screen of the
    /// pack its player plays, the owner's too (Q179); without one, on the first launch's code screen, where
    /// <see cref="EnterCode"/> takes the typed code, keeps the new save and opens the code's form (a tester's code picks it;
    /// the owner's code opens form A). A save
    /// of a pack the game no longer ships starts its player again from Level 1 of the shipped one, and is kept so at once.
    /// A catalogue that did not load shows the problem screen, which no action leaves.</description></item>
    /// <item><description>A tester plays the form's levels in order (Q88): the home screen shows the next level, Play opens
    /// it, and winning it opens the one after: the save keeps the new next level at once, and the win card's Next level
    /// plays it. A level they have passed plays again, from its cell on the home screen or with Play again after its win
    /// (Q212). A tester has no level list, and leaving a level goes home.</description></item>
    /// <item><description>A player of the store's version plays the campaign in the same order from the first launch on, with no
    /// code to type (P15 item 9), but only a win opens their next level (Q126).</description></item>
    /// <item><description>The owner, and a navigator made over a catalogue, play freely: the level list, Open, Next, Again
    /// (the win card's Play again, the fail card's Retry and the top bar's Restart) and BackToList; the owner also switches
    /// between the packs, and the save keeps a pack only once its catalogue has loaded. The owner starts on the home screen
    /// as a tester does (Q179), where Play opens the first level they have not won and a passed level's cell that level
    /// (Q181), and goes from it to the level list and back (<see cref="ShowLevelList"/>, <see cref="ShowHome"/>); leaving a
    /// level takes them back where they came from: the home screen for a level the home opened, and the list for one Open
    /// opened (<see cref="LeavesHome"/>).</description></item>
    /// </list>
    /// Every level it opens, the same one again included, gets a new session: a fresh attempt with nothing seen but the
    /// level's Insight cover, if it has used its Insight (once per level, Q28, carried over to every new session, Q42;
    /// only a player who does not play in order has Insight in the greybox, Q93), so every other cover comes back, the
    /// pencil marks are gone, the peak starts at no bays and the last tap at None. Leaving a level discards its attempt.
    /// A fail shows its choices once the engine's two solves are in (P12 item 5, <see cref="FailShown"/>): the free retry
    /// and leaving, and on Levels 5 to 11 the onboarding's free spare, or from Level 12 the fail screen's paid options, for
    /// test gold or a simulated rewarded ad. The screen counts, and the free spare is had, once the play screen shows the
    /// card (<see cref="FailCardShown"/>). Taking an option lets the attempt go on, and the attempt ends as the fail when
    /// the player retries or leaves. Once a player who sends play data chooses on a fail's card, they are asked whose fault
    /// the fail was (P12 item 8, Q98, <see cref="AsksWhoseFault"/>), once, and may skip the question; the book hears an
    /// answer after the choice's own events, and nothing of a skip, nor for a concede. A win pays its test gold, a win of a
    /// level won before only for the stars it adds (Q125), and ends the player's first game. The player may give the level
    /// up, in play or on its fail (P12 item 6,
    /// <see cref="Concede"/>): the attempt ends as a concede, with no offer shown; a tester's next level opens as on a win
    /// (Q88), but with no gold and the first game going on (Q97), and nobody else's does (Q126). The player's settings (P12 item 11) come from the save and
    /// go back into it once changed (<see cref="ChangeSettings"/>, Q169): a new player has the defaults, and a player who
    /// starts again from Level 1 of a new pack, or the owner switching packs, keeps theirs. The screens of the Daily Lot, the
    /// league, the duels and the shop, the player's lives and Insight, the ads between levels, the player's account online, the copy
    /// of their progress and the cards for new kinds of tags are the class's other parts. An action that does not apply to the
    /// screen shown, or to the player, changes nothing.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>
        /// The survey's rate, which self_blame carries (P12 item 8, Q121): how many fails in a thousand are asked whose
        /// fault they were. In the greybox every fail asks, as <see cref="AsksWhoseFault"/> samples none, so the rate
        /// is a thousand; a lower rate for the release (P15's) needs the asking sampled at it as well.
        /// </summary>
        public static PerMille SurveyRate { get; } = new(1000);

        /// <summary>How the game's navigator keeps the save and loads a pack's catalogue; None for one made over a catalogue.</summary>
        private readonly Option<Install> _install;

        /// <summary>The level list of the catalogue open; None before a pack's catalogue is open, and for one that did not load.</summary>
        private Option<AppScreen.LevelList> _list;

        /// <summary>
        /// Level 1 of the catalogue open, whose lot the home screen plays by itself: kept, so that coming home loads nothing.
        /// None with no list, and for a list of no level.
        /// </summary>
        private Option<CatalogueEntry> _attract;

        /// <summary>Who plays; None for a navigator made over a catalogue, and on the code screen.</summary>
        private Option<TestPlayer> _player;

        /// <summary>
        /// The next level of a player who plays in order, from the save; the owner's is kept but not used: their home screen
        /// plays the first level they have not won.
        /// </summary>
        private LevelNumber _next = new(1);

        /// <summary>
        /// Whether the owner came to the screen they are on from the home screen (Q179): they start there, ShowHome takes
        /// them back and Play opens a level from it, its level cells too; the level list (ShowLevelList), a level opened by
        /// its index (Open) and a pack switch take them to the list. Leaving a level goes back to the one they came from
        /// (<see cref="LeavesHome"/>).
        /// </summary>
        private bool _ownerFromHome;

        /// <summary>The play clock every session's record takes its times from (P12 item 8).</summary>
        private readonly IPlayClock _clock;

        /// <summary>What the navigator tells about each attempt it starts and how each ends (P12 item 8).</summary>
        private readonly IAttemptLog _attempts;

        /// <summary>The game session's counts the fail offer reads, and the offer events (P12 item 5).</summary>
        private readonly IOfferBook _book;

        /// <summary>Who works out a fail screen's facts (P12 item 5).</summary>
        private readonly IFailAnalyst _analyst;

        /// <summary>Whether a fail screen may offer a rewarded ad: simulated, or none in a release build (Q200).</summary>
        private readonly RewardedAds _ads;

        /// <summary>The player's test gold, from the save (P12 item 5); a navigator made over a catalogue starts with none and keeps it in memory.</summary>
        private Gold _gold = new(0);

        /// <summary>Whether the player's first game is over, from the save: at their first won level (Q97).</summary>
        private FirstGame _firstGame = FirstGame.InProgress;

        /// <summary>The free spares P10's onboarding has given the player, from the save.</summary>
        private int _freeSpares;

        /// <summary>The stars of each level of the save's pack the player has won, from the save (item 5's win screen).</summary>
        private LevelStars _stars = LevelStars.None;

        /// <summary>The player's settings, from the save (item 11); a navigator made over a catalogue starts with the defaults and keeps them in memory.</summary>
        private PlaySettings _settings = PlaySettings.Default;

        /// <summary>The fail the level in play shows, from the tap that failed it until the attempt goes on or ends; None otherwise.</summary>
        private Option<FailInPlay> _fail;

        /// <summary>The last win of a level since the game started; None before the first.</summary>
        private Option<WonAttempt> _lastWin;

        /// <summary>The rewarded ads watched in the attempt on screen: a new session's attempt has watched none.</summary>
        private int _adsThisAttempt;

        /// <summary>The game's navigator on a stopped play clock, telling no log: its sessions' records keep no time.</summary>
        public Navigator(ITestSaves saves, Func<ShippedPack, CatalogueResult> catalogueOf, OwnerCode owner)
            : this(saves, catalogueOf, owner, StoppedClock.Instance, NoAttemptLog.Instance)
        {
        }

        /// <summary>The game's navigator with no offer book, its fails' facts worked out on the spot.</summary>
        public Navigator(ITestSaves saves, Func<ShippedPack, CatalogueResult> catalogueOf, OwnerCode owner, IPlayClock clock, IAttemptLog attempts)
            : this(saves, catalogueOf, owner, clock, attempts, NoOfferBook.Instance, AnalystOnTheSpot.Instance)
        {
        }

        /// <summary>The game's navigator with its levels alone.</summary>
        public Navigator(ITestSaves saves, Func<ShippedPack, CatalogueResult> catalogueOf, OwnerCode owner, IPlayClock clock, IAttemptLog attempts, IOfferBook book, IFailAnalyst analyst)
            : this(saves, catalogueOf, owner, clock, attempts, book, analyst, Desks.None)
        {
        }

        /// <summary>The game's navigator, whose fail screens offer the simulated rewarded ads.</summary>
        public Navigator(
            ITestSaves saves, Func<ShippedPack, CatalogueResult> catalogueOf, OwnerCode owner, IPlayClock clock, IAttemptLog attempts, IOfferBook book, IFailAnalyst analyst, Desks desks)
            : this(saves, catalogueOf, owner, clock, attempts, book, analyst, desks, RewardedAds.Simulated)
        {
        }

        /// <summary>
        /// The game's navigator: from the install's save, or on the first launch's code screen without one. Its sessions'
        /// records take their times from <paramref name="clock"/>; it tells <paramref name="attempts"/> each attempt it
        /// starts and how each ends, reads and moves on the game session's counts in <paramref name="book"/>, which logs the
        /// offers, has <paramref name="analyst"/> work out each fail's facts, and offers the player what
        /// <paramref name="desks"/> hold, the Daily Lot with the league on it, the duels, the shop, the lives, Insight, the ads
        /// between levels, the cards for new kinds of tags and the languages, once each is open to them. The copy of the player's
        /// progress is kept up by theirs too. Its fail screens offer the rewarded ads <paramref name="ads"/> says (Q200).
        /// </summary>
        public Navigator(
            ITestSaves saves, Func<ShippedPack, CatalogueResult> catalogueOf, OwnerCode owner, IPlayClock clock, IAttemptLog attempts, IOfferBook book, IFailAnalyst analyst,
            Desks desks, RewardedAds ads)
        {
            _clock = clock;
            _attempts = attempts;
            _book = book;
            _analyst = analyst;
            _ads = ads;
            _daily = desks.Daily;
            if (_daily.TryGet(out DailyDesk? desk))
            {
                Follow(desk);
            }

            _league = desks.League;
            if (_league.TryGet(out LeagueDesk? leagueDesk))
            {
                Follow(leagueDesk);
            }

            _duels = desks.Duels;
            if (_duels.TryGet(out DuelDesk? duelDesk))
            {
                Follow(duelDesk);
            }

            _shop = desks.Shop;
            if (_shop.TryGet(out ShopDesk? shopDesk))
            {
                Follow(shopDesk);
            }

            _lives = desks.Lives;
            _insight = desks.Insight;
            _adDesk = desks.Ads;
            _tags = desks.Tags;
            _languages = desks.Languages;
            _account = desks.Account;
            if (_account.TryGet(out AccountDesk? accountDesk))
            {
                Follow(accountDesk);
            }

            _update = desks.Update;
            _progress = desks.Progress;
            if (_progress.TryGet(out ProgressDesk? progressDesk))
            {
                Follow(progressDesk);
            }

            _connect = desks.Connect;
            if (_connect.TryGet(out ConnectDesk? connectDesk))
            {
                Follow(connectDesk);
            }

            _install = Option.Some(new Install(saves, catalogueOf, owner));
            if (saves.Read().TryGet(out TestSave? kept))
            {
                TestSave save = kept.CountsTheShippedPack ? kept : StartedOver(kept, saves);
                Keep(save);
                Screen = Begin(save.Player, save.Next, catalogueOf(save.Player.Pack));
            }
            else
            {
                Screen = new AppScreen.FirstLaunch(afterAWrongCode: false);
            }
        }

        /// <summary>A navigator over a catalogue already loaded, played freely, with no save, no code screen, a stopped play clock, no log and no offer book.</summary>
        public Navigator(CatalogueResult catalogue)
        {
            _clock = StoppedClock.Instance;
            _attempts = NoAttemptLog.Instance;
            _book = NoOfferBook.Instance;
            _analyst = AnalystOnTheSpot.Instance;
            _ads = RewardedAds.Simulated;
            _daily = Option.None<DailyDesk>();
            _league = Option.None<LeagueDesk>();
            _duels = Option.None<DuelDesk>();
            _shop = Option.None<ShopDesk>();
            _lives = Option.None<LivesDesk>();
            _insight = Option.None<InsightDesk>();
            _adDesk = Option.None<AdDesk>();
            _tags = Option.None<TagDesk>();
            _languages = Option.None<LanguageDesk>();
            _account = Option.None<AccountDesk>();
            _update = Option.None<UpdateDesk>();
            _progress = Option.None<ProgressDesk>();
            _connect = Option.None<ConnectDesk>();
            _install = Option.None<Install>();
            Screen = Opened(catalogue);
        }

        /// <summary>
        /// What to do when the fail on screen has its choices (<see cref="FailShown"/>), which may be after the tap that
        /// failed the level returned: the play screen shows its card. Nothing by default. (Core keeps to the engine's
        /// platform allowlist, which has no events.)
        /// </summary>
        public Action FailDecided { get; set; } = () => { };

        /// <summary>The player's test gold.</summary>
        public Gold Gold => _gold;

        /// <summary>The player's settings (P12 item 11): the save's, or the defaults.</summary>
        public PlaySettings Settings => _settings;

        /// <summary>
        /// The choices of the fail the level in play shows (P12 item 5), once its facts are in and until the attempt goes on
        /// with one of them or ends; None otherwise, and while the facts are being worked out.
        /// </summary>
        public Option<FailChoices> FailShown =>
            _fail.TryGet(out FailInPlay? fail) && fail.Choices.TryGet(out FailChoices? choices) ? Option.Some(choices) : Option.None<FailChoices>();

        /// <summary>Whether the player's gold pays for the paid option: always for an ad, and for a gold option when the gold covers its price.</summary>
        public bool CanAfford(PaidOption option) => PriceOf(option).Value <= _gold.Value;

        /// <summary>
        /// What a price in gold is in money, as the player's store writes it: "$0.50" for 150 gold (K24). None while no gold is
        /// sold to the player, or the store has not said for how much.
        /// </summary>
        public Option<string> WorthOf(Gold price) => OpenShop.TryGet(out ShopDesk? desk) ? desk.WorthOf(price) : Option.None<string>();

        /// <summary>What the fail screen's options cost now, in gold and in money, for the book.</summary>
        private OfferPrices PricesNow() => new(price => OpenShop.TryGet(out ShopDesk? desk) ? desk.InMoney(price) : new RealMoneyLabel.GoldNotSold());

        /// <summary>
        /// Takes the spare bay the fail card offers, for what the card says: nothing (P10's onboarding, whose free spare the save
        /// counted when the card showed it) or test gold, which the player must have. The attempt goes on with one more bay; the
        /// gold and the offer's answer are told to the book. A card without such a spare, gold short of its price and no card
        /// shown change nothing. Returns whether it was taken.
        /// </summary>
        public bool TakeSpare()
        {
            if (!CardOnScreen.TryGet(out (FailInPlay Fail, FailChoices Choices) card))
            {
                return false;
            }

            switch (card.Choices)
            {
                case FailChoices.FreeSpare when card.Fail.Session.TakeSpare():
                    _fail = Option.None<FailInPlay>();
                    TellTheFault(card.Fail);
                    return true;
                case FailChoices.Screen screen when Sells(screen, PaidOption.SpareForGold) && card.Fail.Session.TakeSpare():
                    GoOnWith(card.Fail, screen, OfferAnswer.Spare(PaidOption.SpareForGold));
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Takes the rewind the fail card offers, this many moves back, for what the card says: test gold, which the player must
        /// have, or nothing once an ad has brought it (<see cref="RewardedAdPlayed"/>). The attempt goes on; the gold and the
        /// offer's answer are told to the book. A card without a rewind, gold short of its price, a length past the card's
        /// longest and no card shown change nothing. Returns whether it was taken.
        /// </summary>
        public bool TakeRewind(MoveCount moves)
        {
            if (!CardOnScreen.TryGet(out (FailInPlay Fail, FailChoices Choices) card))
            {
                return false;
            }

            switch (card.Choices)
            {
                case FailChoices.Screen screen when Sells(screen, PaidOption.RewindForGold) && GoesBack(card.Fail, screen, moves):
                    GoOnWith(card.Fail, screen, OfferAnswer.Rewind(PaidOption.RewindForGold, moves));
                    return true;
                case FailChoices.EarnedRewind earned when GoesBack(card.Fail, earned.Offer, moves):
                    GoOnWith(card.Fail, earned.Offer, OfferAnswer.Rewind(PaidOption.AdForRewind, moves));
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The ad the fail card offers has played to its end, and is counted. When it brings the spare bay, the attempt goes on
        /// with it. When it brings a rewind, the card shows again with that rewind alone beside the free retry, as the player
        /// still says how far back (<see cref="TakeRewind"/>). With no such ad on the card it changes nothing. Returns whether
        /// the attempt goes on.
        /// </summary>
        public bool RewardedAdPlayed()
        {
            if (!CardOnScreen.TryGet(out (FailInPlay Fail, FailChoices Choices) card) || !(card.Choices is FailChoices.Screen screen))
            {
                return false;
            }

            if (screen.Paid.Contains(PaidOption.AdForSpare) && card.Fail.Session.TakeSpare())
            {
                CountTheRewardedAd(AdGrant.Spare);
                GoOnWith(card.Fail, screen, OfferAnswer.Spare(PaidOption.AdForSpare));
                return true;
            }

            if (screen.Paid.Contains(PaidOption.AdForRewind))
            {
                CountTheRewardedAd(AdGrant.Rewind);
                card.Fail.Choices = Option.Some<FailChoices>(new FailChoices.EarnedRewind(screen));
            }

            return false;
        }

        /// <summary>
        /// Whether the play screen asks whose fault the fail on screen was, as the player chooses on its card (P12 item 8,
        /// Q98): a fail of a level whose card has shown, of a player whose play data is logged (Q121), as only the log keeps
        /// the answer, until the player answers or skips the question; a fail is asked once. Never at the Example.
        /// </summary>
        public bool AsksWhoseFault =>
            _fail.TryGet(out FailInPlay? fail) && fail.Shown && fail.Level.HasValue && !fail.Reply.HasValue && _book.LogsPlay;

        /// <summary>
        /// The player's answer to whose fault the fail on screen was: kept with the fail, which the book hears after the
        /// choice the player made, so that self_blame follows the fail's own events. Unless <see cref="AsksWhoseFault"/>, it
        /// changes nothing.
        /// </summary>
        public void FaultTold(SelfBlameAnswer answer) => Replied(new SurveyReply.Told(answer));

        /// <summary>
        /// The player skips the question of whose fault the fail on screen was (Q98): the fail is asked no more, and the
        /// book hears nothing of it, so that P13 counts it among the fails with no answer. Unless
        /// <see cref="AsksWhoseFault"/>, it changes nothing.
        /// </summary>
        public void SurveySkipped() => Replied(new SurveyReply.Skipped());

        /// <summary>
        /// The play screen shows the card of the fail on screen, with its choices: a fail screen counts toward the game
        /// session's four and its offers are shown to the book, with the gold the player has; the onboarding's free spare is
        /// had, which the save keeps at once; and the log may work out the rest of the fail's facts while the player
        /// chooses, and log them at the fail (Q23). A fail the player left before its card showed
        /// was never shown and counts for nothing. Told again, or with no fail's choices on screen, it changes nothing.
        /// </summary>
        public void FailCardShown()
        {
            if (!_fail.TryGet(out FailInPlay? fail) || fail.Shown || !fail.Choices.TryGet(out FailChoices? choices))
            {
                return;
            }

            fail.Shown = true;
            switch (choices)
            {
                case FailChoices.Screen screen:
                    fail.BalanceShown = _gold;
                    fail.PricesShown = PricesNow();
                    _book.ScreenShown(screen, fail.PricesShown, _gold);
                    fail.ScreensShown = _book.FailScreensThisSession;
                    break;
                case FailChoices.FreeSpare:
                    _freeSpares++;
                    KeepSave();
                    break;
                case FailChoices.RetryOnly or FailChoices.EarnedRewind:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(choices), "The navigator has no step for this kind of fail choices.");
            }

            if (fail.Facts.TryGet(out OfferFacts? facts))
            {
                _attempts.FailShown(fail.Session, facts);
            }
        }

        /// <summary>The screen shown now.</summary>
        public AppScreen Screen { get; private set; }

        /// <summary>Who plays: None for a navigator made over a catalogue, and on the code screen.</summary>
        public Option<TestPlayer> Player => _player;

        /// <summary>
        /// Whether a level opens only once the one before it is won: a store player's do and a tester's, for whom giving that
        /// one up opens it too (Q88). Neither has a level list.
        /// </summary>
        public bool PlaysInOrder => _player.TryGet(out TestPlayer? player) && player is TestPlayer.Tester or TestPlayer.StorePlayer;

        /// <summary>
        /// Whether leaving the level in play goes to the home screen rather than the level list: always for a player who plays
        /// in order, and for the owner when they came from the home screen (Q179). The play screen's ways out read Home then,
        /// and Levels otherwise.
        /// </summary>
        public bool LeavesHome => PlaysInOrder || (IsOwner && _ownerFromHome);

        /// <summary>
        /// Whether <see cref="ShowLevelList"/> would show the level list: on the owner's home screen (Q179), which shows its
        /// LEVELS plate only then.
        /// </summary>
        public bool CanShowLevelList => Screen is AppScreen.Home && IsOwner;

        /// <summary>
        /// Whether <see cref="ShowHome"/> would show the home screen: on the owner's level list (Q179), which shows its way
        /// back only then.
        /// </summary>
        public bool CanShowHome => Screen is AppScreen.LevelList && IsOwner;

        private bool IsOwner => _player.TryGet(out TestPlayer? player) && player is TestPlayer.Owner;

        /// <summary>
        /// Whether the game has more for the player than its levels, as far as it was made with the desks for it: their lives,
        /// Insight, stats and shop, the Daily Lot, the duels and the ads between levels. A tester has none of it: the greybox
        /// test is of the levels, and what its testers were told of their play data does not cover what these send.
        /// </summary>
        private bool HasMoreThanLevels => _player.TryGet(out TestPlayer? player) && player is TestPlayer.Owner or TestPlayer.StorePlayer;

        /// <summary>Whether giving the next level up opens the one after it: in the greybox test (Q88), while in the game only a win does (Q126).</summary>
        private bool GivingUpOpensTheNext => _player.TryGet(out TestPlayer? player) && player is TestPlayer.Tester;

        /// <summary>
        /// Whether Next would play an entry: a level is in play and another entry follows it; for a player who plays in order,
        /// only once the level in play is won. The win card offers Next level only then.
        /// </summary>
        public bool HasNext => Screen is AppScreen.Playing playing && IsEntry(playing.Index + 1) && (!PlaysInOrder || IsWon(playing));

        /// <summary>
        /// Whether Again would play the level in play once more: a level is in play, won or not (Q212). A try at the Daily Lot
        /// or in a duel is played once. The win card's Play again and the top bar's Restart show only then.
        /// </summary>
        public bool CanPlayAgain => Screen is AppScreen.Playing;

        /// <summary>The win of the level on screen, with what it gave; None while the level is not won.</summary>
        public Option<WonAttempt> WinOnScreen =>
            Screen is AppScreen.Playing playing && _lastWin.TryGet(out WonAttempt? won) && ReferenceEquals(won.Session, playing.Session)
                ? _lastWin
                : Option.None<WonAttempt>();

        /// <summary>The open catalogue's entries: the Example, then Level 1 to N; none before one is open, and for one that did not load.</summary>
        private LevelEntries Entries => _list.TryGet(out AppScreen.LevelList? list) ? list.Entries : LoadedEntries.None;

        /// <summary>
        /// On the code screen, reads the typed code: a tester's code or the owner's code is kept as the install's new save,
        /// with Level 1 next, and opens the player's catalogue on its home screen; anything else shows the code screen again,
        /// saying the code was not one. On any other screen it changes nothing.
        /// </summary>
        public void EnterCode(string typed)
        {
            if (!(Screen is AppScreen.FirstLaunch) || !_install.TryGet(out Install? install))
            {
                return;
            }

            Option<TestPlayer> player = CodeEntry.Read(typed, install.Owner) switch
            {
                CodeEntry.Tester tester => Option.Some<TestPlayer>(new TestPlayer.Tester(tester.Code)),
                CodeEntry.Owner => Option.Some<TestPlayer>(new TestPlayer.Owner(TestForm.A)),
                CodeEntry.NotACode => Option.None<TestPlayer>(),
                _ => throw new ArgumentOutOfRangeException(nameof(typed), "The navigator has no step for this kind of code entry."),
            };
            if (!player.TryGet(out TestPlayer? who))
            {
                Screen = new AppScreen.FirstLaunch(afterAWrongCode: true);
                return;
            }

            TestSave save = TestSave.Start(who).WithSettings(_settings);
            install.Saves.Write(save);
            Keep(save);
            Screen = Begin(save.Player, save.Next, install.CatalogueOf(save.Player.Pack));
        }

        /// <summary>
        /// On the home screen, plays its next level with a new session: a tester's next, or the first level the owner has
        /// not won (Q179); a level that waits for a life opens the card of the lives there instead
        /// (<see cref="LivesCardNow"/>). Once every level is done, or elsewhere, it changes nothing.
        /// </summary>
        public void Play()
        {
            if (Screen is AppScreen.Home home && home.Next.TryGet(out LevelNumber next))
            {
                PlayOrWait(next);
            }
        }

        /// <summary>
        /// On the home screen, plays the level of a level cell that plays it (<see cref="AppScreen.Home.Plays"/>, Q181) with a
        /// new session: the next level, as <see cref="Play()"/> does, or a level the player has passed. Leaving it goes back
        /// home. A locked level, or any other screen, changes nothing.
        /// </summary>
        public void Play(LevelNumber level)
        {
            if (Screen is AppScreen.Home home && home.Plays(level))
            {
                PlayOrWait(level);
            }
        }

        /// <summary>
        /// Plays the entry at this index of the level list, from any screen of a catalogue that loaded, with a new session;
        /// leaving it goes to the list. An index outside the list changes nothing, and so does any index on the problem or
        /// code screen, or a tester's.
        /// </summary>
        public void Open(int index)
        {
            if (!PlaysInOrder && IsEntry(index))
            {
                _ownerFromHome = false;
                Show(PlayingAt(index), EndedBy.Quit);
            }
        }

        /// <summary>
        /// On the owner's home screen, shows the pack's level list (Q179), from which leaving a level comes back to it. For
        /// a tester, or on any other screen, it changes nothing.
        /// </summary>
        public void ShowLevelList()
        {
            if (CanShowLevelList && _list.TryGet(out AppScreen.LevelList? list))
            {
                _ownerFromHome = false;
                Show(list, EndedBy.Quit);
            }
        }

        /// <summary>
        /// On the owner's level list, shows their home screen again (Q179), from which leaving a level comes back to it. For
        /// a tester, or on any other screen, it changes nothing.
        /// </summary>
        public void ShowHome()
        {
            if (CanShowHome)
            {
                _ownerFromHome = true;
                Show(HomeScreen(), EndedBy.Quit);
            }
        }

        /// <summary>
        /// Plays the entry after the one in play, with a new session, and returns its screen. None, with nothing changed,
        /// after the last entry and when no level is in play; for a player in order, also before that level is won. None, too,
        /// when a player who came from home holds no life for that level: the home screen then shows, with the card that says
        /// so (<see cref="LivesCardNow"/>).
        /// </summary>
        public Option<AppScreen.Playing> Next()
        {
            if (!HasNext || !(Screen is AppScreen.Playing playing))
            {
                return Option.None<AppScreen.Playing>();
            }

            var level = new LevelNumber(playing.Index + 1);
            if (LeavesHome && WaitsForALife(level))
            {
                Show(HomeScreen(), EndedBy.Quit);
                _waiting = Option.Some(level);
                return Option.None<AppScreen.Playing>();
            }

            AppScreen.Playing next = PlayingAt(level.Value);
            Show(next, EndedBy.Quit);
            return Option.Some(next);
        }

        /// <summary>Plays the entry in play once more, with a new session, when <see cref="CanPlayAgain"/>; otherwise it changes nothing.</summary>
        public void Again()
        {
            if (CanPlayAgain && Screen is AppScreen.Playing playing)
            {
                Show(PlayingAt(playing.Index), EndedBy.Retry);
            }
        }

        /// <summary>
        /// Leaves the level: the home screen when <see cref="LeavesHome"/>, with a tester's next level as the save keeps it,
        /// or the level list. On the problem or code screen it changes nothing, as neither has a place to go back to, nor on
        /// the screens of the Daily Lot, the league and the duels, which have their own ways back (<see cref="LeaveTheTry"/>,
        /// <see cref="LeaveDaily"/>, <see cref="LeaveLeague"/>, <see cref="LeaveDuels"/>).
        /// </summary>
        public void BackToList()
        {
            if (!(Screen is AppScreen.Playing or AppScreen.LevelList or AppScreen.Home) || !_list.TryGet(out AppScreen.LevelList? list))
            {
                return;
            }

            Show(LeavesHome ? HomeScreen() : list, EndedBy.Quit);
        }

        /// <summary>
        /// Whether <see cref="Concede"/> would give the level in play up: a level is in play, not won and not given up yet,
        /// whether it is in play or on its fail. The play screen offers Give up only then.
        /// </summary>
        public bool CanConcede =>
            Screen is AppScreen.Playing playing && !IsWon(playing) && !playing.Session.Conceded;

        /// <summary>
        /// What <see cref="Concede"/> would do to a tester's next level (Q88): on their next level it opens the one after,
        /// or on the last ends the test; for anybody else, a level that is not the tester's next, or one that cannot be given
        /// up, nothing. The leave card's line tells a tester which.
        /// </summary>
        public ConcedeNext ConcedeNext
        {
            get
            {
                if (!CanConcede || !GivingUpOpensTheNext || !(Screen is AppScreen.Playing playing) || playing.Index != _next.Value)
                {
                    return ConcedeNext.Unchanged;
                }

                return IsEntry(playing.Index + 1) ? ConcedeNext.TheLevelAfter : ConcedeNext.AllPlayed;
            }
        }

        /// <summary>
        /// Gives the level in play up (P12 item 6), in play or on its fail: the attempt ends as a concede, which never shows
        /// the fail offer, and given up on its fail it declines the fail screen's offers and keeps the fail's facts for the
        /// log. For a tester whose next level it is, the level after it is next, as on a win (Q88), and the save keeps it at
        /// once; a concede pays no gold and does not end the first game (Q97). Then the screen leaves the level, as
        /// <see cref="BackToList"/> does, and the log hears the end. Unless <see cref="CanConcede"/>, it changes nothing.
        /// Returns whether the level was given up.
        /// </summary>
        public bool Concede()
        {
            if (!CanConcede || !(Screen is AppScreen.Playing playing) || !_list.TryGet(out AppScreen.LevelList? list) || !playing.Session.Concede())
            {
                return false;
            }

            if (GivingUpOpensTheNext && playing.Index == _next.Value)
            {
                _next = new LevelNumber(playing.Index + 1);
                KeepSave();
            }

            Show(LeavesHome ? HomeScreen() : list, EndedBy.Concede);
            return true;
        }

        /// <summary>
        /// Takes <paramref name="settings"/> as the player's (P12 item 11) and keeps them in the save at once (Q169); a
        /// navigator made over a catalogue keeps them in memory. The screen shown does not change.
        /// </summary>
        public void ChangeSettings(PlaySettings settings)
        {
            _settings = settings;
            KeepSave();
        }

        /// <summary>
        /// Takes the motion the phone is set to (Android's Remove animations), which the game says when it starts and each time
        /// it comes back to the front: the player's motion until they choose one (<see cref="PlaySettings.Motion"/>). Nothing
        /// is written, as it is the phone's.
        /// </summary>
        public void PhoneIsSetTo(Motion motion) => _settings = _settings.OnAPhoneSetTo(motion);

        /// <summary>
        /// The owner's switch to the next pack the game ships (<see cref="ShippedPacks.After"/>): its level list shows, and
        /// the save keeps that pack. When its catalogue does not load, the problem screen shows and the save keeps the pack
        /// before, so the next launch opens the pack that loaded. For a tester, or a navigator made over a catalogue, it
        /// changes nothing.
        /// </summary>
        public void SwitchPack()
        {
            if (!_player.TryGet(out TestPlayer? player) || !(player is TestPlayer.Owner owner) || !_install.TryGet(out Install? install))
            {
                return;
            }

            var switched = new TestPlayer.Owner(ShippedPacks.After(owner.Pack));
            CatalogueResult catalogue = install.CatalogueOf(switched.Pack);
            if (!(catalogue is CatalogueResult.Broken))
            {
                // The stars count the levels of a pack: the next one starts with none.
                _stars = LevelStars.None;
                install.Saves.Write(SaveOf(switched, _next));
            }

            _player = Option.Some<TestPlayer>(switched);
            _ownerFromHome = false;
            Show(Opened(catalogue), EndedBy.Quit);
        }

        /// <summary>
        /// The first screen of the player's pack: the home screen, the owner's too (Q179); the problem screen when the
        /// catalogue did not load.
        /// </summary>
        private AppScreen Begin(TestPlayer player, LevelNumber next, CatalogueResult catalogue)
        {
            _player = Option.Some(player);
            _next = next;
            _ownerFromHome = true;
            AppScreen opened = Opened(catalogue);
            return opened is AppScreen.LevelList ? HomeScreen() : opened;
        }

        /// <summary>
        /// The player's save from Level 1 of the shipped pack, with the settings they had, kept at once in place of a save of
        /// another pack.
        /// </summary>
        private static TestSave StartedOver(TestSave kept, ITestSaves saves)
        {
            TestSave save = TestSave.Start(kept.Player).WithSettings(kept.Settings);
            saves.Write(save);
            return save;
        }

        /// <summary>
        /// The catalogue's first screen: its level list, or the problem screen when it did not load, which has no list. The
        /// covers shown with no desk to keep them go: they are kept by index, and a new catalogue's indices name other levels
        /// (the owner's pack switch), so its levels start with their Insight unused.
        /// </summary>
        private AppScreen Opened(CatalogueResult catalogue)
        {
            _coversShown.Clear();
            AppScreen screen = catalogue switch
            {
                CatalogueResult.Ready ready => new AppScreen.LevelList(new LoadedEntries(ready.Entries)),
                CatalogueResult.InParts inParts => new AppScreen.LevelList(inParts.Entries),
                CatalogueResult.Broken broken => new AppScreen.Problems(broken.Problems),
                _ => throw new ArgumentOutOfRangeException(nameof(catalogue), "The navigator has no first screen for this kind of catalogue result."),
            };
            _list = screen is AppScreen.LevelList list ? Option.Some(list) : Option.None<AppScreen.LevelList>();
            _attract = IsEntry(1) ? Option.Some(Entries[1]) : Option.None<CatalogueEntry>();
            return screen;
        }

        /// <summary>
        /// The player's home screen: the next level of one who plays in order, or the first the owner has not won (Q179), None
        /// once past the last; Level 1 for its attract lot; and today's Daily Lot, the player's league, their duels and the shop, once
        /// they are open to them.
        /// </summary>
        private AppScreen.Home HomeScreen()
        {
            int levels = Entries.Count - 1;
            Option<LevelNumber> next = IsOwner
                ? _stars.FirstNotWon(levels)
                : _next.Value <= levels ? Option.Some(_next) : Option.None<LevelNumber>();
            Option<DailyPage> daily = OpenDaily.TryGet(out DailyDesk? desk) ? Option.Some(desk.PageOf(desk.Today)) : Option.None<DailyPage>();
            return new AppScreen.Home(next, levels, _attract, _stars, daily, LeagueNow, DuelsNow, ShopNow);
        }

        /// <summary>
        /// Keeps a win of the session's level at this index, Level 1 to N: the test gold it pays, the level's stars when they
        /// are the most of its wins, the player's first game over, and for a player in order whose next level it is, the level
        /// after it next; the save keeps them at once, with one write. Then it counts toward Insight and the ads between levels.
        /// The Example, the owner's, is no level of a form: its win pays nothing and changes nothing kept. Returns the win
        /// with what it gave.
        /// </summary>
        private WonAttempt KeepWin(int index, GameSession session)
        {
            if (!LevelNumberOf(index).TryGet(out LevelNumber level))
            {
                return new WonAttempt(session, new Gold(0));
            }

            StarRating rating = Stars.For(session.Peak, session.Entry.PeakPar);
            Option<StarRating> before = _stars.Of(level);

            // Level 20's own win still belongs to the onboarding (Q124): the stage is the one the level was played in.
            OnboardingStage onboarding = IsPastLevel20 ? OnboardingStage.Completed : OnboardingStage.InProgress;
            Gold paid = TestGold.ForWin(session.Entry, rating, before);
            _gold = new Gold(_gold.Value + paid.Value);
            _stars = _stars.Won(level, rating);
            _firstGame = FirstGame.Completed;
            if (PlaysInOrder && index == _next.Value)
            {
                _next = new LevelNumber(index + 1);
            }

            KeepSave();
            if (paid.Value > 0)
            {
                _book.GoldChanged(GoldSource.Win, paid, _gold);
            }

            bool earnsACharge = !before.HasValue && WonForTheFirstTime(session.Entry);
            CountTheWinForAds(onboarding);
            return new WonAttempt(session, paid, earnsACharge);
        }

        /// <summary>
        /// The session's attempt at this index ended at a tap, while the session is the one on screen (a session the screen
        /// has left is no longer the navigator's): a win pays its gold and may move the next level on, and the log hears
        /// how it ended; a fail takes its life, if it costs one (<see cref="AttemptFailed"/>), may make Insight's teaching due
        /// (<see cref="FailedOn"/>), and waits for its facts (<see cref="FailFacts"/>), which decide whether it may go on.
        /// </summary>
        private void Ended(int index, GameSession? session, Outcome outcome)
        {
            if (!(Screen is AppScreen.Playing playing) || !ReferenceEquals(playing.Session, session))
            {
                return;
            }

            if (outcome is Outcome.Won)
            {
                WonAttempt won = KeepWin(index, playing.Session);
                _lastWin = Option.Some(won);
                _attempts.Won(won);
                return;
            }

            AttemptFailed(index);
            FailedOn(index);
            var fail = new FailInPlay(playing.Session, LevelNumberOf(index), EndedByOf(outcome));
            _fail = Option.Some(fail);
            if (!fail.Level.HasValue || !playing.Session.FailToAnalyse().TryGet(out FailedAttempt? failed))
            {
                Decide(fail, new FailChoices.RetryOnly());
                return;
            }

            _analyst.Analyse(failed, facts => FailFacts(fail, facts));
        }

        /// <summary>
        /// The facts of a fail are in: when it is still the fail on screen, its choices are decided from them, the save's free
        /// spares and the game session's counts (<see cref="FailChoices.For"/>). None, an analysis that broke, shows only the
        /// free retry and leaving.
        /// </summary>
        private void FailFacts(FailInPlay fail, Option<OfferFacts> facts)
        {
            if (!_fail.TryGet(out FailInPlay? shown) || !ReferenceEquals(shown, fail))
            {
                return;
            }

            if (!facts.TryGet(out OfferFacts? found))
            {
                Decide(fail, new FailChoices.RetryOnly());
                return;
            }

            fail.Facts = Option.Some(found);
            RewardedAdCapState adCap = _book.AdCap(_firstGame, new AdCount(_adsThisAttempt));
            Decide(fail, FailChoices.For(fail.Level, found, _freeSpares, fail.Session.SpareUsed, _book.FailScreensThisSession, adCap, _ads));
        }

        /// <summary>
        /// The fail's choices are decided, and the play screen hears that its card may show. Even a fail that no option can
        /// let go on waits for the player's choice, as giving the level up ends it otherwise than retrying or leaving.
        /// </summary>
        private void Decide(FailInPlay fail, FailChoices choices)
        {
            fail.Choices = Option.Some(choices);
            FailDecided();
        }

        /// <summary>
        /// The fail's attempt ends, once: as the fail when the player retries or leaves, or as a concede when they give the
        /// level up. A fail screen shown hears that every paid option was declined, then the log hears the end, and then,
        /// unless the level was given up, whose fault the player said the fail was.
        /// </summary>
        private void EndTheFail(FailInPlay fail, EndedBy endedBy)
        {
            if (fail.EndTold)
            {
                return;
            }

            if (fail.Shown && fail.Choices.TryGet(out FailChoices? choices) && ScreenIn(choices).TryGet(out FailChoices.Screen? screen) && screen.Paid.Count > 0)
            {
                _book.ScreenAnswered(screen, fail.PricesShown, fail.BalanceShown, fail.ScreensShown, OfferAnswer.Declined);
            }

            _attempts.Ended(fail.Session, endedBy);
            fail.EndTold = true;
            if (endedBy != EndedBy.Concede)
            {
                TellTheFault(fail);
            }
        }

        /// <summary>The fail whose card the player sees, with its choices; None before the card shows.</summary>
        private Option<(FailInPlay Fail, FailChoices Choices)> CardOnScreen =>
            _fail.TryGet(out FailInPlay? fail) && fail.Shown && fail.Choices.TryGet(out FailChoices? choices)
                ? Option.Some((fail, choices))
                : Option.None<(FailInPlay Fail, FailChoices Choices)>();

        /// <summary>The fail screen among a fail's choices, also once its ad has brought a rewind; None where nothing is sold.</summary>
        private static Option<FailChoices.Screen> ScreenIn(FailChoices choices) => choices switch
        {
            FailChoices.Screen screen => Option.Some(screen),
            FailChoices.EarnedRewind earned => Option.Some(earned.Offer),
            FailChoices.RetryOnly or FailChoices.FreeSpare => Option.None<FailChoices.Screen>(),
            _ => throw new ArgumentOutOfRangeException(nameof(choices), "The navigator does not know this kind of fail choices."),
        };

        private bool Sells(FailChoices.Screen screen, PaidOption option) => screen.Paid.Contains(option) && CanAfford(option);

        private static bool GoesBack(FailInPlay fail, FailChoices.Screen screen, MoveCount moves) =>
            moves.Value <= screen.RewindLimit.Value && fail.Session.Rewind(moves);

        /// <summary>
        /// The attempt goes on from its fail with what the player took of the fail screen: they pay its price, and the book
        /// hears the answer, with the gold they had, and then whose fault they said the fail was.
        /// </summary>
        private void GoOnWith(FailInPlay fail, FailChoices.Screen screen, OfferAnswer answer)
        {
            _fail = Option.None<FailInPlay>();
            Gold balanceOnScreen = _gold;
            if (answer.Taken.TryGet(out PaidOption taken))
            {
                Pay(taken);
            }

            _book.ScreenAnswered(screen, fail.PricesShown, balanceOnScreen, fail.ScreensShown, answer);
            TellTheFault(fail);
        }

        /// <summary>The option's price goes from the player's gold, which the save keeps; an ad costs none.</summary>
        private void Pay(PaidOption option)
        {
            Gold price = PriceOf(option);
            if (price.Value > 0)
            {
                _gold = new Gold(_gold.Value - price.Value);
                KeepSave();
                _book.GoldChanged(OfferAnswer.GrantsRewind(option) ? GoldSource.Rewind : GoldSource.Spare, price, _gold);
            }
        }

        /// <summary>One more rewarded ad watched to its end in this attempt.</summary>
        private void CountTheRewardedAd(AdGrant grant)
        {
            _adsThisAttempt++;
            RewardedAdWatched(grant, new AdCount(_adsThisAttempt));
        }

        /// <summary>The survey's reply is kept with the fail on screen, while the survey asks.</summary>
        private void Replied(SurveyReply reply)
        {
            if (AsksWhoseFault && _fail.TryGet(out FailInPlay? fail))
            {
                fail.Reply = Option.Some(reply);
            }
        }

        /// <summary>
        /// The book hears whose fault the player said the fail was, when they said (P12 item 8), at the survey's rate; a
        /// skip tells it nothing (Q98).
        /// </summary>
        private void TellTheFault(FailInPlay fail)
        {
            if (fail.Reply.TryGet(out SurveyReply? reply) && reply is SurveyReply.Told told)
            {
                _book.FaultTold(told.Answer, SurveyRate);
            }
        }

        /// <summary>
        /// Shows <paramref name="next"/>, then tells the log: the attempt of the level left ends as <paramref name="leftAs"/>
        /// when it is still in play, or on its fail, when the fail's end is not told yet, as a concede when it was given up
        /// (P12 item 6) and as its fail otherwise; and the attempt of a level shown starts, with no rewarded ad watched. A try
        /// at the Daily Lot left in play is the desk's to keep. The card of the lives lies on the home screen alone, so any
        /// other screen puts it away. The screen changes first, so the navigator is never caught between two screens. Once a
        /// player is home, what came from their other phones is taken in (<see cref="TakesInTheOthers"/>).
        /// </summary>
        private void Show(AppScreen next, EndedBy leftAs)
        {
            AppScreen before = Screen;
            Screen = next;
            _adMayFollowTheWin = false;
            if (!(next is AppScreen.Home))
            {
                PutTheLivesCardAway();
            }

            Option<FailInPlay> fail = _fail;
            _fail = Option.None<FailInPlay>();
            if (before is AppScreen.Playing left)
            {
                if (left.Session.Outcome is Outcome.InPlay)
                {
                    _attempts.Ended(left.Session, leftAs);
                }
                else if (fail.TryGet(out FailInPlay? leftFail) && ReferenceEquals(leftFail.Session, left.Session))
                {
                    EndTheFail(leftFail, left.Session.Conceded ? EndedBy.Concede : leftFail.EndedBy);
                }
            }

            if (before is AppScreen.PlayingDaily && _daily.TryGet(out DailyDesk? daily))
            {
                daily.Leave();
            }

            if (_duels.TryGet(out DuelDesk? duels))
            {
                if (before is AppScreen.PlayingDuel)
                {
                    duels.Leave();
                }
                else if (before is AppScreen.Duels && !(next is AppScreen.Duels))
                {
                    duels.PageLeft();
                }
            }

            if (next is AppScreen.Playing playing && !(before is AppScreen.Playing same && ReferenceEquals(same.Session, playing.Session)))
            {
                _adsThisAttempt = 0;
                AttemptBegins(playing.Index);
                _attempts.Started(playing.Session);
            }

            if (next is AppScreen.Home && !(before is AppScreen.Home))
            {
                _ = TakesInTheOthers();
            }
        }

        /// <summary>Takes the save's gold, first game, free spares, stars and settings as the navigator's.</summary>
        private void Keep(TestSave save)
        {
            _gold = save.Gold;
            _firstGame = save.FirstGame;
            _freeSpares = save.FreeSpares;
            _stars = save.Stars;
            _settings = save.Settings.OnAPhoneSetTo(_settings.PhoneMotion);
        }

        /// <summary>
        /// Keeps the save as the navigator stands now: the player, the next level, the gold, the first game, the free spares,
        /// the stars and the settings. Nothing for a navigator made over a catalogue.
        /// </summary>
        private void KeepSave()
        {
            if (_player.TryGet(out TestPlayer? player) && _install.TryGet(out Install? install))
            {
                install.Saves.Write(SaveOf(player, _next));
            }
        }

        /// <summary>The save of <paramref name="player"/> at <paramref name="next"/>, with the navigator's gold, first game, free spares, stars and settings.</summary>
        private TestSave SaveOf(TestPlayer player, LevelNumber next) =>
            new(player, ShippedPacks.IdOf(player.Pack), next, _gold, _firstGame, _freeSpares, _stars, _settings);

        /// <summary>A paid option's test-gold price: the spare's or a rewind's; none for an ad.</summary>
        private static Gold PriceOf(PaidOption option) => option switch
        {
            PaidOption.SpareForGold => TestGold.SparePrice,
            PaidOption.RewindForGold => TestGold.RewindPrice,
            PaidOption.AdForSpare or PaidOption.AdForRewind => new Gold(0),
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown paid option: the set is closed."),
        };

        /// <summary>The level number of the entry at the index: Level 1 to N; None for the Example, which is no level of a form.</summary>
        private static Option<LevelNumber> LevelNumberOf(int index) =>
            index >= 1 ? Option.Some(new LevelNumber(index)) : Option.None<LevelNumber>();

        /// <summary>How an attempt that failed at a tap ended, in the schema's terms: by the fail's kind.</summary>
        private static EndedBy EndedByOf(Outcome outcome) => outcome switch
        {
            Outcome.Failed { Kind: FailKind.SlotsFull } => EndedBy.SlotsFull,
            Outcome.Failed { Kind: FailKind.NoLegalMove } => EndedBy.NoLegalMove,
            var other => throw new UnknownEngineCaseException(other),
        };

        private static bool IsWon(AppScreen.Playing playing) => playing.Session.Outcome is Outcome.Won;

        private bool IsEntry(int index) => index >= 0 && index < Entries.Count;

        /// <summary>A new session of the entry at the index, with the level's Insight shown again when it has used one (Q42).</summary>
        private AppScreen.Playing PlayingAt(int index)
        {
            GameSession? made = null;
            CatalogueEntry entry = Entries[index];
            var session = new GameSession(entry, _clock, ended: outcome => Ended(index, made, outcome));
            made = session;
            if (CoverLiftedOn(index, entry).TryGet(out PieceId cover))
            {
                // The level's Insight carries over to its every new session; a fresh attempt always allows it.
                _ = session.CarryInsight(cover);
            }

            return new AppScreen.Playing(index, session);
        }

        /// <summary>Whether the screen shows some vehicle of the level covered; a vehicle that has left is under no cover.</summary>
        private static bool AnyShownCovered(GameSession session)
        {
            foreach (Vehicle vehicle in session.Entry.Level.Vehicles)
            {
                if (session.IsShownCovered(vehicle.Id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A fail on screen: its session, its level number (None for the Example), how it ended, and once its facts are in,
        /// its choices and the gold the screen showed; whether its end has been told.
        /// </summary>
        private sealed class FailInPlay
        {
            public FailInPlay(GameSession session, Option<LevelNumber> level, EndedBy endedBy)
            {
                Session = session;
                Level = level;
                EndedBy = endedBy;
            }

            public GameSession Session { get; }

            public Option<LevelNumber> Level { get; }

            public EndedBy EndedBy { get; }

            public Option<FailChoices> Choices { get; set; }

            /// <summary>The fail screen's facts, once the analysis found them.</summary>
            public Option<OfferFacts> Facts { get; set; }

            /// <summary>Whether the play screen has shown the fail's card.</summary>
            public bool Shown { get; set; }

            public Gold BalanceShown { get; set; }

            /// <summary>What the options cost when the card showed them. The store can say its prices while the card is open.</summary>
            public OfferPrices PricesShown { get; set; } = new OfferPrices(_ => new RealMoneyLabel.GoldNotSold());

            /// <summary>The game session's fail screens once this fail's screen was counted.</summary>
            public OfferCount ScreensShown { get; set; } = new OfferCount(1);

            public bool EndTold { get; set; }

            /// <summary>
            /// The player's reply to whose fault the fail was (P12 item 8, Q98): their answer, or their skip; None until
            /// they reply, and when they were not asked.
            /// </summary>
            public Option<SurveyReply> Reply { get; set; }
        }

        /// <summary>
        /// A player's reply to the fail survey (P12 item 8, Q98): whose fault they said the fail was, or a skip, which
        /// tells nothing. Either ends the survey of its fail, which is asked once.
        /// </summary>
        private abstract class SurveyReply
        {
            private SurveyReply()
            {
            }

            /// <summary>The player skipped the question: P13 counts the fail among those with no answer.</summary>
            public sealed class Skipped : SurveyReply
            {
            }

            /// <summary>The player said whose fault the fail was.</summary>
            public sealed class Told : SurveyReply
            {
                public Told(SelfBlameAnswer answer) => Answer = answer;

                public SelfBlameAnswer Answer { get; }
            }
        }

        /// <summary>What the game's navigator was made with: where the save is kept, how a pack's catalogue loads, and the owner's code.</summary>
        private sealed class Install
        {
            public Install(ITestSaves saves, Func<ShippedPack, CatalogueResult> catalogueOf, OwnerCode owner)
            {
                Saves = saves;
                CatalogueOf = catalogueOf;
                Owner = owner;
            }

            public ITestSaves Saves { get; }

            public Func<ShippedPack, CatalogueResult> CatalogueOf { get; }

            public OwnerCode Owner { get; }
        }
    }
}

using System;
using CoveredLot.Core;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Data;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Sounds;
using CoveredLot.Core.Surveys;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using CoveredLot.Online;
using PuzzleCore;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The game's one MonoBehaviour and its composition root (design sections 6 and 8.5). It sits on the Main scene's
    /// Game object next to the UIDocument and finds that document itself, so it has no serialized reference fields. In
    /// Awake it makes the navigator, which loads its packs' catalogues through ResourcesLevelTexts when it asks for them.
    /// A release build's plays the campaign, its levels alone, from a save of its own (<see cref="StoreStart"/>), and the
    /// trial's (U32) plays it with all the game has. A development build's is the greybox test's, with the install's save
    /// (<see cref="FileTestSaves"/>, in Application.persistentDataPath) and the owner's code: it starts on the first
    /// launch's code screen without a save (P12); with one, on the home screen of the save's form, a tester's or the
    /// owner's (Q179), or on the problem screen when that catalogue did not load. This object builds the screens once,
    /// with the development line and the culture button only in a development build (Debug.isDebugBuild), which also
    /// replays the engine's golden records once and logs the result (<see cref="LogEngineSmoke"/>), then makes the
    /// development run its launch names, if any (<see cref="LaunchRequest"/>, <see cref="Run"/>). It keeps them in the
    /// document's root, its safe-area padding current, the development line told of each change of the display and the
    /// debug overlay of each fail's reading once it is done (P12 item 10), the screen awake while a level or a try is in
    /// play, and Android's Back followed (<see cref="DocumentScreens"/>). When it is destroyed, the device's cultures go
    /// back. The play data (P12 item 8, <see cref="PlayDataKeeper"/>) opens beside the save once a captures run, which
    /// plays nothing, has gone its own way; the navigator takes its play clock and tells it each attempt, the play
    /// screen's touches and the Rules view's cover reach the session in play and that clock (<see cref="StallHooks"/>),
    /// and this object tells it when the app goes to the background and back, and calls it each frame, to log a fail once
    /// its analysis is done and to watch for a stall. The navigator offers the owner, and the trial's player, the Daily
    /// Lot (Q182), its league (Q184) and the duels (Q191) through three desks over the player's books beside the save
    /// (<see cref="FileDailyBooks"/>, <see cref="FileLeagueBooks"/>, <see cref="FileDuelBooks"/>), which ask the game's
    /// module on Unity Cloud (<see cref="CloudDaily"/>, <see cref="CloudLeague"/>, <see cref="CloudDuels"/>) and read the
    /// day from the phone's clock as the server's answers correct it, or, over the tests' and the bot's folders, servers
    /// that never answer (<see cref="OfflineDailyServer"/>, <see cref="OfflineLeagueServer"/>,
    /// <see cref="OfflineDuelServer"/>). The shop (Q107) keeps what the player has from it beside the save too
    /// (<see cref="FileShopBooks"/>), and sells through Google Play in a release build that has its billing
    /// (<see cref="PhonesStore"/>), and in every other through a store that takes no money (<see cref="TestStoreFor"/>).
    /// Their lives (Q102), which come back by the phone's own clock, and their Insight
    /// (Q105) are kept beside the save too (<see cref="FileLivesBooks"/>, <see cref="FileInsightBooks"/>). Their ads are those
    /// they choose for a reward, and those between levels, as often as the engine's rules let them by what the phone keeps
    /// (<see cref="FileAdBooks"/>): Google's in a build that holds them, and else ads that only say that one would play (P15
    /// item 5, <see cref="AdsOf"/>). The screens sound through the phone's speaker (P15 item 3, <see cref="PhoneSpeaker"/>), but
    /// over a folder of the tests' or the bot's own they are silent. This object tells the navigator, too, when the app goes
    /// to the background and back, and when it has just started, and the play data of each exception that nothing caught.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        /// <summary>The screens in the document; null when Awake found no UIDocument, and this component disabled itself.</summary>
        private DocumentScreens? _screens;

        /// <summary>The play data (P12 item 8), which Awake opens; null before, and in a captures run, which plays nothing.</summary>
        private PlayDataKeeper? _playData;

        /// <summary>The fails' analyst (P12 item 5), whose facts go back to the navigator each frame.</summary>
        private FailAnalystOnAWorker? _analyst;

        /// <summary>The game's screen flow, which Awake makes; null before, and in a captures or bot run, which go their own way.</summary>
        private Navigator? _navigator;

        /// <summary>What the game sounds through; null before Awake, and where it is silent: in a captures or bot run and in the tests.</summary>
        private PhoneSpeaker? _speaker;

        /// <summary>
        /// The folder of the install's save in place of Application.persistentDataPath, which the PlayMode tests set to a
        /// folder of their own so that they never touch a save of the editor's own play; null in the game.
        /// </summary>
        internal static string? SaveFolderForTests { get; set; }

        /// <summary>The words of the languages in place of those the build holds, which a PlayMode test sets; null in the game.</summary>
        internal static IWordTables? WordsForTests { get; set; }

        /// <summary>The kind of build the game takes itself for, which a PlayMode test sets; null in the game.</summary>
        internal static BuildKind? BuildForTests { get; set; }

        /// <summary>
        /// UIDocument runs at execution order -100, so its root element exists by the time this Awake runs. The play data
        /// opens once a development captures run, which drives the screens over saves of its own and plays nothing, has
        /// gone its own way: every launch that plays moves the game-session counts on, and a captures run counts no game
        /// session and begins no log. A development bot run goes its own way there too (<see cref="BotLaunch"/>), so it
        /// never touches the install's save or play data: the bot loads this scene again over each leg's own folder
        /// (<see cref="SaveFolderForTests"/>), where the game opens as it does for a player.
        /// </summary>
        private void Awake()
        {
            UIDocument? document = GetComponent<UIDocument>();
            if (document == null)
            {
                Debug.LogError(nameof(GameRoot) + " needs a " + nameof(UIDocument) + " on the same GameObject, so it disables itself.", this);
                enabled = false;
                return;
            }

            // The design's motions run on the frames the device draws (design-v2 Unity plan, section 4): 60 a second, not
            // the 30 a mobile build gets by default.
            Application.targetFrameRate = 60;
            BuildKind build = BuildForTests ?? BuildKinds.Now();
            if (build == BuildKind.Development && LaunchRequest.RequestedRun().TryGet(out DevRun captures))
            {
                switch (captures)
                {
                    case DevRun.Captures:
                        StartCoroutine(CaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "captures")));
                        return;
                    case DevRun.TicketCaptures:
                        StartCoroutine(TicketCaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "ticket-captures")));
                        return;
                    case DevRun.LeagueCaptures:
                        StartCoroutine(LeagueCaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "league-captures")));
                        return;
                    case DevRun.DuelCaptures:
                        StartCoroutine(DuelCaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "duel-captures")));
                        return;
                    case DevRun.ShopCaptures:
                        StartCoroutine(ShopCaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "shop-captures")));
                        return;
                    case DevRun.MetaCaptures:
                        StartCoroutine(MetaCaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "meta-captures")));
                        return;
                    case DevRun.StoreCaptures:
                        StartCoroutine(StoreCaptureRun.Run(document, System.IO.Path.Combine(Application.persistentDataPath, "store-captures")));
                        return;
                }
            }

            if (build == BuildKind.Development && SaveFolderForTests is null && LaunchRequest.RequestedRun().TryGet(out DevRun bot) && bot == DevRun.Bot)
            {
                BotLaunch.Start();
                return;
            }

            string folder = SaveFolderForTests ?? Application.persistentDataPath;
            PlayDataKeeper playData = PlayDataKeeper.Open(folder, Application.version, PlayDataRouteOf(build, folder));
            _playData = playData;
            Application.logMessageReceived += HearAThrow;
            var analyst = new FailAnalystOnAWorker();
            _analyst = analyst;
            Option<TestStore> testStore = TestStoreFor(build);
            Option<TestAds> testAds = TestAdsFor(build);
            Option<AdNetwork> ads = AdsOf(build, testAds);
            var languages = new LanguageDesk(new FileLanguageBooks(folder), WordsForTests ?? new ResourcesWordTables(), PhoneLanguage.Now());
            Copy.Speak(languages.Words);
            Navigator navigator = build switch
            {
                BuildKind.Release => StoreStart.NavigatorIn(folder, playData, analyst, languages),
                BuildKind.Trial => TrialNavigatorIn(folder, playData, analyst, testStore, ads, languages),
                BuildKind.Development => TestNavigatorIn(
                    folder, playData, analyst, EveryDeskIn(folder, playData, testStore, ads, languages, Option.None<CampaignSaves>()), RewardedOf(ads)),
                _ => throw new ArgumentOutOfRangeException(nameof(build), "The game does not start in a build of this kind."),
            };
            _navigator = navigator;
            _screens = new DocumentScreens(document, navigator, build, playData, testStore, testAds);
            if (SaveFolderForTests is null)
            {
                _speaker = new PhoneSpeaker(gameObject, PhoneSpeaker.NoOtherAppPlays);
                _screens.SoundThrough(_speaker);
            }

            navigator.ComesToTheFront();
            if (build == BuildKind.Development)
            {
                LogEngineSmoke();
                if (LaunchRequest.RequestedRun().TryGet(out DevRun run))
                {
                    Run(run);
                }
            }
        }

        /// <summary>
        /// The way that the play data goes: in a trial build to Unity's statistics, for a player who shares how they play
        /// (Q112), and in a development build, whose players are testers, to a folder on the phone. So it does in a release
        /// build, which asks nobody yet and sends nothing. Over a folder of the tests' or the bot's own the statistics never
        /// answer.
        /// </summary>
        private PlayDataRoute PlayDataRouteOf(BuildKind build, string folder)
        {
            if (build != BuildKind.Trial)
            {
                return PlayDataRoute.OfTheTest(new PhoneFolderSink(System.IO.Path.Combine(folder, PlayDataKeeper.SinkFolderName)));
            }

            IStatisticsServer server = SaveFolderForTests is null ? new CloudStatistics(routine => StartCoroutine(routine)) : OfflineStatisticsServer.Instance;
            return PlayDataRoute.ToTheStatistics(new StatisticsSink(server, new FileStatisticsBooks(folder), Application.version, PhoneClock.Now), CloudStatistics.NewPlayer);
        }

        /// <summary>A trial build's navigator: the store's players' game, with all that it has to open.</summary>
        private Navigator TrialNavigatorIn(
            string folder, PlayDataKeeper playData, IFailAnalyst analyst, Option<TestStore> testStore, Option<AdNetwork> ads, LanguageDesk languages)
        {
            CampaignSaves saves = StoreStart.SavesIn(folder);
            return StoreStart.NavigatorOver(
                saves, playData, analyst, EveryDeskIn(folder, playData, testStore, ads, languages, Option.Some(saves)), RewardedOf(ads));
        }

        /// <summary>A development build's navigator, the greybox test's, over the save in the folder.</summary>
        private static Navigator TestNavigatorIn(string folder, PlayDataKeeper playData, IFailAnalyst analyst, Desks desks, Option<IRewardedAds> rewardedAds) => new(
            new FileTestSaves(folder),
            pack => LevelCatalogue.Load(new ResourcesLevelTexts(), pack),
            OwnerCode.Shipped,
            playData.Clock,
            playData,
            playData.Offers,
            analyst,
            desks,
            rewardedAds);

        /// <summary>All the game has to open, over the books in the folder.</summary>
        /// <param name="campaign">The saves of a player of the campaign, whose progress a copy may be kept of; None for the greybox test's.</param>
        private Desks EveryDeskIn(
            string folder,
            PlayDataKeeper playData,
            Option<TestStore> testStore,
            Option<AdNetwork> ads,
            LanguageDesk languages,
            Option<CampaignSaves> campaign)
        {
            ShopDesk shop = ShopOver(testStore, folder);
            var insight = new InsightDesk(new FileInsightBooks(folder));
            var tags = new TagDesk(new FileTagBooks(folder));
            Desks desks = OnlineDesksIn(
                    folder,
                    playData,
                    (daily, server) => campaign.TryGet(out CampaignSaves? saves)
                        ? Option.Some(new ProgressDesk(
                            new FileLinkBooks(folder), server, new ProgressHere(saves, daily, shop, insight, tags), PhoneClock.Now, CloudProgress.NewPhone))
                        : Option.None<ProgressDesk>())
                .With(shop)
                .With(new LivesDesk(new FileLivesBooks(folder), PhoneClock.Now))
                .With(insight)
                .With(tags)
                .With(new SurveyDesk(new FileSurveyBooks(folder), PhoneClock.Now))
                .With(languages);

            // Over a folder of the tests' or the bot's own none comes between two levels, where they do not expect one.
            return SaveFolderForTests is null && ads.TryGet(out AdNetwork? network)
                ? desks.With(new AdDesk(new FileAdBooks(folder), network.BetweenLevels, network.Consent, PhoneClock.Now))
                : desks;
        }

        /// <summary>
        /// The Daily Lot's desk (Q182), the league's (Q184), the duels' (Q191), that of the player's account (Q114) and that of the
        /// copy of their progress, if they have one, over the player's books in the save's folder. They ask the game's module on
        /// Unity Cloud as one player, whose account the player can have deleted, and its answers' clock corrects the phone's for the
        /// day they read; over a folder of the tests' or the bot's own they ask servers that never answer, so that they never reach
        /// Unity Cloud. In a build that holds Google Play Games there is the desk of the account's link with it too.
        /// </summary>
        /// <param name="progressOver">The desk of the copy over the Daily Lot's and the server.</param>
        private Desks OnlineDesksIn(string folder, PlayDataKeeper playData, Func<DailyDesk, IProgressServer, Option<ProgressDesk>> progressOver)
        {
            var clock = new CorrectedClock(PhoneClock.Now);
            IDailyServer dailyServer = OfflineDailyServer.Instance;
            ILeagueServer leagueServer = OfflineLeagueServer.Instance;
            IDuelServer duelServer = OfflineDuelServer.Instance;
            IProgressServer progressServer = OfflineProgressServer.Instance;
            var gate = new CallGate();
            var accountBooks = new FileAccountBooks(folder);
            var account = new AccountDesk(accountBooks, OfflineAccountServer.Instance, gate);
            var connect = Option.None<ConnectDesk>();
            var update = new UpdateDesk();
            if (SaveFolderForTests is null)
            {
                var player = new InstallationPlayer(routine => StartCoroutine(routine), BuildKinds.ModuleOf(BuildKinds.Now()), gate, clock.ServerSaid);
                dailyServer = new CloudDaily(player);
                leagueServer = new CloudLeague(player);
                duelServer = new CloudDuels(player);
                progressServer = new CloudProgress(player);
                account = new AccountDesk(accountBooks, new CloudAccount(player), gate);
                player.PlayerSignedIn = account.SignedIn;
                player.NoAccountFound = account.FoundNone;
                player.HasAccount = () => account.Code.HasValue;
                player.GameIsTooOld = update.GameIsTooOld;
                if (PlayGamesIds.OfThisBuild is PlayGamesIds ids)
                {
                    connect = Option.Some(new ConnectDesk(new PhonePlayGames(ids), new CloudLink(player), account, gate));
                }
            }

            account.SharingEnds = playData.EndSharing;
            var daily = new DailyDesk(new FileDailyBooks(folder), dailyServer, () => clock.Now, playData.Clock);
            var duels = new DuelDesk(new FileDuelBooks(folder), duelServer, () => clock.Now, PhoneClock.LocalOf, playData.Clock);

            Desks desks = Desks.None.With(daily).With(new LeagueDesk(new FileLeagueBooks(folder), leagueServer, daily)).With(duels).With(account).With(update);
            desks = connect.TryGet(out ConnectDesk? link) ? desks.With(link) : desks;
            return progressOver(daily, progressServer).TryGet(out ProgressDesk? progress) ? desks.With(progress) : desks;
        }

        /// <summary>
        /// The store the shop is tried with, which takes no money: every build's but the release, and none over a folder of the
        /// tests' or the bot's own.
        /// </summary>
        internal static Option<TestStore> TestStoreFor(BuildKind build) =>
            build != BuildKind.Release && SaveFolderForTests is null ? Option.Some(new TestStore(PhoneClock.Now())) : Option.None<TestStore>();

        /// <summary>
        /// The ads that only say that one would play: those of every build but the release, and but one that holds Google's (P15
        /// item 5). Over a folder of the tests' or the bot's own that one has them too, so that a run never reaches Google.
        /// </summary>
        internal static Option<TestAds> TestAdsFor(BuildKind build) =>
            build != BuildKind.Release && !(PhoneGoogleAds.IsInThisBuild && SaveFolderForTests is null) ? Option.Some(new TestAds()) : Option.None<TestAds>();

        /// <summary>The game's ads: the ones that only say that one would play, where the build has them, and else Google's. A release build has none yet.</summary>
        private Option<AdNetwork> AdsOf(BuildKind build, Option<TestAds> testAds)
        {
            if (testAds.TryGet(out TestAds? ads))
            {
                return Option.Some(AdNetwork.Of(ads));
            }

            return build != BuildKind.Release ? Option.Some(AdNetwork.OfGoogle(IsSilent)) : Option.None<AdNetwork>();
        }

        /// <summary>Whether the player has switched the game's sounds off.</summary>
        private bool IsSilent() => _navigator is not null && _navigator.Settings.Sound == SoundSwitch.Off;

        /// <summary>Those that a player chooses to watch.</summary>
        private static Option<IRewardedAds> RewardedOf(Option<AdNetwork> ads) =>
            ads.TryGet(out AdNetwork? network) ? Option.Some(network.Rewarded) : Option.None<IRewardedAds>();

        /// <summary>The shop over the book in the folder. A store that forgets what it sold once the game ends is told by that book.</summary>
        private static ShopDesk ShopOver(Option<TestStore> testStore, string folder)
        {
            IAppStore store = testStore.TryGet(out TestStore? test) ? test : PhonesStore();
            var shop = new ShopDesk(new FileShopBooks(folder), store, PhoneClock.Now);
            test?.SoldBefore(shop.BoughtForGood);
            return shop;
        }

        /// <summary>
        /// The phone's own store (P15 item 6): Google Play in a build that has its billing, which holds its key. Any other has
        /// none, nor has a game over a folder of the tests' or the bot's own, so that they never reach Google.
        /// </summary>
        private static IAppStore PhonesStore() =>
            SaveFolderForTests is null && GooglePlayKey.OfThisBuild.TryGet(out string? key) ? new GooglePlayStore(new PhoneGooglePlay(key)) : new OfflineStore();

        /// <summary>
        /// EngineSmokeTest on the device (P11): a development build replays the engine's golden records once at start, on
        /// the runtime it was built for (IL2CPP on a phone), and logs a line before and the result after, an error when a
        /// record did not replay as the engine pins it. A replay that throws leaves the first line alone, followed by
        /// Unity's log of the exception. adb's logcat shows the lines under the Unity tag.
        /// </summary>
        private void LogEngineSmoke()
        {
            Debug.Log(Copy.EngineSmokeStarting, this);
            ReadOnlyArray<EngineSmokeCheck> checks = EngineSmoke.Run(new ResourcesLevelTexts(), new ResourcesGoldenTexts());
            string line = Copy.EngineSmokeLine(checks);
            if (EngineSmoke.AllPassed(checks))
            {
                Debug.Log(line, this);
            }
            else
            {
                Debug.LogError(line, this);
            }
        }

        /// <summary>
        /// A development run the launch named, made at start after EngineSmoke on the main thread, so the first screen waits
        /// for it. The par-path replay (P12's gate) logs a line before and its result after, an error when a level failed or
        /// a form's levels did not load. P13's fail timing run (<see cref="FailTimingRun"/>) times the staged fail
        /// positions, writes fail-timing.csv beside the save and logs a line before and its summary after, an error when a
        /// position did not fail or too few were timed. adb's logcat shows the lines under the Unity tag. The captures runs
        /// and the bot run start in Awake instead, before the play data and the screens; the scenes the bot loads over its
        /// legs' folders name the bot run too, and make none.
        /// </summary>
        private void Run(DevRun run)
        {
            switch (run)
            {
                case DevRun.Captures:
                case DevRun.TicketCaptures:
                case DevRun.LeagueCaptures:
                case DevRun.DuelCaptures:
                case DevRun.ShopCaptures:
                case DevRun.MetaCaptures:
                case DevRun.StoreCaptures:
                case DevRun.Bot:
                    break;
                case DevRun.ParPaths:
                    Debug.Log(Copy.ParPathStarting, this);
                    ParPathReport report = ParPathReplay.Run(new ResourcesLevelTexts());
                    if (report.AllPassed)
                    {
                        Debug.Log(Copy.ParPathLine(report), this);
                    }
                    else
                    {
                        Debug.LogError(Copy.ParPathLine(report), this);
                    }

                    break;
                case DevRun.FailTimings:
                    _ = FailTimingRun.Run(SaveFolderForTests ?? Application.persistentDataPath);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(run), "The game has no development run of this kind.");
            }
        }

        /// <summary>
        /// When the Game object is activated, UIDocument, which runs first, has made a new root element; this puts the
        /// screens into it at once, so no frame shows the new root empty.
        /// </summary>
        private void OnEnable()
        {
            if (_screens is not null)
            {
                _screens.KeepInDocument();
            }
        }

        private void Update()
        {
            if (_screens is not null)
            {
                _screens.FollowTheLanguage();
                _screens.KeepInDocument();
                _screens.KeepUpWithTheDisplay();
                _screens.KeepAwakeWhileALevelIsOpen();
                _screens.FollowBack();
            }

            _playData?.EachFrame();
            _analyst?.EachFrame();
            _screens?.EachFrame();
            _speaker?.EachFrame(Time.deltaTime);
        }

        /// <summary>No level shows while this component is disabled, so the screen may sleep as the device's settings say.</summary>
        private void OnDisable()
        {
            if (_screens is not null)
            {
                _screens.LetSleep();
            }
        }

        /// <summary>
        /// The app went to the background or came back (P12 item 8): the play data's clock stops or runs again, its
        /// game-session counts follow, and going to the background sends its pending batches, the moment Android may stop
        /// the app. Going there, the Daily Lot's first try in play is kept as it stands; coming back, a record that waits
        /// is sent and the Daily Lot's pages turn over to a new day that began meanwhile. The music stops, and comes back.
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _navigator?.GoesToTheBackground();
            }
            else
            {
                _navigator?.ComesToTheFront();
            }

            _playData?.Paused(paused);
            _speaker?.Paused(paused);
        }

        /// <summary>
        /// The game lost or gained the focus, as under the notification shade: the play data's clock and the music stop or go
        /// on. It gains it after the phone's settings too, whether they covered the game or stood beside it, so that is when
        /// the screens take the phone's motion again.
        /// </summary>
        private void OnApplicationFocus(bool focused)
        {
            if (focused)
            {
                _screens?.FollowThePhone();
            }

            _playData?.Focused(focused);
            _speaker?.Focused(focused);
        }

        /// <summary>Unity has written this to its log. An exception stands there when nothing caught it, and the play data hears of that.</summary>
        private void HearAThrow(string logged, string stackTrace, LogType type)
        {
            if (type == LogType.Exception)
            {
                _playData?.Erred(logged, stackTrace);
            }
        }

        /// <summary>
        /// The game ends with this object: the device's cultures go back, so a culture picked with the culture button does
        /// not outlive the game, as it would in the editor after Play mode.
        /// </summary>
        private void OnDestroy()
        {
            Application.logMessageReceived -= HearAThrow;
            if (_screens is not null)
            {
                _screens.End();
            }
        }

        /// <summary>
        /// The screens, which this object keeps in its UIDocument, and the state of the device that follows them.
        /// <list type="bullet">
        /// <item><description>The screens live in a ScreenHost of their own, not in the document: UIDocument makes a new root
        /// element each time it is enabled, so the host is put back into the document's current root whenever it is not
        /// there, and the same screens, with the same navigator and session, come back after the document is disabled and
        /// enabled again.</description></item>
        /// <item><description>The panel's units and the safe-area padding: whenever the screen's size or safe area in pixels
        /// differs from the last seen (<see cref="DisplayFacts"/>), the panel gets the units for its new window
        /// (<see cref="PanelScale"/>), the host the padding for its safe area in them (SafeInsets), and the host writes its
        /// development line again.</description></item>
        /// <item><description>The sleep timeout: NeverSleep while a level or the Daily Lot is in play, and the device's own
        /// setting on any other screen, set whenever it should change.</description></item>
        /// <item><description>The stall clock's hooks: the play screen's touches and the Rules view's cover of a level in
        /// play reach the session in play and the play data's clock (<see cref="StallHooks"/>).</description></item>
        /// <item><description>The play data's screens: the consent screen until the player answers, and Test data, which
        /// give the play data the player's answers (<see cref="PlayDataView"/>).</description></item>
        /// <item><description>The debug overlay of a development build (P12 item 10): each frame the host takes in the
        /// reading of the fail on screen once it is done (<see cref="DevFailReader"/>).</description></item>
        /// <item><description>Android's Back: the screens step back (<see cref="ScreenHost.Back"/>), or the game goes to
        /// the background.</description></item>
        /// <item><description>The phone's motion: the screens reduce theirs where Android's animations are removed, until the
        /// player chooses otherwise in the game (<see cref="PhoneMotion"/>).</description></item>
        /// <item><description>The language: once the player has chosen another, the screens are made anew in it, as they print
        /// most of their words once (<see cref="ScreenHost.LanguageChanged"/>).</description></item>
        /// </list>
        /// </summary>
        private sealed class DocumentScreens
        {
            private readonly UIDocument _document;

            /// <summary>The document's panel: a copy of the project's own, which in the editor would keep the units it is given.</summary>
            private readonly PanelSettings _panel;
            private readonly Navigator _navigator;

            /// <summary>Makes the screens, in the language the copy speaks at that moment.</summary>
            private readonly Func<ScreenHost> _newHost;
            private ScreenHost _host;

            /// <summary>What the screens sound through; None where they are silent.</summary>
            private Option<ISpeaker> _speaker;

            /// <summary>Whether the player has chosen another language than the screens are printed in.</summary>
            private bool _isInAnotherLanguage;

            /// <summary>The display as these screens last saw it; None until they first see it.</summary>
            private Option<DisplayFacts> _display;

            /// <summary>The sleep timeout set last; None when it has not been set since this was made or since LetSleep.</summary>
            private Option<int> _sleepTimeout;

            public DocumentScreens(
                UIDocument document, Navigator navigator, BuildKind build, PlayDataKeeper playData, Option<TestStore> testStore, Option<TestAds> testAds)
            {
                _document = document;
                _panel = UnityEngine.Object.Instantiate(document.panelSettings);
                PanelFit.To(_panel, DisplayFacts.Now().Scale);
                document.panelSettings = _panel;
                _navigator = navigator;
                var phone = new PhoneSharing(new CardPrinter(document));
                _newHost = () =>
                {
                    ScreenHost host = build == BuildKind.Development
                        ? new ScreenHost(navigator, build, Option.Some<IPlayDataChoice>(playData), phone, testStore)
                        : new ScreenHost(navigator, build, TesterIdentity.Hidden, phone, testStore);
                    if (testAds.TryGet(out TestAds? ads))
                    {
                        host.ShowAdsOf(ads);
                    }

                    StallHooks.Connect(host, playData.Clock);
                    host.LanguageChanged += () => _isInAnotherLanguage = true;

                    return host;
                };
                _host = _newHost();
                FollowThePhone();
            }

            public void SoundThrough(ISpeaker speaker)
            {
                _speaker = Option.Some(speaker);
                _host.SoundThrough(speaker);
            }

            /// <summary>Has the screens take the motion the phone is set to now.</summary>
            public void FollowThePhone() => _host.FollowThePhone(PhoneMotion.Now());

            /// <summary>Puts back the device's cultures, which a development build's culture button may have changed, and lets go of the panel.</summary>
            public void End()
            {
                _host.RestoreCultures();
                UnityEngine.Object.Destroy(_panel);
            }

            /// <summary>
            /// Once the player has chosen another language, makes the screens anew, with the page open on which they chose it. It
            /// is done as a frame begins and not at the press, after which the old screens' plate still has its own work to do.
            /// </summary>
            public void FollowTheLanguage()
            {
                if (!_isInAnotherLanguage)
                {
                    return;
                }

                _isInAnotherLanguage = false;
                _host.RestoreCultures();
                _host.RemoveFromHierarchy();
                _host = _newHost();
                _display = Option.None<DisplayFacts>();
                FollowThePhone();
                if (_speaker.TryGet(out ISpeaker? speaker))
                {
                    _host.SoundThrough(speaker);
                }

                _host.ShowLanguages();
            }

            /// <summary>Puts the screens into the document's current root, unless they are there already; a disabled document has no root.</summary>
            public void KeepInDocument()
            {
                VisualElement? root = _document.rootVisualElement;
                if (root is not null && _host.parent != root)
                {
                    root.Add(_host);
                }
            }

            /// <summary>
            /// Once the display's size or safe area has changed, as by a fold, a split or a turn, gives the panel the units of its
            /// new window and the screens their padding there, and has the development line told.
            /// </summary>
            public void KeepUpWithTheDisplay()
            {
                DisplayFacts display = DisplayFacts.Now();
                if (_display.TryGet(out DisplayFacts seen) && seen.Matches(display))
                {
                    return;
                }

                _display = Option.Some(display);
                PanelFit.To(_panel, display.Scale);
                _host.Pad(display.Insets);
                _host.RefreshDevLine();
            }

            public void KeepAwakeWhileALevelIsOpen()
            {
                int wanted = _navigator.Screen.SessionInPlay.HasValue ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
                if (!_sleepTimeout.TryGet(out int current) || current != wanted)
                {
                    Screen.sleepTimeout = wanted;
                    _sleepTimeout = Option.Some(wanted);
                }
            }

            public void LetSleep()
            {
                Screen.sleepTimeout = SleepTimeout.SystemSetting;
                _sleepTimeout = Option.None<int>();
            }

            /// <summary>Takes in, in a development build, the debug overlay's reading of the fail on screen once it is done.</summary>
            public void EachFrame() => _host.EachFrame();

            /// <summary>
            /// Android's Back, the system's back gesture or key, which reaches the game as the Escape key of the Input
            /// System's keyboard: the screens step back (<see cref="ScreenHost.Back"/>), and when they have nothing to step
            /// back from, the game goes to the background, as Android's own Back does at an app's first screen since Android
            /// 12. The manifest keeps the back key coming to the game: Unity's predictive back support is off, so it sets
            /// enableOnBackInvokedCallback to false, which Android 16 heeds for an app that targets it.
            /// </summary>
            public void FollowBack()
            {
                if (Keyboard.current is not { } keyboard || !keyboard.escapeKey.wasPressedThisFrame || _host.Back())
                {
                    return;
                }

                ToTheBackground();
            }

            /// <summary>
            /// Moves the game's task behind the others, as Android does for Back at an app's first screen; the activity's
            /// object is Unity's, which keeps it, so it is not disposed here. The editor has no task to move.
            /// </summary>
            private static void ToTheBackground()
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                UnityEngine.Android.AndroidApplication.currentActivity.Call<bool>("moveTaskToBack", true);
#endif
            }
        }
    }
}

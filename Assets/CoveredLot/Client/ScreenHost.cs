using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Shop;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Sounds;
using CoveredLot.Core.Stats;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using Motion = CoveredLot.Core.Settings.Motion;

namespace CoveredLot.Client
{
    /// <summary>
    /// The root of the screens in the user's design (Covered Lot v2). It holds one view of each screen and shows the one
    /// the navigator's screen names, changing screens as the prototype does: the new screen fades in over 260 ms and
    /// grows or shrinks into place over 420 ms while the old one fades out the other way (the code screen, then home or
    /// the list, then the Daily Lot's page, the duels' and the shop, then play and the pages behind those, then the
    /// rules), taking no more touches from the moment it starts to leave; with reduced motion the two only fade. Rules
    /// shows the rules over the screens, and Back brings the navigator's screen back as it was; while a level is in play
    /// the host tells both, as it tells the coming and going of the cards over the lot (<see cref="PlayCovered"/>). With
    /// the play data (P12 item 8), the consent screen covers the home screen and the level list until the player answers.
    /// The settings (P12 item 11), which the home bar's and the level list's plates open, cover them until Back, and the
    /// host applies the player's settings when it is made and after each change (<see cref="ApplySettings"/>); with the
    /// play data, Test data, which the settings' plate opens (Q170), covers the settings until its Back
    /// (<see cref="PlayDataView"/>). It reads the design's colours from the sheet once (the ink) and hands them to
    /// every drawn element, runs the motion clocks from the panel's scheduler each frame, keeps every screen's column
    /// inside the display's safe area while their backgrounds stay full-bleed, and in a development build shows the
    /// development line at the foot, with the debug overlay above it while a level is in play (P12 item 10), but for
    /// the captures run's screens (<see cref="ForCaptures"/>).
    /// </summary>
    public sealed class ScreenHost : VisualElement, IHearsPresses
    {
        private const float FadeMs = 260f;
        private const float GrowMs = 420f;

        private readonly Navigator _navigator;
        private readonly BuildKind _build;
        private readonly Ink _ink = new();
        private readonly MotionClock _sceneClock = new();
        private readonly MotionClock _uiClock = new();
        private readonly MotionClock _homeClock = new();
        private readonly MotionClock _attractClock = new();
        private readonly MotionClock _screenClock = new();
        private readonly GameSounds _sounds = new();
        private readonly PlayView _play;
        private readonly LevelListView _list;
        private readonly ProblemView _problems;
        private readonly FirstLaunchView _firstLaunch;
        private readonly HomeView _home;
        private readonly DailyView _daily;
        private readonly LeagueView _league;
        private readonly LeagueIntroView _leagueIntro;
        private readonly LeagueClosedView _leagueClosed;
        private readonly DuelsView _duels;
        private readonly FriendDuelView _friendDuel;
        private readonly CodeToSendView _codeToSend;
        private readonly TypingCodeView _typingCode;
        private readonly DuelEndedView _duelEnded;
        private readonly RatingBoardView _ratingBoard;
        private readonly ReplayView _replay;
        private readonly ShopView _shop;
        private readonly SkinView _skin;
        private readonly GroundView _ground;
        private readonly PrizeView _prize;

        /// <summary>The pages printed on paper, which are all shaped and padded alike.</summary>
        private readonly PaperPage[] _papers;
        private readonly RulesView _rules;
        private readonly SettingsView _settings;
        private readonly StatsView _stats;
        private readonly CreditsView _credits;
        private readonly LanguagesView _languages;

        /// <summary>The play data's consent, which the consent screen and Test data ask and show; None without play data.</summary>
        private readonly Option<IPlayDataChoice> _choice;

        /// <summary>The play data's screens; None without play data.</summary>
        private readonly Option<PlayDataView> _dataView;
        private readonly VisualElement[] _views;

        /// <summary>The foot of a development build's screens: the debug overlay's lines, then the development line.</summary>
        private readonly VisualElement _devBlock = Classed.Element(StyleNames.DevBlock, PickingMode.Ignore);

        /// <summary>Holds the debug overlay's lines (P12 item 10), above the development line.</summary>
        private readonly VisualElement _devOverlay = new() { pickingMode = PickingMode.Ignore };
        private readonly List<Label> _devOverlayLines = new();
        private readonly Label _devLine = Classed.Label(StyleNames.DevLine, PickingMode.Ignore);

        /// <summary>
        /// The debug overlay's reading of the fail on screen, which the overlay's lines are written with; None, and no
        /// overlay, in a release build and on the captures run's screens.
        /// </summary>
        private readonly Option<DevFailReader> _failReader;

        /// <summary>The slips over every screen, which stand for the phone's store and for the ads until the game has them; none in a release build.</summary>
        private readonly List<SlipView> _slipsOver = new();

        /// <summary>
        /// Stands over the view that is leaving while it fades out, under the view coming in, and takes the touches that
        /// would reach the leaving one through an empty spot of the new screen: the prototype takes pointer events from
        /// every screen but the current one. Hidden once the change has played out.
        /// </summary>
        private readonly VisualElement _curtain = Classed.Curtain();

        private readonly Option<DevCultureSwitch> _cultures;
        private bool _rulesShown;

        /// <summary>Whether a card of the play screen covers the level in play, as the rules do (<see cref="PlayView.LotCovered"/>).</summary>
        private bool _cardOverTheLot;

        /// <summary>Whether Test data is open, from its plate until Back.</summary>
        private bool _testDataShown;

        /// <summary>Whether the settings are open, from a Settings plate until Back.</summary>
        private bool _settingsShown;

        /// <summary>Whether the player's stats are open over the settings, from their plate there until Back.</summary>
        private bool _statsShown;

        /// <summary>Whether the credits are open over the settings, from their plate there until Back.</summary>
        private bool _creditsShown;

        /// <summary>Whether the languages are open over the settings, from their plate there until Back.</summary>
        private bool _languagesShown;
        private bool _inkMissingLogged;
        private VisualElement? _shown;
        private long _lastTick = -1;

        /// <summary>The window's shape at the host's last layout, which the home and play screens are laid out for (Q174); None before it.</summary>
        private Option<WindowShape> _shape;

        /// <summary>The screens without play data: no consent screen and no Test data, as the tests have them.</summary>
        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="build">The kind of build: only a development build shows the development line, the culture button and the problems' lines.</param>
        public ScreenHost(Navigator navigator, BuildKind build)
            : this(navigator, build, Option.None<IPlayDataChoice>())
        {
        }

        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="build">The kind of build: only a development build shows the development line, the culture button and the problems' lines.</param>
        /// <param name="playData">The play data's consent, which the consent screen and Test data ask and show; None shows neither.</param>
        public ScreenHost(Navigator navigator, BuildKind build, Option<IPlayDataChoice> playData)
            : this(navigator, build, playData, new GameOnlySharing())
        {
        }

        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="build">The kind of build: only a development build shows the development line, the culture button and the problems' lines.</param>
        /// <param name="playData">The play data's consent, which the consent screen and Test data ask and show; None shows neither.</param>
        /// <param name="phone">What the player copies, pastes and shares passes through it.</param>
        public ScreenHost(Navigator navigator, BuildKind build, Option<IPlayDataChoice> playData, IPhoneSharing phone)
            : this(navigator, build, playData, phone, Option.None<TestStore>())
        {
        }

        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="build">The kind of build: only a development build shows the development line, the culture button and the problems' lines.</param>
        /// <param name="playData">The play data's consent, which the consent screen and Test data ask and show; None shows neither.</param>
        /// <param name="phone">What the player copies, pastes and shares passes through it.</param>
        /// <param name="testStore">The store the shop sells through in a development build, whose window the screens show; None for any other.</param>
        public ScreenHost(Navigator navigator, BuildKind build, Option<IPlayDataChoice> playData, IPhoneSharing phone, Option<TestStore> testStore)
            : this(navigator, build, playData, phone, testStore, DevOverlay.Shown)
        {
        }

        /// <summary>
        /// The screens of a release build (Q200) and of the trial's (U32): no consent screen and no Test data, as these send no
        /// play data; no tester's tag; and at the settings' foot the privacy policy's plate, once the policy has an address.
        /// </summary>
        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="build">The kind of build: only a development build shows the development line, the culture button and the problems' lines.</param>
        /// <param name="identity">Whether the settings show the tester's tag.</param>
        /// <param name="phone">What the player copies, pastes and shares passes through it.</param>
        /// <param name="testStore">The store the trial's shop sells through, whose window the screens show; None in a release build.</param>
        public ScreenHost(Navigator navigator, BuildKind build, TesterIdentity identity, IPhoneSharing phone, Option<TestStore> testStore)
            : this(
                navigator,
                build,
                Option.None<IPlayDataChoice>(),
                phone,
                testStore,
                DevOverlay.Shown,
                identity,
                Copy.NoticeLink,
                UnityEngine.Application.OpenURL)
        {
        }

        /// <summary>A release build's screens, with the privacy notice's address and what opens it given, as the tests and the captures run give them.</summary>
        internal ScreenHost(Navigator navigator, BuildKind build, TesterIdentity identity, Option<string> privacyNotice, Action<string> open)
            : this(
                navigator,
                build,
                Option.None<IPlayDataChoice>(),
                new GameOnlySharing(),
                Option.None<TestStore>(),
                DevOverlay.Shown,
                identity,
                privacyNotice,
                open)
        {
        }

        private ScreenHost(Navigator navigator, BuildKind build, Option<IPlayDataChoice> playData, IPhoneSharing phone, Option<TestStore> testStore, DevOverlay overlay)
            : this(navigator, build, playData, phone, testStore, overlay, TesterIdentity.Shown, Copy.NoticeLink, UnityEngine.Application.OpenURL)
        {
        }

        private ScreenHost(
            Navigator navigator,
            BuildKind build,
            Option<IPlayDataChoice> playData,
            IPhoneSharing phone,
            Option<TestStore> testStore,
            DevOverlay overlay,
            TesterIdentity identity,
            Option<string> privacyNotice,
            Action<string> open)
        {
            _navigator = navigator;
            _build = build;
            _choice = playData;
            _cultures = build == BuildKind.Development ? Option.Some(new DevCultureSwitch()) : Option.None<DevCultureSwitch>();
            _failReader = build == BuildKind.Development && overlay == DevOverlay.Shown
                ? Option.Some(new DevFailReader(navigator, RefreshDevLine))
                : Option.None<DevFailReader>();
            Option<Action> showTestData = playData.HasValue ? Option.Some<Action>(ShowTestData) : Option.None<Action>();
            _play = new PlayView(navigator, _ink, _sceneClock, _uiClock, Repaint, ShowRules, RefreshDevLine, _sounds);
            _play.LotCovered += FollowTheCards;
            _list = new LevelListView(navigator, _ink, Repaint, ShowRules, NextCulture, build, ShowSettings);
            _problems = new ProblemView(_ink, build);
            _firstLaunch = new FirstLaunchView(navigator, _ink, Repaint);
            _home = new HomeView(navigator, _ink, _homeClock, _attractClock, Repaint, ShowRules, ShowSettings);
            _daily = new DailyView(navigator, _ink, Repaint, phone);
            _league = new LeagueView(navigator, _ink, Repaint);
            _leagueIntro = new LeagueIntroView(navigator, _ink, Repaint);
            _leagueClosed = new LeagueClosedView(navigator, _ink, Repaint);
            _duels = new DuelsView(navigator, _ink, Repaint);
            _friendDuel = new FriendDuelView(navigator, _ink, Repaint);
            _codeToSend = new CodeToSendView(navigator, _ink, Repaint, phone);
            _typingCode = new TypingCodeView(navigator, _ink, Repaint, phone);
            _duelEnded = new DuelEndedView(navigator, _ink, Repaint);
            _ratingBoard = new RatingBoardView(navigator, _ink, Repaint);
            _replay = new ReplayView(navigator, _ink, Repaint, _sounds);
            _shop = new ShopView(navigator, _ink, Repaint);
            _skin = new SkinView(navigator, _ink, Repaint);
            _ground = new GroundView(navigator, _ink, Repaint);
            _prize = new PrizeView(navigator, _ink, Repaint);
            _stats = new StatsView(_ink, HideStats);
            _credits = new CreditsView(_ink, HideCredits);
            _languages = new LanguagesView(_ink, Speak, HideLanguages);
            _papers = new PaperPage[]
            {
                _daily, _league, _leagueIntro, _leagueClosed, _duels, _friendDuel, _codeToSend, _typingCode, _duelEnded, _ratingBoard,
                _replay, _shop, _skin, _ground, _prize, _stats, _credits, _languages,
            };
            _rules = new RulesView(_ink, HideRules);
            var ways = new SettingsWays(
                stats: ShowStats,
                languages: ShowLanguages,
                help: ShowRules,
                credits: ShowCredits,
                adOptions: navigator.ShowTheAdOptions,
                testData: showTestData,
                privacyPolicy: privacyNotice.TryGet(out string? address) ? Option.Some<Action>(() => open(address)) : Option.None<Action>());
            _settings = new SettingsView(navigator, _ink, HideSettings, ApplySettings, ways, identity, UnityEngine.Application.version);
            _dataView = playData.TryGet(out IPlayDataChoice? choice)
                ? Option.Some(new PlayDataView(navigator, _ink, choice, HideTestData, Repaint))
                : Option.None<PlayDataView>();
            var views = new List<VisualElement> { _firstLaunch, _home, _list, _problems };
            views.AddRange(_papers);
            views.AddRange(new VisualElement[] { _play, _rules, _settings });
            if (_dataView.TryGet(out PlayDataView? dataView))
            {
                views.Add(dataView);
            }

            _views = views.ToArray();
            AddToClassList(StyleNames.Screen);
            EnableInClassList(StyleNames.Translated, Copy.Language != Language.English);
            pickingMode = PickingMode.Ignore;
            foreach (VisualElement view in _views)
            {
                view.style.display = DisplayStyle.None;
                Add(view);
            }

            Add(_curtain);
            _devBlock.style.display = IsDevelopmentBuild ? DisplayStyle.Flex : DisplayStyle.None;
            _devBlock.Add(_devOverlay);
            _devBlock.Add(_devLine);
            Add(_devBlock);
            if (testStore.TryGet(out TestStore? store))
            {
                LayOver(new TestStoreSlip(store, _ink).View);
            }

            RegisterCallback<CustomStyleResolvedEvent>(ReadInk);
            AddToClassList(StyleNames.Of(ScreenLayout.Column));
            RegisterCallback<GeometryChangedEvent>(_ => FollowTheWindow());
            schedule.Execute(Tick).Every(0);
            ApplySettings();
            _navigator.ScreenUpdated = Repaint;
            Repaint();
        }

        /// <summary>The play view, which shows the level in play.</summary>
        public PlayView Play => _play;

        /// <summary>The first launch's view, which takes the tester code.</summary>
        public FirstLaunchView FirstLaunch => _firstLaunch;

        /// <summary>The game's screen flow, which the development builds' captures run drives.</summary>
        internal Navigator Navigator => _navigator;

        /// <summary>The home screen, a tester's or the owner's (Q179).</summary>
        public HomeView Home => _home;

        /// <summary>The Daily Lot's page (Q199).</summary>
        public DailyView Daily => _daily;

        /// <summary>The league's page (Q199).</summary>
        public LeagueView League => _league;

        /// <summary>How the league works, told once (Q190).</summary>
        public LeagueIntroView LeagueIntro => _leagueIntro;

        /// <summary>What a closed league period came to (Q188).</summary>
        public LeagueClosedView LeagueClosed => _leagueClosed;

        /// <summary>The duels' page (Q199).</summary>
        public DuelsView Duels => _duels;

        /// <summary>The page a friend duel starts from (Q196).</summary>
        public FriendDuelView FriendDuel => _friendDuel;

        /// <summary>The page with a friend duel's code to send (Q196).</summary>
        public CodeToSendView CodeToSend => _codeToSend;

        /// <summary>The page where a friend's code is typed (Q196).</summary>
        public TypingCodeView TypingCode => _typingCode;

        /// <summary>A duel's own page, once the player's try in it has ended (Q168).</summary>
        public DuelEndedView DuelEnded => _duelEnded;

        /// <summary>The rating board's page (Q194).</summary>
        public RatingBoardView RatingBoard => _ratingBoard;

        /// <summary>The page on which a try of a duel is watched (Q199).</summary>
        public ReplayView Replay => _replay;

        /// <summary>The shop (Q107, Q199).</summary>
        public ShopView Shop => _shop;

        /// <summary>The page of one of the shop's skins (Q199).</summary>
        public SkinView Skin => _skin;

        /// <summary>The page of one of the Daily Lot's grounds in the shop (Q222).</summary>
        public GroundView Ground => _ground;

        /// <summary>The card of a ground that the Daily Lot has just given the player (Q222).</summary>
        public PrizeView Prize => _prize;

        /// <summary>The play data's screens, the consent screen and Test data; None without play data.</summary>
        public Option<PlayDataView> DataView => _dataView;

        /// <summary>The settings (P12 item 11), which the home bar's and the level list's plates open.</summary>
        public SettingsView SettingsView => _settings;

        /// <summary>The page of the player's stats (Q101), which a plate in the settings opens.</summary>
        public StatsView Stats => _stats;

        /// <summary>The credits (Q234), which a plate at the settings' foot opens.</summary>
        public CreditsView Credits => _credits;

        /// <summary>The languages the game speaks (Q117), over the settings.</summary>
        public LanguagesView Languages => _languages;

        /// <summary>The level's motion clock, whose speed and reduce motion the player's settings set.</summary>
        internal MotionClock SceneClock => _sceneClock;

        /// <summary>The home screen's demo's motion clock, whose speed and reduce motion the player's settings set.</summary>
        internal MotionClock AttractClock => _attractClock;

        /// <summary>The colours of the drawn shapes, once read from the sheet.</summary>
        public Ink Ink => _ink;

        /// <summary>Whether every motion of every screen has played out.</summary>
        public bool IsIdle => _sceneClock.IsIdle && _uiClock.IsIdle && _screenClock.IsIdle;

        /// <summary>
        /// The Rules view or a card of the play screen's own (<see cref="PlayView.LotCovered"/>) covered a level in play
        /// (true), or the last of them went (false): told only while a level or a try is in play, so the rules opened
        /// from the list or home tell nothing. The stall clock's hooks hold the play clock while the board is covered
        /// (FrontPlayClock.BoardCovered) and take the cover's coming and going as touches of the screen
        /// (GameSession.Touched; <see cref="StallHooks"/>).
        /// </summary>
        public event Action<bool>? PlayCovered;

        /// <summary>
        /// Is raised once the player has chosen another language, which the copy speaks by then. These screens have printed most
        /// of their words in the one before: whoever keeps them makes new ones, and opens the page there again (<see cref="ShowLanguages"/>).
        /// </summary>
        public event Action? LanguageChanged;

        private bool IsDevelopmentBuild => _build == BuildKind.Development;

        /// <summary>
        /// A development build's screens for the design's captures run (<see cref="CaptureRun"/>): no play data, and no
        /// debug overlay, which a player never sees, so the captures show the design's screens, the development line at
        /// the foot.
        /// </summary>
        internal static ScreenHost ForCaptures(Navigator navigator) => ForCaptures(navigator, new GameOnlySharing(), Option.None<TestStore>());

        /// <param name="phone">What is copied, pasted and shared, which stays in the game.</param>
        /// <param name="testStore">The store the shop sells through, whose slip the screens show; None for any other.</param>
        internal static ScreenHost ForCaptures(Navigator navigator, GameOnlySharing phone, Option<TestStore> testStore) =>
            new(navigator, BuildKind.Development, Option.None<IPlayDataChoice>(), phone, testStore, DevOverlay.Hidden);

        /// <summary>From now on the screens sound, and the music plays, through this speaker (P15 item 3); until then they are silent.</summary>
        internal void SoundThrough(ISpeaker speaker) => _sounds.GiveSpeaker(speaker);

        /// <summary>From now on the screens show the test ads (P15 item 5), as they show the test store.</summary>
        internal void ShowAdsOf(TestAds ads) => LayOver(new TestAdSlip(ads, _ink, _screenClock).View);

        void IHearsPresses.Pressed() => _sounds.Pressed();

        /// <summary>
        /// Shows the rules while they are open, then the play data's view while it covers the screen (<see cref="DataOver"/>),
        /// then the player's stats, the credits or the languages while they are open over the settings, then the settings while
        /// they are open, and otherwise the view for the navigator's screen now, repainted.
        /// </summary>
        public void Repaint()
        {
            LayTheGround();
            Option<PlayDataView> data = DataOver();
            VisualElement next = _rulesShown ? _rules
                : data.TryGet(out PlayDataView? over) ? over
                : _statsShown ? _stats
                : _creditsShown ? _credits
                : _languagesShown ? _languages
                : _settingsShown ? _settings
                : ViewOf(_navigator.Screen);
            bool screenShown = !_rulesShown && !data.HasValue && !_settingsShown;
            if (next == _settings)
            {
                _settings.Show();
            }

            switch (_navigator.Screen)
            {
                case AppScreen.Playing playing when screenShown:
                    _play.Show(playing.Session);
                    break;
                case AppScreen.LevelList list when screenShown:
                    _list.Show(list);
                    break;
                case AppScreen.Problems problems when screenShown:
                    _problems.Show(problems);
                    break;
                case AppScreen.FirstLaunch firstLaunch when screenShown:
                    _firstLaunch.Show(firstLaunch);
                    break;
                case AppScreen.Home home when screenShown:
                    _home.Show(home);
                    break;
                case AppScreen.Daily daily when screenShown:
                    _daily.Show(daily);
                    break;
                case AppScreen.League league when screenShown:
                    _league.Show(league);
                    break;
                case AppScreen.LeagueIntro when screenShown:
                    _leagueIntro.Show();
                    break;
                case AppScreen.LeagueClosed closed when screenShown:
                    _leagueClosed.Show(closed);
                    break;
                case AppScreen.Duels duels when screenShown:
                    _duels.Show(duels);
                    break;
                case AppScreen.FriendDuel friend when screenShown:
                    _friendDuel.Show(friend);
                    break;
                case AppScreen.CodeToSend code when screenShown:
                    _codeToSend.Show(code);
                    break;
                case AppScreen.TypingCode typing when screenShown:
                    _typingCode.Show(typing);
                    break;
                case AppScreen.DuelEnded ended when screenShown:
                    _duelEnded.Show(ended);
                    break;
                case AppScreen.RatingBoard board when screenShown:
                    _ratingBoard.Show(board);
                    break;
                case AppScreen.Replay replay when screenShown:
                    _replay.Show(replay);
                    break;
                case AppScreen.Shop shop when screenShown:
                    _shop.Show(shop);
                    break;
                case AppScreen.SkinInShop skin when screenShown:
                    _skin.Show(skin);
                    break;
                case AppScreen.GroundInShop ground when screenShown:
                    _ground.Show(ground);
                    break;
                case AppScreen.DailyPrize prize when screenShown:
                    _prize.Show(prize);
                    break;
                case AppScreen.PlayingDaily playing when screenShown:
                    _play.Show(playing.Play.Session);
                    break;
                case AppScreen.PlayingDuel playing when screenShown:
                    _play.Show(playing.Game.Session);
                    break;
            }

            if (next == _home)
            {
                _shop.OpenAtTheTop();
            }
            else
            {
                _home.Leave();
            }

            if (next != _league)
            {
                _league.Leave();
            }

            if (next != _duels)
            {
                _duels.Leave();
            }

            if (next != _friendDuel)
            {
                _friendDuel.Leave();
            }

            if (next != _codeToSend)
            {
                _codeToSend.Leave();
            }

            if (next != _typingCode)
            {
                _typingCode.Leave();
            }

            if (next != _duelEnded)
            {
                _duelEnded.Leave();
            }

            if (next != _ratingBoard)
            {
                _ratingBoard.Leave();
            }

            if (next != _replay)
            {
                _replay.Leave();
            }

            if (next != _shop)
            {
                _shop.Leave();
            }

            if (next != _skin)
            {
                _skin.Leave();
            }

            if (next != _ground)
            {
                _ground.Leave();
            }

            Change(next);
            _sounds.Follow(_navigator.Screen, _navigator.Settings);
            RefreshDevLine();
        }

        /// <summary>Lays the ground of the skin the player's lots have (Q107), and has all that is drawn on the last one drawn again.</summary>
        private void LayTheGround()
        {
            if (_ink.Laid != _navigator.SkinInUse)
            {
                _ink.Lay(_navigator.SkinInUse);
                DrawAnew();
            }
        }

        private void DrawAnew() => this.Query<VisualElement>().ForEach(element => element.MarkDirtyRepaint());

        /// <summary>
        /// Follows the window's shape (Q174): laid out at a size whose form or orientation differs from the last, the host
        /// puts the layout's class on the screens, so the sheet lays the home and play screens out for it (design A's column
        /// on a phone or a tall window, design B on a square or a wide one), and tells both screens, which pad and arrange
        /// themselves for it, and the settings, whose plates keep clear of a fold. A fold, a split or a turn resizes the
        /// panel and the host with it, as the captures run's and the tests' panels do; until the first layout the screens
        /// stand in the column.
        /// </summary>
        private void FollowTheWindow()
        {
            int width = Whole.Units(layout.width);
            int height = Whole.Units(layout.height);
            if (width == 0 || height == 0)
            {
                return;
            }

            WindowShape shape = WindowShape.Of(new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height)));
            if (_shape.TryGet(out WindowShape was) && was.Matches(shape))
            {
                return;
            }

            _shape = Option.Some(shape);
            string shown = StyleNames.Of(shape.Layout);
            foreach (string name in StyleNames.Layouts)
            {
                EnableInClassList(name, name == shown);
            }

            _play.Shape(shape);
            _home.Shape(shape);
            _settings.Shape(shape);
            foreach (PaperPage page in _papers)
            {
                page.Shape(shape);
            }

            foreach (SlipView slip in _slipsOver)
            {
                slip.Shape(shape);
            }
        }

        /// <summary>
        /// Pads every screen's column so that nothing reaches outside the display's safe area, the backgrounds staying
        /// full-bleed: the home and play screens as their layout asks (<see cref="ColumnPadding"/>), the others as before.
        /// </summary>
        public void Pad(SafeInsets insets)
        {
            _play.Pad(insets);
            _list.Pad(insets);
            _problems.Pad(insets);
            _firstLaunch.Pad(insets);
            _home.Pad(insets);
            foreach (PaperPage page in _papers)
            {
                page.Pad(insets);
            }

            _rules.Pad(insets);
            _settings.Pad(insets);
            if (_dataView.TryGet(out PlayDataView? dataView))
            {
                dataView.Pad(insets);
            }
        }

        /// <summary>
        /// Writes the development line from what holds now: the screen, the lot's geometry while a level is in play, the
        /// culture's name, and the display; and above it, while the level in play is on show, the debug overlay's lines
        /// (P12 item 10): the level's grade, PeakPar and slack, then the reading of the fail on screen once it is done, none
        /// on the captures run's screens. The rules over the level take those lines away until Back: at 360 units they
        /// covered the rules' last card (Q156's phone check). A release build has neither, so this writes nothing.
        /// </summary>
        public void RefreshDevLine()
        {
            if (!IsDevelopmentBuild)
            {
                return;
            }

            Option<LotGeometry> lot = _navigator.Screen.SessionInPlay.HasValue ? _play.Scene.Geometry : Option.None<LotGeometry>();
            DisplayFacts display = DisplayFacts.Now();
            _devLine.text = Copy.DevLine(new DevFacts(_navigator.Screen, lot, DevCultureSwitch.CurrentName(), display.Size, display.SafeArea));
            ReadOnlyArray<string> overlay = _shown == _play && _navigator.Screen is AppScreen.Playing playing
                && _failReader.TryGet(out DevFailReader? reader)
                ? Copy.DevOverlay(playing.Session.Entry, reader.Reading)
                : ReadOnlyArray.Empty<string>();
            Classed.Resize(_devOverlayLines, _devOverlay, overlay.Count, () => Classed.Label(StyleNames.DevOverlayLine, PickingMode.Ignore));
            for (int index = 0; index < overlay.Count; index++)
            {
                _devOverlayLines[index].text = overlay[index];
            }
        }

        /// <summary>
        /// What the game calls each frame, as it calls the fail analyst: the play screen, while it is the one that shows, looks
        /// whether it is time to teach Insight (<see cref="PlayView.EachFrame"/>); and a development build takes in the debug
        /// overlay's reading of the fail on screen once it is done (P12 item 10, <see cref="DevFailReader"/>).
        /// </summary>
        public void EachFrame()
        {
            if (_shown == _play)
            {
                _play.EachFrame();
            }
            else if (_shown == _home && _navigator.AdFormComesNow)
            {
                _navigator.ShowTheAdForm();
            }

            if (_failReader.TryGet(out DevFailReader? reader))
            {
                reader.EachFrame();
            }
        }

        /// <summary>Puts back the cultures the device had when the views were made; a release build never changed them.</summary>
        public void RestoreCultures()
        {
            if (_cultures.TryGet(out DevCultureSwitch? cultures))
            {
                cultures.Restore();
                _list.ShowCulture(cultures.Current);
            }
        }

        /// <summary>
        /// Android's Back, the system's back gesture or key (<see cref="GameRoot"/>): the screen steps back as its own plates
        /// would, and the result tells whether it did. What the test store asks is answered with no, and the test ad is
        /// closed; the rules close, then Test data; the consent screen, which waits for the player's answer, takes nothing;
        /// the stats, the credits and the languages close, then what the settings have over them, then the settings; over a level
        /// or a try the play view steps back (<see cref="PlayView.Back"/>), and a page printed on paper itself
        /// (<see cref="PaperPage.Back"/>); the card of the lives over the home goes (<see cref="HomeView.Back"/>); and the
        /// owner's level list goes home. The home screen itself, the code screen and the problem screen have nothing behind them,
        /// so they take nothing, and the game goes to the background as Android's own Back does at an app's first screen.
        /// </summary>
        internal bool Back()
        {
            foreach (SlipView slip in _slipsOver)
            {
                if (slip.Back())
                {
                    return true;
                }
            }

            if (_rulesShown)
            {
                HideRules();
                return true;
            }

            if (_testDataShown)
            {
                HideTestData();
                return true;
            }

            if (ConsentAsks)
            {
                return false;
            }

            if (_statsShown)
            {
                HideStats();
                return true;
            }

            if (_creditsShown)
            {
                HideCredits();
                return true;
            }

            if (_languagesShown)
            {
                HideLanguages();
                return true;
            }

            if (_settingsShown)
            {
                if (!_settings.Back())
                {
                    HideSettings();
                }

                return true;
            }

            switch (ViewOf(_navigator.Screen))
            {
                case PlayView play:
                    play.Back();
                    return true;
                case PaperPage page:
                    page.Back();
                    return true;
                case HomeView home when home.Back():
                    return true;
            }

            if (_navigator.CanShowHome)
            {
                _navigator.ShowHome();
                Repaint();
                return true;
            }

            return false;
        }

        /// <summary>Shows the rules, as Rules does: the development builds' captures run opens them.</summary>
        internal void ScriptShowRules() => ShowRules();

        /// <summary>Hides the rules, as Back does: the development builds' captures run closes them.</summary>
        internal void ScriptHideRules() => HideRules();

        /// <summary>
        /// Takes the settings as the player's, as a press on the settings screen does: the save keeps them, and the play
        /// screen and both clocks take them at once. The development builds' bot run begins each leg in its control mode so.
        /// </summary>
        internal void ScriptChangeSettings(PlaySettings settings)
        {
            _navigator.ChangeSettings(settings);
            ApplySettings();
        }

        /// <summary>
        /// Takes the motion the phone is set to, which counts until the player chooses one (<see cref="PlaySettings.Motion"/>):
        /// the motions follow it at once, and so does the settings' switch, should it show.
        /// </summary>
        internal void FollowThePhone(Motion motion)
        {
            if (motion == _navigator.Settings.PhoneMotion)
            {
                return;
            }

            _navigator.PhoneIsSetTo(motion);
            ApplySettings();
            Repaint();
        }

        /// <summary>Steps every motion on by this many milliseconds at once, as frames would: the tests' way to let the screens settle.</summary>
        internal void Advance(float milliseconds)
        {
            _sceneClock.Advance(milliseconds);
            _uiClock.Advance(milliseconds);
            _homeClock.Advance(milliseconds);
            _attractClock.Advance(milliseconds);
            _replay.Advance(milliseconds);
            _screenClock.Advance(milliseconds);
        }

        /// <summary>
        /// The play data's view when it covers the navigator's screen, made ready: Test data while it is open, and the consent
        /// screen while the player has not answered and the save names who plays, on the home screen or the level list
        /// (consent.md's P12-1); None under the rules, otherwise, and without play data.
        /// </summary>
        private Option<PlayDataView> DataOver()
        {
            if (_rulesShown || !_dataView.TryGet(out PlayDataView? view) || !_choice.TryGet(out IPlayDataChoice? choice))
            {
                return Option.None<PlayDataView>();
            }

            if (_testDataShown)
            {
                view.ShowTestData();
                return Option.Some(view);
            }

            if (ConsentAsks)
            {
                view.ShowConsent();
                return Option.Some(view);
            }

            return Option.None<PlayDataView>();
        }

        /// <summary>
        /// Whether the consent screen waits for the player's answer: the game keeps play data, the player has not answered,
        /// and the home screen or the level list is on screen (consent.md's P12-1).
        /// </summary>
        private bool ConsentAsks =>
            _dataView.HasValue && _choice.TryGet(out IPlayDataChoice? choice) && !choice.Consent.HasValue
            && _navigator.Screen is AppScreen.Home or AppScreen.LevelList;

        private void ShowTestData()
        {
            _testDataShown = true;
            Repaint();
        }

        private void HideTestData()
        {
            _testDataShown = false;
            Repaint();
        }

        private void ShowSettings()
        {
            _settingsShown = true;
            Repaint();
        }

        private void HideSettings()
        {
            _settingsShown = false;
            Repaint();
        }

        /// <summary>Opens the player's stats, counted now, over the settings; without any the settings have no plate for them.</summary>
        private void ShowStats()
        {
            if (_navigator.Stats.TryGet(out PlayerStats? stats))
            {
                _stats.Show(stats);
                _statsShown = true;
                Repaint();
            }
        }

        private void HideStats()
        {
            _statsShown = false;
            Repaint();
        }

        private void ShowCredits()
        {
            _creditsShown = true;
            Repaint();
        }

        private void HideCredits()
        {
            _creditsShown = false;
            Repaint();
        }

        /// <summary>Opens the languages over the settings; while the game speaks one alone the settings have no plate for them, and this does nothing.</summary>
        internal void ShowLanguages()
        {
            if (_navigator.Languages.TryGet(out LanguagesPicture? languages))
            {
                _languages.Show(languages);
                _settingsShown = true;
                _languagesShown = true;
                Repaint();
            }
        }

        private void HideLanguages()
        {
            _languagesShown = false;
            Repaint();
        }

        private void Speak(Language language)
        {
            _navigator.Speak(language);
            ShowLanguages();
            LanguageChanged?.Invoke();
        }

        /// <summary>
        /// Applies the settings the navigator keeps (P12 item 11), as the prototype's settings reach its play and home stages:
        /// the play screen sends a piece out as they say, and the rules tell it so (Q211); the level's clock and the home
        /// screen's demo's run at their speed and reduce motion as they say, a clock taking the speed as a share of the
        /// design's (Core holds no floating point, so the settings keep it in percent); and the effects and the music go on
        /// or off as they say. The screens' changes, the play screen's cards and toasts and the home screen's own two motions
        /// keep the design's timing at any speed; with reduced motion the first only fade, and the home's two stand still.
        /// </summary>
        private void ApplySettings()
        {
            PlaySettings settings = _navigator.Settings;
            _play.SlideBy = settings.SlideBy;
            _rules.Follow(settings);
            _sceneClock.Follow(settings);
            _attractClock.Follow(settings);
            _uiClock.FollowTheMotion(settings);
            _homeClock.FollowTheMotion(settings);
            _screenClock.FollowTheMotion(settings);
            _sounds.Follow(_navigator.Screen, settings);
        }

        private VisualElement ViewOf(AppScreen screen) => screen switch
        {
            AppScreen.Playing => _play,
            AppScreen.LevelList => _list,
            AppScreen.Problems => _problems,
            AppScreen.FirstLaunch => _firstLaunch,
            AppScreen.Home => _home,
            AppScreen.Daily => _daily,
            AppScreen.League => _league,
            AppScreen.LeagueIntro => _leagueIntro,
            AppScreen.LeagueClosed => _leagueClosed,
            AppScreen.Duels => _duels,
            AppScreen.FriendDuel => _friendDuel,
            AppScreen.CodeToSend => _codeToSend,
            AppScreen.TypingCode => _typingCode,
            AppScreen.DuelEnded => _duelEnded,
            AppScreen.RatingBoard => _ratingBoard,
            AppScreen.Replay => _replay,
            AppScreen.Shop => _shop,
            AppScreen.SkinInShop => _skin,
            AppScreen.GroundInShop => _ground,
            AppScreen.DailyPrize => _prize,
            AppScreen.PlayingDaily or AppScreen.PlayingDuel => _play,
            _ => throw new InvalidOperationException("The screen host has no view for this kind of app screen."),
        };

        /// <summary>The prototype's order of the screens: one later in it grows in from smaller, one earlier from larger.</summary>
        private int OrderOf(VisualElement view) =>
            view == _firstLaunch ? 0
            : view == _home || view == _list || view == _problems ? 1
            : view == _daily || view == _duels || view == _shop ? 2
            : view == _play || view == _league || view == _leagueIntro || view == _leagueClosed || view == _skin || view == _ground || view == _prize ? 3
            : view == _friendDuel || view == _codeToSend || view == _typingCode || view == _duelEnded || view == _ratingBoard ? 3
            : view == _stats || view == _credits || view == _languages || view == _rules ? 5
            : 4;

        private void Change(VisualElement next)
        {
            VisualElement? before = _shown;
            if (before == next)
            {
                next.style.display = DisplayStyle.Flex;
                return;
            }

            _shown = next;
            _screenClock.StopAll();
            foreach (VisualElement view in _views)
            {
                if (view != next && view != before)
                {
                    view.style.display = DisplayStyle.None;
                }
            }

            next.style.display = DisplayStyle.Flex;
            if (before is null)
            {
                next.BringToFront();
                BringWhatLiesOverToFront();
                Settle(next);
                return;
            }

            _curtain.style.display = DisplayStyle.Flex;
            _curtain.BringToFront();
            next.BringToFront();
            BringWhatLiesOverToFront();

            float into = OrderOf(next) > OrderOf(before) ? 1.06f : 0.94f;
            float outOf = OrderOf(next) > OrderOf(before) ? 0.94f : 1.06f;
            VisualElement old = before;
            _screenClock.Start(Fade(next, old, into, outOf));
        }

        /// <summary>The development line, the test store's slip and the test ad's lie over every screen.</summary>
        private void BringWhatLiesOverToFront()
        {
            _devBlock.BringToFront();
            foreach (SlipView slip in _slipsOver)
            {
                slip.BringToFront();
            }
        }

        private void LayOver(SlipView slip)
        {
            _slipsOver.Add(slip);
            Add(slip);
            if (_shape.TryGet(out WindowShape shape))
            {
                slip.Shape(shape);
            }
        }

        /// <summary>The new screen fades in as it grows or shrinks into place and the old one goes out the other way; with reduced motion they only fade.</summary>
        private IEnumerator<Cue> Fade(VisualElement next, VisualElement old, float into, float outOf)
        {
            Cue fade = _screenClock.Run(FadeMs, (t, _) => { next.style.opacity = t; old.style.opacity = 1f - t; }, Curve.Linear);
            yield return _screenClock.Reduced
                ? fade
                : _screenClock.Run(
                    GrowMs,
                    (t, _) =>
                    {
                        next.style.scale = new Scale(Vector2.one * (into + ((1f - into) * t)));
                        old.style.scale = new Scale(Vector2.one * (1f + ((outOf - 1f) * t)));
                    },
                    Curve.Standard);
            old.style.display = DisplayStyle.None;
            _curtain.style.display = DisplayStyle.None;
            Settle(old);
            Settle(next);
        }

        /// <summary>
        /// Puts a view at rest, whole and at its own size. Its scale goes back to the sheet's, which sets none, rather
        /// than being written as 1: the panel takes a scale written within 1e-5 of the one it has as the same, so the
        /// scale a grow's last frame leaves at a phone's frame rate, a few millionths from 1, would stay in the view's
        /// style, though the panel draws a scale that near 1 as none.
        /// </summary>
        private static void Settle(VisualElement view)
        {
            view.style.opacity = 1f;
            view.style.scale = StyleKeyword.Null;
        }

        private void Tick(TimerState state)
        {
            long now = state.now;
            float milliseconds = _lastTick < 0 ? 0f : now - _lastTick;
            _lastTick = now;
            if (milliseconds > 0f)
            {
                Advance(Mathf.Min(milliseconds, 100f));
            }
        }

        /// <summary>
        /// Reads the ink from the screens' root once its style is computed. A sheet that lacks one of the ink's colours leaves
        /// every drawn shape blank, so the names it lacks are logged as an error, once.
        /// </summary>
        private void ReadInk(CustomStyleResolvedEvent resolved)
        {
            if (_ink.IsResolved)
            {
                return;
            }

            IReadOnlyList<string> missing = _ink.Resolve(resolved.customStyle);
            if (missing.Count > 0)
            {
                if (!_inkMissingLogged)
                {
                    _inkMissingLogged = true;
                    Debug.LogError("The screens draw no shapes: the style sheet gives the screens' root no " + string.Join(", ", missing) + ".");
                }

                return;
            }

            _play.InkResolved();
            _list.InkResolved();
            _problems.InkResolved();
            _firstLaunch.InkResolved();
            _home.InkResolved();
            foreach (PaperPage page in _papers)
            {
                page.InkResolved();
            }

            _rules.InkResolved();
            _settings.InkResolved();
            if (_dataView.TryGet(out PlayDataView? dataView))
            {
                dataView.InkResolved();
            }

            DrawAnew();
        }

        private void ShowRules() => LayTheRulesOver(true);

        private void HideRules() => LayTheRulesOver(false);

        private void LayTheRulesOver(bool shown)
        {
            _rulesShown = shown;
            _play.RulesLieOver = shown;
            Repaint();
            TellPlayCovered();
        }

        private void FollowTheCards(bool cover)
        {
            _cardOverTheLot = cover;
            TellPlayCovered();
        }

        /// <summary>Tells whether the rules or a card of the play screen's own cover the lot in play, while one is in play.</summary>
        private void TellPlayCovered()
        {
            if (_navigator.Screen.SessionInPlay.HasValue)
            {
                PlayCovered?.Invoke(_rulesShown || _cardOverTheLot);
            }
        }

        /// <summary>Sets the next culture of the cycle, names it on the culture button and on the development line.</summary>
        private void NextCulture()
        {
            if (_cultures.TryGet(out DevCultureSwitch? cultures))
            {
                cultures.Next();
                _list.ShowCulture(cultures.Current);
                RefreshDevLine();
            }
        }

        /// <summary>Whether a development build's screens show the debug overlay: the captures run's do not.</summary>
        private enum DevOverlay
        {
            Shown,
            Hidden,
        }
    }
}

using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The game's screen flow (design section 7; P12).
    /// <list type="bullet">
    /// <item><description>Launch: the game's navigator starts from the install's save: with one, on the catalogue of the
    /// form its player plays; without one, on the first launch's code screen, where <see cref="EnterCode"/> takes the typed
    /// code, keeps the new save and opens the code's form (a tester's code picks it; the owner's code opens form A). A save
    /// of a pack the game no longer ships starts its player again from Level 1 of the shipped one, and is kept so at once.
    /// A catalogue that did not load shows the problem screen, which no action leaves.</description></item>
    /// <item><description>A tester plays the form's levels in order (Q88): the home screen shows the next level, Play opens
    /// it, and winning it opens the one after: the save keeps the new next level at once, and the win card's Next level
    /// plays it. A tester has no level list and no Play again: Retry and Restart start the level in play again until it is
    /// won, and leaving a level goes home.</description></item>
    /// <item><description>The owner, and a navigator made over a catalogue, play freely: the level list, Open, Next, Again
    /// (the win card's Play again, the fail card's Retry and the top bar's Restart) and BackToList; the owner also switches
    /// between the forms, and the save keeps a form only once its catalogue has loaded.</description></item>
    /// </list>
    /// Every level it opens, the same one again included, gets a new session: a fresh attempt with nothing seen but the
    /// level's Insight cover, if it has used its Insight (once per level, Q28, carried over to every new session, Q42;
    /// only a player who does not play in order has Insight in the greybox, Q93), so every other cover comes back, the
    /// pencil marks are gone, the peak starts at no bays and the last tap at None. Leaving a level discards its attempt.
    /// An action that does not apply to the screen shown, or to the player, changes nothing.
    /// </summary>
    public sealed class Navigator
    {
        /// <summary>How the game's navigator keeps the save and loads a form's catalogue; None for one made over a catalogue.</summary>
        private readonly Option<Install> _install;

        /// <summary>The level list of the catalogue open; None before a form's catalogue is open, and for one that did not load.</summary>
        private Option<AppScreen.LevelList> _list;

        /// <summary>Who plays; None for a navigator made over a catalogue, and on the code screen.</summary>
        private Option<TestPlayer> _player;

        /// <summary>The next level a tester plays, from the save; the owner's is kept but not used.</summary>
        private LevelNumber _next = new(1);

        /// <summary>
        /// The cover each level's Insight showed, by the level's index in the list of the catalogue open: once per level
        /// (Q28), and carried over to the level's every new session (Q42). At most one for each entry; a new catalogue
        /// starts with none.
        /// </summary>
        private readonly Dictionary<int, PieceId> _insights = new Dictionary<int, PieceId>();

        /// <summary>The play clock every session's record takes its times from (P12 item 8).</summary>
        private readonly IPlayClock _clock;

        /// <summary>What the navigator tells about each attempt it starts and how each ends (P12 item 8).</summary>
        private readonly IAttemptLog _attempts;

        /// <summary>The game's navigator on a stopped play clock, telling no log: its sessions' records keep no time.</summary>
        public Navigator(ITestSaves saves, Func<TestForm, CatalogueResult> catalogueOf, OwnerCode owner)
            : this(saves, catalogueOf, owner, StoppedClock.Instance, NoAttemptLog.Instance)
        {
        }

        /// <summary>
        /// The game's navigator: from the install's save, or on the first launch's code screen without one. Its sessions'
        /// records take their times from <paramref name="clock"/>, and it tells <paramref name="attempts"/> each attempt it
        /// starts and how each ends.
        /// </summary>
        public Navigator(ITestSaves saves, Func<TestForm, CatalogueResult> catalogueOf, OwnerCode owner, IPlayClock clock, IAttemptLog attempts)
        {
            _clock = clock;
            _attempts = attempts;
            _install = Option.Some(new Install(saves, catalogueOf, owner));
            if (saves.Read().TryGet(out TestSave? kept))
            {
                TestSave save = kept.CountsTheShippedPack ? kept : StartedOver(kept.Player, saves);
                Screen = Begin(save.Player, save.Next, catalogueOf(save.Player.Form));
            }
            else
            {
                Screen = new AppScreen.FirstLaunch(afterAWrongCode: false);
            }
        }

        /// <summary>A navigator over a catalogue already loaded, played freely, with no save, no code screen, a stopped play clock and no log.</summary>
        public Navigator(CatalogueResult catalogue)
        {
            _clock = StoppedClock.Instance;
            _attempts = NoAttemptLog.Instance;
            _install = Option.None<Install>();
            Screen = Opened(catalogue);
        }

        /// <summary>The screen shown now.</summary>
        public AppScreen Screen { get; private set; }

        /// <summary>Who plays: None for a navigator made over a catalogue, and on the code screen.</summary>
        public Option<TestPlayer> Player => _player;

        /// <summary>Whether the levels are played in order: a tester's, who has a home screen and no list or Play again.</summary>
        public bool PlaysInOrder => _player.TryGet(out TestPlayer? player) && player is TestPlayer.Tester;

        /// <summary>
        /// Whether Next would play an entry: a level is in play and another entry follows it; for a tester, only once the
        /// level in play is won. The win card offers Next level only then.
        /// </summary>
        public bool HasNext => Screen is AppScreen.Playing playing && IsEntry(playing.Index + 1) && (!PlaysInOrder || IsWon(playing));

        /// <summary>
        /// Whether Again would play the level in play once more: a level is in play and, for a tester, it is not won yet.
        /// The win card's Play again and the top bar's Restart show only then.
        /// </summary>
        public bool CanPlayAgain => Screen is AppScreen.Playing playing && !(PlaysInOrder && IsWon(playing));

        /// <summary>
        /// Whether the player has Insight at all (P12 item 4): in the greybox only a player who does not play in order, the
        /// owner, as the debug grant, and a navigator made over a catalogue; testers get none (Q93).
        /// </summary>
        public bool HasInsight => !PlaysInOrder;

        /// <summary>
        /// Whether the level in play can still use its Insight: the player has Insight (<see cref="HasInsight"/>); once per
        /// level (Q28); and only while the level is in play with a vehicle shown covered.
        /// </summary>
        public bool CanUseInsight =>
            Screen is AppScreen.Playing playing
            && HasInsight
            && !_insights.ContainsKey(playing.Index)
            && playing.Session.Outcome is Outcome.InPlay
            && AnyShownCovered(playing.Session);

        /// <summary>
        /// Uses the level's Insight on the vehicle when <see cref="CanUseInsight"/> and the engine shows its colour; the
        /// level then keeps that cover for its every new session. Otherwise nothing changes. Returns whether the colour was
        /// shown.
        /// </summary>
        public bool UseInsight(PieceId piece)
        {
            if (!CanUseInsight || !(Screen is AppScreen.Playing playing) || !playing.Session.UseInsight(piece))
            {
                return false;
            }

            _insights[playing.Index] = piece;
            return true;
        }

        /// <summary>The open catalogue's entries: the Example, then Level 1 to N; none before one is open, and for one that did not load.</summary>
        private ReadOnlyArray<CatalogueEntry> Entries =>
            _list.TryGet(out AppScreen.LevelList? list) ? list.Entries : ReadOnlyArray.Empty<CatalogueEntry>();

        /// <summary>
        /// On the code screen, reads the typed code: a tester's code or the owner's code is kept as the install's new save,
        /// with Level 1 next, and opens the form's catalogue; anything else shows the code screen again, saying the code was
        /// not one. On any other screen it changes nothing.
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

            TestSave save = TestSave.Start(who);
            install.Saves.Write(save);
            Screen = Begin(save.Player, save.Next, install.CatalogueOf(save.Player.Form));
        }

        /// <summary>On a tester's home screen, plays the next level with a new session; once every level is done, or elsewhere, it changes nothing.</summary>
        public void Play()
        {
            if (Screen is AppScreen.Home home && home.Next.TryGet(out LevelNumber next))
            {
                Show(PlayingAt(next.Value), EndedBy.Quit);
            }
        }

        /// <summary>
        /// Plays the entry at this index of the level list, from any screen of a catalogue that loaded, with a new session.
        /// An index outside the list changes nothing, and so does any index on the problem or code screen, or a tester's.
        /// </summary>
        public void Open(int index)
        {
            if (!PlaysInOrder && IsEntry(index))
            {
                Show(PlayingAt(index), EndedBy.Quit);
            }
        }

        /// <summary>
        /// Plays the entry after the one in play, with a new session, and returns its screen. None, with nothing changed,
        /// after the last entry and when no level is in play; for a tester, also before the level in play is won.
        /// </summary>
        public Option<AppScreen.Playing> Next()
        {
            if (HasNext && Screen is AppScreen.Playing playing)
            {
                AppScreen.Playing next = PlayingAt(playing.Index + 1);
                Show(next, EndedBy.Quit);
                return Option.Some(next);
            }

            return Option.None<AppScreen.Playing>();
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
        /// Leaves the level: a tester's home screen, with the next level as the save keeps it, or the level list. On the
        /// problem or code screen it changes nothing: neither has a place to go back to.
        /// </summary>
        public void BackToList()
        {
            if (Screen is AppScreen.Problems || Screen is AppScreen.FirstLaunch || !_list.TryGet(out AppScreen.LevelList? list))
            {
                return;
            }

            Show(PlaysInOrder ? HomeScreen() : list, EndedBy.Quit);
        }

        /// <summary>
        /// The owner's switch between the forms: the other form's level list shows, and the save keeps that form. When the
        /// other form's catalogue does not load, the problem screen shows and the save keeps the form before, so the next
        /// launch opens the form that loaded. For a tester, or a navigator made over a catalogue, it changes nothing.
        /// </summary>
        public void SwitchForm()
        {
            if (!_player.TryGet(out TestPlayer? player) || !(player is TestPlayer.Owner owner) || !_install.TryGet(out Install? install))
            {
                return;
            }

            var other = new TestPlayer.Owner(owner.Form == TestForm.A ? TestForm.B : TestForm.A);
            CatalogueResult catalogue = install.CatalogueOf(other.Form);
            if (catalogue is CatalogueResult.Ready)
            {
                install.Saves.Write(TestSave.Of(other, _next));
            }

            Show(Begin(other, _next, catalogue), EndedBy.Quit);
        }

        /// <summary>The first screen of the player's form: a tester's home screen, or the level list; the problem screen when the catalogue did not load.</summary>
        private AppScreen Begin(TestPlayer player, LevelNumber next, CatalogueResult catalogue)
        {
            _player = Option.Some(player);
            _next = next;
            AppScreen opened = Opened(catalogue);
            return opened is AppScreen.LevelList && PlaysInOrder ? HomeScreen() : opened;
        }

        /// <summary>The player's save from Level 1 of the shipped pack, kept at once in place of a save of another pack.</summary>
        private static TestSave StartedOver(TestPlayer player, ITestSaves saves)
        {
            TestSave save = TestSave.Start(player);
            saves.Write(save);
            return save;
        }

        /// <summary>
        /// The catalogue's first screen: its level list, or the problem screen when it did not load, which has no list. The
        /// levels' Insight covers go: they are kept by index, and a new catalogue's indices name other levels (the owner's
        /// form switch), so its levels start with their Insight unused.
        /// </summary>
        private AppScreen Opened(CatalogueResult catalogue)
        {
            _insights.Clear();
            AppScreen screen = catalogue switch
            {
                CatalogueResult.Ready ready => new AppScreen.LevelList(ready.Entries),
                CatalogueResult.Broken broken => new AppScreen.Problems(broken.Problems),
                _ => throw new ArgumentOutOfRangeException(nameof(catalogue), "The navigator has no first screen for this kind of catalogue result."),
            };
            _list = screen is AppScreen.LevelList list ? Option.Some(list) : Option.None<AppScreen.LevelList>();
            return screen;
        }

        /// <summary>A tester's home screen: the next level, or None once it is past the last, and Level 1 for its attract lot.</summary>
        private AppScreen.Home HomeScreen()
        {
            int levels = Entries.Count - 1;
            Option<LevelNumber> next = _next.Value <= levels ? Option.Some(_next) : Option.None<LevelNumber>();
            Option<CatalogueEntry> attract = levels >= 1 ? Option.Some(Entries[1]) : Option.None<CatalogueEntry>();
            return new AppScreen.Home(next, levels, attract);
        }

        /// <summary>
        /// A tester's win of the level at this index: when it is the next level, the next level is the one after, and the
        /// save keeps it at once.
        /// </summary>
        private void Won(int index)
        {
            if (!PlaysInOrder || index != _next.Value || !_player.TryGet(out TestPlayer? player) || !_install.TryGet(out Install? install))
            {
                return;
            }

            _next = new LevelNumber(index + 1);
            install.Saves.Write(TestSave.Of(player, _next));
        }

        /// <summary>
        /// The session's attempt at this index ended at a tap: a win moves a tester's next level on, and the log hears how it
        /// ended, while the session is the one on screen; a session the screen has left is no longer the log's.
        /// </summary>
        private void Ended(int index, GameSession? session, Outcome outcome)
        {
            if (outcome is Outcome.Won)
            {
                Won(index);
            }

            if (Screen is AppScreen.Playing playing && ReferenceEquals(playing.Session, session))
            {
                _attempts.Ended(playing.Session, EndedByOf(outcome));
            }
        }

        /// <summary>
        /// Shows <paramref name="next"/>, then tells the log: the attempt of the level left ends as <paramref name="leftAs"/>
        /// when it is still in play, and the attempt of a level shown starts. The screen changes first, so the navigator is
        /// never caught between two screens.
        /// </summary>
        private void Show(AppScreen next, EndedBy leftAs)
        {
            AppScreen before = Screen;
            Screen = next;
            if (before is AppScreen.Playing left && left.Session.Outcome is Outcome.InPlay)
            {
                _attempts.Ended(left.Session, leftAs);
            }

            if (next is AppScreen.Playing playing)
            {
                _attempts.Started(playing.Session);
            }
        }

        /// <summary>How an attempt that ended at a tap ended, in the schema's terms: a win, or a fail by its kind.</summary>
        private static EndedBy EndedByOf(Outcome outcome) => outcome switch
        {
            Outcome.Won => EndedBy.Won,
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
            var session = new GameSession(Entries[index], _clock, ended: outcome => Ended(index, made, outcome));
            made = session;
            if (_insights.TryGetValue(index, out PieceId cover))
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

        /// <summary>What the game's navigator was made with: where the save is kept, how a form's catalogue loads, and the owner's code.</summary>
        private sealed class Install
        {
            public Install(ITestSaves saves, Func<TestForm, CatalogueResult> catalogueOf, OwnerCode owner)
            {
                Saves = saves;
                CatalogueOf = catalogueOf;
                Owner = owner;
            }

            public ITestSaves Saves { get; }

            public Func<TestForm, CatalogueResult> CatalogueOf { get; }

            public OwnerCode Owner { get; }
        }
    }
}

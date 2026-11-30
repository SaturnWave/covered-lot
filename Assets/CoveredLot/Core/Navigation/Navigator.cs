using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The game's screen flow (design section 7; P12). The game's navigator starts from the install's save: with one, on
    /// the catalogue of the form its player plays; without one, on the first launch's code screen, where
    /// <see cref="EnterCode"/> takes the typed code, keeps the new save and opens the code's form (a tester's code picks
    /// it; the owner's code opens form A). A catalogue that loaded shows the level list, and one that did not the problem
    /// screen, which no action leaves. Open plays an entry of the list, Next the entry after the one in play, Again the one
    /// in play once more (the win card's Play again, the fail card's Retry and the top bar's Restart), and BackToList
    /// returns to the list. Every level it opens, the same one again included, gets a new session: a fresh attempt with
    /// nothing seen, so every cover comes back, the peak starts at no bays and the last tap at None. Leaving a level
    /// discards its attempt. An action that does not apply to the screen shown changes nothing.
    /// </summary>
    public sealed class Navigator
    {
        /// <summary>How the game's navigator keeps the save and loads a form's catalogue; None for one made over a catalogue.</summary>
        private readonly Option<Install> _install;

        /// <summary>The level list; None before a form's catalogue is open, and for a catalogue that did not load, which has none.</summary>
        private Option<AppScreen.LevelList> _list;

        /// <summary>The game's navigator: from the install's save, or on the first launch's code screen without one.</summary>
        public Navigator(ITestSaves saves, Func<TestForm, CatalogueResult> catalogueOf, OwnerCode owner)
        {
            _install = Option.Some(new Install(saves, catalogueOf, owner));
            if (saves.Read().TryGet(out TestSave? save))
            {
                Screen = Opened(catalogueOf(save.Player.Form));
            }
            else
            {
                Screen = new AppScreen.FirstLaunch(afterAWrongCode: false);
            }
        }

        /// <summary>A navigator over a catalogue already loaded, played freely, with no save and no code screen.</summary>
        public Navigator(CatalogueResult catalogue)
        {
            _install = Option.None<Install>();
            Screen = Opened(catalogue);
        }

        /// <summary>The screen shown now.</summary>
        public AppScreen Screen { get; private set; }

        /// <summary>Whether Next would play an entry: a level is in play and another entry follows it. The win card offers Next level only then.</summary>
        public bool HasNext => Screen is AppScreen.Playing playing && IsEntry(playing.Index + 1);

        /// <summary>The catalogue's entries; none for a catalogue that did not load or before one is open.</summary>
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

            install.Saves.Write(TestSave.Start(who));
            Screen = Opened(install.CatalogueOf(who.Form));
        }

        /// <summary>
        /// Plays the entry at this index of the level list, from any screen of a catalogue that loaded, with a new session.
        /// An index outside the list changes nothing, and so does any index on the problem or code screen.
        /// </summary>
        public void Open(int index)
        {
            if (IsEntry(index))
            {
                Screen = PlayingAt(index);
            }
        }

        /// <summary>
        /// Plays the entry after the one in play, with a new session, and returns its screen. None, with nothing changed,
        /// after the last entry and when no level is in play.
        /// </summary>
        public Option<AppScreen.Playing> Next()
        {
            if (Screen is AppScreen.Playing playing && IsEntry(playing.Index + 1))
            {
                AppScreen.Playing next = PlayingAt(playing.Index + 1);
                Screen = next;
                return Option.Some(next);
            }

            return Option.None<AppScreen.Playing>();
        }

        /// <summary>Plays the entry in play once more, with a new session. Off a level it changes nothing.</summary>
        public void Again()
        {
            if (Screen is AppScreen.Playing playing)
            {
                Screen = PlayingAt(playing.Index);
            }
        }

        /// <summary>Shows the level list. On the problem or code screen it changes nothing: neither has a list to go back to.</summary>
        public void BackToList()
        {
            if (_list.TryGet(out AppScreen.LevelList? list))
            {
                Screen = list;
            }
        }

        /// <summary>The first screen of a form's catalogue: its level list, or the problem screen when it did not load.</summary>
        private AppScreen Opened(CatalogueResult catalogue)
        {
            AppScreen screen = catalogue switch
            {
                CatalogueResult.Ready ready => new AppScreen.LevelList(ready.Entries),
                CatalogueResult.Broken broken => new AppScreen.Problems(broken.Problems),
                _ => throw new ArgumentOutOfRangeException(nameof(catalogue), "The navigator has no first screen for this kind of catalogue result."),
            };
            _list = screen is AppScreen.LevelList list ? Option.Some(list) : Option.None<AppScreen.LevelList>();
            return screen;
        }

        private bool IsEntry(int index) => index >= 0 && index < Entries.Count;

        private AppScreen.Playing PlayingAt(int index) => new AppScreen.Playing(index, new GameSession(Entries[index]));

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

using System;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// A tester's home screen (P12): the game's title, the next level's line ("Level 12 of 91") and Play, which opens it,
    /// or once every level is done the line that the test is over, without Play; and the Rules button. Testers play the
    /// levels in order and have no level list.
    /// </summary>
    public sealed class HomeView : VisualElement
    {
        private readonly Navigator _navigator;
        private readonly Action _screenChanged;
        private readonly Label _line = Classed.Label(StyleNames.Message);
        private readonly Button _play;

        /// <param name="navigator">The game's screen flow, which Play drives.</param>
        /// <param name="screenChanged">What Play does after the navigator has opened the level: repaint the screens.</param>
        /// <param name="showRules">What the Rules button does: show the rules over the screens.</param>
        public HomeView(Navigator navigator, Action screenChanged, Action showRules)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.Home);
            Label title = Classed.Label(StyleNames.Title);
            title.text = Copy.GameTitle;
            Add(title);
            Add(_line);
            _play = Classed.Button(Copy.Play, Play);
            Add(_play);
            Add(Classed.Button(Copy.RulesButton, showRules));
        }

        /// <summary>Shows the next level's line and Play, or the line that the test is over without Play.</summary>
        public void Show(AppScreen.Home home)
        {
            if (home.Next.TryGet(out LevelNumber next))
            {
                _line.text = Copy.HomeLine(next, home.Levels);
                _play.style.display = DisplayStyle.Flex;
            }
            else
            {
                _line.text = Copy.TestDone;
                _play.style.display = DisplayStyle.None;
            }
        }

        private void Play()
        {
            _navigator.Play();
            _screenChanged();
        }
    }
}

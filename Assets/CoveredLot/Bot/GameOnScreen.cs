using System;
using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The game in the Main scene as the bot sees it: the screens GameRoot keeps in the Game object's UIDocument, the
    /// navigator behind them, the panel the finger aims at, and what the screens show, read from their elements as a
    /// player sees them, not from the screens' own state.
    /// </summary>
    internal sealed class GameOnScreen
    {
        private const string GameObjectName = "Game";

        /// <summary>The play screen's cards, the one on top first: the ad over the fail card; the survey and the leave card over the lot.</summary>
        private static readonly (string ClassName, ShownScreen Screen)[] Cards =
        {
            (StyleNames.AdCard, ShownScreen.AdCard),
            (StyleNames.SurveyCard, ShownScreen.SurveyCard),
            (StyleNames.LeaveCard, ShownScreen.LeaveCard),
            (StyleNames.FailCard, ShownScreen.FailCard),
            (StyleNames.WinCard, ShownScreen.WinCard),
        };

        private GameOnScreen(UIDocument document, ScreenHost host)
        {
            Document = document;
            Host = host;
        }

        /// <summary>The Game object's document, whose panel settings a picture of the screens points at a texture.</summary>
        public UIDocument Document { get; }

        public ScreenHost Host { get; }

        public Navigator Navigator => Host.Navigator;

        /// <summary>Whether every motion of the screens has played out.</summary>
        public bool IsIdle => Host.IsIdle;

        public IPanel Panel => Host.panel ?? throw new InvalidOperationException("The game's screens are in no panel.");

        /// <summary>The game of the loaded Main scene; None while no Game object holds the screens.</summary>
        public static Option<GameOnScreen> InScene()
        {
            GameObject game = GameObject.Find(GameObjectName);
            if (game == null || !game.TryGetComponent(out UIDocument document) || document.rootVisualElement is not { } root)
            {
                return Option.None<GameOnScreen>();
            }

            return root.Q<ScreenHost>() is { } host ? Option.Some(new GameOnScreen(document, host)) : Option.None<GameOnScreen>();
        }

        public ShownScreen Shown()
        {
            if (Host.Q<RulesView>() is { } rules && Elements.IsShown(rules))
            {
                return ShownScreen.Rules;
            }

            if (Host.DataView.TryGet(out PlayDataView? data) && Elements.IsShown(data))
            {
                return ShownScreen.PlayData;
            }

            return Navigator.Screen switch
            {
                AppScreen.FirstLaunch => ShownScreen.FirstLaunch,
                AppScreen.Home => ShownScreen.Home,
                AppScreen.LevelList => ShownScreen.LevelList,
                AppScreen.Problems => ShownScreen.Problems,
                AppScreen.Playing => CardOverTheLot(),
                _ => throw new InvalidOperationException("The navigator shows a screen the bot does not know."),
            };
        }

        /// <summary>The one shown, pressable plate whose words are the text; None when no plate or more than one reads it.</summary>
        public Option<PlateButton> PlateReading(string text)
        {
            var found = new List<PlateButton>();
            foreach (VisualElement element in Elements.ShownWithClass(Host, StyleNames.Pressable))
            {
                if (element is PlateButton plate && Elements.WordsOf(plate.Face) == text)
                {
                    found.Add(plate);
                }
            }

            return found.Count == 1 ? Option.Some(found[0]) : Option.None<PlateButton>();
        }

        /// <summary>The words of every shown, pressable plate, in the tree's order: what a report names when a plate is missing.</summary>
        public List<string> PlateWords()
        {
            var words = new List<string>();
            foreach (VisualElement element in Elements.ShownWithClass(Host, StyleNames.Pressable))
            {
                if (element is PlateButton plate)
                {
                    words.Add(Elements.WordsOf(plate.Face));
                }
            }

            return words;
        }

        private ShownScreen CardOverTheLot()
        {
            foreach ((string className, ShownScreen screen) in Cards)
            {
                if (Elements.ShownWithClass(Host.Play, className).Count > 0)
                {
                    return screen;
                }
            }

            return ShownScreen.InPlay;
        }
    }
}

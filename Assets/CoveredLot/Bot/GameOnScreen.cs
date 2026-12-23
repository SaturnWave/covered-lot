using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>The play screen's top bar holds four plates: Home, the level's plate, the rules' and Restart.</summary>
        private const int TopBarPlateCount = 4;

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

            if (Elements.IsShown(Host.SettingsView))
            {
                return ShownScreen.Settings;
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

        /// <summary>
        /// The plates of the play screen's top bar, as the design lays it: Home at its left, the level's plate, then the rules'
        /// plate and Restart at its right. None while the bar shows no such four.
        /// </summary>
        public Option<IReadOnlyList<PlateButton>> TopBarPlates()
        {
            if (!(Host.Play.Q(className: StyleNames.TopBar) is { } bar) || !Elements.IsShown(bar))
            {
                return Option.None<IReadOnlyList<PlateButton>>();
            }

            List<PlateButton> plates = bar.Query<PlateButton>().ToList();
            return plates.Count == TopBarPlateCount ? Option.Some<IReadOnlyList<PlateButton>>(plates) : Option.None<IReadOnlyList<PlateButton>>();
        }

        /// <summary>The texts of the shown labels with the USS class, in the tree's order.</summary>
        public List<string> TextsShown(string className)
        {
            var texts = new List<string>();
            foreach (VisualElement element in Elements.ShownWithClass(Host, className))
            {
                if (element is Label label)
                {
                    texts.Add(label.text);
                }
            }

            return texts;
        }

        /// <summary>The text of the one shown label with the USS class; None while none shows, or more than one.</summary>
        public Option<string> TextShown(string className)
        {
            List<string> texts = TextsShown(className);
            return texts.Count == 1 ? Option.Some(texts[0]) : Option.None<string>();
        }

        /// <summary>The words of the card while it shows over the lot; empty while it does not.</summary>
        public string WordsOfTheCard(ShownScreen card)
        {
            foreach ((string className, ShownScreen screen) in Cards)
            {
                if (screen == card)
                {
                    return string.Join(" ", Elements.ShownWithClass(Host.Play, className).Select(Elements.WordsOf));
                }
            }

            throw new ArgumentOutOfRangeException(nameof(card), card, "The play screen shows no such card.");
        }

        /// <summary>
        /// The shown plates of the fail card's rewind rows: for each row, in the card's order, the plates of its lengths, the
        /// first going one move back.
        /// </summary>
        public List<List<PlateButton>> RewindLengthPlates()
        {
            var rows = new List<List<PlateButton>>();
            foreach (VisualElement lengths in Elements.ShownWithClass(Host.Play, StyleNames.OfferLengths))
            {
                rows.Add(lengths.Query<PlateButton>().ToList());
            }

            return rows;
        }

        /// <summary>The words of the one shown element with the USS class, a paragraph's whole text; None while none shows, or more than one.</summary>
        public Option<string> WordsShown(string className)
        {
            List<VisualElement> shown = Elements.ShownWithClass(Host, className);
            return shown.Count == 1 ? Option.Some(Elements.WordsOf(shown[0])) : Option.None<string>();
        }

        /// <summary>The first launch's field for the tester's code while the code screen shows; None otherwise.</summary>
        public Option<TextField> CodeField() =>
            Host.Q<FirstLaunchView>() is { } view && Elements.IsShown(view) ? Option.Some(view.Code) : Option.None<TextField>();

        /// <summary>Home's rules plate, the one plate of its bar with the bar's class; None while home does not show it.</summary>
        public Option<PlateButton> HomesRulesPlate() => OnePlate(StyleNames.HomeBar);

        /// <summary>The owner's LEVELS at the left of the home's bar (Q179); None while the home does not show it.</summary>
        public Option<PlateButton> HomesLevelsPlate() => OnePlate(StyleNames.HomeLevels);

        /// <summary>The home's PLAY, which opens the next level; None while the home does not show it, as once every level is played.</summary>
        public Option<PlateButton> HomesPlay() => OnePlate(Host.Home, StyleNames.PlayButton);

        /// <summary>The level list's way back to the owner's home, left of its title (Q179); None while the list does not show it.</summary>
        public Option<PlateButton> ListsWayHome() => OnePlate(StyleNames.ListHome);

        /// <summary>The rules' Back, the plate of their bar; None while the rules do not show.</summary>
        public Option<PlateButton> RulesBack() =>
            Host.Q<RulesView>() is { } rules && Elements.IsShown(rules) && rules.Q(className: StyleNames.RulesBar)?.Q<PlateButton>() is { } back
                ? Option.Some(back)
                : Option.None<PlateButton>();

        /// <summary>The settings' Back, the plate of their bar; None while the settings do not show.</summary>
        public Option<PlateButton> SettingsBack() =>
            Elements.IsShown(Host.SettingsView) && Host.SettingsView.Q(className: StyleNames.RulesBar)?.Q<PlateButton>() is { } back
                ? Option.Some(back)
                : Option.None<PlateButton>();

        /// <summary>
        /// The plate of these words in the settings' row under this heading, as several rows say OFF and ON; None while no such
        /// row or plate shows.
        /// </summary>
        public Option<PlateButton> SettingsPlate(string heading, string words)
        {
            foreach (VisualElement head in Elements.ShownWithClass(Host.SettingsView, StyleNames.SettingHead))
            {
                if (Elements.WordsOf(head) != heading)
                {
                    continue;
                }

                VisualElement rows = head.hierarchy.parent;
                foreach (VisualElement element in Elements.ShownWithClass(rows[rows.IndexOf(head) + 1], StyleNames.Pressable))
                {
                    if (element is PlateButton plate && Elements.WordsOf(plate.Face) == words)
                    {
                        return Option.Some(plate);
                    }
                }
            }

            return Option.None<PlateButton>();
        }

        /// <summary>The words of the settings' picked choices, the plates whose tick shows, in the tree's order.</summary>
        public List<string> PickedSettings()
        {
            var picked = new List<string>();
            foreach (VisualElement element in Elements.ShownWithClass(Host.SettingsView, StyleNames.SettingChoice))
            {
                if (element is PlateButton plate && plate.Q<IconFigure>() is { } tick && Elements.IsShown(tick))
                {
                    picked.Add(Elements.WordsOf(plate.Face));
                }
            }

            return picked;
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

        /// <summary>The one shown plate of the class; None when none or more than one shows.</summary>
        private Option<PlateButton> OnePlate(string className) => OnePlate(Host, className);

        /// <summary>The one shown plate of the class under the element; None when none or more than one shows.</summary>
        private static Option<PlateButton> OnePlate(VisualElement within, string className)
        {
            List<PlateButton> plates = Elements.ShownWithClass(within, className).OfType<PlateButton>().ToList();
            return plates.Count == 1 ? Option.Some(plates[0]) : Option.None<PlateButton>();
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

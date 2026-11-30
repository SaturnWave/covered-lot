using System;
using CoveredLot.Core;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The first launch's screen (P12): the game's title, the prompt, a field for the tester code from the invitation,
    /// Start, and after a code that is not one, a line asking for it again. Start hands the typed text to the navigator,
    /// which reads it; the screen host then shows whatever screen the navigator shows.
    /// </summary>
    public sealed class FirstLaunchView : VisualElement
    {
        /// <summary>The most characters the field takes: the owner's 16, with room for spaces and dashes typed or pasted with it.</summary>
        private const int MostTypedCharacters = 24;

        private readonly Navigator _navigator;
        private readonly Action _screenChanged;
        private readonly TextField _code = new();
        private readonly Label _notACode = Classed.Label(StyleNames.Message);

        /// <param name="navigator">The game's screen flow, which takes the typed code.</param>
        /// <param name="screenChanged">What to do after Start: repaint the screen the navigator shows now.</param>
        public FirstLaunchView(Navigator navigator, Action screenChanged)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.FirstLaunch);
            Label title = Classed.Label(StyleNames.Title);
            title.text = Copy.GameTitle;
            Add(title);
            Label prompt = Classed.Label(StyleNames.Message);
            prompt.text = Copy.TesterCodePrompt;
            Add(prompt);
            _code.AddToClassList(StyleNames.CodeField);
            _code.maxLength = MostTypedCharacters;
            _code.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            Add(_code);
            Add(Classed.Button(Copy.Start, Submit));
            _notACode.text = Copy.NotATesterCode;
            Add(_notACode);
        }

        /// <summary>The field for the tester code.</summary>
        public TextField Code => _code;

        /// <summary>Shows the wrong-code line only after a code that was not one.</summary>
        public void Show(AppScreen.FirstLaunch screen) =>
            _notACode.style.display = screen.AfterAWrongCode ? DisplayStyle.Flex : DisplayStyle.None;

        private void Submit()
        {
            _navigator.EnterCode(_code.value);
            _screenChanged();
        }
    }
}

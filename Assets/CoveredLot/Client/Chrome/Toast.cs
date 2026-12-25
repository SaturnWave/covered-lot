using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>The design's toasts: cream for what a move did, red for a bump, dark for a hint or a prompt.</summary>
    public enum ToastKind
    {
        Light,
        Bad,
        Hint,
    }

    /// <summary>
    /// A toast over the lot (Covered Lot v2: the prototype's showToast and hideToast): a chamfered plate with a soft shadow,
    /// the colour's swatch when the toast is about a colour, or Insight's eye when it is about that (Q229), and one line. It
    /// pops in over 360 ms, rising 10 units, grown from 70% past 107% and back, and goes in 220 ms, rising 8 units and
    /// shrinking to 94%; with reduced motion it only fades in and out in its place.
    /// </summary>
    public sealed class Toast : VisualElement
    {
        private static readonly Curve ShowCurve = Curve.Bezier(0.2f, 0.8f, 0.3f, 1f);
        private static readonly Curve HideCurve = Curve.Bezier(0.3f, 0f, 0.8f, 0.2f);

        private readonly MotionClock _clock;
        private readonly PlateButton _plate;
        private readonly SwatchToken _token;
        private readonly IconFigure _eye = new(Icon.Eye, 20f, 2.3f, IconStroke.Round);
        private readonly Label _text = new();
        private int _shows;
        private bool _shown;

        public Toast(Ink ink, MotionClock clock)
        {
            _clock = clock;
            AddToClassList(StyleNames.Toast);
            pickingMode = PickingMode.Ignore;
            _plate = new PlateButton(chamfer: 7, depth: 0, null) { pickingMode = PickingMode.Ignore };
            _plate.Face.pickingMode = PickingMode.Ignore;
            _token = new SwatchToken(ink, 17f, 2f);
            _text.AddToClassList(StyleNames.ToastText);
            _text.pickingMode = PickingMode.Ignore;
            _plate.Face.Add(_token);
            _plate.Face.Add(_eye);
            _plate.Face.Add(_text);
            Add(_plate);
            style.opacity = 0f;
        }

        /// <summary>The line shown, or was last shown.</summary>
        public string Text => _text.text;

        /// <summary>Whether a toast shows now.</summary>
        public bool IsShown => _shown;

        /// <summary>Pops the toast in with this line, in this kind, with the colour's swatch when it has one.</summary>
        public void Show(string text, ToastKind kind, Option<Swatch> swatch)
        {
            if (swatch.TryGet(out Swatch shown))
            {
                _token.Show(shown);
            }

            Display(_token, swatch.HasValue);
            Display(_eye, false);
            Show(text, kind);
        }

        /// <summary>Pops the cream toast in with this line after Insight's eye.</summary>
        public void ShowOfInsight(string text)
        {
            Display(_token, false);
            Display(_eye, true);
            Show(text, ToastKind.Light);
        }

        private void Show(string text, ToastKind kind)
        {
            _text.text = text;
            _plate.EnableInClassList(StyleNames.ToastBad, kind == ToastKind.Bad);
            _plate.EnableInClassList(StyleNames.ToastHint, kind == ToastKind.Hint);
            _text.EnableInClassList(StyleNames.ToastBad, kind == ToastKind.Bad);
            _text.EnableInClassList(StyleNames.ToastHint, kind == ToastKind.Hint);
            _shown = true;
            int show = ++_shows;
            _clock.Start(Pop(show));
        }

        /// <summary>
        /// Hides the toast: with its motion when at is true, at once otherwise, which also takes away a toast still fading
        /// out, as a stopped clock leaves its fade where it was.
        /// </summary>
        public void Hide(bool at)
        {
            if (!at)
            {
                _shown = false;
                ++_shows;
                style.opacity = 0f;
                return;
            }

            if (!_shown)
            {
                return;
            }

            _shown = false;
            int show = ++_shows;
            _clock.Start(Go(show));
        }

        private static void Display(VisualElement element, bool shown) => element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        private IEnumerator<Cue> Pop(int show)
        {
            bool moves = !_clock.Reduced;
            yield return _clock.Run(
                360,
                (t, _) =>
                {
                    if (show != _shows)
                    {
                        return;
                    }

                    float first = Mathf.Clamp01(t / 0.6f);
                    float second = Mathf.Clamp01((t - 0.6f) / 0.4f);
                    float grown = t < 0.6f ? 0.7f + (0.37f * first) : 1.07f - (0.07f * second);
                    style.opacity = first;
                    style.translate = new Translate(0, moves ? 10f * (1f - first) : 0f);
                    style.scale = new Scale(Vector2.one * (moves ? grown : 1f));
                },
                ShowCurve);
        }

        private IEnumerator<Cue> Go(int show)
        {
            bool moves = !_clock.Reduced;
            yield return _clock.Run(
                220,
                (t, _) =>
                {
                    if (show != _shows)
                    {
                        return;
                    }

                    style.opacity = 1f - t;
                    if (moves)
                    {
                        style.translate = new Translate(0, -8f * t);
                        style.scale = new Scale(Vector2.one * (1f - (0.06f * t)));
                    }
                },
                HideCurve);
        }
    }

    /// <summary>
    /// The screens' columns and the safe area (design-v2 Unity plan, section 3): the prototype draws a 30-unit status bar and
    /// leaves 22 units for the home indicator, and the device's insets stand in for them, at least as large. The column
    /// stands in the middle of the screen, where an inset at a side reaches it only on a narrow one.
    /// </summary>
    public static class ScreenColumns
    {
        /// <summary>The column's width, as the sheet's <c>.cl-column</c> has it.</summary>
        public const int Width = 360;

        /// <summary>The prototype's status bar.</summary>
        public const int StatusBar = 30;

        /// <summary>The prototype's room for the home indicator under the play screen.</summary>
        public const int HomeIndicator = 22;

        public static void Pad(VisualElement column, SafeInsets insets)
        {
            SafeInsets inside = insets.InColumn(new HorizontalPanelUnits(Width));
            column.style.paddingTop = Mathf.Max(inside.Top.Value, StatusBar);
            column.style.paddingBottom = Mathf.Max(inside.Bottom.Value, HomeIndicator);
            column.style.paddingLeft = inside.Left.Value;
            column.style.paddingRight = inside.Right.Value;
        }
    }
}

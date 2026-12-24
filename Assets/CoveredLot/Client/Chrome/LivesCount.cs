using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// The player's lives on the home's bar, beside their gold (Q229; docs/design-q198/pick/home.css, ".lives"): the heart and
    /// how many they hold, a little dimmer than the gold and on no plate, as a press on them does nothing. The sheet shows it
    /// on the home of a player whose lives count.
    /// </summary>
    internal sealed class LivesCount : VisualElement
    {
        private readonly HeartFigure _heart = new();
        private readonly Label _held = Classed.Label(StyleNames.LivesHeld, PickingMode.Ignore);

        public LivesCount()
        {
            AddToClassList(StyleNames.Lives);
            pickingMode = PickingMode.Ignore;
            Add(_heart);
            Add(_held);
        }

        public void Show(LivesCountPicture lives)
        {
            _heart.IsFilled = !lives.HoldsNone;
            _held.text = lives.Held;
        }
    }
}

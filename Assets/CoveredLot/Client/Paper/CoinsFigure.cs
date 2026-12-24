using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A pile of gold: the one stack beside a win's "+30", a coin for each star, or the stacks a pack in the shop has, the
    /// highest at the left. Its size follows from its stacks and from the width of a coin, which the sheet gives as --cl-coin
    /// where the page does not.
    /// </summary>
    public sealed class CoinsFigure : VisualElement
    {
        private static readonly CustomStyleProperty<float> CoinProperty = new("--cl-coin");

        private readonly Ink _ink;
        private readonly CoinPainter _painter;
        private readonly ReadOnlyArray<int> _stacks;
        private float _coin;

        /// <param name="stacks">How many coins each stack has, the left one first.</param>
        public CoinsFigure(Ink ink, ReadOnlyArray<int> stacks)
            : this(ink, stacks, Option.None<float>())
        {
        }

        /// <param name="stacks">How many coins each stack has, the left one first.</param>
        /// <param name="coin">How wide a coin is, whatever the sheet says.</param>
        public CoinsFigure(Ink ink, ReadOnlyArray<int> stacks, float coin)
            : this(ink, stacks, Option.Some(coin))
        {
        }

        private CoinsFigure(Ink ink, ReadOnlyArray<int> stacks, Option<float> given)
        {
            _ink = ink;
            _painter = new CoinPainter(ink);
            _stacks = stacks;
            AddToClassList(StyleNames.Coins);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            if (given.TryGet(out float width))
            {
                SetCoin(width);
                return;
            }

            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                if (resolved.customStyle.TryGetValue(CoinProperty, out float coin))
                {
                    SetCoin(coin);
                }
            });
        }

        /// <summary>How many coins lie in the pile, in all its stacks.</summary>
        internal int Coins
        {
            get
            {
                int coins = 0;
                foreach (int stack in _stacks)
                {
                    coins += stack;
                }

                return coins;
            }
        }

        /// <summary>The stack of three that stands for an amount of gold.</summary>
        public static CoinsFigure OfAnAmount(Ink ink) => new(ink, ReadOnlyArray.Of(3));

        /// <summary>How wide the pile is with coins of this width.</summary>
        internal float WidthAt(float coin) => CoinPainter.WidthOf(_stacks.Count, coin);

        /// <summary>Makes a coin this wide, and the pile as large as that asks.</summary>
        internal void SetCoin(float width)
        {
            _coin = width;
            style.width = CoinPainter.WidthOf(_stacks.Count, width);
            style.height = CoinPainter.HeightOf(HighestOf(_stacks), width) + (2f * CoinPainter.RoomRound * width);
            MarkDirtyRepaint();
        }

        private static int HighestOf(ReadOnlyArray<int> stacks)
        {
            int highest = 0;
            foreach (int stack in stacks)
            {
                highest = Mathf.Max(highest, stack);
            }

            return highest;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !(_coin > 0f))
            {
                return;
            }

            float foot = layout.height - (CoinPainter.RoomRound * _coin);
            for (int stack = 0; stack < _stacks.Count; stack++)
            {
                _painter.DrawStack(context, new Vector2(CoinPainter.LeftOf(stack, _coin), foot), _stacks[stack], _coin);
            }
        }
    }
}

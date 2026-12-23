using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The way never to meet the opponent again, at the right end of the bar over a duel's own page: BLOCK, as quiet as the
    /// page's small print, and BLOCKED, which takes no press, once it is done.
    /// </summary>
    public sealed class BlockCorner : VisualElement
    {
        private const float IconSize = 17f;

        /// <summary>The icon's stroke on its 24-unit square, as the design's SVG gives it.</summary>
        private const float IconStrokeWidth = 2.3f;

        private readonly Label _word = Classed.Label(StyleNames.BlockWord, PickingMode.Ignore);

        /// <param name="pressed">What a press on it does until the opponent is blocked.</param>
        public BlockCorner(Action pressed)
        {
            AddToClassList(StyleNames.BlockCorner);
            Add(new IconFigure(Icon.Block, IconSize, IconStrokeWidth, IconStroke.Round));
            Add(_word);
            Classed.OpenByAPress(this, pressed);
        }

        /// <summary>Shows how far the player is with it; None for a duel without an opponent to block, over which nothing stands.</summary>
        public void Show(Option<DuelBlockPicture> block)
        {
            style.display = block.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (block.TryGet(out DuelBlockPicture? shown))
            {
                _word.text = shown.Word;
                pickingMode = shown.IsDone ? PickingMode.Ignore : PickingMode.Position;
            }
        }
    }
}

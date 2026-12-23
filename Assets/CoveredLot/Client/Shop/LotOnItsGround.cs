using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The lot on the page of one skin (docs/design-q198/pick/shop.html, "lotOnGround"): it stands right on the page's own
    /// ground, without a slab, as wide as its place and with as many rows as that has room for, its last ones bare enough to
    /// show the ground.
    /// </summary>
    internal sealed class LotOnItsGround : VisualElement
    {
        /// <summary>The room for the dashes round it, both sides together.</summary>
        private const float RoomForTheBound = 3f;

        private readonly Ink _ink;
        private readonly LotPainter _painter;
        private readonly Func<GroundInk> _ground;
        private readonly int _across;

        /// <param name="ground">The ground it stands on.</param>
        /// <param name="across">How many cells wide it is.</param>
        public LotOnItsGround(Ink ink, Func<GroundInk> ground, int across)
        {
            _ink = ink;
            _painter = new LotPainter(ink);
            _ground = ground;
            _across = across;
            AddToClassList(StyleNames.SkinLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_ink.IsResolved || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            int down = Mathf.Max(1, Mathf.RoundToInt(height * _across / width));
            float cell = Mathf.Min((width - RoomForTheBound) / _across, (height - RoomForTheBound) / down);
            var place = new LotPlace(new Vector2((width - (_across * cell)) / 2f, RoomForTheBound / 2f), cell, rim: 0f);
            PicturedLot lot = PicturedLot.ShowingItsGround(new LotCells(across: _across, down: down));
            _painter.DrawLines(context.painter2D, place, lot.Cells, _ground());
            _painter.DrawWhatStandsOn(context, place, lot);
        }
    }
}

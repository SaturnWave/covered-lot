using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// A small lot on a skin's ground, as the shop shows a skin. The sheet gives its width and how far its slab reaches past its
    /// cells (--cl-rim), and the rest follows from them, its own height too.
    /// </summary>
    internal sealed class SmallLotFigure : VisualElement
    {
        private static readonly CustomStyleProperty<float> RimProperty = new("--cl-rim");

        private readonly Ink _ink;
        private readonly PicturedLot _lot;
        private readonly Func<GroundInk> _ground;
        private readonly LotPainter _painter;
        private float _rim;

        /// <param name="ground">The ground it stands on.</param>
        public SmallLotFigure(Ink ink, PicturedLot lot, Func<GroundInk> ground)
        {
            _ink = ink;
            _lot = lot;
            _ground = ground;
            _painter = new LotPainter(ink);
            AddToClassList(StyleNames.SmallLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                resolved.customStyle.TryGetValue(RimProperty, out _rim);
                TakeHeight();
            });
            RegisterCallback<GeometryChangedEvent>(_ => TakeHeight());
        }

        /// <summary>Where the lot lies in its element: as large as the element's width allows.</summary>
        private LotPlace Place => new(Vector2.zero, cell: (layout.width - (2f * _rim)) / _lot.Cells.Across, rim: _rim);

        private void TakeHeight()
        {
            LotPlace place = Place;
            if (place.Cell > 0f)
            {
                style.height = place.SizeFor(_lot.Cells).y + place.Thickness;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            LotPlace place = Place;
            if (_ink.IsResolved && place.Cell > 0f)
            {
                _painter.Draw(context, place, _lot, _ground(), LotGround.Yard);
            }
        }
    }
}

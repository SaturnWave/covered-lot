using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The ground the shop's wares stand on (docs/design-q198/pick/b.css, ".slab"): a slab as wide as the page, lit along its
    /// far edge, with its thickness and two flat shadows under it, which lie on the page and take no room. It holds the wares.
    /// Under them it is laid in the ground's one flat tone; on the page of one skin it has the ground's pattern too, in line
    /// with the cells of the lot that stands there.
    /// </summary>
    internal sealed class Yard : VisualElement
    {
        private const float Thickness = 9f;
        private const float RimWidth = 2f;
        private const float LipWidth = 1.5f;

        private readonly Ink _ink;
        private readonly Func<GroundInk> _ground;
        private readonly Option<LotOnItsGround> _lot = Option.None<LotOnItsGround>();

        /// <param name="ground">The ground it is laid with now.</param>
        public Yard(Ink ink, Func<GroundInk> ground)
        {
            _ink = ink;
            _ground = ground;
            AddToClassList(StyleNames.Yard);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>A yard with this lot on it, over or beside what is added next.</summary>
        public Yard(Ink ink, Func<GroundInk> ground, LotOnItsGround lot)
            : this(ink, ground)
        {
            _lot = Option.Some(lot);
            AddToClassList(StyleNames.InHalves);
            Add(lot);
            lot.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        /// <summary>The ground it is laid with now.</summary>
        public GroundInk Ground => _ground();

        /// <summary>Where the ground's pattern lies on it; None under the wares, and before the lot is laid out.</summary>
        public Option<LaidGround> Laid
        {
            get
            {
                if (!_lot.TryGet(out LotOnItsGround? lot) || !lot.Lies.TryGet(out (LotCells Cells, LotPlace Place) lies))
                {
                    return Option.None<LaidGround>();
                }

                // The lot is the yard's own child. The pattern begins under the light along the far edge.
                Vector2 corner = lot.layout.position + lies.Place.Grid;
                var slab = new Rect(-corner.x, RimWidth - corner.y, layout.width, layout.height - RimWidth);
                return Option.Some(new LaidGround(new PatternPlace(lies.Place.Cell, lies.Cells, slab), corner));
            }
        }

        /// <summary>Tells what shows this ground through a hole whenever the ground is laid anew.</summary>
        public void FollowTheGround(EventCallback<GeometryChangedEvent> laidAnew)
        {
            RegisterCallback(laidAnew);
            if (_lot.TryGet(out LotOnItsGround? lot))
            {
                lot.RegisterCallback(laidAnew);
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_ink.IsResolved || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            Painter2D painter = context.painter2D;
            GroundInk ground = Ground;
            Shapes.FillRect(painter, 6f, height, width - 12f, 23f, _ink.Shadow22);
            Shapes.FillRect(painter, 2f, height, width - 4f, 15f, _ink.Shadow32);
            Shapes.FillRect(painter, 0f, height, width, Thickness, ground.Face);
            Shapes.FillRect(painter, 0f, height, width, LipWidth, ground.Lip);
            if (Laid.TryGet(out LaidGround laid))
            {
                Shapes.FillRect(painter, 0f, 0f, width, height, ground.Top);
                PatternPainter.Draw(context, ground, laid.Place, laid.Corner);
            }
            else
            {
                Shapes.FillRect(painter, 0f, 0f, width, height, ground.Flat);
            }

            Shapes.FillRect(painter, 0f, 0f, width, RimWidth, ground.Rim);
        }
    }
}

using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The ground the shop's wares stand on (docs/design-q198/pick/b.css, ".slab"): a slab as wide as the page, lit along its
    /// far edge, with its thickness and two flat shadows under it, which lie on the page and take no room. It holds the wares.
    /// </summary>
    internal sealed class Yard : VisualElement
    {
        private const float Thickness = 9f;
        private const float RimWidth = 2f;
        private const float LipWidth = 1.5f;

        private readonly Ink _ink;
        private readonly Func<GroundInk> _ground;

        /// <param name="ground">The ground it is laid with now.</param>
        public Yard(Ink ink, Func<GroundInk> ground)
        {
            _ink = ink;
            _ground = ground;
            AddToClassList(StyleNames.Yard);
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

            Painter2D painter = context.painter2D;
            GroundInk ground = _ground();
            Shapes.FillRect(painter, 6f, height, width - 12f, 23f, _ink.Shadow22);
            Shapes.FillRect(painter, 2f, height, width - 4f, 15f, _ink.Shadow32);
            Shapes.FillRect(painter, 0f, height, width, Thickness, ground.Face);
            Shapes.FillRect(painter, 0f, height, width, LipWidth, ground.Lip);
            Shapes.FillRect(painter, 0f, 0f, width, height, ground.Flat);
            Shapes.FillRect(painter, 0f, 0f, width, RimWidth, ground.Rim);
        }
    }
}

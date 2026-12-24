using System;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// The days that gave a ground, punched through the ticket that says so (docs/design-q198/pick/reward.html, "punched"): a hole
    /// for each, the dark behind the ticket in it, and the paper's thickness round that, which shows the most along the top.
    /// </summary>
    internal sealed class PunchedDays : VisualElement
    {
        /// <summary>The dark in a hole, against the hole's width: its radius, and how much lower than the hole it lies.</summary>
        private const float DarkRadius = 0.46f;
        private const float DarkLower = 0.04f;

        private readonly Ink _ink;
        private readonly float _hole;
        private readonly Vector2[] _middles;
        private readonly Vector2[] _darks;

        public PunchedDays(Ink ink, HoleGrid holes)
        {
            _ink = ink;
            _hole = holes.Hole;
            _middles = Enumerable.Range(0, holes.Count).Select(holes.MiddleOf).ToArray();
            _darks = Array.ConvertAll(_middles, middle => middle + new Vector2(0f, DarkLower * holes.Hole));
            AddToClassList(StyleNames.PrizeHoles);
            pickingMode = PickingMode.Ignore;
            style.width = holes.Width;
            style.height = holes.Height;
            generateVisualContent += Draw;
        }

        /// <summary>How many days are punched.</summary>
        internal int Count => _middles.Length;

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Shapes.FillCircles(context.painter2D, _middles, _hole / 2f, _ink.HoleRim);
            Shapes.FillCircles(context.painter2D, _darks, DarkRadius * _hole, _ink.HoleDark);
        }
    }
}

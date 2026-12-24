using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The lot on the page of one skin (docs/design-q198/pick/shop.html, "lotOnGround" and "lay"): it stands right on the
    /// page's own ground, without a slab, as wide as its place and with as many rows as that has room for, bare enough to show
    /// the ground.
    /// </summary>
    internal sealed class LotOnItsGround : VisualElement
    {
        /// <summary>The room for the dashes round it, both sides together.</summary>
        private const float RoomForTheBound = 3f;

        /// <summary>
        /// The fewest rows it has: the pillar stands in the last of them. A place too low for them has smaller cells, and more
        /// of them side by side, up to these many times the usual number.
        /// </summary>
        private const int FewestRows = 3;
        private const int MostTimesAcross = 4;

        private readonly Ink _ink;
        private readonly LotPainter _painter;
        private readonly Func<GroundInk> _ground;
        private readonly Func<LotCells, PicturedLot> _lotOf;
        private readonly int _across;

        /// <param name="ground">The ground it stands on.</param>
        /// <param name="window">The window's form, which says how many cells wide it is.</param>
        /// <param name="lotOf">Gives the lot of so many cells.</param>
        public LotOnItsGround(Ink ink, Func<GroundInk> ground, TicketForm window, Func<LotCells, PicturedLot> lotOf)
        {
            _ink = ink;
            _painter = new LotPainter(ink);
            _ground = ground;
            _lotOf = lotOf;
            _across = window is TicketForm.Tall or TicketForm.Wide ? 7 : 5;
            AddToClassList(StyleNames.SkinLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>How many cells it has, and where they lie in this element; None before it is laid out.</summary>
        public Option<(LotCells Cells, LotPlace Place)> Lies
        {
            get
            {
                float width = layout.width;
                float height = layout.height;
                if (!(width > RoomForTheBound) || !(height > RoomForTheBound))
                {
                    return Option.None<(LotCells Cells, LotPlace Place)>();
                }

                LotCells cells = CellsIn(width, height);
                float cell = Mathf.Min((width - RoomForTheBound) / cells.Across, (height - RoomForTheBound) / cells.Down);
                var corner = new Vector2((width - (cells.Across * cell)) / 2f, RoomForTheBound / 2f);
                return Option.Some((cells, new LotPlace(corner, cell, rim: 0f)));
            }
        }

        private LotCells CellsIn(float width, float height)
        {
            int down = Mathf.RoundToInt(height * _across / width);
            if (down >= FewestRows)
            {
                return new LotCells(across: _across, down: down);
            }

            float across = Mathf.Clamp(FewestRows * width / height, _across, MostTimesAcross * _across);
            return new LotCells(across: Mathf.RoundToInt(across), down: FewestRows);
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_ink.IsResolved && Lies.TryGet(out (LotCells Cells, LotPlace Place) lies))
            {
                _painter.DrawLines(context.painter2D, lies.Place, lies.Cells, _ground());
                _painter.DrawWhatStandsOn(context, lies.Place, _lotOf(lies.Cells));
            }
        }
    }
}

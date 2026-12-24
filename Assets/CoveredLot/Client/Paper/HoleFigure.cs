using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A day's hole on the ticket (docs/design-q198/pick/a.css, ".hole"): punched through the paper, with the paper's
    /// thickness and its shade along the top; a dashed ring where one is to come; or whole paper. The sheet gives its size.
    /// </summary>
    public sealed class HoleFigure : VisualElement
    {
        private readonly Ink _ink;

        /// <summary>How far the paper's thickness shows at the hole's top, and how far its shade reaches.</summary>
        private readonly float _rimDepth;
        private readonly float _wallDepth;
        private readonly Crescent _crescent = new();
        private DayHole _hole = DayHole.None;

        public HoleFigure(Ink ink)
            : this(ink, rimDepth: 2f, wallDepth: 4f)
        {
        }

        private HoleFigure(Ink ink, float rimDepth, float wallDepth)
        {
            _ink = ink;
            _rimDepth = rimDepth;
            _wallDepth = wallDepth;
            AddToClassList(StyleNames.Hole);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>One about half as wide or less, whose paper is as much thinner.</summary>
        public static HoleFigure Small(Ink ink) => new(ink, rimDepth: 1.5f, wallDepth: 2.5f);

        public void Show(DayHole hole)
        {
            _hole = hole;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float radius = layout.width / 2f;
            if (!_ink.IsResolved || !(radius > 0f))
            {
                return;
            }

            switch (_hole)
            {
                case DayHole.None:
                    break;
                case DayHole.Ring:
                    DashedRing.Draw(context.painter2D, new Vector2(radius, radius), radius, _ink.TicketDash);
                    break;
                case DayHole.Punched:
                    DrawPunched(context, radius);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_hole), _hole, "A day's hole has three looks.");
            }
        }

        /// <summary>The ground through the hole, then the shade and over it the paper's thickness, each a crescent along the top.</summary>
        private void DrawPunched(MeshGenerationContext context, float radius)
        {
            var middle = new Vector2(radius, radius);
            Shapes.FillCircle(context.painter2D, middle, radius, _ink.Well);
            _crescent.Fill(context, middle, radius, _wallDepth, _ink.HoleWall);
            _crescent.Fill(context, middle, radius, _rimDepth, _ink.HoleRim);
        }
    }
}

using System.Linq;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The dim behind the play screen's cards (the prototype's dim behind the fail card): its colour over the whole play
    /// screen but an opening it leaves lit, where the full bays that ended the level stay bright (Core's PlayOverlays.Lit).
    /// Under the card with a fail's rescues the opening is the bays themselves with PAR's flag over them, as no more is lit
    /// there. It is drawn as one mesh, the four sides around the opening sharing their corners, so no seam shows where two
    /// sides meet; until it is given an opening it covers its box whole. The sheet gives its colour (--cl-dim-colour); the
    /// play screen fades it in and out by its opacity, and lets it take the presses while a card stands over it.
    /// </summary>
    public sealed class Dim : VisualElement
    {
        private static readonly CustomStyleProperty<Color> ColourProperty = new("--cl-dim-colour");

        private Color _colour = Color.clear;

        /// <summary>The opening left lit, in the dim's own box; None until the play screen has laid its bays out.</summary>
        private Option<PanelRect> _lit;

        /// <summary>The middle of PAR's pole, where the opening is the bays and the upper <see cref="ParFlag.Rise"/> of it is the flag's.</summary>
        private Option<HorizontalPanelUnits> _pole;

        public Dim()
        {
            AddToClassList(StyleNames.Dim);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                _colour = resolved.customStyle.TryGetValue(ColourProperty, out Color colour) ? colour : Color.clear;
                MarkDirtyRepaint();
            });
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        /// <summary>What the dim leaves lit of its own box; None until the play screen has laid its bays out.</summary>
        internal Option<PanelRect> Lit => _lit;

        /// <summary>Leaves this rectangle of the dim's own box lit, and dims the rest of the box.</summary>
        public void Light(PanelRect lit) => Light(lit, Option.None<HorizontalPanelUnits>());

        /// <summary>Leaves the bays lit, with PAR's flag over them, and dims the rest of the box.</summary>
        /// <param name="par">How many bays the par takes; its flag is left out when that is all of them.</param>
        internal void LightTheBays(BayRailGeometry rail, int par)
        {
            Option<HorizontalPanelUnits> pole = rail.ParPoleX(par);
            int over = pole.HasValue ? (int)ParFlag.Rise : 0;
            PanelRect bays = rail.Rail;
            var high = new VerticalPanelUnits(over + bays.Size.Height.Value + (int)RailFigure.Face);
            Light(new PanelRect(bays.X, new VerticalPanelUnits(bays.Y.Value - over), new PanelSize(bays.Size.Width, high)), pole);
        }

        private void Light(PanelRect lit, Option<HorizontalPanelUnits> pole)
        {
            if (_lit.TryGet(out PanelRect shown) && Same(shown, lit) && _pole == pole)
            {
                return;
            }

            _lit = Option.Some(lit);
            _pole = pole;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (_colour.a <= 0f || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            // With no opening the opening closes to the box's top-left corner, and the sides cover the box between them.
            Rect open = _lit.TryGet(out PanelRect lit) ? Opening(lit, width, height) : Rect.zero;
            MeshWriteData mesh = context.Allocate(8, 24);
            Corner(mesh, 0f, 0f);
            Corner(mesh, width, 0f);
            Corner(mesh, width, height);
            Corner(mesh, 0f, height);
            Corner(mesh, open.xMin, open.yMin);
            Corner(mesh, open.xMax, open.yMin);
            Corner(mesh, open.xMax, open.yMax);
            Corner(mesh, open.xMin, open.yMax);

            // Each side runs from an edge of the box to the opening's edge, its corners clockwise as Unity draws a mesh.
            Side(mesh, 0, 1, 5, 4);
            Side(mesh, 1, 2, 6, 5);
            Side(mesh, 2, 3, 7, 6);
            Side(mesh, 3, 0, 4, 7);
            if (_pole.TryGet(out HorizontalPanelUnits pole))
            {
                DrawBesideTheFlag(context, open, pole.Value);
            }
        }

        /// <summary>Dims the opening's upper part, over the rail, to the left of PAR's pole and to the right of its flag.</summary>
        private void DrawBesideTheFlag(MeshGenerationContext context, Rect open, float pole)
        {
            float rail = open.yMin + ParFlag.Rise;
            float left = pole - ParFlag.HalfPole;
            DrawConvex(context, new Vector2(open.xMin, open.yMin), new Vector2(left, open.yMin), new Vector2(left, rail), new Vector2(open.xMin, rail));
            DrawConvex(context, ParFlag.TailOver(pole, rail).Reverse().Append(new Vector2(open.xMax, open.yMin)).Append(new Vector2(open.xMax, rail)).ToArray());
        }

        /// <summary>A convex part of the dim, its corners clockwise.</summary>
        private void DrawConvex(MeshGenerationContext context, params Vector2[] corners)
        {
            MeshWriteData mesh = context.Allocate(corners.Length, 3 * (corners.Length - 2));
            foreach (Vector2 corner in corners)
            {
                Corner(mesh, corner.x, corner.y);
            }

            for (ushort corner = 2; corner < corners.Length; corner++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(corner - 1));
                mesh.SetNextIndex(corner);
            }
        }

        /// <summary>The opening as far as it lies inside the dim's box.</summary>
        private static Rect Opening(PanelRect lit, float width, float height)
        {
            float left = Mathf.Clamp(lit.X.Value, 0f, width);
            float top = Mathf.Clamp(lit.Y.Value, 0f, height);
            float right = Mathf.Clamp(lit.X.Value + lit.Size.Width.Value, left, width);
            float bottom = Mathf.Clamp(lit.Y.Value + lit.Size.Height.Value, top, height);
            return Rect.MinMaxRect(left, top, right, bottom);
        }

        private void Corner(MeshWriteData mesh, float x, float y) => mesh.SetNextVertex(new Vertex
        {
            position = new Vector3(x, y, Vertex.nearZ),
            tint = _colour,
        });

        private static void Side(MeshWriteData mesh, ushort first, ushort second, ushort third, ushort fourth)
        {
            mesh.SetNextIndex(first);
            mesh.SetNextIndex(second);
            mesh.SetNextIndex(third);
            mesh.SetNextIndex(first);
            mesh.SetNextIndex(third);
            mesh.SetNextIndex(fourth);
        }

        private static bool Same(PanelRect one, PanelRect other) =>
            one.X.Value == other.X.Value && one.Y.Value == other.Y.Value
            && one.Size.Width.Value == other.Size.Width.Value && one.Size.Height.Value == other.Size.Height.Value;
    }
}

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
    /// It is drawn as one mesh, the four sides around the opening sharing their corners, so no seam shows where two sides
    /// meet; until it is given an opening it covers its box whole. The sheet gives its colour (--cl-dim-colour); the play
    /// screen fades it in and out by its opacity, and lets it take the presses while a card stands over it.
    /// </summary>
    public sealed class Dim : VisualElement
    {
        private static readonly CustomStyleProperty<Color> ColourProperty = new("--cl-dim-colour");

        private Color _colour = Color.clear;

        /// <summary>The opening left lit, in the dim's own box; None until the play screen has laid its bays out.</summary>
        private Option<PanelRect> _lit;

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

        /// <summary>Leaves this rectangle of the dim's own box lit, and dims the rest of the box.</summary>
        public void Light(PanelRect lit)
        {
            if (_lit.TryGet(out PanelRect shown) && Same(shown, lit))
            {
                return;
            }

            _lit = Option.Some(lit);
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

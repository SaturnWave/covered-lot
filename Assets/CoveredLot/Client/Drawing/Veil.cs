using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// A faded group's veil (the prototype fades a ledger pill at none and Insight with none left as one layer): the screen's
    /// backdrop drawn again over the group, at the share the fade takes away, so that every pixel of the group comes out
    /// mixed with the backdrop under it exactly as the browser shows a group faded as one layer, its shapes covering one
    /// another as they do unfaded. Unity fades each shape of a faded element on its own, which lets each shape show through
    /// the one above it (the Insight button's gleam through its badge). Over the backdrop alone the veil changes nothing, so
    /// it may reach past the group's box to cover what stands out of it. It is the group's last child, hidden until the
    /// group is faded (CoveredLot.uss: the class Faded on the group shows it, and --cl-shows says how much of the group
    /// shows). It samples the backdrop's own texture where the backdrop lies under it, worked out when it is drawn, so it is
    /// drawn again whenever the group or the veil is laid out anew, and when its owner says the screen moved.
    /// </summary>
    public sealed class Veil : VisualElement
    {
        private static readonly CustomStyleProperty<float> ShowsProperty = new("--cl-shows");

        private readonly Backdrop _backdrop;
        private float _shows = 1f;

        /// <param name="backdrop">The screen's backdrop, which lies under the group.</param>
        /// <param name="group">The group the veil is added to, last.</param>
        public Veil(Backdrop backdrop, VisualElement group)
        {
            _backdrop = backdrop;
            AddToClassList(StyleNames.Veil);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                _shows = resolved.customStyle.TryGetValue(ShowsProperty, out float shows) ? Mathf.Clamp01(shows) : 1f;
                MarkDirtyRepaint();
            });
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            group.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            group.Add(this);
        }

        private void Draw(MeshGenerationContext context)
        {
            Texture2D? texture = _backdrop.resolvedStyle.backgroundImage.texture;
            Rect under = _backdrop.worldBound;
            float width = layout.width;
            float height = layout.height;
            float takes = 1f - _shows;
            if (texture == null || takes <= 0f || !(under.width > 0f) || !(under.height > 0f) || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            Color tint = Color.white;
            tint.a = takes;
            MeshWriteData mesh = context.Allocate(4, 6, texture);
            Corner(mesh, under, new Vector2(0f, 0f), tint);
            Corner(mesh, under, new Vector2(width, 0f), tint);
            Corner(mesh, under, new Vector2(width, height), tint);
            Corner(mesh, under, new Vector2(0f, height), tint);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
        }

        /// <summary>A corner of the veil, at a point of its own box, with the backdrop's texture coordinate that lies under it.</summary>
        private void Corner(MeshWriteData mesh, Rect under, Vector2 corner, Color tint)
        {
            Vector2 onScreen = this.LocalToWorld(corner);
            float u = (onScreen.x - under.x) / under.width;
            float v = 1f - ((onScreen.y - under.y) / under.height);
            mesh.SetNextVertex(new Vertex
            {
                position = new Vector3(corner.x, corner.y, Vertex.nearZ),
                tint = tint,
                uv = new Vector2(u, v),
            });
        }
    }
}

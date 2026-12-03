using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// The design's pressable plate (Covered Lot v2): a chamfered face on a darker base of the same shape that shows a few
    /// units below it, a thin gleam inside its top edge, and, for some, a soft drop shadow under the whole. Pressed, the
    /// face sinks toward the base, as the prototype's `:active { transform: translateY(..) }` sinks its button. Its tone (a
    /// class: dark, accent, on, raised or panel) gives the colours, read from CoveredLot.uss as custom properties, so the
    /// hover and the press are styles, not code. Without an action it is the same plate, not pressable (the level's plate).
    /// The face holds the plate's content: labels, icons, swatches.
    /// </summary>
    public class PlateButton : VisualElement
    {
        private static readonly CustomStyleProperty<Color> BaseProperty = new("--cl-base");
        private static readonly CustomStyleProperty<Color> DropProperty = new("--cl-drop");
        private static readonly CustomStyleProperty<float> DropYProperty = new("--cl-drop-y");
        private static readonly CustomStyleProperty<float> DropBlurProperty = new("--cl-drop-blur");

        private readonly Vector2[] _corners = new Vector2[8];
        private readonly int _chamfer;
        private readonly int _depth;
        private readonly bool _squareBottom;
        private readonly Action? _clicked;
        private Color _base;
        private Color _drop;
        private float _dropY;
        private float _dropBlur;

        /// <param name="chamfer">How far the corners are cut, in units.</param>
        /// <param name="depth">How far the base shows below the face, in units.</param>
        /// <param name="clicked">What a press and release on the plate does; none for a plate that is not pressable.</param>
        /// <param name="squareBottom">Whether only the top corners are cut, as the mark sheet's and the win card's head are.</param>
        public PlateButton(int chamfer, int depth, Action? clicked, bool squareBottom = false)
        {
            _chamfer = chamfer;
            _depth = depth;
            _squareBottom = squareBottom;
            _clicked = clicked;
            Face = new PlateFace(chamfer, squareBottom);
            AddToClassList(StyleNames.Plate);
            style.paddingBottom = depth;
            Add(Face);
            if (clicked is not null)
            {
                AddToClassList(StyleNames.Pressable);
                this.AddManipulator(new Clickable(clicked));
            }

            generateVisualContent += DrawBase;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        /// <summary>The face, which holds the plate's content.</summary>
        public PlateFace Face { get; }

        /// <summary>Does what a press does, as the development builds' captures run presses a plate.</summary>
        internal void ScriptPress() => _clicked?.Invoke();

        /// <summary>Sets the plate's tone (its colours), taking any other tone off.</summary>
        public void SetTone(string toneClass)
        {
            foreach (string tone in StyleNames.Tones)
            {
                EnableInClassList(tone, tone == toneClass);
            }
        }

        private void ReadStyle(CustomStyleResolvedEvent resolved)
        {
            ICustomStyle custom = resolved.customStyle;
            custom.TryGetValue(BaseProperty, out _base);
            _drop = custom.TryGetValue(DropProperty, out Color drop) ? drop : Color.clear;
            _dropY = custom.TryGetValue(DropYProperty, out float dropY) ? dropY : 0f;
            _dropBlur = custom.TryGetValue(DropBlurProperty, out float dropBlur) ? dropBlur : 0f;
            MarkDirtyRepaint();
        }

        private void DrawBase(MeshGenerationContext context)
        {
            float width = resolvedStyle.width;
            float height = resolvedStyle.height - _depth;
            if (width <= 0f || height <= 0f)
            {
                return;
            }

            if (_drop.a > 0f && _dropBlur > 0f)
            {
                Plate(_corners, 0f, 0f, width, height + _depth, _chamfer, _squareBottom);
                SoftShadow.Draw(context, _corners, 8, new Vector2(0f, _dropY), _dropBlur, _drop);
            }

            if (_base.a > 0f && _depth > 0)
            {
                Plate(_corners, 0f, _depth, width, height, _chamfer, _squareBottom);
                Shapes.FillPolygon(context.painter2D, _corners, 8, Vector2.zero, _base);
            }
        }

        /// <summary>The plate's outline: an octagon, or with only its top corners cut (the bottom corners' points doubled).</summary>
        internal static void Plate(Vector2[] into, float x, float y, float w, float h, float chamfer, bool squareBottom)
        {
            Shapes.Octagon(into, x, y, w, h, chamfer);
            if (squareBottom)
            {
                into[3] = new Vector2(x + w, y + h);
                into[4] = new Vector2(x + w, y + h);
                into[5] = new Vector2(x, y + h);
                into[6] = new Vector2(x, y + h);
            }
        }
    }

    /// <summary>
    /// A plate's face: the chamfered top in its tone's colour, the gleam inside its top edge (the prototype's inset box
    /// shadow, clipped by the chamfers), and a ring inside its edge when its tone has one (the mark sheet's picked colours).
    /// </summary>
    public sealed class PlateFace : VisualElement
    {
        private static readonly CustomStyleProperty<Color> FaceProperty = new("--cl-face");
        private static readonly CustomStyleProperty<Color> GleamProperty = new("--cl-gleam");
        private static readonly CustomStyleProperty<float> GleamDepthProperty = new("--cl-gleam-depth");
        private static readonly CustomStyleProperty<Color> RingProperty = new("--cl-ring");

        /// <summary>How wide the ring inside a picked colour's edge is (the prototype's inset 0 0 0 3px).</summary>
        private const float RingWidth = 3f;

        private readonly Vector2[] _corners = new Vector2[8];
        private readonly Vector2[] _band = new Vector2[4];
        private readonly int _chamfer;
        private readonly bool _squareBottom;
        private Color _face;
        private Color _gleam;
        private float _gleamDepth;
        private Color _ring;

        public PlateFace(int chamfer, bool squareBottom)
        {
            _chamfer = chamfer;
            _squareBottom = squareBottom;
            AddToClassList(StyleNames.PlateFace);
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        private void ReadStyle(CustomStyleResolvedEvent resolved)
        {
            ICustomStyle custom = resolved.customStyle;
            custom.TryGetValue(FaceProperty, out _face);
            _gleam = custom.TryGetValue(GleamProperty, out Color gleam) ? gleam : Color.clear;
            _gleamDepth = custom.TryGetValue(GleamDepthProperty, out float depth) ? depth : 2f;
            _ring = custom.TryGetValue(RingProperty, out Color ring) ? ring : Color.clear;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = resolvedStyle.width;
            float height = resolvedStyle.height;
            if (width <= 0f || height <= 0f || _face.a <= 0f)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            Vector2 origin = Vector2.zero;
            PlateButton.Plate(_corners, 0f, 0f, width, height, _chamfer, _squareBottom);
            Shapes.FillPolygon(painter, _corners, 8, origin, _face);
            if (_gleam.a > 0f && _gleamDepth > 0f)
            {
                float d = Mathf.Min(_gleamDepth, _chamfer);
                _band[0] = new Vector2(_chamfer, 0f);
                _band[1] = new Vector2(width - _chamfer, 0f);
                _band[2] = new Vector2(width - _chamfer + d, d);
                _band[3] = new Vector2(_chamfer - d, d);
                if (_gleamDepth > _chamfer)
                {
                    Shapes.FillRect(painter, origin.x, origin.y, width, _gleamDepth, _gleam);
                }
                else
                {
                    Shapes.FillPolygon(painter, _band, 4, origin, _gleam);
                }
            }

            if (_ring.a > 0f)
            {
                DrawRing(painter, width, height);
            }
        }

        /// <summary>
        /// The ring inside the face's edge, as the prototype's inset box shadow draws it under the plate's clip: a band
        /// along each straight edge, its ends cut along the chamfers, so that the cut corners show no ring.
        /// </summary>
        private void DrawRing(Painter2D painter, float w, float h)
        {
            const float r = RingWidth;
            float top = _chamfer;
            float bottom = _squareBottom ? 0f : _chamfer;
            Band(painter, new Vector2(top, 0f), new Vector2(w - top, 0f), new Vector2(w - top + r, r), new Vector2(top - r, r));
            Band(painter, new Vector2(Mathf.Max(0f, bottom - r), h - r), new Vector2(Mathf.Min(w, w - bottom + r), h - r), new Vector2(w - bottom, h), new Vector2(bottom, h));
            Band(painter, new Vector2(0f, top), new Vector2(r, top - r), new Vector2(r, Mathf.Min(h, h - bottom + r)), new Vector2(0f, h - bottom));
            Band(painter, new Vector2(w - r, top - r), new Vector2(w, top), new Vector2(w, h - bottom), new Vector2(w - r, Mathf.Min(h, h - bottom + r)));
        }

        private void Band(Painter2D painter, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            _band[0] = a;
            _band[1] = b;
            _band[2] = c;
            _band[3] = d;
            Shapes.FillPolygon(painter, _band, 4, Vector2.zero, _ring);
        }
    }
}

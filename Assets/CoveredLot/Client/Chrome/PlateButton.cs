using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// A plate's tone: the colours of its face, its gleam and its base, each a class of CoveredLot.uss (StyleNames' tones).
    /// Closed set.
    /// </summary>
    public enum PlateTone
    {
        /// <summary>The dark plates: the top bar's squares, the boosters, the level cells, a colour of the sheet unmarked.</summary>
        Dark,

        /// <summary>The red of PLAY, START, Retry, Next level and Done.</summary>
        Accent,

        /// <summary>Cream: a picked pill, a marked colour, the next level's cell, a booster switched on, the code ticket.</summary>
        On,

        /// <summary>The raised panel of the second button on a card.</summary>
        Raised,

        /// <summary>The panels: the level's plate, the cards, the sheet, the tags' rows, the ledger's pills.</summary>
        Panel,
    }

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

        private readonly Vector2[] _corners = new Vector2[PlateOutline.PointCount];
        private readonly PlateOutline _outline;
        private readonly int _depth;
        private readonly Action? _clicked;
        private Color _base;
        private Color _drop;
        private float _dropY;
        private float _dropBlur;

        /// <param name="chamfer">How far the corners are cut, in units.</param>
        /// <param name="depth">How far the base shows below the face, in units.</param>
        /// <param name="clicked">What a press and release on the plate does; none for a plate that is not pressable.</param>
        /// <param name="squareBottom">Whether only the top corners are cut, as the mark sheet's and the win card's head are.</param>
        /// <remarks>Every call names the chamfer and the depth (chamfer: 8, depth: 6), as two whole numbers side by side would swap unseen.</remarks>
        public PlateButton(int chamfer, int depth, Action? clicked, bool squareBottom = false)
            : this(squareBottom ? PlateOutline.SquareAtTheFoot(chamfer) : PlateOutline.Cut(chamfer), depth, clicked)
        {
        }

        /// <param name="outline">The plate's shape.</param>
        /// <param name="depth">How far the base shows below the face, in units.</param>
        /// <param name="clicked">What a press and release on the plate does; none for a plate that is not pressable.</param>
        public PlateButton(PlateOutline outline, int depth, Action? clicked)
        {
            _outline = outline;
            _depth = depth;
            _clicked = clicked;
            Face = new PlateFace(outline);
            AddToClassList(StyleNames.Plate);
            style.paddingBottom = depth;
            Add(Face);
            if (clicked is not null)
            {
                AddToClassList(StyleNames.Pressable);
                this.AddManipulator(new Clickable(Press));
            }

            generateVisualContent += DrawBase;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        /// <summary>The face, which holds the plate's content.</summary>
        public PlateFace Face { get; }

        /// <summary>
        /// Whether the plate takes no press for now, as PLAY does until a code is whole: it is pushed in, its base gone under
        /// it and its print faint.
        /// </summary>
        public bool IsDull
        {
            get => ClassListContains(StyleNames.PlateDull);
            set
            {
                EnableInClassList(StyleNames.PlateDull, value);
                Face.style.translate = value ? new Translate(0f, _depth) : StyleKeyword.Null;
            }
        }

        /// <summary>Whether the plate's press is silent: what it does has a sound of its own, or it does nothing now.</summary>
        public bool IsQuiet { get; set; }

        /// <summary>Lets no press reach the plate any more, though it looks as before: it is held while an answer is awaited.</summary>
        internal void TakeNoPress()
        {
            pickingMode = PickingMode.Ignore;
            Face.pickingMode = PickingMode.Ignore;
        }

        /// <summary>Does what a press does, as the development builds' captures run presses a plate.</summary>
        internal void ScriptPress() => Press();

        /// <summary>Sets the plate's tone (its colours), taking any other tone off.</summary>
        public void SetTone(PlateTone tone)
        {
            string toneClass = ClassOf(tone);
            foreach (string each in StyleNames.Tones)
            {
                EnableInClassList(each, each == toneClass);
            }
        }

        private void Press()
        {
            if (IsDull)
            {
                return;
            }

            if (!IsQuiet)
            {
                Classed.TellOfAPress(this);
            }

            _clicked?.Invoke();
        }

        private static string ClassOf(PlateTone tone) => tone switch
        {
            PlateTone.Dark => StyleNames.ToneDark,
            PlateTone.Accent => StyleNames.ToneAccent,
            PlateTone.On => StyleNames.ToneOn,
            PlateTone.Raised => StyleNames.ToneRaised,
            PlateTone.Panel => StyleNames.TonePanel,
            _ => throw new ArgumentOutOfRangeException(nameof(tone), "A plate has no class for this tone."),
        };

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
                SoftShadow.Draw(context, new Rect(0f, 0f, width, height + _depth), new Vector2(0f, _dropY), _dropBlur, _drop);
            }

            if (_base.a > 0f && _depth > 0)
            {
                _outline.Write(_corners, new Rect(0f, _depth, width, height));
                Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _base);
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

        private readonly Vector2[] _corners = new Vector2[PlateOutline.PointCount];
        private readonly Vector2[] _band = new Vector2[4];
        private readonly Vector2[] _deepGleam = new Vector2[6];
        private readonly PlateOutline _outline;
        private Color _face;
        private Color _gleam;
        private float _gleamDepth;
        private Color _ring;

        public PlateFace(PlateOutline outline)
        {
            _outline = outline;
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

            Vector2 origin = Vector2.zero;
            float left = _outline.Left;
            float right = _outline.Right;
            _outline.Write(_corners, new Rect(0f, 0f, width, height));
            Shapes.FillPolygon(context, _corners, _corners.Length, origin, _face);
            if (_gleam.a > 0f && _gleamDepth > 0f)
            {
                if (_gleamDepth > Mathf.Min(left, right))
                {
                    // Deeper than the chamfer: the face's own outline down to the gleam's depth, so the cut corners stay clear.
                    float d = Mathf.Min(_gleamDepth, height);
                    _deepGleam[0] = new Vector2(left, 0f);
                    _deepGleam[1] = new Vector2(width - right, 0f);
                    _deepGleam[2] = new Vector2(width, right);
                    _deepGleam[3] = new Vector2(width, d);
                    _deepGleam[4] = new Vector2(0f, d);
                    _deepGleam[5] = new Vector2(0f, left);
                    Shapes.FillPolygon(context, _deepGleam, 6, origin, _gleam);
                }
                else
                {
                    float d = _gleamDepth;
                    _band[0] = new Vector2(left, 0f);
                    _band[1] = new Vector2(width - right, 0f);
                    _band[2] = new Vector2(width - right + d, d);
                    _band[3] = new Vector2(left - d, d);
                    Shapes.FillPolygon(context, _band, 4, origin, _gleam);
                }
            }

            if (_ring.a > 0f)
            {
                DrawRing(context, width, height);
            }
        }

        /// <summary>
        /// The ring inside the face's edge, as the prototype's inset box shadow draws it under the plate's clip: a band
        /// along each straight edge, its ends cut along the chamfers, so that the cut corners show no ring. No plate with a
        /// nose is picked, so the ring takes the corners at both sides as cut alike.
        /// </summary>
        private void DrawRing(MeshGenerationContext context, float w, float h)
        {
            const float r = RingWidth;
            float top = _outline.Right;
            float bottom = _outline.IsSquareAtTheFoot ? 0f : _outline.Right;
            Band(context, new Vector2(top, 0f), new Vector2(w - top, 0f), new Vector2(w - top + r, r), new Vector2(top - r, r));
            Band(context, new Vector2(Mathf.Max(0f, bottom - r), h - r), new Vector2(Mathf.Min(w, w - bottom + r), h - r), new Vector2(w - bottom, h), new Vector2(bottom, h));
            Band(context, new Vector2(0f, top), new Vector2(r, top - r), new Vector2(r, Mathf.Min(h, h - bottom + r)), new Vector2(0f, h - bottom));
            Band(context, new Vector2(w - r, top - r), new Vector2(w, top), new Vector2(w, h - bottom), new Vector2(w - r, Mathf.Min(h, h - bottom + r)));
        }

        private void Band(MeshGenerationContext context, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            _band[0] = a;
            _band[1] = b;
            _band[2] = c;
            _band[3] = d;
            Shapes.FillPolygon(context, _band, 4, Vector2.zero, _ring);
        }
    }
}

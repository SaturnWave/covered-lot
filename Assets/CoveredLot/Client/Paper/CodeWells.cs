using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A friend's code on its ticket (docs/design-q198/pick/friend.css, ".code"): a well of ink for each letter, in the two
    /// groups in which the code is read and copied, one under the other.
    /// </summary>
    public sealed class CodeWells : VisualElement
    {
        private const int LettersInAGroup = 4;

        private readonly CodeWell[] _wells;

        /// <param name="letters">How many wells the code has.</param>
        public CodeWells(int letters)
        {
            AddToClassList(StyleNames.Wells);
            pickingMode = PickingMode.Ignore;
            _wells = new CodeWell[letters];
            VisualElement group = this;
            for (int at = 0; at < letters; at++)
            {
                if (at % LettersInAGroup == 0)
                {
                    group = Classed.Element(StyleNames.WellsGroup, PickingMode.Ignore);
                    Add(group);
                }

                _wells[at] = new CodeWell();
                group.Add(_wells[at]);
            }
        }

        /// <summary>Whether the wells have gone dull, as those of a code do that opens no duel.</summary>
        public bool IsDull
        {
            get => ClassListContains(StyleNames.WellsDull);
            set => EnableInClassList(StyleNames.WellsDull, value);
        }

        /// <summary>Shows these letters, one in each well, an empty string in a well with none.</summary>
        /// <param name="letters">As many as there are wells.</param>
        /// <param name="next">The well the next letter falls into, which has a red foot; None when none does.</param>
        public void Show(ReadOnlyArray<string> letters, Option<int> next)
        {
            if (letters.Count != _wells.Length)
            {
                throw new ArgumentException("A code has a letter, or none yet, for each of its wells.", nameof(letters));
            }

            for (int at = 0; at < _wells.Length; at++)
            {
                _wells[at].Print(letters[at]);
                _wells[at].EnableInClassList(StyleNames.WellNext, next == Option.Some(at));
            }
        }

        /// <summary>
        /// One letter's well: a cell with its corners cut, a shade along its head, and along the foot of the next letter's a
        /// red band. The sheet has their sizes, for each size of the paper, and their colours.
        /// </summary>
        private sealed class CodeWell : VisualElement
        {
            private static readonly CustomStyleProperty<Color> FaceProperty = new("--cl-letter-well");
            private static readonly CustomStyleProperty<Color> ShadeProperty = new("--cl-letter-shade");
            private static readonly CustomStyleProperty<Color> FootProperty = new("--cl-letter-foot");
            private static readonly CustomStyleProperty<float> CutProperty = new("--cl-letter-cut");
            private static readonly CustomStyleProperty<float> ShadeDepthProperty = new("--cl-letter-shade-depth");
            private static readonly CustomStyleProperty<float> FootDepthProperty = new("--cl-letter-foot-depth");

            private readonly Label _letter = Classed.Label(StyleNames.WellLetter, PickingMode.Ignore);
            private readonly Vector2[] _corners = new Vector2[8];
            private readonly Vector2[] _band = new Vector2[6];
            private Color _face = Color.clear;
            private Color _shade = Color.clear;
            private Color _foot = Color.clear;
            private float _cut;
            private float _shadeDepth;
            private float _footDepth;

            public CodeWell()
            {
                AddToClassList(StyleNames.Well);
                pickingMode = PickingMode.Ignore;
                Add(_letter);
                generateVisualContent += Draw;
                RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
            }

            public void Print(string letter) => _letter.text = letter;

            private void ReadStyle(CustomStyleResolvedEvent resolved)
            {
                ICustomStyle custom = resolved.customStyle;
                _face = custom.TryGetValue(FaceProperty, out Color face) ? face : Color.clear;
                _shade = custom.TryGetValue(ShadeProperty, out Color shade) ? shade : Color.clear;
                _foot = custom.TryGetValue(FootProperty, out Color foot) ? foot : Color.clear;
                _cut = custom.TryGetValue(CutProperty, out float cut) ? cut : 0f;
                _shadeDepth = custom.TryGetValue(ShadeDepthProperty, out float shadeDepth) ? shadeDepth : 0f;
                _footDepth = custom.TryGetValue(FootDepthProperty, out float footDepth) ? footDepth : 0f;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext context)
            {
                float width = layout.width;
                float height = layout.height;
                if (!(width > 0f) || !(height > 0f))
                {
                    return;
                }

                Shapes.Octagon(_corners, 0f, 0f, width, height, _cut);
                Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _face);
                FillBand(context, edge: 0f, inner: _shadeDepth, _shade);
                FillBand(context, edge: height, inner: height - _footDepth, _foot);
            }

            /// <summary>A band along the well's head or foot, its ends as the cut corners leave them.</summary>
            /// <param name="edge">Where the head or the foot lies.</param>
            /// <param name="inner">Where the band ends inside the well.</param>
            private void FillBand(MeshGenerationContext context, float edge, float inner, Color colour)
            {
                if (inner == edge)
                {
                    return;
                }

                float right = layout.width;
                float cutPassed = Mathf.Min(Mathf.Abs(inner - edge), _cut);
                float cutLeft = _cut - cutPassed;
                float cutEnd = Mathf.MoveTowards(edge, inner, cutPassed);
                _band[0] = new Vector2(_cut, edge);
                _band[1] = new Vector2(right - _cut, edge);
                _band[2] = new Vector2(right - cutLeft, cutEnd);
                _band[3] = new Vector2(right - cutLeft, inner);
                _band[4] = new Vector2(cutLeft, inner);
                _band[5] = new Vector2(cutLeft, cutEnd);
                Shapes.FillPolygon(context, _band, _band.Length, Vector2.zero, colour);
            }
        }
    }
}

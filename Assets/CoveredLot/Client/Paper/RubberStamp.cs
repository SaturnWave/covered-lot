using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A rubber stamp to press, seen a little from above (Q232; docs/design-q198/pick/result.html, "rubber"): a handle in the
    /// tarps' colours on a dark block with a ready-made line on its front, the black rubber under the block, and its shadow on
    /// the paper. Pressed, the block goes down on the rubber. It is drawn for a box 129 wide, and as much larger as its own.
    /// </summary>
    internal sealed class RubberStamp : VisualElement
    {
        private const float DrawnWidth = 129f;
        private const float Middle = DrawnWidth / 2f;

        /// <summary>The block's front: where it begins, how high it is, and how far its corners are cut.</summary>
        private const float FrontTop = 43f;
        private const float FrontHeight = 44f;
        private const float Cut = 8f;

        /// <summary>The far edge of the block's top, and where its two slopes bend toward it.</summary>
        private const float Back = FrontTop - 9f;
        private const float Bend = FrontTop + Cut - 9f;
        private const float BendIn = 4f;

        private static readonly Vector2[] Shadow = OctagonAt(9f, FrontTop + 14f, DrawnWidth - 6f, FrontHeight - 5f, Cut);
        private static readonly Vector2[] Rubber = OctagonAt(4f, FrontTop + 6f, DrawnWidth - 8f, FrontHeight - 1f, Cut - 1f);
        private static readonly Vector2[] Front = OctagonAt(0f, FrontTop, DrawnWidth, FrontHeight, Cut);
        private static readonly Vector2[] FrontLight = Turned(FrontTop, DrawnWidth - (2f * Cut), FrontTop + 1.5f, DrawnWidth - (2f * Cut) + 3f);

        private static readonly Vector2[] Top =
        {
            new(0f, FrontTop + Cut), new(BendIn, Bend), new(Cut + BendIn, Back),
            new(DrawnWidth - Cut - BendIn, Back), new(DrawnWidth - BendIn, Bend), new(DrawnWidth, FrontTop + Cut),
        };

        private static readonly Vector2[] LeftSlope =
        {
            new(0f, FrontTop + Cut), new(BendIn, Bend), new(Cut + BendIn, Back), new(Cut, FrontTop),
        };

        private static readonly Vector2[] RightSlope =
        {
            new(DrawnWidth, FrontTop + Cut), new(DrawnWidth - BendIn, Bend), new(DrawnWidth - Cut - BendIn, Back), new(DrawnWidth - Cut, FrontTop),
        };

        /// <summary>The handle's shadow on the block, at its right.</summary>
        private static readonly Vector2[] HandleShadow = { new(Middle + 17f, 36f), new(Middle + 21f, 37f), new(Middle + 25f, 41f), new(Middle + 17f, 41f) };

        /// <summary>The handle, turned on a lathe, from its foot on the block up: the foot, the leg over it, the neck, and the knob's underside, rim and top.</summary>
        private static readonly Vector2[] HandleFoot = Turned(36f, 34f, 40f, 34f);
        private static readonly Vector2[] HandleLeg = Turned(30f, 18f, 36f, 34f);
        private static readonly Vector2[] HandleNeck = Turned(22f, 14f, 30f, 18f);
        private static readonly Vector2[] KnobUnder = Turned(15f, 38f, 23f, 18f);
        private static readonly Vector2[] KnobRim = Turned(7f, 38f, 15f, 38f);
        private static readonly Vector2[] KnobTop = Turned(0f, 22f, 7f, 38f);

        private readonly Ink _ink;
        private readonly Vector2[] _corners = new Vector2[8];

        /// <summary>What goes down with a press: the block with its handle, and the words on its front.</summary>
        private readonly VisualElement _block = Classed.Element(StyleNames.RubberBlock, PickingMode.Ignore);

        private RubberInk _rubber;

        public RubberStamp(Ink ink, Action pressed)
        {
            _ink = ink;
            AddToClassList(StyleNames.Rubber);
            Add(_block);
            Classed.OpenByAPress(this, pressed);
            generateVisualContent += DrawUnderTheBlock;
            _block.generateVisualContent += DrawTheBlock;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        /// <summary>Prints these words on the block's front, one under the other; one alone is printed a little larger.</summary>
        public void Say(ReadOnlyArray<string> words)
        {
            _block.Clear();
            foreach (string word in words)
            {
                _block.Add(PaperText.Print(StyleNames.RubberWord, word));
            }

            EnableInClassList(StyleNames.RubberSingle, words.Count == 1);
        }

        private static Vector2[] OctagonAt(float x, float y, float width, float height, float cut)
        {
            var corners = new Vector2[8];
            Shapes.Octagon(corners, x, y, width, height, cut);
            return corners;
        }

        /// <summary>A shape as wide on either side of the stamp's middle: so wide at its top, and so wide at its foot.</summary>
        private static Vector2[] Turned(float top, float topWidth, float foot, float footWidth) => new Vector2[]
        {
            new(Middle - (topWidth / 2f), top), new(Middle + (topWidth / 2f), top), new(Middle + (footWidth / 2f), foot), new(Middle - (footWidth / 2f), foot),
        };

        private void ReadStyle(CustomStyleResolvedEvent resolved)
        {
            _rubber = RubberInk.Of(resolved.customStyle);
            MarkDirtyRepaint();
            _block.MarkDirtyRepaint();
        }

        private void DrawUnderTheBlock(MeshGenerationContext context)
        {
            Fill(context, Shadow, _rubber.Shadow);
            Fill(context, Rubber, _rubber.Foot);
        }

        private void DrawTheBlock(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Fill(context, Top, _rubber.Top);
            Fill(context, LeftSlope, _rubber.Left);
            Fill(context, RightSlope, _rubber.Right);
            Fill(context, HandleShadow, _ink.Shadow30);
            Fill(context, HandleFoot, _ink.TarpFold);
            Fill(context, HandleLeg, _ink.Tarp);
            Fill(context, HandleNeck, _ink.TarpSide);
            Fill(context, KnobUnder, _ink.RopeBack);
            Fill(context, KnobRim, _ink.TarpFold);
            Fill(context, KnobTop, _ink.Tarp);
            Fill(context, Front, _rubber.Face);
            Fill(context, FrontLight, _rubber.Light);
        }

        /// <summary>Fills a shape of the drawing at the size of the stamp's box.</summary>
        private void Fill(MeshGenerationContext context, Vector2[] drawn, Color colour)
        {
            float scale = layout.width / DrawnWidth;
            if (!(scale > 0f))
            {
                return;
            }

            for (int index = 0; index < drawn.Length; index++)
            {
                _corners[index] = drawn[index] * scale;
            }

            Shapes.FillPolygon(context, _corners, drawn.Length, Vector2.zero, colour);
        }
    }
}

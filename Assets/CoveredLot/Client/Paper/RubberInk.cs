using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>The colours of a rubber stamp's block, of the rubber under it and of its shadow on the paper, as the sheet gives them for the stamp's class.</summary>
    internal readonly struct RubberInk
    {
        private static readonly CustomStyleProperty<Color> FaceProperty = new("--cl-rubber-face");
        private static readonly CustomStyleProperty<Color> LightProperty = new("--cl-rubber-light");
        private static readonly CustomStyleProperty<Color> TopProperty = new("--cl-rubber-top");
        private static readonly CustomStyleProperty<Color> LeftProperty = new("--cl-rubber-left");
        private static readonly CustomStyleProperty<Color> RightProperty = new("--cl-rubber-right");
        private static readonly CustomStyleProperty<Color> FootProperty = new("--cl-rubber-foot");
        private static readonly CustomStyleProperty<Color> ShadowProperty = new("--cl-rubber-shadow");

        private RubberInk(Color face, Color light, Color top, Color left, Color right, Color foot, Color shadow)
        {
            Face = face;
            Light = light;
            Top = top;
            Left = left;
            Right = right;
            Foot = foot;
            Shadow = shadow;
        }

        /// <summary>The block's front, which has the line on it.</summary>
        public Color Face { get; }

        /// <summary>The line of light along the front's upper edge.</summary>
        public Color Light { get; }

        /// <summary>The block's top, and its slopes at the left and at the right.</summary>
        public Color Top { get; }

        public Color Left { get; }

        public Color Right { get; }

        /// <summary>The rubber under the block.</summary>
        public Color Foot { get; }

        /// <summary>The shadow on the paper.</summary>
        public Color Shadow { get; }

        public static RubberInk Of(ICustomStyle style) => new(
            face: Read(style, FaceProperty),
            light: Read(style, LightProperty),
            top: Read(style, TopProperty),
            left: Read(style, LeftProperty),
            right: Read(style, RightProperty),
            foot: Read(style, FootProperty),
            shadow: Read(style, ShadowProperty));

        private static Color Read(ICustomStyle style, CustomStyleProperty<Color> property) =>
            style.TryGetValue(property, out Color colour) ? colour : Color.clear;
    }
}

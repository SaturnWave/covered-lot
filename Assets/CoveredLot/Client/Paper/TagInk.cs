using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The colours a league band's tag is cut from, small beside a name or hanging large: the sheet gives them by the band's
    /// class (<c>StyleNames.Of(LeagueBand)</c>), which gives its print's colour too.
    /// </summary>
    internal readonly struct TagInk
    {
        private static readonly CustomStyleProperty<Color> FaceProperty = new("--cl-tag-face");
        private static readonly CustomStyleProperty<Color> BaseProperty = new("--cl-tag-base");
        private static readonly CustomStyleProperty<Color> LightProperty = new("--cl-tag-light");
        private static readonly CustomStyleProperty<Color> HoleProperty = new("--cl-tag-hole");

        private TagInk(Color face, Color side, Color light, Color hole)
        {
            Face = face;
            Side = side;
            Light = light;
            Hole = hole;
        }

        public Color Face { get; }

        /// <summary>The tag's thickness under its face.</summary>
        public Color Side { get; }

        /// <summary>The line of light along the small tag's top edge.</summary>
        public Color Light { get; }

        /// <summary>The small tag's hole.</summary>
        public Color Hole { get; }

        public static TagInk Of(ICustomStyle style) => new(
            Read(style, FaceProperty),
            Read(style, BaseProperty),
            Read(style, LightProperty),
            Read(style, HoleProperty));

        private static Color Read(ICustomStyle style, CustomStyleProperty<Color> property) =>
            style.TryGetValue(property, out Color colour) ? colour : Color.clear;
    }
}

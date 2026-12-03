using System;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The colours of the design's drawn shapes (Covered Lot v2), read from CoveredLot.uss: the Client constructs no colour
    /// (ClientRules), so each colour is a custom property on the screens' root (`.cl-screen`), which the root resolves once
    /// its style is computed and hands to every drawn element. A drawn element draws nothing until the ink is resolved, so
    /// a frame before the first style pass shows no shape in a colour the sheet does not give.
    /// </summary>
    public sealed class Ink
    {
        private static readonly CustomStyleProperty<Color>[] SwatchTops =
        {
            Property("red"), Property("blue"), Property("yellow"), Property("green"), Property("pink"), Property("orange"),
        };

        private static readonly CustomStyleProperty<Color>[] SwatchSides =
        {
            Property("red-side"), Property("blue-side"), Property("yellow-side"), Property("green-side"), Property("pink-side"), Property("orange-side"),
        };

        private readonly Color[] _tops = new Color[6];
        private readonly Color[] _sides = new Color[6];

        /// <summary>Whether the colours are read from the sheet; until then every colour is clear.</summary>
        public bool IsResolved { get; private set; }

        public Color Cream { get; private set; }

        public Color Accent { get; private set; }

        public Color AccentBase { get; private set; }

        /// <summary>The colour marks and the tags' numbers are printed in.</summary>
        public Color Mark { get; private set; }

        public Color Ink900 { get; private set; }

        public Color White { get; private set; }

        public Color Tarp { get; private set; }

        public Color TarpSide { get; private set; }

        public Color TarpFold { get; private set; }

        public Color TarpStitch { get; private set; }

        public Color Tape { get; private set; }

        public Color SlabTop { get; private set; }

        public Color SlabFace { get; private set; }

        public Color SlabRim { get; private set; }

        public Color SlabLip { get; private set; }

        public Color SlabLine { get; private set; }

        public Color SlabDash { get; private set; }

        public Color PillarTop { get; private set; }

        public Color PillarSide { get; private set; }

        public Color PillarRing { get; private set; }

        public Color Hazard { get; private set; }

        public Color RailFace { get; private set; }

        public Color RailTop { get; private set; }

        public Color RailRim { get; private set; }

        public Color Well { get; private set; }

        public Color WellShade { get; private set; }

        public Color WellLip { get; private set; }

        public Color FlashSide { get; private set; }

        public Color BevelTop { get; private set; }

        public Color BevelClear { get; private set; }

        public Color BevelBottom { get; private set; }

        public Color Shadow22 { get; private set; }

        public Color Shadow28 { get; private set; }

        public Color Shadow32 { get; private set; }

        public Color Shadow35 { get; private set; }

        public Color Shadow38 { get; private set; }

        public Color Shadow40 { get; private set; }

        public Color Shadow50 { get; private set; }

        public Color Shadow60 { get; private set; }

        public Color Dust { get; private set; }

        public Color GhostLine { get; private set; }

        public Color CreamFaint { get; private set; }

        public Color Plate { get; private set; }

        public Color PlateHover { get; private set; }

        public Color PlateBase { get; private set; }

        public Color PlatePressedBase { get; private set; }

        public Color Panel { get; private set; }

        public Color PanelRaised { get; private set; }

        public Color PanelRaisedHover { get; private set; }

        public Color AccentHover { get; private set; }

        public Color Gleam10 { get; private set; }

        public Color Gleam12 { get; private set; }

        public Color Gleam14 { get; private set; }

        public Color Gleam16 { get; private set; }

        public Color Gleam28 { get; private set; }

        public Color Gleam30 { get; private set; }

        public Color Dim { get; private set; }

        public Color Ticket { get; private set; }

        public Color TicketDash { get; private set; }

        public Color CodeCell { get; private set; }

        public Color BackdropGlow { get; private set; }

        public Color BackdropMid { get; private set; }

        public Color BackdropEdge { get; private set; }

        public Color PlayGlow { get; private set; }

        public Color OutlineStar { get; private set; }

        public Color RulesBlueSide { get; private set; }

        public Color RulesGreenSide { get; private set; }

        /// <summary>The top colour of a piece of this swatch.</summary>
        public Color TopOf(Swatch swatch) => _tops[IndexOf(swatch)];

        /// <summary>The colour of a piece's side face: its top's colour 42% darker, as the prototype's shade(hex, -0.42).</summary>
        public Color SideOf(Swatch swatch) => _sides[IndexOf(swatch)];

        /// <summary>Reads every colour from the element's resolved custom properties; says whether all of them were there.</summary>
        public bool Resolve(ICustomStyle style)
        {
            bool all = true;
            for (int index = 0; index < SwatchTops.Length; index++)
            {
                all &= Read(style, SwatchTops[index], out _tops[index]);
                all &= Read(style, SwatchSides[index], out _sides[index]);
            }

            Cream = Get(style, "cream", ref all);
            Accent = Get(style, "accent", ref all);
            AccentBase = Get(style, "accent-base", ref all);
            AccentHover = Get(style, "accent-hover", ref all);
            Mark = Get(style, "mark", ref all);
            Ink900 = Get(style, "ink", ref all);
            White = Get(style, "white", ref all);
            Tarp = Get(style, "tarp", ref all);
            TarpSide = Get(style, "tarp-side", ref all);
            TarpFold = Get(style, "tarp-fold", ref all);
            TarpStitch = Get(style, "tarp-stitch", ref all);
            Tape = Get(style, "tape", ref all);
            SlabTop = Get(style, "slab-top", ref all);
            SlabFace = Get(style, "slab-face", ref all);
            SlabRim = Get(style, "slab-rim", ref all);
            SlabLip = Get(style, "slab-lip", ref all);
            SlabLine = Get(style, "slab-line", ref all);
            SlabDash = Get(style, "slab-dash", ref all);
            PillarTop = Get(style, "pillar-top", ref all);
            PillarSide = Get(style, "pillar-side", ref all);
            PillarRing = Get(style, "pillar-ring", ref all);
            Hazard = Get(style, "hazard", ref all);
            RailFace = Get(style, "rail-face", ref all);
            RailTop = Get(style, "rail-top", ref all);
            RailRim = Get(style, "rail-rim", ref all);
            Well = Get(style, "well", ref all);
            WellShade = Get(style, "well-shade", ref all);
            WellLip = Get(style, "well-lip", ref all);
            FlashSide = Get(style, "flash-side", ref all);
            BevelTop = Get(style, "bevel-top", ref all);
            BevelClear = Get(style, "bevel-clear", ref all);
            BevelBottom = Get(style, "bevel-bottom", ref all);
            Shadow22 = Get(style, "shadow-22", ref all);
            Shadow28 = Get(style, "shadow-28", ref all);
            Shadow32 = Get(style, "shadow-32", ref all);
            Shadow35 = Get(style, "shadow-35", ref all);
            Shadow38 = Get(style, "shadow-38", ref all);
            Shadow40 = Get(style, "shadow-40", ref all);
            Shadow50 = Get(style, "shadow-50", ref all);
            Shadow60 = Get(style, "shadow-60", ref all);
            Dust = Get(style, "dust", ref all);
            GhostLine = Get(style, "ghost-line", ref all);
            CreamFaint = Get(style, "cream-faint", ref all);
            Plate = Get(style, "plate", ref all);
            PlateHover = Get(style, "plate-hover", ref all);
            PlateBase = Get(style, "plate-base", ref all);
            PlatePressedBase = Get(style, "plate-on-base", ref all);
            Panel = Get(style, "panel", ref all);
            PanelRaised = Get(style, "panel-raised", ref all);
            PanelRaisedHover = Get(style, "panel-raised-hover", ref all);
            Gleam10 = Get(style, "gleam-10", ref all);
            Gleam12 = Get(style, "gleam-12", ref all);
            Gleam14 = Get(style, "gleam-14", ref all);
            Gleam16 = Get(style, "gleam-16", ref all);
            Gleam28 = Get(style, "gleam-28", ref all);
            Gleam30 = Get(style, "gleam-30", ref all);
            Dim = Get(style, "dim", ref all);
            Ticket = Get(style, "ticket", ref all);
            TicketDash = Get(style, "ticket-dash", ref all);
            CodeCell = Get(style, "code-cell", ref all);
            BackdropGlow = Get(style, "backdrop-glow", ref all);
            BackdropMid = Get(style, "backdrop-mid", ref all);
            BackdropEdge = Get(style, "backdrop-edge", ref all);
            PlayGlow = Get(style, "play-glow", ref all);
            OutlineStar = Get(style, "outline-star", ref all);
            RulesBlueSide = Get(style, "rules-blue-side", ref all);
            RulesGreenSide = Get(style, "rules-green-side", ref all);
            IsResolved = all;
            return all;
        }

        private static CustomStyleProperty<Color> Property(string name) => new("--cl-" + name);

        private static bool Read(ICustomStyle style, CustomStyleProperty<Color> property, out Color colour) => style.TryGetValue(property, out colour);

        private static Color Get(ICustomStyle style, string name, ref bool all)
        {
            all &= style.TryGetValue(Property(name), out Color colour);
            return colour;
        }

        private static int IndexOf(Swatch swatch) => swatch switch
        {
            Swatch.Red => 0,
            Swatch.Blue => 1,
            Swatch.Yellow => 2,
            Swatch.Green => 3,
            Swatch.Pink => 4,
            Swatch.Orange => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(swatch), "The ink has no colour for this swatch."),
        };
    }
}

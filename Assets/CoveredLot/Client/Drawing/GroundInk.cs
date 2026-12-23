using System;
using UnityEngine;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The colours of a lot's ground: the slab the pieces stand on. They are all that a skin changes (Q107), so each skin has
    /// its own six in the sheet, and nothing else of the lot asks which skin it has.
    /// </summary>
    public sealed class GroundInk
    {
        /// <summary>The ground of a sheet that is not read yet: every colour is clear.</summary>
        internal static readonly GroundInk Unread = new();

        private GroundInk()
        {
        }

        /// <summary>The slab's top.</summary>
        public Color Top { get; private set; }

        /// <summary>The slab's thickness, seen under its top.</summary>
        public Color Face { get; private set; }

        /// <summary>The light along the top's far edge.</summary>
        public Color Rim { get; private set; }

        /// <summary>The line between the top and the thickness under it.</summary>
        public Color Lip { get; private set; }

        /// <summary>The lines between the cells.</summary>
        public Color Line { get; private set; }

        /// <summary>The dashes round the lot.</summary>
        public Color Dash { get; private set; }

        /// <summary>Reads the six colours, each by the name it has among a skin's.</summary>
        internal static GroundInk Read(Func<string, Color> colourOf) => new()
        {
            Top = colourOf("top"),
            Face = colourOf("face"),
            Rim = colourOf("rim"),
            Lip = colourOf("lip"),
            Line = colourOf("line"),
            Dash = colourOf("dash"),
        };
    }
}

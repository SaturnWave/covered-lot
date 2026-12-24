using System;
using System.Linq;
using CoveredLot.Core.Shop;
using UnityEngine;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The colours of a lot's ground: the slab the pieces stand on. They are all that a skin changes (Q107), so each skin has
    /// its own in the sheet, and nothing else of the lot asks which skin it has. A ground of the Daily Lot has a pattern on its
    /// top besides (<see cref="Grounds.GroundPatterns"/>), in tones of its own.
    /// </summary>
    public sealed class GroundInk
    {
        /// <summary>The ground of a sheet that is not read yet: every colour is clear.</summary>
        internal static readonly GroundInk Unread = new();

        /// <summary>What the sheet calls the tones of a pattern, as many as the richest one has.</summary>
        private static readonly string[] ToneNames =
        {
            "tone-1", "tone-2", "tone-3", "tone-4", "tone-5", "tone-6", "tone-7", "tone-8", "tone-9", "tone-10", "tone-11",
        };

        private Color[] _tones = Array.Empty<Color>();

        private GroundInk()
        {
        }

        /// <summary>The skin whose ground it is.</summary>
        public LotSkin Skin { get; private set; } = LotSkin.Concrete;

        /// <summary>The slab's top. Under a pattern it is what shows between the pattern's stones or boards.</summary>
        public Color Top { get; private set; }

        /// <summary>One tone for the whole ground, where small words lie on it or it is too small for its pattern: the top's, if it has none.</summary>
        public Color Flat { get; private set; }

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

        /// <summary>Whether the slab's top has a pattern on it.</summary>
        internal bool HasPattern => _tones.Length > 0;

        /// <summary>A tone of the pattern on the slab's top, counted from 0.</summary>
        internal Color ToneOf(int index) => _tones[index];

        /// <summary>Reads the colours, each by the name it has among a skin's.</summary>
        /// <param name="skin">The skin whose ground it is.</param>
        /// <param name="tones">How many tones its pattern has: none for a ground of one flat colour.</param>
        /// <param name="colourOf">Gives the colour of a name.</param>
        internal static GroundInk Read(LotSkin skin, int tones, Func<string, Color> colourOf)
        {
            Color top = colourOf("top");
            return new GroundInk
            {
                Skin = skin,
                _tones = ToneNames.Take(tones).Select(colourOf).ToArray(),
                Flat = tones > 0 ? colourOf("flat") : top,
                Top = top,
                Face = colourOf("face"),
                Rim = colourOf("rim"),
                Lip = colourOf("lip"),
                Line = colourOf("line"),
                Dash = colourOf("dash"),
            };
        }
    }
}

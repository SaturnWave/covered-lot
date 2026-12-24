using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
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

        /// <summary>What the sheet calls each skin's colours, and how many tones its ground's pattern has, in the order of <see cref="IndexOf(LotSkin)"/>.</summary>
        private static readonly (LotSkin Skin, string Name, int Tones)[] Skins =
        {
            (LotSkin.Concrete, "concrete", 0), (LotSkin.Slate, "slate", 0), (LotSkin.Asphalt, "asphalt", 0),
            (LotSkin.Sandstone, "sandstone", 0), (LotSkin.Brick, "brick", 0),
            (LotSkin.Cobble, "cobble", 7), (LotSkin.Timber, "timber", 11), (LotSkin.Marble, "marble", 6), (LotSkin.Brass, "brass", 7),
        };

        /// <summary>The facets that a tarp folded back over itself falls in, from its head to its foot.</summary>
        private static readonly CustomStyleProperty<Color>[] TarpFacets =
        {
            Property("tarp-facet-1"), Property("tarp-facet-2"), Property("tarp-facet-3"), Property("tarp-facet-4"),
        };

        private readonly Color[] _tops = new Color[6];
        private readonly Color[] _sides = new Color[6];
        private readonly Color[] _tarpFacets = new Color[4];
        private readonly GroundInk[] _grounds = Skins.Select(_ => GroundInk.Unread).ToArray();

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

        /// <summary>The skin whose ground lies under every lot of the game: the player's, and the one every player has until it is known.</summary>
        public LotSkin Laid { get; private set; } = LotSkin.Concrete;

        /// <summary>The ground under every lot of the game.</summary>
        public GroundInk Ground => GroundOf(Laid);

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

        public Color Shadow18 { get; private set; }

        public Color Shadow22 { get; private set; }

        public Color Shadow24 { get; private set; }

        public Color Shadow25 { get; private set; }

        public Color Shadow26 { get; private set; }

        public Color Shadow28 { get; private set; }

        public Color Shadow30 { get; private set; }

        public Color Shadow32 { get; private set; }

        public Color Shadow34 { get; private set; }

        public Color Shadow35 { get; private set; }

        public Color Shadow38 { get; private set; }

        public Color Shadow40 { get; private set; }

        public Color Shadow42 { get; private set; }

        public Color Shadow50 { get; private set; }

        public Color Dust { get; private set; }

        public Color GhostLine { get; private set; }

        public Color Gleam30 { get; private set; }

        public Color Gleam55 { get; private set; }

        public Color TicketDash { get; private set; }

        /// <summary>The printed dot of a day still to come, where a ticket counts more of them than it has room for rings.</summary>
        public Color DayToCome { get; private set; }

        /// <summary>The edge of a paper ticket, seen under it.</summary>
        public Color PaperSide { get; private set; }

        /// <summary>The same paper gone dull: the half of a duel that did not win.</summary>
        public Color DullPaper { get; private set; }

        /// <summary>The tear line between the two halves of a duel, which shows on both papers.</summary>
        public Color DarkTear { get; private set; }

        /// <summary>The dashes round a place that is still free, on the ground.</summary>
        public Color FreePlace { get; private set; }

        /// <summary>The place of a stub that is not printed yet, and the dashes around it.</summary>
        public Color FreeStub { get; private set; }

        public Color FreeStubLine { get; private set; }

        /// <summary>The underside of a tarp whose corner is turned back.</summary>
        public Color TarpUnder { get; private set; }

        /// <summary>The light along the fold that corner is turned over.</summary>
        public Color TarpTurn { get; private set; }

        /// <summary>The ring of a big tarp's eyelet.</summary>
        public Color EyeletRim { get; private set; }

        public Color EyeletHole { get; private set; }

        /// <summary>The paper's thickness at a punched hole's top.</summary>
        public Color HoleRim { get; private set; }

        /// <summary>The shade the paper throws on the ground seen through a hole.</summary>
        public Color HoleWall { get; private set; }

        /// <summary>The ring set round the hole a tag's rope goes through.</summary>
        public Color HoleRing { get; private set; }

        /// <summary>What is seen through that hole.</summary>
        public Color HoleDark { get; private set; }

        /// <summary>The paper of a life that is spent, in the light and in the shade of a fold, the edge of the shaded one, and the tear lines between lives.</summary>
        public Color SpentLight { get; private set; }

        public Color SpentShade { get; private set; }

        public Color SpentShadeSide { get; private set; }

        public Color SpentTear { get; private set; }

        /// <summary>The outline of the rope a tag hangs on.</summary>
        public Color RopeLine { get; private set; }

        /// <summary>The rope where it runs behind the tag; before it, it has the tarp's colour.</summary>
        public Color RopeBack { get; private set; }

        /// <summary>The side of a lump that a piece makes in the tarp over a covered lot.</summary>
        public Color LumpSide { get; private set; }

        public Color LumpTop { get; private set; }

        /// <summary>The line between two coins of a stack.</summary>
        public Color CoinEdge { get; private set; }

        public Color CoinBand { get; private set; }

        /// <summary>The dashes of a coin's place that is still empty.</summary>
        public Color CoinPlace { get; private set; }

        /// <summary>What shows through a closed tarp of the things under it: a thing's top, the front of a pile of coins, and a lot's slab.</summary>
        public Color RaisedTop { get; private set; }

        public Color RaisedFront { get; private set; }

        public Color RaisedSlab { get; private set; }

        /// <summary>The bay that the fail card holds over the full strip, nearer to the eye: its top, and the light on its edge.</summary>
        public Color NewBayTop { get; private set; }

        public Color NewBayRim { get; private set; }

        /// <summary>The board of the fail card's ad, and the light on its edge.</summary>
        public Color BoardTop { get; private set; }

        public Color BoardRim { get; private set; }

        /// <summary>The plate of a rescue that the player's gold does not reach.</summary>
        public Color RescueDull { get; private set; }

        /// <summary>A crease of a tarp folded together, its underside up.</summary>
        public Color TarpCrease { get; private set; }

        /// <summary>The same crease down the cloth's side.</summary>
        public Color TarpCreaseSide { get; private set; }

        /// <summary>The light along the hem of a tarp folded back over itself.</summary>
        public Color TarpEdge { get; private set; }

        /// <summary>The light of a big cloth's bevel, weaker than a piece's.</summary>
        public Color ClothBevelTop { get; private set; }

        /// <summary>The base under a cream plate or tag.</summary>
        public Color CreamBase { get; private set; }

        public Color CodeCell { get; private set; }

        public Color BackdropGlow { get; private set; }

        public Color BackdropMid { get; private set; }

        public Color BackdropEdge { get; private set; }

        public Color PlayGlow { get; private set; }

        public Color RulesBlueSide { get; private set; }

        public Color RulesGreenSide { get; private set; }

        /// <summary>The top colour of a piece of this swatch.</summary>
        public Color TopOf(Swatch swatch) => _tops[IndexOf(swatch)];

        /// <summary>The colour of a piece's side face: its top's colour 42% darker, as the prototype's shade(hex, -0.42).</summary>
        public Color SideOf(Swatch swatch) => _sides[IndexOf(swatch)];

        /// <summary>The colour of a facet of a tarp folded back over itself, counted from the fold's head: there are four, and a longer fold has them again.</summary>
        public Color TarpFacet(int facet) => _tarpFacets[facet % _tarpFacets.Length];

        /// <summary>The ground of a lot with this skin.</summary>
        public GroundInk GroundOf(LotSkin skin) => _grounds[IndexOf(skin)];

        /// <summary>Lays this skin's ground under every lot of the game. What is drawn already keeps the last one's until it is drawn again.</summary>
        public void Lay(LotSkin skin) => Laid = skin;

        /// <summary>
        /// Reads every colour from the element's resolved custom properties, and gives the names of those the sheet lacks:
        /// none once the ink is resolved. While one is missing the ink stays unresolved and every drawn shape draws nothing,
        /// so the screen host logs the names.
        /// </summary>
        public IReadOnlyList<string> Resolve(ICustomStyle style)
        {
            var missing = new List<string>();
            for (int index = 0; index < SwatchTops.Length; index++)
            {
                _tops[index] = Get(style, SwatchTops[index], missing);
                _sides[index] = Get(style, SwatchSides[index], missing);
            }

            for (int facet = 0; facet < TarpFacets.Length; facet++)
            {
                _tarpFacets[facet] = Get(style, TarpFacets[facet], missing);
            }

            Cream = Get(style, "cream", missing);
            Accent = Get(style, "accent", missing);
            AccentBase = Get(style, "accent-base", missing);
            Mark = Get(style, "mark", missing);
            Ink900 = Get(style, "ink", missing);
            White = Get(style, "white", missing);
            Tarp = Get(style, "tarp", missing);
            TarpSide = Get(style, "tarp-side", missing);
            TarpFold = Get(style, "tarp-fold", missing);
            TarpStitch = Get(style, "tarp-stitch", missing);
            Tape = Get(style, "tape", missing);
            for (int index = 0; index < Skins.Length; index++)
            {
                (LotSkin skin, string its, int tones) = Skins[index];
                _grounds[index] = GroundInk.Read(skin, tones, name => Get(style, its + "-" + name, missing));
            }

            PillarTop = Get(style, "pillar-top", missing);
            PillarSide = Get(style, "pillar-side", missing);
            PillarRing = Get(style, "pillar-ring", missing);
            Hazard = Get(style, "hazard", missing);
            RailFace = Get(style, "rail-face", missing);
            RailTop = Get(style, "rail-top", missing);
            RailRim = Get(style, "rail-rim", missing);
            Well = Get(style, "well", missing);
            WellShade = Get(style, "well-shade", missing);
            WellLip = Get(style, "well-lip", missing);
            FlashSide = Get(style, "flash-side", missing);
            BevelTop = Get(style, "bevel-top", missing);
            BevelClear = Get(style, "bevel-clear", missing);
            BevelBottom = Get(style, "bevel-bottom", missing);
            Shadow18 = Get(style, "shadow-18", missing);
            Shadow22 = Get(style, "shadow-22", missing);
            Shadow24 = Get(style, "shadow-24", missing);
            Shadow25 = Get(style, "shadow-25", missing);
            Shadow26 = Get(style, "shadow-26", missing);
            Shadow28 = Get(style, "shadow-28", missing);
            Shadow30 = Get(style, "shadow-30", missing);
            Shadow32 = Get(style, "shadow-32", missing);
            Shadow34 = Get(style, "shadow-34", missing);
            Shadow35 = Get(style, "shadow-35", missing);
            Shadow38 = Get(style, "shadow-38", missing);
            Shadow40 = Get(style, "shadow-40", missing);
            Shadow42 = Get(style, "shadow-42", missing);
            Shadow50 = Get(style, "shadow-50", missing);
            Dust = Get(style, "dust", missing);
            GhostLine = Get(style, "ghost-line", missing);
            Gleam30 = Get(style, "gleam-30", missing);
            Gleam55 = Get(style, "gleam-55", missing);
            TicketDash = Get(style, "ticket-dash", missing);
            DayToCome = Get(style, "day-to-come", missing);
            PaperSide = Get(style, "paper-side", missing);
            DullPaper = Get(style, "dull-paper", missing);
            DarkTear = Get(style, "dark-tear", missing);
            FreePlace = Get(style, "free-place", missing);
            FreeStub = Get(style, "free-stub", missing);
            FreeStubLine = Get(style, "free-stub-line", missing);
            TarpUnder = Get(style, "tarp-under", missing);
            TarpTurn = Get(style, "tarp-turn", missing);
            EyeletRim = Get(style, "eyelet-rim", missing);
            EyeletHole = Get(style, "eyelet-hole", missing);
            HoleRim = Get(style, "hole-rim", missing);
            HoleWall = Get(style, "hole-wall", missing);
            HoleRing = Get(style, "hole-ring", missing);
            HoleDark = Get(style, "hole-dark", missing);
            SpentLight = Get(style, "spent-light", missing);
            SpentShade = Get(style, "spent-shade", missing);
            SpentShadeSide = Get(style, "spent-shade-side", missing);
            SpentTear = Get(style, "spent-tear", missing);
            RopeLine = Get(style, "rope-line", missing);
            RopeBack = Get(style, "rope-back", missing);
            LumpSide = Get(style, "lump-side", missing);
            LumpTop = Get(style, "lump-top", missing);
            CoinEdge = Get(style, "coin-edge", missing);
            CoinBand = Get(style, "coin-band", missing);
            CoinPlace = Get(style, "coin-place", missing);
            RaisedTop = Get(style, "raised-top", missing);
            RaisedFront = Get(style, "raised-front", missing);
            RaisedSlab = Get(style, "raised-slab", missing);
            NewBayTop = Get(style, "new-bay-top", missing);
            NewBayRim = Get(style, "new-bay-rim", missing);
            BoardTop = Get(style, "board-top", missing);
            BoardRim = Get(style, "board-rim", missing);
            RescueDull = Get(style, "rescue-dull", missing);
            TarpCrease = Get(style, "tarp-crease", missing);
            TarpCreaseSide = Get(style, "tarp-crease-side", missing);
            TarpEdge = Get(style, "tarp-edge", missing);
            ClothBevelTop = Get(style, "cloth-bevel-top", missing);
            CreamBase = Get(style, "plate-on-base", missing);
            CodeCell = Get(style, "code-cell", missing);
            BackdropGlow = Get(style, "backdrop-glow", missing);
            BackdropMid = Get(style, "backdrop-mid", missing);
            BackdropEdge = Get(style, "backdrop-edge", missing);
            PlayGlow = Get(style, "play-glow", missing);
            RulesBlueSide = Get(style, "rules-blue-side", missing);
            RulesGreenSide = Get(style, "rules-green-side", missing);
            IsResolved = missing.Count == 0;
            return missing;
        }

        private static CustomStyleProperty<Color> Property(string name) => new("--cl-" + name);

        private static Color Get(ICustomStyle style, string name, List<string> missing) => Get(style, Property(name), missing);

        /// <summary>The colour the property gives, or clear, its name then noted as missing.</summary>
        private static Color Get(ICustomStyle style, CustomStyleProperty<Color> property, List<string> missing)
        {
            if (!style.TryGetValue(property, out Color colour))
            {
                missing.Add(property.name);
            }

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

        private static int IndexOf(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => 0,
            LotSkin.Slate => 1,
            LotSkin.Asphalt => 2,
            LotSkin.Sandstone => 3,
            LotSkin.Brick => 4,
            LotSkin.Cobble => 5,
            LotSkin.Timber => 6,
            LotSkin.Marble => 7,
            LotSkin.Brass => 8,
            _ => throw new ArgumentOutOfRangeException(nameof(skin), "The ink has no ground for this skin."),
        };
    }
}

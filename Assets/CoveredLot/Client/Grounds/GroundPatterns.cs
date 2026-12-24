using System;
using System.Collections.Generic;
using CoveredLot.Core.Shop;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// The pattern of each ground. It takes a while to work out, a marble most of all, so the last few asked for are kept: a
    /// level's slab and the veil over it have the same, and so has a page that is drawn again.
    /// </summary>
    internal static class GroundPatterns
    {
        /// <summary>As many as one page of the game shows side by side: the Daily Lot's four grounds, the lot that has the one in use, and one to spare.</summary>
        internal const int MostKept = 6;

        /// <summary>Those kept, the one asked for last at the end.</summary>
        private static readonly List<Kept> Last = new();

        /// <summary>What the skin's ground has on a slab in this place; nothing for one of a single flat tone.</summary>
        public static GroundPattern Of(LotSkin skin, PatternPlace place)
        {
            int index = Last.FindIndex(kept => kept.Skin == skin && kept.Place.Equals(place));
            Kept pattern = index < 0 ? new Kept(skin, place, Made(skin, place)) : Last[index];
            if (index >= 0)
            {
                Last.RemoveAt(index);
            }
            else if (Last.Count == MostKept)
            {
                Last.RemoveAt(0);
            }

            Last.Add(pattern);
            return pattern.Pattern;
        }

        private static GroundPattern Made(LotSkin skin, PatternPlace place) => skin switch
        {
            LotSkin.Concrete or LotSkin.Slate or LotSkin.Asphalt or LotSkin.Sandstone or LotSkin.Brick => GroundPattern.None,
            LotSkin.Cobble => CobblePattern.On(place),
            LotSkin.Timber => TimberPattern.On(place),
            LotSkin.Marble => MarblePattern.On(place),
            LotSkin.Brass => BrassPattern.On(place),
            _ => throw new ArgumentOutOfRangeException(nameof(skin), "No pattern is known for this ground."),
        };

        private sealed class Kept
        {
            public Kept(LotSkin skin, PatternPlace place, GroundPattern pattern)
            {
                Skin = skin;
                Place = place;
                Pattern = pattern;
            }

            public LotSkin Skin { get; }

            public PatternPlace Place { get; }

            public GroundPattern Pattern { get; }
        }
    }
}

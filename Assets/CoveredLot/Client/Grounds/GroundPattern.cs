using System;
using System.Collections.Generic;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// What a ground of the Daily Lot has on its slab (docs/design-q198/pick/grounds.js): stones, boards, marble or brass, as flat
    /// shapes in the ground's own tones, the lowest layer first. It lies on the slab's top, under the light along the top's far
    /// edge, the lines between the cells and everything that stands there.
    /// </summary>
    internal sealed class GroundPattern
    {
        public GroundPattern(params PatternLayer[] layers) => Layers = layers;

        /// <summary>What a ground of one flat tone has: nothing.</summary>
        public static GroundPattern None { get; } = new(Array.Empty<PatternLayer>());

        public IReadOnlyList<PatternLayer> Layers { get; }
    }
}

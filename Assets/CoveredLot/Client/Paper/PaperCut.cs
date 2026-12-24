namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// How a ticket's paper is cut for its size, in units: its corners, the notches at its tear lines, how far from them the
    /// dashes start, and the shadow it throws. Closed set: a screen's own ticket, the one in the picture of a day that is
    /// shared, a sheet that runs on, a small one among other things, the one on a win's card, those the duels' lists are made
    /// of, and the stub that lies on a ground in the shop.
    /// </summary>
    public sealed class PaperCut
    {
        /// <summary>A ticket that is a screen of its own, or a slip over one (docs/design-q198/pick/a.css, ".pap").</summary>
        public static readonly PaperCut Large = new(corner: 14f, notch: 7f, tearInset: 11f, shadowDrop: 18f, shadowDeviation: 22f);

        /// <summary>The ticket in the picture SHARE sends (docs/design-q198/pick/share.css, ".share .pap").</summary>
        public static readonly PaperCut Shared = new(corner: 16f, notch: 8f, tearInset: 11f, shadowDrop: 18f, shadowDeviation: 22f);

        /// <summary>A continuous sheet, printed with a table (docs/design-q198/pick/a.css, ".sheet").</summary>
        public static readonly PaperCut Sheet = new(corner: 12f, notch: 7f, tearInset: 11f, shadowDrop: 18f, shadowDeviation: 22f);

        /// <summary>A ticket among other things, as on the home (docs/design-q198/pick/home.css, ".ent .pap").</summary>
        public static readonly PaperCut Small = new(corner: 11f, notch: 5f, tearInset: 8f, shadowDrop: 10f, shadowDeviation: 9f);

        /// <summary>What a win gave, across the edge of its card (docs/design-q198/pick/insight.css, ".earned .pap").</summary>
        public static readonly PaperCut Earned = new(corner: 10f, notch: 7f, tearInset: 11f, shadowDrop: 5f, shadowDeviation: 5f);

        /// <summary>The player's half of a duel that waits for a rival (docs/design-q198/pick/duel.css, ".halves .pap").</summary>
        public static readonly PaperCut Half = new(corner: 9f, notch: 4f, tearInset: 11f, shadowDrop: 8f, shadowDeviation: 8f);

        /// <summary>The two halves of a duel that is over, in the list (docs/design-q198/pick/duel.css, ".pr .pap").</summary>
        public static readonly PaperCut Pair = new(corner: 9f, notch: 4f, tearInset: 5f, shadowDrop: 8f, shadowDeviation: 8f);

        /// <summary>Those two halves as large as a wide window has them.</summary>
        public static readonly PaperCut LargePair = new(corner: 12f, notch: 6f, tearInset: 5f, shadowDrop: 8f, shadowDeviation: 8f);

        /// <summary>The stub on the page of one of the Daily Lot's grounds (docs/design-q198/pick/shop.css, ".stub").</summary>
        public static readonly PaperCut OnAGround = new(corner: 14f, notch: 7f, tearInset: 11f, shadowDrop: 10f, shadowDeviation: 11f);

        private PaperCut(float corner, float notch, float tearInset, float shadowDrop, float shadowDeviation)
        {
            Corner = corner;
            Notch = notch;
            TearInset = tearInset;
            ShadowDrop = shadowDrop;
            ShadowDeviation = shadowDeviation;
        }

        /// <summary>How far the paper's own corners are cut.</summary>
        public float Corner { get; }

        /// <summary>How far a stub's corner is cut where it meets another stub.</summary>
        public float Notch { get; }

        /// <summary>How far from the stub's corners its tear line starts and ends.</summary>
        public float TearInset { get; }

        /// <summary>How far under the paper its shadow lies.</summary>
        public float ShadowDrop { get; }

        /// <summary>How soft the shadow is.</summary>
        public float ShadowDeviation { get; }
    }
}

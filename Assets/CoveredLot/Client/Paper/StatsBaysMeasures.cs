using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Where the rail of the stats' bays, the pieces in them and their print lie, in units, in a place of any size
    /// (docs/design-q198/pick/stats.html, "bays"). The wells are as large as the place lets them be: across all of it, or, where
    /// it is low, as high as the print over and under them leaves room for. The pieces are as long as the counts they stand for,
    /// at the largest scale that leaves each its print.
    /// </summary>
    internal sealed class StatsBaysMeasures
    {
        /// <summary>
        /// The rail against one of its wells, which the design draws at 50: the gap between two, the rim round them all, and
        /// the face under it.
        /// </summary>
        private const float GapShare = 6f / 50f;
        private const float RimShare = 9f / 50f;
        private const float FaceShare = 7f / 50f;

        /// <summary>
        /// How deep the shade in a well is, how far over the well's foot a piece ends, and how wide a piece is: as long as that
        /// is the shortest one, as in the game's bays.
        /// </summary>
        private const float ShadeShare = 0.1f;
        private const float FootShare = 0.13f;
        private const float PieceShare = 0.84f;

        /// <summary>The size of the design's counts, at which the distances below are in units.</summary>
        private const float DesignCount = 30f;

        private const float UnderACount = 8f;
        private const float PennantHeight = 23f;
        private const float UnderThePennant = 6f;
        private const float PoleWidth = 5f;
        private const float OverTheWords = 15f;

        /// <summary>How much higher one of two short pieces stands than the other.</summary>
        private const float ShortStep = 8f;

        /// <summary>How high a count is and how high a word is, for each unit of their size.</summary>
        private const float CountHeight = 0.7f;
        private const float WordHeight = 0.73f;

        /// <summary>The bay par's flag flies over: its pole stands before it.</summary>
        private const int UnderTheFlag = 1;

        private readonly float _unit;
        private readonly float _countHeight;
        private readonly float _wordHeight;
        private readonly float _well;
        private readonly float _railTop;
        private readonly float _railFoot;
        private readonly float _pieceFoot;
        private readonly float _left;
        private readonly float[] _lengths;

        /// <param name="place">The size of the figure's place.</param>
        /// <param name="countSize">The size the counts are set in.</param>
        /// <param name="wordSize">The size the words under the bays are set in.</param>
        /// <param name="levels">How many levels each bay stands for, from the left.</param>
        public StatsBaysMeasures(Vector2 place, float countSize, float wordSize, IReadOnlyList<int> levels)
        {
            _unit = countSize / DesignCount;
            _countHeight = CountHeight * countSize;
            _wordHeight = WordHeight * wordSize;

            int bays = levels.Count;
            float railAcross = bays + ((bays - 1) * GapShare) + (2f * RimShare);
            const float railDown = 1f + (2f * RimShare);
            float underTheRail = (OverTheWords * _unit) + _wordHeight;
            float room = place.y - underTheRail - RoomOver(UnderTheFlag);
            _well = Mathf.Min(place.x / railAcross, room / (railDown + FaceShare));
            float railWidth = railAcross * _well;
            float railTop = place.y - underTheRail - ((railDown + FaceShare) * _well);
            Rail = new Rect((place.x - railWidth) / 2f, railTop, railWidth, railDown * _well);
            _railTop = Rail.yMin;
            _railFoot = Rail.yMax;
            _left = Rail.xMin + (RimShare * _well);
            _pieceFoot = _railFoot - ((RimShare + FootShare) * _well);
            _lengths = LengthsFor(levels);
        }

        /// <summary>The rail's top, and how much of its face shows under it.</summary>
        public Rect Rail { get; }

        public float Face => FaceShare * _well;

        public float WellShade => ShadeShare * _well;

        /// <summary>The flag's pole, from the rail's foot to over the counts beside it, between the first two wells.</summary>
        public Rect Pole
        {
            get
            {
                float width = PoleWidth * _unit;
                float middle = WellOf(UnderTheFlag).xMin - (GapShare * _well / 2f);
                float top = Mathf.Min(NoseOf(0) - RoomOver(0), NoseOf(UnderTheFlag) - RoomOver(UnderTheFlag));

                return new Rect(middle - (width / 2f), top, width, _railFoot - top);
            }
        }

        public Rect WellOf(int bay) => new(_left + (bay * (1f + GapShare) * _well), _railTop + (RimShare * _well), _well, _well);

        /// <summary>The top of the bay's piece, as long as its count says.</summary>
        public Rect PieceOf(int bay)
        {
            float width = PieceShare * _well;

            return new Rect(WellOf(bay).center.x - (width / 2f), _pieceFoot - _lengths[bay], width, _lengths[bay]);
        }

        /// <summary>The line of the bay's count, over its piece, or over the rail where the piece does not reach past it.</summary>
        public Rect CountOf(int bay) => LineOver(bay, NoseOf(bay) - (UnderACount * _unit) - _countHeight, _countHeight);

        /// <summary>The line of the bay's word, under the rail.</summary>
        public Rect WordOf(int bay) => LineOver(bay, _railFoot + Face + (OverTheWords * _unit), _wordHeight);

        /// <summary>A line in the middle of the bay, as wide as from one bay to the next.</summary>
        private Rect LineOver(int bay, float top, float height)
        {
            float width = (1f + GapShare) * _well;

            return new Rect(WellOf(bay).center.x - (width / 2f), top, width, height);
        }

        private float NoseOf(int bay) => Mathf.Min(_pieceFoot - _lengths[bay], _railTop);

        /// <summary>What a bay's piece has to leave free over it: its count, and in the bay under the flag the pennant too.</summary>
        private float RoomOver(int bay) => _countHeight + (UnderACount * _unit) + (bay == UnderTheFlag ? (PennantHeight + UnderThePennant) * _unit : 0f);

        /// <summary>
        /// The pieces' lengths, each its count's share. One that would be shorter than a piece is in the bays gets that length,
        /// and stands a step higher for each other one of a smaller count.
        /// </summary>
        private float[] LengthsFor(IReadOnlyList<int> levels)
        {
            float perLevel = levels.Select((count, bay) => (_pieceFoot - RoomOver(bay)) / Mathf.Max(1, count)).Min();
            float shortest = PieceShare * _well;

            return levels.Select(LengthOf).ToArray();

            float LengthOf(int count) => IsShort(count)
                ? shortest + (ShortStep * _unit * levels.Count(other => IsShort(other) && other < count))
                : Mathf.Max(shortest, count * perLevel);

            bool IsShort(int count) => count > 0 && count * perLevel < shortest;
        }
    }
}

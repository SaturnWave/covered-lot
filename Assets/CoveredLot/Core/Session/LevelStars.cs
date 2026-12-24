using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The stars of each level of a pack a player has won (P12 item 5): the most stars any of its wins earned, which the
    /// home screen's cells show and the save keeps. A level never won has none. Levels are counted by their numbers, from
    /// Level 1, up to the highest won.
    /// </summary>
    public sealed class LevelStars : IEquatable<LevelStars>
    {
        /// <summary>The stars of Level 1 up to the highest level won, each 0 for a level never won or its number of stars.</summary>
        private readonly byte[] _stars;

        /// <summary>The stars of the wins whose levels an update has taken off the map (Q120): no number names them any more, and they only count.</summary>
        private readonly ReadOnlyArray<StarRating> _offTheMap;

        private LevelStars(byte[] stars, ReadOnlyArray<StarRating> offTheMap)
        {
            _stars = stars;
            _offTheMap = offTheMap;
        }

        /// <summary>No level won: a new player's.</summary>
        public static LevelStars None { get; } = new(Array.Empty<byte>(), ReadOnlyArray.Empty<StarRating>());

        /// <summary>
        /// The stars kept for Level 1 up to the highest won, each 0 for a level not won or its number of stars, as the save
        /// reads them; None unless a level is given, every value is 0 to 3, and the last is a won level's.
        /// </summary>
        internal static Option<LevelStars> Kept(byte[] stars)
        {
            bool kept = stars.Length > 0 && stars[stars.Length - 1] > 0 && Array.TrueForAll(stars, value => value <= (byte)StarRating.Three);
            return kept ? Option.Some(new LevelStars((byte[])stars.Clone(), ReadOnlyArray.Empty<StarRating>())) : Option.None<LevelStars>();
        }

        /// <summary>The highest level won; None when no level is.</summary>
        public Option<LevelNumber> HighestWon =>
            _stars.Length > 0 ? Option.Some(new LevelNumber(_stars.Length)) : Option.None<LevelNumber>();

        /// <summary>
        /// The stars of every level won, together, those off the map too: what the CAMPAIGN ticket of design C's home counts
        /// (Q180). At most three a level, so no pack's count comes near an overflow.
        /// </summary>
        public int Total
        {
            get
            {
                int total = 0;
                foreach (byte stars in _stars)
                {
                    total += stars;
                }

                foreach (StarRating stars in _offTheMap)
                {
                    total += (int)stars;
                }

                return total;
            }
        }

        /// <summary>How many levels, on the map or off it, keep exactly this many stars.</summary>
        public int CountOf(StarRating rating)
        {
            int levels = 0;
            foreach (byte stars in _stars)
            {
                levels += stars == (byte)rating ? 1 : 0;
            }

            foreach (StarRating stars in _offTheMap)
            {
                levels += stars == rating ? 1 : 0;
            }

            return levels;
        }

        /// <summary>The most stars a win of the level earned; None when it was never won.</summary>
        public Option<StarRating> Of(LevelNumber level) =>
            level.Value <= _stars.Length && _stars[level.Value - 1] > 0
                ? Option.Some((StarRating)_stars[level.Value - 1])
                : Option.None<StarRating>();

        /// <summary>
        /// The first of Level 1 to <paramref name="levels"/> never won, which the owner's home screen plays next (Q179); None
        /// once every one of them is won.
        /// </summary>
        public Option<LevelNumber> FirstNotWon(int levels)
        {
            for (int level = 1; level <= levels; level++)
            {
                if (level > _stars.Length || _stars[level - 1] == 0)
                {
                    return Option.Some(new LevelNumber(level));
                }
            }

            return Option.None<LevelNumber>();
        }

        /// <summary>
        /// These stars with a win of the level that earned <paramref name="rating"/>: the level keeps the most stars of
        /// its wins. A win earns one to three stars; any other rating throws.
        /// </summary>
        public LevelStars Won(LevelNumber level, StarRating rating)
        {
            if (rating is not (StarRating.One or StarRating.Two or StarRating.Three))
            {
                throw new ArgumentOutOfRangeException(nameof(rating), rating, "A win earns one to three stars.");
            }

            if (Of(level).TryGet(out StarRating kept) && kept >= rating)
            {
                return this;
            }

            var stars = new byte[Math.Max(_stars.Length, level.Value)];
            Array.Copy(_stars, stars, _stars.Length);
            stars[level.Value - 1] = (byte)rating;
            return new LevelStars(stars, _offTheMap);
        }

        /// <summary>These stars with those of the wins whose levels an update has taken off the map, in place of any before.</summary>
        public LevelStars WithOffTheMap(ReadOnlyArray<StarRating> offTheMap) => new(_stars, offTheMap);

        public bool Equals(LevelStars? other) =>
            other is not null && _stars.AsSpan().SequenceEqual(other._stars) && _offTheMap.Equals(other._offTheMap);

        public override bool Equals(object? obj) => Equals(obj as LevelStars);

        /// <summary>
        /// The levels' stars, two bits each, shifted by the level's place and mixed with no arithmetic that can
        /// overflow: Core is built with overflow checks, and a save hashes its stars.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = _stars.Length;
            for (int index = 0; index < _stars.Length; index++)
            {
                hash ^= _stars[index] << (2 * (index % 15));
            }

            return hash;
        }
    }
}

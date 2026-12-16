using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Session;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player's best stars on each level the module accepted a win of, as the module keeps it in the player's Protected
    /// Cloud Save item <see cref="Key"/>: <c>{"levels":{"greybox-jam-1-a-0000":3}}</c>, each level by its id, each rating
    /// as its number of stars. A level's best only rises, so the total only grows. Only the module writes the item, so a
    /// stored value of another shape is a defect and does not read.
    /// </summary>
    public sealed class BestStars
    {
        /// <summary>The Protected Cloud Save key. "test-" because only test players and bots write it before the release (U30).</summary>
        public const string Key = "test-best-stars";

        private const string LevelsField = "levels";

        /// <summary>Each level's best, by level id in ordinal order, so the stored text does not depend on the order of wins.</summary>
        private readonly SortedDictionary<string, StarRating> _levels;

        private BestStars(SortedDictionary<string, StarRating> levels) => _levels = levels;

        /// <summary>A player with no accepted win.</summary>
        public static BestStars None { get; } = new(new SortedDictionary<string, StarRating>(StringComparer.Ordinal));

        /// <summary>The stars of every level's best, added up: the test board's score.</summary>
        public int Total => _levels.Values.Sum(StarCount);

        public Option<StarRating> For(LevelId level) =>
            _levels.TryGetValue(level.Value, out StarRating best) ? Option.Some(best) : Option.None<StarRating>();

        /// <summary>Whether the rating beats the level's best, or the level has none yet.</summary>
        public bool Improves(LevelId level, StarRating stars) =>
            !For(level).TryGet(out StarRating best) || StarCount(stars) > StarCount(best);

        /// <summary>These bests with the level's best raised to the rating, when it beats the level's best.</summary>
        public BestStars With(LevelId level, StarRating stars)
        {
            if (!Improves(level, stars))
            {
                return this;
            }

            return new BestStars(new SortedDictionary<string, StarRating>(_levels, StringComparer.Ordinal) { [level.Value] = stars });
        }

        public JObject ToJson()
        {
            var levels = new JObject();
            foreach (KeyValuePair<string, StarRating> level in _levels)
            {
                levels.Add(level.Key, StarCount(level.Value));
            }

            return new JObject { [LevelsField] = levels };
        }

        /// <summary>Reads a stored value. Throws <see cref="FormatException"/> when the value is not the item's shape.</summary>
        public static BestStars FromJson(JToken value)
        {
            if (!(value is JObject document) || !(document[LevelsField] is JObject levels) || document.Count != 1)
            {
                throw new FormatException("The best stars item is not an object with one \"levels\" object.");
            }

            var read = new SortedDictionary<string, StarRating>(StringComparer.Ordinal);
            foreach (JProperty level in levels.Properties())
            {
                if (!LevelId.Parse(level.Name).HasValue || !(level.Value is JValue { Type: JTokenType.Integer } count)
                    || !(count.Value is long stars) || stars < 1 || stars > 3)
                {
                    throw new FormatException("The best stars item holds an entry that is not a level id with one to three stars.");
                }

                read.Add(level.Name, (StarRating)(int)stars);
            }

            return new BestStars(read);
        }

        private static int StarCount(StarRating stars) => stars switch
        {
            StarRating.One => 1,
            StarRating.Two => 2,
            StarRating.Three => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(stars), "Not a star rating."),
        };
    }
}

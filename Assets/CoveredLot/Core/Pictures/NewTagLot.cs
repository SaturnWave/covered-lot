using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The small lot on the card for a new kind of tag (Q234; docs/design-q198/pick/tag.html): what the tag says, as a picture of
    /// its own and never the level's lot. What the tag speaks of stands in the light, and the rest in the dark.
    /// </summary>
    public sealed class NewTagLot
    {
        /// <summary>As many touching pieces of a colour as the lot has room for: more than any level's tag has counted yet.</summary>
        private const int MostTouching = 5;

        private NewTagLot(int across, int down, NewTagCover cover, Option<NewTagLink> link, IEnumerable<NewTagPiece> pieces)
        {
            Across = across;
            Down = down;
            Cover = cover;
            Link = link;
            Pieces = ReadOnlyArray.CopyOf(pieces.OrderBy(piece => piece.Row));
        }

        /// <summary>How many cells it is wide.</summary>
        public int Across { get; }

        /// <summary>How many cells it is deep.</summary>
        public int Down { get; }

        /// <summary>The covered piece with the tag.</summary>
        public NewTagCover Cover { get; }

        /// <summary>The line from the covered piece to the first one in its way, for a tag that speaks of that one.</summary>
        public Option<NewTagLink> Link { get; }

        /// <summary>The pieces round the covered one, the farthest rows first.</summary>
        public ReadOnlyArray<NewTagPiece> Pieces { get; }

        /// <summary>Whether a lot can show what this tag says. A level whose tag counts more pieces explains its kind another time.</summary>
        public static bool HasRoomFor(LotClue tag) => tag is not LotClue.Touch touch || touch.Count <= MostTouching;

        /// <summary>The lot that shows what this tag says, in the tag's own colour and with its count.</summary>
        public static NewTagLot Of(LotClue tag) => tag switch
        {
            LotClue.Not not => WithAColourItHasNot(Palette.SwatchOf(not.Colour)),
            LotClue.Ahead { Relation: AheadRelation.Same } => WithItsColourAhead(),
            LotClue.Ahead { Relation: AheadRelation.Differs } => WithAnotherColourAhead(),
            LotClue.Touch touch => WithTouching(touch.Count, Palette.SwatchOf(touch.Colour)),
            _ => throw new UnknownEngineCaseException(tag),
        };

        /// <summary>The covered piece can have the colours that stand in the light, and not the one in the dark.</summary>
        private static NewTagLot WithAColourItHasNot(Swatch colour)
        {
            Swatch[] others = OthersThan(colour, Swatch.Blue, Swatch.Yellow, Swatch.Red);

            return new NewTagLot(across: 4, down: 3, new NewTagCover(row: 2, column: 1, Option.None<Swatch>()), Option.None<NewTagLink>(), new[]
            {
                Lit(row: 0, column: 0, Facing.North, others[0]),
                Dark(row: 0, column: 1, Facing.North, colour),
                Lit(row: 0, column: 2, Facing.North, others[1]),
            });
        }

        /// <summary>The covered piece's nose has come out from under its tarp, in the colour of the piece in its way.</summary>
        private static NewTagLot WithItsColourAhead() =>
            new(across: 5, down: 4, new NewTagCover(row: 1, column: 0, Option.Some(Swatch.Blue)), Option.Some(new NewTagLink(column: 4, isSame: true)), new[]
            {
                Dark(row: 0, column: 3, Facing.East, Swatch.Orange),
                Lit(row: 1, column: 4, Facing.North, Swatch.Blue),
                Dark(row: 2, column: 0, Facing.South, Swatch.Green),
                Dark(row: 3, column: 1, Facing.East, Swatch.Yellow),
            });

        /// <summary>The tarp stays closed, as the tag does not give the colour away.</summary>
        private static NewTagLot WithAnotherColourAhead() =>
            new(across: 5, down: 4, new NewTagCover(row: 1, column: 0, Option.None<Swatch>()), Option.Some(new NewTagLink(column: 4, isSame: false)), new[]
            {
                Dark(row: 0, column: 1, Facing.West, Swatch.Blue),
                Lit(row: 0, column: 4, Facing.South, Swatch.Pink),
                Dark(row: 2, column: 2, Facing.South, Swatch.Green),
                Dark(row: 3, column: 3, Facing.East, Swatch.Yellow),
            });

        /// <summary>
        /// As many pieces of the colour as the tag counts touch the covered one, in the light. In the dark a piece of another
        /// colour touches it, and one of the colour comes near its corner alone; that one stands in the light where none touches.
        /// </summary>
        private static NewTagLot WithTouching(int count, Swatch colour)
        {
            Swatch[] others = OthersThan(colour, Swatch.Blue, Swatch.Green, Swatch.Pink, Swatch.Yellow);
            var pieces = new List<NewTagPiece>
            {
                Dark(row: 0, column: 0, Facing.North, others[0]),
                count >= 2 ? Lit(row: 0, column: 1, Facing.West, colour) : Dark(row: 0, column: 1, Facing.West, others[1]),
                count >= 1 ? Lit(row: 2, column: 2, Facing.South, colour) : Dark(row: 2, column: 2, Facing.South, others[2]),
                count >= 1 ? Dark(row: 2, column: 4, Facing.South, colour) : Lit(row: 2, column: 4, Facing.South, colour),
            };
            pieces.AddRange(new[]
            {
                Lit(row: 0, column: 3, Facing.East, colour),
                Lit(row: 2, column: 1, Facing.South, colour),
                Lit(row: 2, column: 3, Facing.South, colour),
            }.Take(Math.Max(0, count - 2)));

            return new NewTagLot(across: 5, down: 4, new NewTagCover(row: 1, column: 1, Option.None<Swatch>()), Option.None<NewTagLink>(), pieces);
        }

        private static Swatch[] OthersThan(Swatch colour, params Swatch[] from) => from.Where(other => other != colour).ToArray();

        private static NewTagPiece Lit(int row, int column, Facing facing, Swatch colour) => new(row, column, facing, colour, isLit: true);

        private static NewTagPiece Dark(int row, int column, Facing facing, Swatch colour) => new(row, column, facing, colour, isLit: false);
    }
}

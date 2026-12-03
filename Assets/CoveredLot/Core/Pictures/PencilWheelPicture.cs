using System.Collections.Generic;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The pencil-mark wheel of a covered vehicle (CoveredLot.md, "Input"; P12 item 4), which a long press on its tile
    /// opens while the level is in play: each colour of the level's vehicles, in ascending order of the colours' ids, by
    /// its swatch and letter, and whether the player has marked it on this cover. A tap on a colour marks it or takes the
    /// mark off (<see cref="GameSession.ToggleMark"/>).
    /// </summary>
    public sealed class PencilWheelPicture
    {
        private PencilWheelPicture(PieceId piece, ReadOnlyArray<WheelOption> options, GridBox box)
        {
            Piece = piece;
            Options = options;
            FirstCell = Copy.CellName(box.Row.Value, box.Column.Value);
            LastCell = Copy.CellName(box.Row.Value + box.Rows - 1, box.Column.Value + box.Columns - 1);
        }

        /// <summary>The covered vehicle whose marks the wheel shows.</summary>
        public PieceId Piece { get; }

        public ReadOnlyArray<WheelOption> Options { get; }

        /// <summary>The name of the vehicle's first cell, as the design's mark sheet shows it before its dash: "C3".</summary>
        public string FirstCell { get; }

        /// <summary>The name of the vehicle's last cell, after the dash: "C4".</summary>
        public string LastCell { get; }

        /// <summary>
        /// The wheel of the vehicle while the level is in play and the session shows the vehicle covered; None otherwise,
        /// so a long press on an open tile, or once the level is over, opens nothing. The vehicle must be one of the level's.
        /// </summary>
        public static Option<PencilWheelPicture> Of(GameSession session, PieceId piece)
        {
            if (!(session.Outcome is Outcome.InPlay) || !session.IsShownCovered(piece))
            {
                return Option.None<PencilWheelPicture>();
            }

            MarkedColours marks = session.MarksOn(piece);
            var options = new List<WheelOption>();
            foreach (ColourId colour in ColoursOf(session.Entry.Level))
            {
                options.Add(new WheelOption(colour, marks.Contains(colour)));
            }

            LotLevel level = session.Entry.Level;
            var box = new GridBox(level.FootprintOf(piece), level.Size);
            return Option.Some(new PencilWheelPicture(piece, ReadOnlyArray.CopyOf(options), box));
        }

        /// <summary>The colours of the level's vehicles, each once, in ascending order of their ids.</summary>
        private static List<ColourId> ColoursOf(LotLevel level)
        {
            var colours = new List<ColourId>();
            for (byte value = ColourId.MinValue; value <= ColourId.MaxValue; value++)
            {
                var colour = new ColourId(value);
                foreach (Vehicle vehicle in level.Vehicles)
                {
                    if (vehicle.Colour == colour)
                    {
                        colours.Add(colour);
                        break;
                    }
                }
            }

            return colours;
        }
    }

    /// <summary>One colour of the pencil-mark wheel: the colour a tap marks, its swatch and letter, and whether the cover carries its mark.</summary>
    public sealed class WheelOption
    {
        internal WheelOption(ColourId colour, bool marked)
        {
            Colour = colour;
            Swatch = Palette.SwatchOf(colour);
            Letter = Palette.LetterOf(colour);
            Marked = marked;
        }

        /// <summary>The colour a tap on the option marks or unmarks.</summary>
        public ColourId Colour { get; }

        public Swatch Swatch { get; }

        /// <summary>The colour's letter: "R".</summary>
        public string Letter { get; }

        /// <summary>Whether the player has marked this colour on the cover.</summary>
        public bool Marked { get; }
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The lot the play screen shows against the position the game is in, once the screens are still: the pieces standing
    /// in the lot (shown and touchable, as the PlayMode tests read them) are those that have not left, and the bays show
    /// the waiting colours from the first bay on, as the position keeps them in its leftmost slots.
    /// </summary>
    internal static class BoardCheck
    {
        /// <summary>What the lot shows that the position does not hold; None when they agree.</summary>
        public static Option<string> Differences(LotScene scene, LotLevel level, LotState position)
        {
            var differences = new List<string>();
            List<int> shown = PiecesShown(scene, level);
            List<int> standing = PiecesStanding(level, position);
            if (!shown.SequenceEqual(standing))
            {
                differences.Add("the lot shows pieces " + Numbers(shown) + " where the position has " + Numbers(standing));
            }

            List<Swatch> bays = scene.BayColours();
            List<Swatch> waiting = ColoursWaiting(position);
            if (!bays.SequenceEqual(waiting))
            {
                differences.Add("the bays show " + Colours(bays) + " where the position holds " + Colours(waiting));
            }

            return differences.Count == 0 ? Option.None<string>() : Option.Some(string.Join("; ", differences));
        }

        /// <summary>The position in words: the pieces still in the lot, and the colours waiting in its bays.</summary>
        public static string Describe(LotLevel level, LotState position) =>
            "pieces " + Numbers(PiecesStanding(level, position)) + " in the lot, " + Colours(ColoursWaiting(position)) + " in "
            + position.Capacity.Value.ToString(CultureInfo.InvariantCulture) + " bays";

        /// <summary>The piece's figure while it stands in the lot, shown and touchable; null once it has left.</summary>
        public static PieceFigure? FigureInTheLot(LotScene scene, PieceId piece) =>
            scene.Q<PieceFigure>(StyleNames.PieceElement(piece.Value)) is { } figure && figure.ClassListContains(StyleNames.Tile) && Elements.IsShown(figure)
                ? figure
                : null;

        private static List<int> PiecesShown(LotScene scene, LotLevel level)
        {
            var shown = new List<int>();
            for (int index = 0; index < level.VehicleCount; index++)
            {
                if (FigureInTheLot(scene, new PieceId((byte)index)) is not null)
                {
                    shown.Add(index);
                }
            }

            return shown;
        }

        private static List<int> PiecesStanding(LotLevel level, LotState position)
        {
            var standing = new List<int>();
            for (int index = 0; index < level.VehicleCount; index++)
            {
                if (!position.HasExited(new PieceId((byte)index)))
                {
                    standing.Add(index);
                }
            }

            return standing;
        }

        private static List<Swatch> ColoursWaiting(LotState position)
        {
            var waiting = new List<Swatch>();
            for (int slot = 0; slot < position.Capacity.Value; slot++)
            {
                if (position.ColourIn(new SlotIndex((byte)slot)).TryGet(out ColourId colour))
                {
                    waiting.Add(Palette.SwatchOf(colour));
                }
            }

            return waiting;
        }

        private static string Numbers(List<int> values) => "[" + string.Join(",", values.Select(value => value.ToString(CultureInfo.InvariantCulture))) + "]";

        private static string Colours(List<Swatch> swatches) => "[" + string.Join(",", swatches.Select(swatch => swatch.ToString())) + "]";
    }
}

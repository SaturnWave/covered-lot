using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>
    /// Draws the bays and the vehicles in them on the fail card's rescues (docs/design-q198/pick/fail.html, "well", "frame" and
    /// "token"): the play screen's own, at any size. On a rescue that the player's gold does not reach they are faded into its plate.
    /// </summary>
    internal sealed class RescuePainter
    {
        /// <summary>The side of the play screen's wells, for which the drawing gives its lines.</summary>
        private const float PlayWell = 50f;

        /// <summary>How much of the drawing on a dull rescue shows.</summary>
        private const float DullShows = 0.36f;

        private readonly Ink _ink;
        private readonly bool _isDull;
        private readonly Vector2[] _parked = new Vector2[8];
        private readonly Vector2[] _leaving = new Vector2[6];

        public RescuePainter(Ink ink, bool isDull)
        {
            _ink = ink;
            _isDull = isDull;
        }

        private GroundFade Fade => _isDull ? new GroundFade(_ink.RescueDull, DullShows) : GroundFade.None;

        /// <summary>A unit of the play screen's bays, for bays whose wells have this side.</summary>
        public static float UnitOf(float well) => well / PlayWell;

        public void Fill(Painter2D painter, Rect rect, Color colour) => Shapes.FillRect(painter, rect.x, rect.y, rect.width, rect.height, Fade.Of(colour));

        /// <summary>A well, with the line round it: red round a full one as the level is lost, cream round one that is free.</summary>
        public void DrawWell(Painter2D painter, Rect well, Color line)
        {
            float unit = UnitOf(well.width);
            Fill(painter, well, _ink.Well);
            Fill(painter, new Rect(well.x, well.y, well.width, 5f * unit), _ink.WellShade);
            Fill(painter, new Rect(well.x, well.yMax - (1.5f * unit), well.width, 1.5f * unit), _ink.WellLip);
            Shapes.StrokeRect(painter, well.x - unit, well.y - unit, well.width + (2f * unit), well.height + (2f * unit), Fade.Of(line), 3f * unit);
        }

        /// <summary>The vehicle that waits in this well.</summary>
        public void DrawParked(MeshGenerationContext context, Rect well, Swatch swatch)
        {
            float unit = UnitOf(well.width);
            float side = well.width - (8f * unit);
            Shapes.Octagon(_parked, -side / 2f, -side / 2f, side, side, 3f * unit);
            Fill(context, _parked, well.center + (new Vector2(2f, 7f) * unit), _ink.Shadow40);
            Fill(context, _parked, well.center + new Vector2(0f, 4f * unit), _ink.SideOf(swatch));
            Fill(context, _parked, well.center, _ink.TopOf(swatch));
            Shapes.FillMark(context.painter2D, Palette.MarkOf(swatch), 0.15f * well.width, well.center, Fade.Of(_ink.Mark));
            Bevel.Draw(context, _parked, _parked.Length, well.center, BevelInk.Of(_ink, Fade), 1.6f * unit);
        }

        /// <summary>A vehicle on its way out of a well of this side, nose west.</summary>
        public void DrawLeaving(MeshGenerationContext context, Rect top, float well, Swatch swatch)
        {
            float unit = UnitOf(well);
            float depth = 0.1f * well;
            Shapes.Nose(_leaving, top.width, top.height, Facing.West, 0.26f * well);
            Fill(context, _leaving, top.center + new Vector2(3f * unit, depth + (4f * unit)), _ink.Shadow35);
            Fill(context, _leaving, top.center + new Vector2(0f, depth), _ink.SideOf(swatch));
            Fill(context, _leaving, top.center, _ink.TopOf(swatch));
            Bevel.Draw(context, _leaving, _leaving.Length, top.center, BevelInk.Of(_ink, Fade), 1.8f * unit);
        }

        private void Fill(MeshGenerationContext context, Vector2[] outline, Vector2 offset, Color colour) =>
            Shapes.FillPolygon(context, outline, outline.Length, offset, Fade.Of(colour));
    }
}

using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>
    /// An ad (docs/design-q198/pick/fail.html, "board"): an advertisement's board beside the lot, on two posts whose feet have the
    /// pillars' stripes.
    /// </summary>
    internal sealed class AdBoardFigure : VisualElement
    {
        private static readonly Vector2 DrawnSize = new(124f, 95f);
        private static readonly Vector2 DrawnMiddle = new(60.5f, 31f);

        /// <summary>How far each post stands from the board's middle.</summary>
        private const float Post = 38f;

        private readonly Ink _ink;
        private readonly float _scale;
        private readonly HazardStripes _stripes = new();
        private readonly Vector2[] _board = new Vector2[8];
        private readonly Vector2[] _screen = new Vector2[8];
        private readonly Vector2[] _rim;
        private readonly Vector2[] _play;

        /// <param name="scale">How many times its drawn size it has.</param>
        public AdBoardFigure(Ink ink, RescuePicture.WatchAnAd picture, float scale)
        {
            _ink = ink;
            _scale = scale;
            Shapes.Octagon(_board, -59f * scale, -30f * scale, 118f * scale, 60f * scale, 9f * scale);
            Shapes.Octagon(_screen, -53.5f * scale, -24.5f * scale, 107f * scale, 49f * scale, 5f * scale);
            _rim = new[] { At(-50f, -30f), At(50f, -30f), At(52f, -28f), At(-52f, -28f) };
            _play = new[] { At(-46f, -13.5f), At(-23.5f, 0f), At(-46f, 13.5f) };
            pickingMode = PickingMode.Ignore;
            style.width = DrawnSize.x * scale;
            style.height = DrawnSize.y * scale;
            style.flexShrink = 0f;
            Add(DrawnWord.From(Middle + At(-14.5f, -3.6f), StyleNames.RescueBoardWord, picture.Watch, 15f * scale));
            Add(DrawnWord.From(Middle + At(-14.5f, 14.4f), StyleNames.RescueBoardWord, picture.AnAd, 15f * scale));
            generateVisualContent += Draw;
        }

        private Vector2 Middle => DrawnMiddle * _scale;

        private Vector2 At(float x, float y) => new Vector2(x, y) * _scale;

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Shapes.FillPolygon(context, _board, _board.Length, Middle + At(3f, 9f), _ink.Shadow28);
            DrawPost(context.painter2D, -Post);
            DrawPost(context.painter2D, Post);
            Shapes.FillPolygon(context, _board, _board.Length, Middle + At(0f, 6f), _ink.PillarSide);
            Shapes.FillPolygon(context, _board, _board.Length, Middle, _ink.BoardTop);
            Shapes.FillPolygon(context, _rim, _rim.Length, Middle, _ink.BoardRim);
            Shapes.FillPolygon(context, _screen, _screen.Length, Middle, _ink.Well);
            Shapes.FillPolygon(context, _play, _play.Length, Middle, _ink.Cream);
        }

        private void DrawPost(Painter2D painter, float x)
        {
            Fill(painter, x - 5f, 60f, 14f, 3.5f, _ink.Shadow35);
            Fill(painter, x - 5f, 28f, 10f, 23f, _ink.PillarTop);
            Fill(painter, x + 2f, 28f, 3f, 23f, _ink.PillarRing);
            Fill(painter, x - 5f, 36f, 10f, 3f, _ink.Shadow30);
            Vector2 foot = Middle + At(x - 5f, 51f);
            _stripes.Draw(painter, new Rect(foot.x, foot.y, 10f * _scale, 10f * _scale), period: 6f * _scale, _ink);
        }

        private void Fill(Painter2D painter, float x, float y, float width, float height, Color colour)
        {
            Vector2 corner = Middle + At(x, y);
            Shapes.FillRect(painter, corner.x, corner.y, width * _scale, height * _scale, colour);
        }
    }
}

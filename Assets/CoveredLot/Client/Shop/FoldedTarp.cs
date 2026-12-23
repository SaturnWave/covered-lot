using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// Draws a big tarp folded back over the far edge of what it covered (docs/design-q198/pick/b.js, "folded"): its underside
    /// is up, its hem and its cut corners lie at the far side, and the fold is nearest the player.
    /// </summary>
    internal sealed class FoldedTarp
    {
        private const float Thickness = 9f;
        private const float Cut = 20f;
        private const float HemInset = 8f;

        /// <summary>How uneven the fold is.</summary>
        private const float Slant = 5f;

        /// <summary>The creases in it: where each begins across the cloth and down it, and where across it meets the fold.</summary>
        private static readonly Vector3[] Creases =
        {
            new(0.13f, 0.5f, 0.17f), new(0.3f, 0.28f, 0.27f), new(0.46f, 0.62f, 0.5f), new(0.62f, 0.3f, 0.6f), new(0.83f, 0.5f, 0.88f),
        };

        private readonly Ink _ink;
        private readonly Vector2[] _cloth = new Vector2[8];
        private readonly Vector2[] _fold = new Vector2[4];
        private readonly Vector2[] _side = new Vector2[8];
        private readonly Vector2[] _hem = new Vector2[6];

        public FoldedTarp(Ink ink) => _ink = ink;

        /// <summary>Draws the cloth this large, from the place's upper left corner on; its side and its shadow come under it.</summary>
        /// <param name="unit">The size of the drawing's unit.</param>
        public void Draw(MeshGenerationContext context, Vector2 size, float unit)
        {
            SetCloth(size, unit);
            Vector2 down = new Vector2(0f, Thickness) * unit;
            Shapes.FillPolygon(context, _cloth, _cloth.Length, new Vector2(4f, Thickness + 7f) * unit, _ink.Shadow42);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, down, _ink.TarpSide);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, Vector2.zero, _ink.TarpUnder);
            DrawCreases(context.painter2D, size, unit);
            DrawHem(context.painter2D, size, unit);

            // Its side under the fold once more, over what of the creases and the hem runs past it.
            ClothDetails.SideUnder(_side, _fold, down.y);
            Shapes.FillPolygon(context, _side, _side.Length, Vector2.zero, _ink.TarpSide);
            Bevel.Draw(context, _cloth, _cloth.Length, Vector2.zero, BevelInk.Of(_ink, GroundFade.None), 1.8f * unit);
            var eyelet = new Vector2(Cut + 5f, HemInset + 11f) * unit;
            ClothDetails.DrawEyelet(context.painter2D, _ink, eyelet, 0.9f * unit);
            ClothDetails.DrawEyelet(context.painter2D, _ink, new Vector2(size.x - eyelet.x, eyelet.y), 0.9f * unit);
            ClothDetails.LightEdge(context.painter2D, _ink, _fold, 2.4f * unit);
        }

        private void SetCloth(Vector2 size, float unit)
        {
            float cut = Cut * unit;
            float slant = Slant * unit;
            _fold[0] = new Vector2(size.x - (3f * unit), size.y - slant);
            _fold[1] = new Vector2(0.62f * size.x, size.y);
            _fold[2] = new Vector2(0.3f * size.x, size.y - (0.6f * slant));
            _fold[3] = new Vector2(3f * unit, size.y);
            _cloth[0] = new Vector2(cut, 0f);
            _cloth[1] = new Vector2(size.x - cut, 0f);
            _cloth[2] = new Vector2(size.x, cut);
            _fold.CopyTo(_cloth, 3);
            _cloth[7] = new Vector2(0f, cut);
        }

        private void DrawCreases(Painter2D painter, Vector2 size, float unit)
        {
            painter.strokeColor = _ink.TarpCrease;
            painter.lineWidth = 2f * unit;
            painter.lineCap = LineCap.Round;
            foreach (Vector3 crease in Creases)
            {
                painter.BeginPath();
                painter.MoveTo(new Vector2(crease.x * size.x, crease.y * size.y));
                painter.QuadraticCurveTo(
                    new Vector2(((crease.x + crease.z) / 2f * size.x) + (5f * unit), (crease.y + 1f) / 2f * size.y),
                    new Vector2(crease.z * size.x, 1.04f * size.y));
                painter.Stroke();
            }
        }

        private void DrawHem(Painter2D painter, Vector2 size, float unit)
        {
            float inset = HemInset * unit;
            float cut = (Cut * unit) + (ClothDetails.HemCut * inset);
            float past = size.y + 4f;
            _hem[0] = new Vector2(inset, past);
            _hem[1] = new Vector2(inset, cut);
            _hem[2] = new Vector2(cut, inset);
            _hem[3] = new Vector2(size.x - cut, inset);
            _hem[4] = new Vector2(size.x - inset, cut);
            _hem[5] = new Vector2(size.x - inset, past);
            ClothDetails.Stitch(painter, _ink, _hem, unit);
        }
    }
}

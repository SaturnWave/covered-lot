using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// The small lot on the card for a new kind of tag (Q234; docs/design-q198/pick/tag.html, "lot"): its slab lies on the ticket,
    /// what the tag speaks of stands in the light and the rest in the dark, and the covered piece wears its tag as large as it can
    /// be. A tag that speaks of the piece ahead has its line over all of it.
    /// </summary>
    internal sealed class NewTagLotFigure : VisualElement
    {
        /// <summary>The slab past the cells, and how thick it is seen under them, in cells.</summary>
        private const float Rim = 0.16f;
        private const float Thickness = 0.18f;

        /// <summary>The dark foot of the slab's front, in cells, and how far under its top the front begins, in units.</summary>
        private const float DarkFoot = 0.05f;
        private const float FrontFrom = 4f;

        private const float LightOnTheTop = 2f;
        private const float LightOnTheFront = 1.5f;

        /// <summary>The line to the piece ahead: its disc, and the size of a unit of the play stage's mark, in cells.</summary>
        private const float LinkDisc = 0.25f;
        private const float LinkUnit = 1f / 46f;

        private static readonly Vector2 Shadow = new(0.1f, 0.17f);

        /// <summary>The tag's eyelet, in cells from the covered piece's middle.</summary>
        private static readonly Vector2 Eyelet = new(0.26f - CoveredPiece.End, 0.3f - CoveredPiece.Edge);

        private readonly Ink _ink;
        private readonly NewTagLot _lot;
        private readonly LotCells _cells;
        private readonly LotPlace _place;
        private readonly CellPlace _cover;
        private readonly LotPainter _painter;
        private readonly TiedTag _tag;

        /// <param name="width">The slab's width, in units; its height follows from the lot's cells.</param>
        public NewTagLotFigure(Ink ink, NewTagPicture picture, float width)
        {
            _ink = ink;
            _lot = picture.Lot;
            _cells = new LotCells(across: _lot.Across, down: _lot.Down);
            float cell = width / (_lot.Across + (2f * Rim));
            _place = new LotPlace(Vector2.zero, cell: cell, rim: Rim * cell);
            _cover = new CellPlace(_place.MiddleOf(_lot.Cover.Row, _lot.Cover.Column, new LotCells(across: NewTagCover.Length, down: 1)), cell);
            _painter = new LotPainter(ink);
            _tag = new TiedTag(ink, _cover.At(Eyelet), cell);
            AddToClassList(StyleNames.NewTagLot);
            pickingMode = PickingMode.Ignore;
            style.width = width;
            style.height = _place.SizeFor(_cells).y + (Thickness * cell);
            Add(_tag.Number(picture.Number));
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            DrawSlab(context);
            _painter.DrawLines(context.painter2D, _place, _cells, _ink.Ground);
            DrawPieces(context, piece => piece.Row < _lot.Cover.Row);
            DrawCover(context);
            DrawPieces(context, piece => piece.Row >= _lot.Cover.Row);
            if (_lot.Link.TryGet(out NewTagLink? link))
            {
                DrawLink(context.painter2D, link);
            }
        }

        /// <summary>The slab: its shadow on the paper, its front with the light on its edge, and its top on the ground that is laid.</summary>
        private void DrawSlab(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            GroundInk ground = _ink.Ground;
            float cell = _place.Cell;
            Vector2 top = _place.SizeFor(_cells);
            float thickness = Thickness * cell;
            Shapes.FillRect(painter, Shadow.x * cell, Shadow.y * cell, top.x, top.y + thickness, _ink.Shadow28);
            Shapes.FillRect(painter, 0f, FrontFrom, top.x, top.y + thickness - FrontFrom, ground.Face);
            Shapes.FillRect(painter, 0f, top.y, top.x, thickness - (DarkFoot * cell), ground.Lip);
            Shapes.FillRect(painter, 0f, top.y, top.x, LightOnTheFront, ground.Rim);
            Shapes.FillRect(painter, 0f, 0f, top.x, top.y, ground.Top);
            PatternPainter.Draw(context, ground, PatternPlace.OnASlab(cell, _cells, _place.Rim), _place.Grid);
            Shapes.FillRect(painter, 0f, 0f, top.x, LightOnTheTop, ground.Rim);
        }

        /// <summary>The open pieces in these rows. A row nearer to the player is drawn over the one behind it.</summary>
        private void DrawPieces(MeshGenerationContext context, Func<NewTagPiece, bool> isDrawnNow)
        {
            foreach (NewTagPiece piece in _lot.Pieces)
            {
                if (isDrawnNow(piece))
                {
                    var pictured = new PicturedPiece(piece.Row, piece.Column, piece.Facing, Option.Some(piece.Colour));
                    _painter.DrawPiece(context, _place, pictured, piece.IsLit ? LotLight.Full : LotLight.DarkOn(_ink.Ground));
                }
            }
        }

        private void DrawCover(MeshGenerationContext context)
        {
            if (_lot.Cover.Nose.TryGet(out Swatch colour))
            {
                NoseOutPiece.Draw(context, _ink, _cover, colour);
            }
            else
            {
                CoveredPiece.Draw(context, _ink, _cover);
            }

            _tag.Draw(context);
        }

        /// <summary>The line from the covered piece's front cell to the first piece in its way.</summary>
        private void DrawLink(Painter2D painter, NewTagLink link)
        {
            var one = new LotCells(across: 1, down: 1);
            Vector2 front = _place.MiddleOf(_lot.Cover.Row, _lot.Cover.Column + NewTagCover.Length - 1, one);
            Vector2 ahead = _place.MiddleOf(_lot.Cover.Row, link.Column, one);
            AheadLink.Draw(painter, _ink, front, ahead, LinkDisc * _place.Cell, LinkUnit * _place.Cell, link.IsSame);
        }
    }
}

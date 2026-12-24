using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// The board a prize is (docs/design-q198/pick/reward.html, "slab"): a slab of the new ground with the ground's name in raised
    /// letters over a small lot, two holes for its ropes, and on its lower left corner the gold that comes with it. It lies in
    /// an element as wide as itself, the middle of whose upper edge is the middle between the board's eyelets, and swings
    /// about that.
    /// </summary>
    internal sealed class PrizeBoard : VisualElement
    {
        /// <summary>The light along the upper edges of the board's top and of its thickness, and where the thickness begins under the first.</summary>
        private const float EdgeLight = 2f;
        private const float ThicknessFrom = 4f;

        /// <summary>The foot of the thickness that the light does not reach, in the ropes' units.</summary>
        private const float DarkFoot = 3f;

        /// <summary>A hole, the light on its rim and the dark in it, which begins a little lower, in the ropes' units.</summary>
        private const float RimRadius = 17f;
        private const float HoleRadius = 15f;
        private const float HoleLower = 2f;

        /// <summary>How deep the name's letters stand, each unit of it a copy of them, in the ropes' units.</summary>
        private const float RaisedBy = 6f;

        /// <summary>How far under the middle of its capitals a line stands, for each unit of its size.</summary>
        private const float UnderTheMiddle = 0.345f;

        /// <summary>How the gold's tag is turned, in degrees clockwise.</summary>
        private const float TagTurn = -7f;

        private readonly Ink _ink;
        private readonly LotSkin _skin;
        private readonly BoardMeasures _measures;
        private readonly PicturedLot _lot;
        private readonly LotPainter _lots;

        /// <param name="stacks">The coins beside the gold's tag, as many in each stack.</param>
        public PrizeBoard(Ink ink, PrizePicture prize, BoardMeasures measures, ReadOnlyArray<int> stacks)
        {
            _ink = ink;
            _skin = prize.Skin;
            _measures = measures;
            _lot = BoardLot.Of(prize.Skin, measures.Cells);
            _lots = new LotPainter(ink);
            AddToClassList(StyleNames.PrizeLayer);
            pickingMode = PickingMode.Ignore;
            style.transformOrigin = new TransformOrigin(Length.Percent(50f), 0f);
            style.rotate = new Rotate(Angle.Degrees(measures.Turn));
            AddName(prize.Name);
            AddGold(prize.Gold, stacks);
            generateVisualContent += Draw;
        }

        private void AddName(string name)
        {
            float size = _measures.NameSize;
            float baseline = _measures.Drop + _measures.Name + (UnderTheMiddle * size);
            for (int lower = Mathf.RoundToInt(RaisedBy * _measures.Unit); lower >= 0; lower--)
            {
                Label line = HangingPrint.MiddleLine(name, baseline + lower, size);
                line.EnableInClassList(StyleNames.HangingRaised, lower > 0);
                Add(line);
            }
        }

        private void AddGold(string amount, ReadOnlyArray<int> stacks)
        {
            GoldMeasures gold = _measures.Gold;
            var tag = new CreamTag(_ink, amount, gold.Tag, _measures.Behind);
            tag.style.transformOrigin = new TransformOrigin(0f, Length.Percent(50f));
            tag.style.rotate = new Rotate(Angle.Degrees(TagTurn));
            AddOnTheCorner(new CoinsFigure(_ink, stacks, gold.Coin), gold.CoinsAt);
            AddOnTheCorner(tag, gold.TagAt);
        }

        /// <summary>Adds an element whose lower left corner lies this far to the right of the top's own and over it.</summary>
        private void AddOnTheCorner(VisualElement element, Vector2 at)
        {
            element.style.position = Position.Absolute;
            element.style.left = at.x;
            element.style.bottom = _measures.Reach - _measures.Drop - _measures.Size.y + at.y;
            Add(element);
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            GroundInk ground = _ink.GroundOf(_skin);
            DrawSlab(context, ground);
            DrawHole(context.painter2D, -_measures.Eyelet, ground);
            DrawHole(context.painter2D, _measures.Eyelet, ground);
        }

        /// <summary>The slab with its shadow and its thickness, the lot on it, and the light along its edges.</summary>
        private void DrawSlab(MeshGenerationContext context, GroundInk ground)
        {
            Painter2D painter = context.painter2D;
            float top = _measures.Drop;
            Vector2 size = _measures.Size;
            Vector2 shadow = _measures.Shadow;
            float thickness = _measures.Thickness;
            Shapes.FillRect(painter, shadow.x, top + shadow.y, size.x, size.y + thickness, _measures.Behind == TagBehind.Paper ? _ink.Shadow26 : _ink.Shadow34);
            Shapes.FillRect(painter, 0f, top + ThicknessFrom, size.x, size.y + thickness - ThicknessFrom, ground.Face);
            Shapes.FillRect(painter, 0f, top + size.y, size.x, thickness - (DarkFoot * _measures.Unit), ground.Lip);
            Shapes.FillRect(painter, 0f, top, size.x, size.y, ground.Top);

            LotPlace place = _measures.LotOn(new Vector2(0f, top));
            PatternPainter.Draw(context, ground, PatternPlace.OnASlab(place.Cell, _lot.Cells, place.Rim), place.Grid);
            _lots.DrawLines(painter, place, _lot.Cells, ground);
            foreach (PicturedPiece piece in _lot.Pieces)
            {
                _lots.DrawPiece(context, place, piece);
            }

            Shapes.FillRect(painter, 0f, top + size.y, size.x, EdgeLight, ground.Rim);
            Shapes.FillRect(painter, 0f, top, size.x, EdgeLight, ground.Rim);
        }

        /// <summary>The hole that the rope from the eyelet this far from the middle goes through.</summary>
        private void DrawHole(Painter2D painter, float eyelet, GroundInk ground)
        {
            float unit = _measures.Unit;
            var middle = new Vector2((_measures.Size.x / 2f) + eyelet, _measures.Drop + _measures.Holes);
            Shapes.FillCircle(painter, middle, RimRadius * unit, ground.Rim);
            Shapes.FillCircle(painter, middle + new Vector2(0f, HoleLower * unit), HoleRadius * unit, _ink.HoleDark);
        }
    }
}

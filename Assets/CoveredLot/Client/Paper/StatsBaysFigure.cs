using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The player's wins in the game's own bays (docs/design-q198/pick/stats.html, "bays"): a well for those at par, one for
    /// those a single bay over it, and one for the rest, with par's flag after the first, as the game has it. In each well
    /// stands a piece, as long as its share of the largest count (<see cref="StatsBaysMeasures"/>); a well with no win is empty.
    /// The sheet gives the figure its place and its print the sizes.
    /// </summary>
    public sealed class StatsBaysFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly LotPainter _lot;
        private readonly StatsBaysPicture _picture;
        private readonly Label[] _counts;
        private readonly Label[] _words;
        private readonly PaperFlag _flag;
        private Option<StatsBaysMeasures> _measures;

        public StatsBaysFigure(Ink ink, StatsBaysPicture picture)
        {
            _ink = ink;
            _lot = new LotPainter(ink);
            _picture = picture;
            _counts = picture.Bays.Select(bay => PaperText.Print(StyleNames.StatsCount, bay.Count)).ToArray();
            _words = picture.Bays.Select(bay => PaperText.Print(StyleNames.StatsBayWord, bay.Word)).ToArray();
            _flag = new PaperFlag(ink, picture.Par, fliesBack: false);
            AddToClassList(StyleNames.StatsRail);
            pickingMode = PickingMode.Ignore;
            foreach (Label label in _counts.Concat(_words))
            {
                Add(label);
            }

            Add(_flag);
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => LayOut());
        }

        /// <summary>Lays the print and the flag out over the bays, as large as the figure's place now lets them be.</summary>
        private void LayOut()
        {
            float countSize = _counts[0].resolvedStyle.fontSize;
            float wordSize = _words[0].resolvedStyle.fontSize;
            if (!(layout.width > 0f) || !(layout.height > 0f) || !(countSize > 0f) || !(wordSize > 0f))
            {
                return;
            }

            int[] levels = _picture.Bays.Select(bay => bay.Levels).ToArray();
            var measures = new StatsBaysMeasures(layout.size, countSize: countSize, wordSize: wordSize, levels);
            _measures = Option.Some(measures);
            for (int bay = 0; bay < levels.Length; bay++)
            {
                Place(_counts[bay], measures.CountOf(bay));
                Place(_words[bay], measures.WordOf(bay));
            }

            Place(_flag, measures.Pole);
            MarkDirtyRepaint();
        }

        private static void Place(VisualElement element, Rect place)
        {
            element.style.left = place.x;
            element.style.top = place.y;
            element.style.width = place.width;
            element.style.height = place.height;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !_measures.TryGet(out StatsBaysMeasures? measures))
            {
                return;
            }

            BayRail.DrawRail(context.painter2D, measures.Rail, measures.Face, _ink);
            for (int bay = 0; bay < _picture.Bays.Count; bay++)
            {
                BayRail.DrawWell(context.painter2D, measures.WellOf(bay), measures.WellShade, _ink);
            }

            for (int bay = 0; bay < _picture.Bays.Count; bay++)
            {
                if (_picture.Bays[bay].Levels > 0)
                {
                    _lot.DrawStanding(context, measures.PieceOf(bay), _picture.Bays[bay].Colour);
                }
            }
        }
    }
}

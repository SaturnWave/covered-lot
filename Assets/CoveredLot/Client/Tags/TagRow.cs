using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// A row of the tags list (design section 9): the number its piece wears on the lot, and what the piece's tags say. The list
    /// beside the lot is made of them, and the card for a new kind of tag keeps the tag's own lit.
    /// </summary>
    internal sealed class TagRow : PlateButton
    {
        private const float Token = 13f;

        /// <summary>How far the words may pass the row's end before they count as running past it: the layout's rounding.</summary>
        private const float Slack = 0.5f;

        private readonly VisualElement _words;

        public TagRow(Ink ink, ClueRow row)
            : base(chamfer: 5, depth: 0, null)
        {
            Piece = row.Piece;
            _words = TagWords.Of(ink, row.Parts, Token);
            pickingMode = PickingMode.Ignore;
            Face.pickingMode = PickingMode.Ignore;
            SetTone(PlateTone.Panel);
            AddToClassList(StyleNames.TagRow);
            Face.Add(TagBadge.InTheList(ink, row.Badge.Text));
            Face.Add(_words);
            RegisterCallback<GeometryChangedEvent>(_ => WrapIfWide());
        }

        /// <summary>The piece on the lot that these tags are on.</summary>
        public PieceId Piece { get; }

        /// <summary>Lets the row lie on one line again, to be measured anew where another layout puts it.</summary>
        public void Unwrap() => _words.RemoveFromClassList(StyleNames.TagWrap);

        /// <summary>
        /// Lets the row break its words onto more lines once it is seen to be wider than the list, as the prototype's rows wrap,
        /// or, stretched to the list's width as design B's square panel stacks them (Q174), once its words are seen to run past
        /// the row's end; a row lies on one line until then, since Unity's layout can break a wrapping row that fits by a
        /// fraction of a unit. A row that wraps keeps wrapping, so the check settles.
        /// </summary>
        private void WrapIfWide()
        {
            if (parent is null)
            {
                return;
            }

            float room = parent.contentRect.width - resolvedStyle.marginLeft - resolvedStyle.marginRight;
            bool isWider = room > 0f && layout.width > room;
            bool spills = _words.childCount > 0 && _words[_words.childCount - 1].layout.xMax > _words.contentRect.width + Slack;
            if (isWider || spills)
            {
                _words.AddToClassList(StyleNames.TagWrap);
            }
        }
    }
}

using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What a win gave (Q229; docs/design-q198/pick/insight.html, "earned"): a ticket across the win card where its head ends, a stub
    /// with the gold, and torn from it a stub with the charge of Insight, if the win earned one. The coins stand on the ticket,
    /// not in its paper, so that they pass its edge.
    /// </summary>
    internal sealed class EarnedTicket : VisualElement
    {
        private readonly Label _gold = Classed.Label(StyleNames.EarnedCount, PickingMode.Ignore);
        private readonly Label _goldWord = Classed.Label(StyleNames.EarnedWord, PickingMode.Ignore);
        private readonly Label _charge = Classed.Label(StyleNames.EarnedCount, PickingMode.Ignore);
        private readonly Label _chargeWord = Classed.Label(StyleNames.EarnedWord, PickingMode.Ignore);
        private readonly VisualElement _chargeStub;

        public EarnedTicket(Ink ink)
        {
            AddToClassList(StyleNames.Earned);
            pickingMode = PickingMode.Ignore;
            VisualElement goldStub = StubOf(Classed.Element(StyleNames.EarnedCoins, PickingMode.Ignore), _gold, _goldWord);
            goldStub.AddToClassList(StyleNames.EarnedGold);
            _chargeStub = StubOf(new InsightMark(ink), _charge, _chargeWord);
            var paper = new TicketPaper(ink, PaperCut.Earned, StyleNames.EarnedPaper);
            paper.Add(goldStub);
            paper.Add(_chargeStub);
            paper.MakeOf(goldStub, _chargeStub);
            Add(paper);
            Add(new CoinsFigure(ink, ReadOnlyArray.Of(5, 3)));
        }

        /// <summary>Shows what the win gave, or no ticket.</summary>
        public void Show(Option<EarnedPicture> earned)
        {
            Display(this, earned.HasValue);
            if (!earned.TryGet(out EarnedPicture? picture))
            {
                return;
            }

            _gold.text = picture.Gold;
            _goldWord.text = picture.GoldWord;
            _charge.text = picture.Charge.Or(string.Empty);
            _chargeWord.text = picture.ChargeWord;
            Display(_chargeStub, picture.Charge.HasValue);
            EnableInClassList(StyleNames.EarnedAlone, !picture.Charge.HasValue);
        }

        /// <summary>A stub: what it is about, and beside that how much of it over its name.</summary>
        private static VisualElement StubOf(VisualElement thing, Label count, Label word) =>
            Classed.Box(StyleNames.EarnedStub, thing, Classed.Box(StyleNames.EarnedWhat, count, word));

        private static void Display(VisualElement element, bool shown) => element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
    }
}

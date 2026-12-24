using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Development;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Client.Shop
{
    /// <summary>What a development build's store asks, on a slip over every screen, where a phone's store would open its own window (<see cref="TestStore"/>).</summary>
    internal sealed class TestStoreSlip
    {
        private readonly TestStore _store;

        public TestStoreSlip(TestStore store, Ink ink)
        {
            _store = store;
            View = new SlipView(ink, Answer);
            store.Changed = Show;
        }

        public SlipView View { get; }

        private void Show() => View.Show(
            _store.Asks.TryGet(out StoreProduct product) ? Option.Some(SlipPicture.OfTheTestStore(product)) : Option.None<SlipPicture>());

        private void Answer(SlipAct act)
        {
            if (act == SlipAct.Buy)
            {
                _store.Sell();
            }
            else
            {
                _store.Leave();
            }
        }
    }
}

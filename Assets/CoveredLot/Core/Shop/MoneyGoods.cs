namespace CoveredLot.Core.Shop
{
    /// <summary>How what costs money stands in the shop. Closed set.</summary>
    public abstract class MoneyGoods
    {
        private MoneyGoods()
        {
        }

        /// <summary>The player cannot buy for money (Q110): no price in money shows.</summary>
        public sealed class Off : MoneyGoods
        {
            internal Off()
            {
            }
        }

        /// <summary>The store has been asked for the prices, and has not answered yet.</summary>
        public sealed class Asked : MoneyGoods
        {
            internal Asked()
            {
            }
        }

        /// <summary>The store did not answer.</summary>
        public sealed class NoAnswer : MoneyGoods
        {
            internal NoAnswer()
            {
            }
        }

        public sealed class OnSale : MoneyGoods
        {
            internal OnSale(StorePrices prices) => Prices = prices;

            public StorePrices Prices { get; }
        }
    }
}

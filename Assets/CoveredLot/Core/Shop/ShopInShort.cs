using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>The shop as home's plate shows it: the player's gold, and whether the starter pack waits there unseen.</summary>
    public sealed class ShopInShort
    {
        internal ShopInShort(Gold gold, bool isNew)
        {
            Gold = gold;
            IsNew = isNew;
        }

        public Gold Gold { get; }

        public bool IsNew { get; }
    }
}

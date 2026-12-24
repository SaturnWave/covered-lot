using System;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The store's own name for one purchase: the same each time the store tells of it, and no other purchase's. The game only
    /// compares it, to hand out no purchase twice (<see cref="StoreNotes"/>).
    /// </summary>
    public sealed class PurchaseId : IEquatable<PurchaseId>
    {
        public PurchaseId(string text) =>
            Text = text.Length > 0 ? text : throw new ArgumentException("A store names every purchase.", nameof(text));

        public string Text { get; }

        public bool Equals(PurchaseId? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as PurchaseId);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

        public override string ToString() => Text;
    }
}

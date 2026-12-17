namespace CoveredLotCloud
{
    /// <summary>A value as it was read, with Cloud Save's write lock; no lock when nothing was stored.</summary>
    public sealed record Stored<T>(T Value, string? WriteLock);
}

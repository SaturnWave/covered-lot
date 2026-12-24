namespace CoveredLot.PackParts
{
    /// <summary>A file of a pack in parts: its path in the game's Levels folder, and its text.</summary>
    public sealed record PartFile(string Path, string Text);
}

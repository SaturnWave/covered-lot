using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The host's part of the smoke test: the text of a golden record, handed over unchanged, or None when it holds no such
    /// text. The game's host, the Client's ResourcesGoldenTexts, reads Unity's Resources; the tests read the files on disk
    /// or texts of their own. What a text means is the smoke test's business, so a host neither checks nor changes one.
    /// </summary>
    public interface IGoldenTexts
    {
        Option<string> Read(GoldenRecord record);
    }
}

using System;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLotCloud.Check
{
    /// <summary>The changed fingerprints that records the module must refuse name.</summary>
    public static class Fingerprints
    {
        /// <summary>The fingerprint with its first hex digit changed: well formed, and not the level's.</summary>
        public static LevelFingerprint OneDigitChanged(LevelFingerprint fingerprint)
        {
            string hex = fingerprint.Hex;
            string changed = string.Concat(hex[0] == '0' ? "1" : "0", hex.AsSpan(1));
            return LevelFingerprint.Parse(changed).TryGet(out LevelFingerprint parsed)
                ? parsed
                : throw new InvalidOperationException("A fingerprint with one digit changed does not parse.");
        }
    }
}

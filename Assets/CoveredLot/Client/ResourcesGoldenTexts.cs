using CoveredLot.Core.Development;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The game's host of the engine's golden records (P11): the TextAssets that Unity's Resources hold under
    /// Assets/Generated/Resources/Golden, which ship in the player for the development build's smoke test. Each record is
    /// loaded by its Resources path, handed over unchanged, and the asset is unloaded once its text is read. This is the
    /// one place where a missing record, a null from Resources.Load, becomes None.
    /// </summary>
    public sealed class ResourcesGoldenTexts : IGoldenTexts
    {
        public Option<string> Read(GoldenRecord record)
        {
            TextAsset? asset = Resources.Load<TextAsset>(record.ResourcesPath);
            if (asset == null)
            {
                return Option.None<string>();
            }

            try
            {
                return Option.Some(asset.text);
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }
    }
}

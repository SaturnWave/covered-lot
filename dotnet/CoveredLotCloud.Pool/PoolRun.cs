using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using PuzzleCore.Randomness;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// One generation of boards for a pool: a pack id drawn at random for it, and the folder the engine writes the boards
    /// into. The engine builds a board from public inputs only, the pack id among them, so the pack id is the secret that
    /// keeps a board unknown until it is served (Q99): 128 random bits after the pool's start, never served and never
    /// shown. The folder is named by the time the run started, so naming it shows nothing of the pack id; the engine's
    /// files in it carry the pack id.
    /// </summary>
    public sealed class PoolRun
    {
        private const int SecretBytes = 16;

        private PoolRun(PackId pack, string folder)
        {
            Pack = pack;
            Folder = folder;
        }

        public PackId Pack { get; }

        public string Folder { get; }

        /// <summary>Draws the run's pack id for the pool asked for and makes its folder in the pool folder. Throws <see cref="PoolException"/> when the folder exists.</summary>
        public static PoolRun Start(string poolDirectory, PoolAsk ask, TimeProvider clock)
        {
            string stamp = clock.GetUtcNow().UtcDateTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string folder = Path.Combine(poolDirectory, "run-" + stamp);
            if (Directory.Exists(folder))
            {
                throw new PoolException("The run folder " + folder + " is there already; start the fill again.");
            }

            string secret = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(SecretBytes));
            PackId pack = PackId.Parse(ask.PackPrefix + secret).TryGet(out PackId parsed)
                ? parsed
                : throw new InvalidOperationException("A pool pack id is not a pack id.");
            Directory.CreateDirectory(folder);
            return new PoolRun(pack, folder);
        }
    }
}

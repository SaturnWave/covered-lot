using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The test players a run makes. Each one's id is added to the player file, a line each, before the run uses the player,
    /// so that tools/cloud-check.sh deletes every one, even after a run that broke off. The console shows each id cut short.
    /// </summary>
    public sealed class TestPlayers
    {
        private readonly UgsRest _ugs;
        private readonly string _file;
        private readonly List<TestPlayer> _made = new();
        private readonly Lock _gate = new();

        public TestPlayers(UgsRest ugs, string file)
        {
            _ugs = ugs;
            _file = file;
        }

        /// <summary>Every player made so far, in the order made.</summary>
        public IReadOnlyList<TestPlayer> Made
        {
            get
            {
                lock (_gate)
                {
                    return _made.ToArray();
                }
            }
        }

        /// <summary>
        /// A new anonymous test player, whose id the player file holds once this returns. Throws
        /// <see cref="CheckBrokeOffException"/> when the sign-up gives no player.
        /// </summary>
        public async Task<TestPlayer> SignUpAsync()
        {
            TestPlayer player = await _ugs.SignUpAsync();
            lock (_gate)
            {
                string? folder = Path.GetDirectoryName(Path.GetFullPath(_file));
                if (folder is not null)
                {
                    Directory.CreateDirectory(folder);
                }

                File.AppendAllText(_file, player.Id + "\n");
                _made.Add(player);
            }

            Console.WriteLine("made " + player);
            return player;
        }

        /// <summary>The text with the id of every player made so far cut short wherever it appears.</summary>
        public string Mask(string text)
        {
            string masked = text;
            foreach (TestPlayer player in Made)
            {
                masked = player.Mask(masked);
            }

            return masked;
        }
    }
}

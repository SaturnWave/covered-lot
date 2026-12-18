using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The test players a run makes, and those it signs in again. Each made player's id is added to the player file, a line
    /// each, before the run uses the player, so that tools/cloud-check.sh deletes every one, even after a run that broke
    /// off; a player signed in again is one a bots' run kept for its week's close, whose id the close's player file holds.
    /// The console shows each id cut short.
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

        /// <summary>Every player made or signed in again so far, in that order, each once with its latest tokens.</summary>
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

        /// <summary>
        /// The kept player signed in again with its session token, as one of <see cref="Made"/>: in the place of the made
        /// player with its id, when this run made it. Throws <see cref="CheckBrokeOffException"/> when the sign-in gives no
        /// player, or another one.
        /// </summary>
        public async Task<TestPlayer> SignInAsync(KeptPlayer kept)
        {
            TestPlayer player = await _ugs.SignInAsync(kept.Session);
            if (player.Id != kept.Id)
            {
                throw new CheckBrokeOffException("The session token of a kept test player signed in another player.");
            }

            lock (_gate)
            {
                int made = _made.FindIndex(earlier => earlier.Id == player.Id);
                if (made >= 0)
                {
                    _made[made] = player;
                }
                else
                {
                    _made.Add(player);
                }
            }

            Console.WriteLine("signed in " + player + " again, " + (player.Session == kept.Session ? "its session token unchanged" : "with a new session token"));
            return player;
        }

        /// <summary>The text with the id of every player made or signed in so far cut short wherever it appears.</summary>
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

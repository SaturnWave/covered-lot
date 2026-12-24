using CoveredLot.Core.Saves;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The save of the campaign as a file on the phone (P15 item 9): covered-lot-save.json in the folder given, kept as
    /// <see cref="KeptFile"/> keeps a file. A save that is there but cannot be read, or that the game cannot play on from, is
    /// renamed (<see cref="KeptFile.PutAside"/>), so that the new player's never takes its place.
    /// </summary>
    internal sealed class FileCampaignSave : ICampaignFile
    {
        public const string FileName = "covered-lot-save.json";

        private readonly KeptFile _file;

        public FileCampaignSave(string folder) => _file = new KeptFile(folder, FileName, "campaign's save");

        public Option<string> Read()
        {
            Option<string> text = _file.Read();
            if (!text.HasValue && _file.Exists)
            {
                _ = _file.PutAside();
            }

            return text;
        }

        public void Write(string text) => _ = _file.Write(text);

        public void PutAside(string why)
        {
            Debug.LogWarning("The game cannot play on from the campaign's save at " + _file.Path + " (" + why + "), so it puts the file aside and starts at Level 1.");
            _ = _file.PutAside();
        }
    }
}

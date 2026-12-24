using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The install's save as a file on the phone (P12): greybox-save.txt in the folder given, which the game takes from
    /// Application.persistentDataPath, kept as <see cref="KeptFile"/> keeps a file: UTF-8 without a byte-order mark,
    /// written beside the file and flushed to the disk before it takes the file's place. Read gives None for a missing
    /// file, and for one that does not read as a save, which it logs as a warning. A file that cannot be read or written is
    /// logged as an error and the game goes on without it: a lost save sends the player back to the code screen, which
    /// brings the same form back. The store's version reads the one the closed test left (<see cref="StoreStart"/>).
    /// </summary>
    public sealed class FileTestSaves : ITestSaves
    {
        public const string FileName = "greybox-save.txt";

        private readonly KeptFile _file;

        public FileTestSaves(string folder) => _file = new KeptFile(folder, FileName, "save");

        public Option<TestSave> Read()
        {
            if (!_file.Read().TryGet(out string? text))
            {
                return Option.None<TestSave>();
            }

            Option<TestSave> save = TestSaveText.Read(text);
            if (!save.HasValue)
            {
                Debug.LogWarning("The file at " + _file.Path + " does not read as a save, so the game goes on without it.");
            }

            return save;
        }

        public void Write(TestSave save) => _ = _file.Write(TestSaveText.Write(save));
    }
}

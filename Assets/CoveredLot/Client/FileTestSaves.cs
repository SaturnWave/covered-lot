using System;
using System.IO;
using System.Text;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The install's save as a file on the phone (P12): greybox-save.txt in the folder given, which the game takes from
    /// Application.persistentDataPath, as UTF-8 without a byte-order mark. Read gives None for a missing file, and for one
    /// that does not read as a save, which it logs as a warning. Write writes the new text beside the file, flushes it to
    /// the disk, and only then puts it in the file's place, so a game stopped while writing keeps the save before, and the
    /// file never holds text that has not reached the disk. A file that cannot be read or written is logged as an error and
    /// the game goes on without it: a lost save sends the player back to the code screen, which brings the same form back.
    /// </summary>
    public sealed class FileTestSaves : ITestSaves
    {
        public const string FileName = "greybox-save.txt";

        private static readonly Encoding Utf8WithoutMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private readonly string _path;

        public FileTestSaves(string folder) => _path = Path.Combine(folder, FileName);

        public Option<TestSave> Read()
        {
            if (!File.Exists(_path))
            {
                return Option.None<TestSave>();
            }

            try
            {
                Option<TestSave> save = TestSaveText.Read(File.ReadAllText(_path, Utf8WithoutMark));
                if (!save.HasValue)
                {
                    Debug.LogWarning("The file at " + _path + " does not read as a save, so the game starts from the code screen.");
                }

                return save;
            }
            catch (IOException problem)
            {
                return Unread(problem);
            }
            catch (UnauthorizedAccessException problem)
            {
                return Unread(problem);
            }
        }

        public void Write(TestSave save)
        {
            string written = _path + ".new";
            try
            {
                WriteToTheDisk(written, TestSaveText.Write(save));
                if (File.Exists(_path))
                {
                    File.Replace(written, _path, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(written, _path);
                }
            }
            catch (IOException problem)
            {
                Debug.LogError("The save could not be written to " + _path + ": " + problem.Message);
            }
            catch (UnauthorizedAccessException problem)
            {
                Debug.LogError("The save could not be written to " + _path + ": " + problem.Message);
            }
        }

        /// <summary>Writes the text to the file, in place of anything there, and waits until it has reached the disk.</summary>
        private static void WriteToTheDisk(string path, string text)
        {
            byte[] bytes = Utf8WithoutMark.GetBytes(text);
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }
        }

        private Option<TestSave> Unread(Exception problem)
        {
            Debug.LogError("The save at " + _path + " could not be read: " + problem.Message);
            return Option.None<TestSave>();
        }
    }
}

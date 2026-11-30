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
    /// Application.persistentDataPath, as UTF-8 without a byte-order mark. Read gives None for a missing file or one that
    /// does not read as a save. Write writes the new text beside the file and then puts it in the file's place, so a game
    /// stopped while writing keeps the save before. A file that cannot be read or written is logged as an error and the
    /// game goes on without it: a lost save sends the player back to the code screen, which brings the same form back.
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
                return TestSaveText.Read(File.ReadAllText(_path, Utf8WithoutMark));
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
                File.WriteAllText(written, TestSaveText.Write(save), Utf8WithoutMark);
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

        private Option<TestSave> Unread(Exception problem)
        {
            Debug.LogError("The save at " + _path + " could not be read: " + problem.Message);
            return Option.None<TestSave>();
        }
    }
}

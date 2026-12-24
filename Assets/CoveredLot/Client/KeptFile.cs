using System;
using System.IO;
using System.Text;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// A text file the game keeps in a folder on the phone (P12), as UTF-8 without a byte-order mark. Read gives its text
    /// whole. Write writes the new text beside the file, flushes it to the disk and only then puts it in the file's place,
    /// so a game stopped while writing keeps the text before, and the file never holds text that has not reached the disk.
    /// The folder must exist: a file never makes one. A file that cannot be read or written is logged as an error, which
    /// names what the file keeps, and the game goes on without it.
    /// </summary>
    internal sealed class KeptFile
    {
        private static readonly Encoding Utf8WithoutMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>What a file put aside has after its name: the first of these that is free. The last is used again once all are taken.</summary>
        private static readonly string[] AsideEndings = { ".unread-1", ".unread-2", ".unread-3", ".unread-4", ".unread-5" };

        /// <summary>What the file keeps, as the log names it, such as "save".</summary>
        private readonly string _keeps;

        public KeptFile(string folder, string name, string keeps)
        {
            Path = System.IO.Path.Combine(folder, name);
            _keeps = keeps;
        }

        public string Path { get; }

        /// <summary>Whether the file is there, read or not.</summary>
        public bool Exists => File.Exists(Path);

        /// <summary>The file's text; None when there is no file, or when it could not be read, which is logged as an error.</summary>
        public Option<string> Read()
        {
            if (!File.Exists(Path))
            {
                return Option.None<string>();
            }

            try
            {
                return Option.Some(File.ReadAllText(Path, Utf8WithoutMark));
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

        /// <summary>Puts the text in the file's place once it has reached the disk. Returns whether the file holds it now.</summary>
        public bool Write(string text)
        {
            string written = Path + ".new";
            try
            {
                WriteToTheDisk(written, text);
                if (File.Exists(Path))
                {
                    File.Replace(written, Path, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(written, Path);
                }

                return true;
            }
            catch (IOException problem)
            {
                return Unwritten(problem);
            }
            catch (UnauthorizedAccessException problem)
            {
                return Unwritten(problem);
            }
        }

        /// <summary>
        /// Renames the file, so that a later one takes no place of it (<see cref="AsideEndings"/>). Returns whether it is out of
        /// the way; one that could not be renamed is logged as an error.
        /// </summary>
        public bool PutAside()
        {
            string free = Array.Find(AsideEndings, ending => !File.Exists(Path + ending)) ?? AsideEndings[AsideEndings.Length - 1];
            try
            {
                File.Delete(Path + free);
                File.Move(Path, Path + free);
                return true;
            }
            catch (IOException problem)
            {
                return NotPutAside(problem);
            }
            catch (UnauthorizedAccessException problem)
            {
                return NotPutAside(problem);
            }
        }

        /// <summary>
        /// Deletes the file, and a new text left beside it by a write that was stopped. Returns whether both are gone; one
        /// that could not be deleted is logged as an error.
        /// </summary>
        public bool Delete()
        {
            try
            {
                File.Delete(Path);
                File.Delete(Path + ".new");
                return true;
            }
            catch (IOException problem)
            {
                return Undeleted(problem);
            }
            catch (UnauthorizedAccessException problem)
            {
                return Undeleted(problem);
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

        private Option<string> Unread(Exception problem)
        {
            Debug.LogError("The " + _keeps + " at " + Path + " could not be read: " + problem.Message);
            return Option.None<string>();
        }

        private bool NotPutAside(Exception problem)
        {
            Debug.LogError("The " + _keeps + " at " + Path + " could not be put aside: " + problem.Message);
            return false;
        }

        private bool Undeleted(Exception problem)
        {
            Debug.LogError("The " + _keeps + " at " + Path + " could not be deleted: " + problem.Message);
            return false;
        }

        private bool Unwritten(Exception problem)
        {
            Debug.LogError("The " + _keeps + " could not be written to " + Path + ": " + problem.Message);
            return false;
        }
    }
}

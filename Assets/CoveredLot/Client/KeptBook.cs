using System;
using System.Collections.Generic;
using CoveredLot.Core;
using PuzzleCore;
using PuzzleCore.Json;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// A book of the player's as a file on the phone beside the save, kept as <see cref="KeptFile"/> keeps a file. Read
    /// gives None for a missing file, and for one that does not read as the book, which it logs as a warning naming only
    /// where the book does not read: a book may hold the text of a lot, which the game never logs. With None its desk starts
    /// from an empty book.
    /// </summary>
    internal sealed class KeptBook<T>
        where T : class
    {
        private readonly KeptFile _file;
        private readonly string _of;
        private readonly Func<string, FileLoadResult<T>> _read;
        private readonly Func<T, string> _write;

        /// <param name="folder">The save's folder, which must exist.</param>
        /// <param name="fileName">The book's file in it.</param>
        /// <param name="of">What the book is of, as the log names it: "Daily Lot".</param>
        /// <param name="read">Reads the book from its text.</param>
        /// <param name="write">The book's text.</param>
        public KeptBook(string folder, string fileName, string of, Func<string, FileLoadResult<T>> read, Func<T, string> write)
        {
            _file = new KeptFile(folder, fileName, of + "'s book");
            _of = of;
            _read = read;
            _write = write;
        }

        public Option<T> Read()
        {
            if (!_file.Read().TryGet(out string? text))
            {
                return Option.None<T>();
            }

            FileLoadResult<T> result = _read(text);
            switch (result)
            {
                case FileLoadResult<T>.Loaded loaded:
                    return Option.Some(loaded.Value);
                case FileLoadResult<T>.Invalid invalid:
                    Debug.LogWarning("The " + _of + "'s book at " + _file.Path + " does not read at " + PathsOf(invalid.Problems) + ", so the " + _of + " starts from an empty book.");
                    return Option.None<T>();
                default:
                    throw new UnknownEngineCaseException(result);
            }
        }

        public void Write(T book) => _ = _file.Write(_write(book));

        /// <summary>Where the problems lie in the file, without their words, which may quote what the book holds.</summary>
        private static string PathsOf(IReadOnlyList<FileProblem> problems)
        {
            string[] paths = new string[problems.Count];
            for (int index = 0; index < problems.Count; index++)
            {
                paths[index] = problems[index].Path;
            }

            return string.Join(", ", paths);
        }
    }
}

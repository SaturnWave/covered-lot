using System.Collections.Generic;
using CoveredLot.Core;
using CoveredLot.Core.Daily;
using PuzzleCore;
using PuzzleCore.Json;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The player's Daily Lot book as a file on the phone (Q182): covered-lot-daily.json beside the save, kept as
    /// <see cref="KeptFile"/> keeps a file. Read gives None for a missing file, and for one that does not read as a book,
    /// which it logs as a warning naming only where the book does not read: the book holds the text of the lots it served,
    /// which the game never logs. With None the desk starts from an empty book.
    /// </summary>
    public sealed class FileDailyBooks : IDailyBooks
    {
        public const string FileName = "covered-lot-daily.json";

        private readonly KeptFile _file;

        public FileDailyBooks(string folder) => _file = new KeptFile(folder, FileName, "Daily Lot's book");

        public Option<DailyBook> Read()
        {
            if (!_file.Read().TryGet(out string? text))
            {
                return Option.None<DailyBook>();
            }

            FileLoadResult<DailyBook> result = DailyBookJson.Read(text);
            switch (result)
            {
                case FileLoadResult<DailyBook>.Loaded loaded:
                    return Option.Some(loaded.Value);
                case FileLoadResult<DailyBook>.Invalid invalid:
                    Debug.LogWarning("The Daily Lot's book at " + _file.Path + " does not read at " + PathsOf(invalid.Problems) + ", so the Daily Lot starts from an empty book.");
                    return Option.None<DailyBook>();
                default:
                    throw new UnknownEngineCaseException(result);
            }
        }

        public void Write(DailyBook book) => _ = _file.Write(DailyBookJson.Write(book));

        /// <summary>Where the problems lie in the file, without their words, which may quote a lot's text.</summary>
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

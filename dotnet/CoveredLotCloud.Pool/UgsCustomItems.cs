using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// The Private custom items of the project's environment, read and written through the UGS tool, which must already be
    /// signed in: this tool never reads its login. A Private item is only a server's to read or write. The values pass
    /// through memory and the tool's arguments only. A failed call's output goes to the pool folder's error file, never to
    /// the terminal, since it may hold a board.
    /// </summary>
    public sealed class UgsCustomItems
    {
        private const string Visibility = "private";

        /// <summary>A bound on the pages of one item, far over the 100 pages of 20 that its 2000 keys fill, so a cursor that never ends stops.</summary>
        private const int MostPages = 1000;

        private readonly PoolOptions _options;

        public UgsCustomItems(PoolOptions options)
        {
            _options = options;
            ErrorFile = Path.Combine(options.PoolDirectory, "ugs-errors.txt");
        }

        /// <summary>The file a failed call's output is added to.</summary>
        public string ErrorFile { get; }

        /// <summary>Every item the Private custom item holds, page by page; none when it holds none.</summary>
        public IReadOnlyList<CustomItem> Items(string customId)
        {
            var items = new List<CustomItem>();
            var cursors = new HashSet<string>(StringComparer.Ordinal);
            Option<string> after = Option.None<string>();
            for (int page = 0; page < MostPages; page++)
            {
                var arguments = new List<string> { "cloud-save", "data", "custom", "get", "--custom-id", customId, "--visibility", Visibility };
                if (after.TryGet(out string? cursor))
                {
                    arguments.Add("--after");
                    arguments.Add(cursor);
                }

                CustomItemPage read = PageOf(Call(arguments, "the read of " + customId), customId);
                items.AddRange(read.Items);
                if (!read.After.TryGet(out string? next))
                {
                    return items;
                }

                if (!cursors.Add(next))
                {
                    throw new PoolException("The UGS tool's pages of " + customId + " come round to a page they gave before.");
                }

                after = Option.Some(next);
            }

            throw new PoolException("The custom item " + customId + " gives more pages than it can hold.");
        }

        /// <summary>Writes the key's value with no write lock, which Cloud Save takes as a new item; the caller knows the key is free.</summary>
        public void Create(string customId, string key, JObject value) => Set(customId, key, value);

        /// <summary>
        /// Writes the key's value with no write lock over the value it holds, which Cloud Save does without a check of who
        /// wrote it last; the caller is the value's only writer.
        /// </summary>
        public void Overwrite(string customId, string key, JObject value) => Set(customId, key, value);

        private void Set(string customId, string key, JObject value) =>
            Call(
                new List<string>
                {
                    "cloud-save", "data", "custom", "set", "--custom-id", customId, "--key", key,
                    "--value", value.ToString(Formatting.None), "--visibility", Visibility,
                },
                "the write of " + key + " to " + customId);

        private static CustomItemPage PageOf(string output, string customId)
        {
            try
            {
                return CustomItemPage.Read(output);
            }
            catch (FormatException unreadable)
            {
                throw new PoolException("The UGS tool's page of " + customId + " does not read: " + unreadable.Message, unreadable);
            }
        }

        /// <summary>Runs the UGS tool on the project's environment; its standard output, or a <see cref="PoolException"/> when it fails.</summary>
        private string Call(List<string> arguments, string what)
        {
            arguments.AddRange(new[] { "-p", _options.ProjectId, "-e", _options.Environment, "--json" });
            ProcessOutput output = ChildProcess.Run(_options.Ugs, arguments);
            if (output.ExitCode == 0)
            {
                return output.StandardOutput;
            }

            string exitCode = output.ExitCode.ToString(CultureInfo.InvariantCulture);
            File.AppendAllText(ErrorFile, "== " + what + ": exit code " + exitCode + "\n" + output.StandardOutput + output.StandardError + "\n");
            throw new PoolException("The UGS tool failed on " + what + " with exit code " + exitCode + "; its output is in " + ErrorFile + ".");
        }
    }
}

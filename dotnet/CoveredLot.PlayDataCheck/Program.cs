using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient.Analytics;

namespace CoveredLot.PlayDataCheck
{
    /// <summary>
    /// "CoveredLot.PlayDataCheck &lt;folder&gt; &lt;records-folder&gt;", the schema test of the play data and the reading half
    /// of tools/validate-records.sh (the game bot's terms, Q1; P12's gate): it finds every folder at or under &lt;folder&gt;
    /// where the game kept play data, reads that play data as strictly as the game reads its own, checks each event against
    /// shared §5 (<see cref="EventSchema"/>), writes each record to a file of its own for the engine's validate, and says
    /// what each folder held.
    /// <list type="bullet">
    /// <item>A folder kept play data when it holds the outbox's file or the sink's folder, as the game's PlayDataKeeper
    /// names them: a leg's folder of a bot run, in the editor or copied off a phone.</item>
    /// <item>The outbox's file is read with the shared client package's reader (<see cref="OutboxText.Read"/>). So is each
    /// envelope the sink tied to no destination kept, as the one batch of an outbox that has written none of it, since the
    /// package reads an envelope only inside its outbox's file; a problem's path then starts at $.batches[0].envelope.</item>
    /// <item>A batch kept more than once (written to the sink and still in the outbox, or written again as it grew) counts
    /// once, in the copy with the most changes: the outbox only ever adds to a batch, so that copy holds the others.</item>
    /// <item>Every batch is Covered Lot's, of the game jam, and every event is as shared §5 writes it; the first
    /// <see cref="MostEventProblemsShown"/> problems of a folder's events are shown, and how many more there are.</item>
    /// <item>The records go to &lt;records-folder&gt;/&lt;name&gt;/NNNN.json, where &lt;name&gt; is the folder's path from
    /// the one that holds &lt;folder&gt;, the oldest batch's first and each batch's in the order the game made them: each
    /// the exact text the game's RecordJson wrote, as UTF-8 with no byte-order mark.</item>
    /// </list>
    /// Exit code 0 = every file read, every event as §5 writes it and every record written; 1 = the play data break a rule
    /// (an event not as §5 writes it, a batch of another game, two copies of a batch with as many changes that differ, or a
    /// record the outbox dropped, which validate then never sees); 2 = bad arguments, no play data at or under the folder,
    /// or a file that cannot be read or that the package's reader refuses.
    /// </summary>
    internal static class Program
    {
        /// <summary>The outbox's file, as the game's PlayDataKeeper (CoveredLot.Client) names it.</summary>
        private const string OutboxFileName = "greybox-outbox.json";

        /// <summary>The sink's folder beside it, as PlayDataKeeper names it.</summary>
        private const string SinkFolderName = "play-data";

        /// <summary>Covered Lot's game, as an envelope and its events name it.</summary>
        private const string Game = "jam";

        private const int MostEventProblemsShown = 20;

        private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        /// <summary>What a folder's play data come to; the exit code is the worst of them.</summary>
        private enum Verdict
        {
            Read = 0,
            BrokenRule = 1,
            Unreadable = 2,
        }

        private static int Main(string[] arguments)
        {
            TextWriter output = Console.Out;
            if (arguments.Length != 2 || !Directory.Exists(arguments[0]) || Path.Exists(arguments[1]))
            {
                output.Write("usage: CoveredLot.PlayDataCheck <folder> <records-folder>, a folder that exists and a records folder that does not\n");
                return (int)Verdict.Unreadable;
            }

            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(arguments[0]));
            IReadOnlyList<string> folders = FoldersWithPlayData(root);
            if (folders.Count == 0)
            {
                output.Write(root + ": no play data at or under it\n");
                return (int)Verdict.Unreadable;
            }

            string namesFrom = Directory.GetParent(root)?.FullName ?? root;
            Verdict worst = Verdict.Read;
            foreach (string folder in folders)
            {
                Verdict verdict = Read(folder, Name(namesFrom, folder), arguments[1], output);
                worst = verdict > worst ? verdict : worst;
            }

            return (int)worst;
        }

        /// <summary>The folders at or under the root that hold the outbox's file or the sink's folder, in ordinal order.</summary>
        private static IReadOnlyList<string> FoldersWithPlayData(string root) =>
            new[] { root }
                .Concat(Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories))
                .Where(folder => File.Exists(Path.Combine(folder, OutboxFileName)) || Directory.Exists(Path.Combine(folder, SinkFolderName)))
                .OrderBy(folder => folder, StringComparer.Ordinal)
                .ToList();

        /// <summary>A folder's name in the lines and under the records folder: its path from namesFrom, with forward slashes.</summary>
        private static string Name(string namesFrom, string folder) =>
            Path.GetRelativePath(namesFrom, folder).Replace(Path.DirectorySeparatorChar, '/');

        /// <summary>One folder's play data: read, each batch once, its records written, and lines that say what it held.</summary>
        private static Verdict Read(string folder, string name, string recordsFolder, TextWriter output)
        {
            var unreadable = new List<string>();
            IReadOnlyList<OutboxBatch> inOutbox = OutboxFile(folder, unreadable);
            IReadOnlyList<OutboxBatch> inSink = SinkFiles(folder, unreadable);
            var broken = new List<string>();
            IReadOnlyList<OutboxBatch> batches = EachOnce(inOutbox.Concat(inSink), broken);
            broken.AddRange(OfAnotherGame(batches));
            broken.AddRange(DroppedRecords(batches));
            List<string> events = EventProblems(batches).ToList();
            broken.AddRange(events.Take(MostEventProblemsShown));
            if (events.Count > MostEventProblemsShown)
            {
                broken.Add("and " + Number(events.Count - MostEventProblemsShown) + " more problems with the events");
            }

            int records = WriteRecords(batches, Path.Combine(recordsFolder, name));
            output.Write(name + ": " + Held(batches, inOutbox.Count, inSink.Count, records, events.Count) + "\n");
            foreach (string problem in unreadable.Concat(broken))
            {
                output.Write(name + ": " + problem + "\n");
            }

            return unreadable.Count > 0 ? Verdict.Unreadable : broken.Count > 0 ? Verdict.BrokenRule : Verdict.Read;
        }

        /// <summary>The batches in the folder's outbox file: none when it has none, or when the file cannot be read.</summary>
        private static IReadOnlyList<OutboxBatch> OutboxFile(string folder, List<string> unreadable)
        {
            string path = Path.Combine(folder, OutboxFileName);
            if (!File.Exists(path) || !TextOf(path, OutboxFileName, unreadable).TryGet(out string? text))
            {
                return Array.Empty<OutboxBatch>();
            }

            return BatchesIn(OutboxText.Read(text), OutboxFileName, unreadable);
        }

        /// <summary>The batches of the envelopes in the folder's sink folder, each the one batch of an outbox.</summary>
        private static IReadOnlyList<OutboxBatch> SinkFiles(string folder, List<string> unreadable)
        {
            string sink = Path.Combine(folder, SinkFolderName);
            if (!Directory.Exists(sink))
            {
                return Array.Empty<OutboxBatch>();
            }

            var batches = new List<OutboxBatch>();
            foreach (string path in Directory.EnumerateFiles(sink).OrderBy(path => path, StringComparer.Ordinal))
            {
                string file = SinkFolderName + "/" + Path.GetFileName(path);
                if (TextOf(path, file, unreadable).TryGet(out string? text))
                {
                    batches.AddRange(BatchesIn(OutboxText.Read(AsOutbox(text)), file, unreadable));
                }
            }

            return batches;
        }

        /// <summary>A file's text, read as strict UTF-8; None, after noting why, when it cannot be read.</summary>
        private static Option<string> TextOf(string path, string file, List<string> unreadable)
        {
            try
            {
                return Option.Some(File.ReadAllText(path, Utf8));
            }
            catch (IOException problem)
            {
                return CannotRead(file, problem, unreadable);
            }
            catch (UnauthorizedAccessException problem)
            {
                return CannotRead(file, problem, unreadable);
            }
            catch (DecoderFallbackException problem)
            {
                return CannotRead(file, problem, unreadable);
            }
        }

        private static Option<string> CannotRead(string file, Exception problem, List<string> unreadable)
        {
            unreadable.Add(file + ": cannot read: " + problem.Message);
            return Option.None<string>();
        }

        /// <summary>
        /// The envelope a sink's file holds, as the one batch of an outbox that has written none of it: the form the package's
        /// reader takes. Text that is not JSON stays as it is, for the reader to refuse.
        /// </summary>
        private static string AsOutbox(string envelope) =>
            JsonReader.Parse(envelope) is JsonParseResult.Parsed parsed
                ? JsonWriter.Canonical(new JsonObject(new[]
                {
                    new JsonMember("format", new JsonString(OutboxText.Format)),
                    new JsonMember("format_version", new JsonInteger(OutboxText.FormatVersion)),
                    new JsonMember("writes", new JsonObject(new[]
                    {
                        new JsonMember("day", new JsonInteger(0)),
                        new JsonMember("count", new JsonInteger(0)),
                    })),
                    new JsonMember("batches", new JsonArray(new JsonValue[]
                    {
                        new JsonObject(new[]
                        {
                            new JsonMember("changes_written", new JsonInteger(0)),
                            new JsonMember("envelope", parsed.Value),
                        }),
                    })),
                }))
                : envelope;

        /// <summary>The batches a read gave; none, after noting each problem, when the reader refused the file.</summary>
        private static IReadOnlyList<OutboxBatch> BatchesIn(FileLoadResult<Outbox> read, string file, List<string> unreadable)
        {
            switch (read)
            {
                case FileLoadResult<Outbox>.Loaded loaded:
                    return loaded.Value.Batches;
                case FileLoadResult<Outbox>.Invalid invalid:
                    unreadable.AddRange(invalid.Problems.Select(problem => file + ": " + problem.ToString()));
                    return Array.Empty<OutboxBatch>();
                default:
                    throw new InvalidOperationException("Unknown file load result.");
            }
        }

        /// <summary>
        /// Each batch once, oldest first: of its copies, the one with the most changes. Two copies with as many changes must
        /// be the same envelope; a pair that is not breaks the outbox's rule that a batch only grows.
        /// </summary>
        private static IReadOnlyList<OutboxBatch> EachOnce(IEnumerable<OutboxBatch> copies, List<string> broken)
        {
            var newest = new Dictionary<string, OutboxBatch>(StringComparer.Ordinal);
            foreach (OutboxBatch copy in copies)
            {
                if (!newest.TryGetValue(copy.Key, out OutboxBatch? kept) || copy.Changes > kept.Changes)
                {
                    newest[copy.Key] = copy;
                }
                else if (copy.Changes == kept.Changes && EnvelopeText(copy) != EnvelopeText(kept))
                {
                    broken.Add("batch " + copy.Key + " has two copies of " + Number(copy.Changes) + " changes that differ");
                }
            }

            return newest.Values.OrderBy(batch => batch.OpenedAt.UnixSeconds).ThenBy(batch => batch.Session.Value).ToList();
        }

        private static string EnvelopeText(OutboxBatch batch) => JsonWriter.Canonical(Envelope.Json(batch));

        private static IEnumerable<string> OfAnotherGame(IReadOnlyList<OutboxBatch> batches) =>
            batches
                .Where(batch => EventWords.Of(batch.Header.Game) != Game)
                .Select(batch => "batch " + batch.Key + " is of the game " + EventWords.Of(batch.Header.Game) + ", not Covered Lot's " + Game);

        /// <summary>Each event's problems against shared §5, as "batch &lt;key&gt;, event &lt;n&gt;: &lt;problem&gt;".</summary>
        private static IEnumerable<string> EventProblems(IReadOnlyList<OutboxBatch> batches) =>
            batches.SelectMany(batch => batch.Events.SelectMany((analyticsEvent, index) =>
                EventSchema.ProblemsOf(analyticsEvent, new EnvelopeFacts(Game: EventWords.Of(batch.Header.Game), Build: batch.Header.Build.Text))
                    .Select(problem => "batch " + batch.Key + ", event " + Number(index + 1) + ": " + problem)));

        private static IEnumerable<string> DroppedRecords(IReadOnlyList<OutboxBatch> batches) =>
            batches
                .Where(batch => batch.DroppedRecords > 0)
                .Select(batch => "batch " + batch.Key + " dropped " + Counted(batch.DroppedRecords, "record", "records")
                    + " because the outbox was full, so validate cannot judge every attempt");

        /// <summary>Writes the batches' records as NNNN.json in a folder of their own; how many it wrote.</summary>
        private static int WriteRecords(IReadOnlyList<OutboxBatch> batches, string folder)
        {
            Directory.CreateDirectory(folder);
            int written = 0;
            foreach (string record in batches.SelectMany(batch => batch.Records))
            {
                written = checked(written + 1);
                File.WriteAllBytes(Path.Combine(folder, written.ToString("D4", CultureInfo.InvariantCulture) + ".json"), Utf8.GetBytes(record));
            }

            return written;
        }

        /// <summary>
        /// "N batches (O in the outbox's file, S in the sink's folder), R records, E events (P problems with them against
        /// shared section 5), dropped …, testers …".
        /// </summary>
        private static string Held(IReadOnlyList<OutboxBatch> batches, int inOutbox, int inSink, int records, int eventProblems)
        {
            string testers = string.Join(" ", batches.Select(batch => batch.Header.Tester.Text).Distinct(StringComparer.Ordinal));
            return Counted(batches.Count, "batch", "batches") + " (" + Number(inOutbox) + " in the outbox's file, " + Number(inSink)
                + " in the sink's folder), " + Counted(records, "record", "records") + ", "
                + Counted(batches.Sum(batch => batch.Events.Count), "event", "events") + " ("
                + Counted(eventProblems, "problem", "problems") + " with them against shared section 5), dropped "
                + Counted(batches.Sum(batch => batch.DroppedEvents), "event", "events") + " and "
                + Counted(batches.Sum(batch => batch.DroppedRecords), "record", "records") + ", testers " + (testers.Length > 0 ? testers : "none");
        }

        private static string Counted(int count, string one, string many) => Number(count) + " " + (count == 1 ? one : many);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}

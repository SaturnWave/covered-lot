using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using CoveredLot.Core.Tests.Support;
using CoveredLot.Shared;

namespace CoveredLot.UnityChecks.Support
{
    /// <summary>The two modes the Unity Test Framework runs tests in; each has a test assembly of its own.</summary>
    internal enum UnityTestMode
    {
        EditMode,
        PlayMode,
    }

    /// <summary>
    /// What Unity leaves for these checks: the assemblies it compiled from every asmdef under Assets/CoveredLot,
    /// Assets/Tests and Assets/Generated/SharedClient (the shared client package, P11), in Library/ScriptAssemblies, and the NUnit report and editor log of each of the four test runs, in
    /// artifacts/local/unity under the names tools/check.sh gives them (EditMode-tr-TR.xml, EditMode-tr-TR.log, ...).
    /// </summary>
    internal static class UnityOutputs
    {
        public const string ScriptAssembliesFolder = "Library/ScriptAssemblies";

        /// <summary>The file names of the DLLs Unity builds from the assembly folders: the game's and the shared client package's.</summary>
        public static IReadOnlyList<string> DllPatterns { get; } = new[] { "CoveredLot*.dll", "Shared.Client*.dll" };
        public const string RunsFolder = "artifacts/local/unity";

        private const string ProjectVersionFile = "ProjectSettings/ProjectVersion.txt";
        private const string EditorVersionKey = "m_EditorVersion: ";

        /// <summary>
        /// The folders whose asmdefs make the assemblies these checks read: the game's and its tests', and the shared client
        /// package's, which tools/sync-engine.sh stages from the engine (P11).
        /// </summary>
        private static readonly string[] AssemblyFolders = { "Assets/CoveredLot", "Assets/Tests", "Assets/Generated/SharedClient" };

        private static readonly UnityTestMode[] Modes = { UnityTestMode.EditMode, UnityTestMode.PlayMode };

        /// <summary>One per asmdef under the assembly folders, named as the asmdef names it, in ordinal order.</summary>
        public static IReadOnlyList<UnityAssembly> Assemblies()
        {
            var assemblies = new List<UnityAssembly>();
            foreach (string folder in AssemblyFolders)
            {
                foreach (string asmdef in RepositoryLayout.FilesWithExtension(folder, FileExtension.Asmdef))
                {
                    assemblies.Add(AssemblyOf(asmdef));
                }
            }

            return assemblies.OrderBy(assembly => assembly.Name, StringComparer.Ordinal).ToList();
        }

        public static UnityAssembly Assembly(string name) =>
            Assemblies().SingleOrDefault(assembly => assembly.Name == name)
            ?? throw new InvalidOperationException("No asmdef under " + string.Join(" or ", AssemblyFolders) + " names " + name + ".");

        /// <summary>The four runs tools/check.sh makes, in its order: EditMode and PlayMode, each under tr-TR and sv-SE.</summary>
        public static IReadOnlyList<TestRun> Runs()
        {
            var runs = new List<TestRun>();
            foreach (UnityTestMode mode in Modes)
            {
                foreach (string culture in HostileCulture.AllowedCultureNames)
                {
                    runs.Add(new TestRun { Mode = mode, Culture = CultureInfo.GetCultureInfo(culture) });
                }
            }

            return runs;
        }

        public static TestRun Run(string name) =>
            Runs().SingleOrDefault(run => run.Name == name) ?? throw new InvalidOperationException("No test run is named " + name + ".");

        /// <summary>A scanner over the assembly Unity built; fails, naming the file, when Unity has not built it.</summary>
        public static AssemblyScanner Scan(string assemblyName)
        {
            UnityAssembly assembly = Assembly(assemblyName);
            if (!File.Exists(assembly.DllPath))
            {
                throw new FileNotFoundException(assembly.DllRelativePath + " is missing: run the Unity tests first, as tools/check.sh does.", assembly.DllPath);
            }

            return new AssemblyScanner(assembly.DllPath);
        }

        /// <summary>The editor version the project pins (ProjectSettings/ProjectVersion.txt), which the log of every run must name.</summary>
        public static string PinnedEditorVersion()
        {
            string? line = File.ReadLines(RepositoryLayout.FullPath(ProjectVersionFile))
                .FirstOrDefault(candidate => candidate.StartsWith(EditorVersionKey, StringComparison.Ordinal));
            return line is null
                ? throw new InvalidDataException(ProjectVersionFile + " has no '" + EditorVersionKey.TrimEnd() + "' line.")
                : line[EditorVersionKey.Length..].Trim();
        }

        private static UnityAssembly AssemblyOf(string asmdef)
        {
            string relative = RepositoryLayout.Relative(asmdef);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(asmdef, Encoding.UTF8));
            string name = document.RootElement.GetProperty("name").GetString() ?? throw new InvalidDataException(relative + " names no assembly.");
            return new UnityAssembly { Name = name, Folder = relative[..relative.LastIndexOf('/')] };
        }
    }

    /// <summary>An assembly these checks read, the game's or the shared client package's: its name, and the folder of its asmdef, from the repository root with '/' separators.</summary>
    internal sealed record UnityAssembly
    {
        public required string Name { get; init; }

        public required string Folder { get; init; }

        public string DllRelativePath => UnityOutputs.ScriptAssembliesFolder + "/" + Name + ".dll";

        public string DllPath => RepositoryLayout.FullPath(DllRelativePath);

        /// <summary>The portable PDB Unity writes with the DLL, which records every source it compiled with the SHA-256 of its bytes.</summary>
        public string PdbRelativePath => UnityOutputs.ScriptAssembliesFolder + "/" + Name + ".pdb";

        public string PdbPath => RepositoryLayout.FullPath(PdbRelativePath);

        /// <summary>
        /// Every file whose change Unity compiles into the assembly: the .cs files, the asmdef and csc.rsp in its folder and
        /// below, leaving out a folder below that holds an asmdef of its own. Names are compared in any letter case, as the
        /// file system and MSBuild on Windows compare them.
        /// </summary>
        public IReadOnlyList<string> Sources()
        {
            var sources = new List<string>();
            AddSources(RepositoryLayout.FullPath(Folder), sources);
            return sources;
        }

        /// <summary>The assembly's .cs files with the bytes they hold now, for the content check of its PDB.</summary>
        public CurrentSources SourcesNow()
        {
            var files = new List<CurrentSource>();
            foreach (string source in Sources().Where(path => RepositoryLayout.HasExtension(path, FileExtension.CSharp)))
            {
                files.Add(new CurrentSource { RelativePath = RepositoryLayout.Relative(source), Content = File.ReadAllBytes(source).ToImmutableArray() });
            }

            return new CurrentSources { Folder = Folder, Files = files };
        }

        /// <summary>Adds the sources in the folder, and in each folder below it that holds no asmdef of its own.</summary>
        private static void AddSources(string folder, List<string> sources)
        {
            sources.AddRange(Directory.EnumerateFiles(folder).Where(IsSource));
            foreach (string below in Directory.EnumerateDirectories(folder))
            {
                if (!Directory.EnumerateFiles(below).Any(file => RepositoryLayout.HasExtension(file, FileExtension.Asmdef)))
                {
                    AddSources(below, sources);
                }
            }
        }

        private static bool IsSource(string path) =>
            RepositoryLayout.HasExtension(path, FileExtension.CSharp)
            || RepositoryLayout.HasExtension(path, FileExtension.Asmdef)
            || string.Equals(Path.GetFileName(path), "csc.rsp", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>One of the four Unity test runs: its mode and the culture it was asked for, and the report and log it leaves.</summary>
    internal sealed record TestRun
    {
        public required UnityTestMode Mode { get; init; }

        public required CultureInfo Culture { get; init; }

        /// <summary>The mode as the Test Framework, the test assemblies and the file names spell it.</summary>
        public string ModeName => Mode switch
        {
            UnityTestMode.EditMode => "EditMode",
            UnityTestMode.PlayMode => "PlayMode",
            _ => throw new ArgumentOutOfRangeException(nameof(Mode), Mode, "Not a Unity test mode."),
        };

        public string Name => ModeName + "-" + Culture.Name;

        public string ReportRelativePath => UnityOutputs.RunsFolder + "/" + Name + ".xml";

        public string LogRelativePath => UnityOutputs.RunsFolder + "/" + Name + ".log";

        /// <summary>
        /// What the run's report has to show: the tests of this mode's assembly and, in EditMode, of the shared client
        /// package's (P11), each with its culture guard, run under this culture.
        /// </summary>
        public ExpectedTestRun Expected => new()
        {
            TestAssembly = "CoveredLot.Tests." + ModeName,
            Culture = Culture.Name,
            PackageAssemblies = Mode switch
            {
                UnityTestMode.EditMode => new[] { SharedClientTests },
                UnityTestMode.PlayMode => Array.Empty<ExpectedTestAssembly>(),
                _ => throw new ArgumentOutOfRangeException(nameof(Mode), Mode, "Not a Unity test mode."),
            },
        };

        /// <summary>The shared client package's EditMode tests and their culture guard.</summary>
        private static ExpectedTestAssembly SharedClientTests => new() { Name = "Shared.Client.Tests", CultureGuardFixture = "SharedClient.Tests.CultureGuardTests" };
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CoveredLot.Core.Catalogue;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The level texts the game ships in Assets/Generated/Resources/Levels (P12): each greybox form's folder, named by its
    /// pack id, holds the form's presentation.json and one text per level it lists, named by its level id; six-by-six.txt,
    /// the Example, sits beside the folders. The tests of the shipped catalogue load <see cref="Form"/>.
    /// </summary>
    internal static class ShippedLevels
    {
        public const string Folder = "Assets/Generated/Resources/Levels";
        public const string ExampleName = "six-by-six";
        public const string PresentationFileName = "presentation.json";

        /// <summary>The form whose catalogue the tests of the shipped catalogue load.</summary>
        public const TestForm Form = TestForm.A;

        /// <summary>Strict UTF-8 that keeps a byte-order mark as U+FEFF, so the engine's readers see every byte of a file.</summary>
        public static Encoding StrictUtf8 { get; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        /// <summary>The pack of <see cref="Form"/>, which names its folder and its levels' ids.</summary>
        public static PackId Pack => TestForms.PackOf(Form);

        /// <summary>The levels the presentation.json of <see cref="Form"/> lists, in its order.</summary>
        public static IReadOnlyList<PresentationLevel> Listed() => Listed(Form);

        /// <summary>Every form's listed levels, form A's first: each level text the game ships besides the Example.</summary>
        public static IReadOnlyList<PresentationLevel> ListedInEveryForm() => TestForms.All.SelectMany(Listed).ToList();

        /// <summary>The levels the form's presentation.json lists, in its order.</summary>
        public static IReadOnlyList<PresentationLevel> Listed(TestForm form) =>
            PresentationJson.Read(PresentationText(form)) switch
            {
                PresentationReadResult.Read read => read.File.Levels,
                var unreadable => throw new XunitException(PresentationPath(form) + " does not read: " + unreadable),
            };

        /// <summary>
        /// The full path of the shipped text with the name: a level id, in its form's folder (the id begins with the form's
        /// pack id), or the Example's name.
        /// </summary>
        public static string TextPath(string name) => RepositoryLayout.FullPath(Folder + "/" + FolderOf(name) + name + ".txt");

        /// <summary>The shipped text with the name (a level id, or the Example's name), decoded as the engine's readers see it.</summary>
        public static string Text(string name) => StrictUtf8.GetString(File.ReadAllBytes(TextPath(name)));

        /// <summary>The presentation.json of <see cref="Form"/>, decoded as the engine's reader sees it.</summary>
        public static string PresentationText() => PresentationText(Form);

        /// <summary>The form's presentation.json, decoded as the engine's reader sees it.</summary>
        public static string PresentationText(TestForm form) => StrictUtf8.GetString(File.ReadAllBytes(PresentationPath(form)));

        public static string PresentationPath() => PresentationPath(Form);

        public static string PresentationPath(TestForm form) =>
            RepositoryLayout.FullPath(Folder + "/" + TestForms.PackOf(form).Value + "/" + PresentationFileName);

        /// <summary>"greybox-jam-1-a/" for a level of form A, "greybox-jam-1-b/" for one of form B, nothing for the Example.</summary>
        private static string FolderOf(string name)
        {
            foreach (TestForm form in TestForms.All)
            {
                string pack = TestForms.PackOf(form).Value;
                if (name.StartsWith(pack + "-", StringComparison.Ordinal))
                {
                    return pack + "/";
                }
            }

            return string.Empty;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The module's host of the level texts: the texts the game ships, which the module's project embeds under "Levels/"
    /// and the path the engine sync gives each in Assets/Generated/Resources/Levels, the path
    /// <see cref="LevelTextName.FileName"/> spells. A text is handed over as its file holds it, decoded with strict UTF-8
    /// that keeps every byte; None when the module holds no such text. An embedded name keeps the folder separator of the
    /// machine that built the module, so names are compared with '/' alone.
    /// </summary>
    public sealed class EmbeddedLevelTexts : ILevelTexts
    {
        private const string Folder = "Levels/";

        private static readonly Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        private readonly Assembly _assembly = typeof(EmbeddedLevelTexts).Assembly;

        /// <summary>Each embedded name, written with '/', and the name the assembly holds it under.</summary>
        private readonly Dictionary<string, string> _names;

        public EmbeddedLevelTexts() =>
            _names = _assembly.GetManifestResourceNames().ToDictionary(name => name.Replace('\\', '/'), name => name);

        public Option<string> Read(LevelTextName name)
        {
            if (!_names.TryGetValue(Folder + name.FileName, out string? embedded))
            {
                return Option.None<string>();
            }

            using Stream? stream = _assembly.GetManifestResourceStream(embedded);
            if (stream is null)
            {
                return Option.None<string>();
            }

            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            return Option.Some(StrictUtf8.GetString(bytes.ToArray()));
        }
    }
}

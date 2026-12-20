using System.IO;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// A file to which a run adds a line for each thing it makes on production, before it goes on, so that
    /// tools/cloud-check.sh finds every one, even after a run that broke off.
    /// </summary>
    public sealed class LineFile
    {
        private readonly string _path;

        public LineFile(string path) => _path = path;

        /// <summary>Adds the line at the file's end; makes the file, and its folder, when they are not there yet.</summary>
        public void Add(string line)
        {
            string? folder = Path.GetDirectoryName(Path.GetFullPath(_path));
            if (folder is not null)
            {
                Directory.CreateDirectory(folder);
            }

            File.AppendAllText(_path, line + "\n");
        }
    }
}

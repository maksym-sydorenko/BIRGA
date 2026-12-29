using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Birga
{
    /// <summary>
    /// Remembers which model belongs to which folder of charts, so stocks and coins do not share one
    /// </summary>
    internal static class FolderModels
    {
        private const char Separator = '|'; // cannot be a part of a path

        /// <summary>
        /// Folder of the model for these charts, or null
        /// </summary>
        public static string Get(string chartsPath)
        {
            string result;
            return Read().TryGetValue(Normalize(chartsPath), out result) ? result : null;
        }

        public static void Set(string chartsPath, string modelPath)
        {
            Dictionary<string, string> models = Read();
            models[Normalize(chartsPath)] = modelPath;
            Properties.Settings.Default.FolderModels = string.Join("\n", models.Select(m => m.Key + Separator + m.Value));
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Earlier versions had one model for everything. It stays with the last opened charts
        /// </summary>
        public static void MoveOldSetting()
        {
            var settings = Properties.Settings.Default;
            if (settings.ModelPath != "" && settings.ChartsPath != "")
            {
                string modelPath = settings.ModelPath;
                settings.ModelPath = "";
                if (Get(settings.ChartsPath) == null)
                {
                    Set(settings.ChartsPath, modelPath);
                }
                settings.Save();
            }
        }

        /// <summary>
        /// Name of the folder where the model trained on these charts is kept
        /// </summary>
        public static string AutoSaveName(string chartsPath)
        {
            string path = Normalize(chartsPath);
            using (SHA256 hash = SHA256.Create())
            {
                // Folders in different places can have the same name
                string id = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant())), 0, 4).Replace("-", "");
                string name = Path.GetFileName(path);
                return (name == "" ? "charts" : name) + "-" + id;
            }
        }

        private static string Normalize(string path)
        {
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
        }

        private static Dictionary<string, string> Read()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in Properties.Settings.Default.FolderModels.Split('\n'))
            {
                string[] parts = line.Trim('\r').Split(Separator);
                if (parts.Length == 2)
                {
                    result[parts[0]] = parts[1];
                }
            }
            return result;
        }
    }
}

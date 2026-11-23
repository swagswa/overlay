using System.Collections.Generic;
using System.IO;

namespace GlassOverlay
{
    // Plain "key=value" file. Unknown or broken lines are ignored.
    internal static class SettingsFile
    {
        public static Dictionary<string, string> Read(string path)
        {
            var values = new Dictionary<string, string>();
            if (!File.Exists(path)) return values;
            foreach (var line in File.ReadAllLines(path))
            {
                int eq = line.IndexOf('=');
                if (eq > 0) values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return values;
        }

        public static void Write(string path, Dictionary<string, string> values)
        {
            var lines = new List<string>();
            foreach (var kv in values) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(path, lines.ToArray());
        }
    }
}

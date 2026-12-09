using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace JupJup.Tests {
    /// <summary>Keeps personal data and real-world identifiers out of the public repository.</summary>
    public static class RepoHygieneTests {
        // Base64 so this file does not trip its own check.
        private static readonly string[] Forbidden = {
            "7LWc6ri47IiY", "Y3ZiNDkxNA==", "Z21haWw=", "R1NQQw==", "a2lsc3U=", "dmVyY2VsLmFwcA==", "Rzpc",
            "QzpcVXNlcnM=", "VmlkZW9TYXZlcg==", "QWtLNU05bzBURTQ=", "RGNGNTN3Ym1adHU=", "66eQ7Yuw7KaI", "TVRa" };

        private static readonly string[] TextExtensions = { ".cs", ".xaml", ".ps1", ".json", ".md", ".manifest", ".txt", ".gitignore" };

        private static IEnumerable<string> RepoFiles() {
            string root = Directory.GetCurrentDirectory();
            foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) {
                string rel = f.Substring(root.Length).TrimStart('\\', '/');
                if (rel.StartsWith("out" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                if (rel.StartsWith(".git" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (Path.GetFileName(f) == ".gitignore" || TextExtensions.Contains(ext)) yield return rel;
            }
        }

        private static List<string> Hits(IEnumerable<string> files, IEnumerable<string> needles) {
            var hits = new List<string>();
            foreach (var rel in files) {
                var lines = File.ReadAllLines(rel, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                    foreach (var n in needles)
                        if (lines[i].IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) hits.Add(rel + ":" + (i + 1) + ":" + n);
            }
            return hits;
        }

        public static void RepoHygiene_NoForbiddenWords() {
            var words = Forbidden.Select(b => Encoding.UTF8.GetString(Convert.FromBase64String(b)));
            var hits = Hits(RepoFiles(), words);
            Check.True(hits.Count == 0, "forbidden words found:\n" + string.Join("\n", hits.Take(40)));
        }

        public static void RepoHygiene_FixturesHaveNoRealUrls() {
            var fixtures = Directory.GetFiles(Path.Combine("tests", "fixtures"), "*.json").Select(f => f.Replace('/', '\\'));
            var hits = Hits(fixtures, new[] { "googlevideo", "cdninstagram", "fbcdn", "ip=" });
            Check.True(hits.Count == 0, "real media URLs in fixtures:\n" + string.Join("\n", hits.Take(40)));
        }
    }
}

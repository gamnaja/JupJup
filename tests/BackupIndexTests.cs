using System;
using System.IO;
using System.Linq;

namespace JupJup.Tests {
    public static class BackupIndexTests {
        private static string TempDir() {
            string d = Path.Combine(Path.GetTempPath(), "jupjup-idx-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d);
            return d;
        }

        public static void BackupIndex_AppendRead_RoundTrip() {
            string d = TempDir();
            try {
                BackupIndex.Append(d, new IndexEntry { url = "https://u/1", file = "a.mp4", savedAt = "2026-12-10T10:00:00+09:00", kind = "video", width = 1920, height = 1080, codec = "AV1" });
                BackupIndex.Append(d, new IndexEntry { url = "https://u/2", file = "b.jpg", savedAt = "2026-12-10T10:01:00+09:00", kind = "image" });
                var all = BackupIndex.Read(d);
                Check.Equal(2, all.Count, "count");
                Check.Equal("https://u/1", all[0].url, "order");
                Check.Equal("AV1", all[0].codec, "codec");
                var attrs = File.GetAttributes(Path.Combine(d, BackupIndex.FileName));
                Check.True((attrs & FileAttributes.Hidden) != 0, "hidden");
            } finally { Directory.Delete(d, true); }
        }

        public static void BackupIndex_CorruptFile_Recovers() {
            string d = TempDir();
            try {
                File.WriteAllText(Path.Combine(d, BackupIndex.FileName), "{not json");
                BackupIndex.Append(d, new IndexEntry { url = "https://u/1", file = "a.mp4", kind = "video" });
                Check.Equal(1, BackupIndex.Read(d).Count, "fresh index");
                Check.True(Directory.GetFiles(d, ".jupjup-index.broken-*.json").Length == 1, "broken copy kept");
            } finally { Directory.Delete(d, true); }
        }

        public static void BackupIndex_Now_IsIsoWithOffset() {
            string s = BackupIndex.Now();
            DateTimeOffset parsed;
            Check.True(DateTimeOffset.TryParse(s, out parsed), "parses: " + s);
            Check.True(s.Contains("T") && (s.Contains("+") || s.EndsWith("Z") || s.LastIndexOf('-') > 10), "has offset: " + s);
        }
    }
}

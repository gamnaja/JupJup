using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace JupJup {
    /// <summary>One record per saved file, so a later tool can find the backup of a link.</summary>
    internal sealed class IndexEntry {
        public string url;
        public string file;
        public string savedAt;
        public string kind;
        public int width;
        public int height;
        public string codec;
    }

    internal static class BackupIndex {
        public const string FileName = ".jupjup-index.json";

        public static string Now() { return DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture); }

        public static List<IndexEntry> Read(string folder) {
            string path = Path.Combine(folder, FileName);
            if (!File.Exists(path)) return new List<IndexEntry>();
            var list = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<IndexEntry>>(File.ReadAllText(path, Encoding.UTF8));
            return list ?? new List<IndexEntry>();
        }

        public static void Append(string folder, IndexEntry entry) {
            string path = Path.Combine(folder, FileName);
            List<IndexEntry> list;
            try { list = Read(folder); }
            catch (ArgumentException) { list = Quarantine(folder, path); }
            catch (InvalidOperationException) { list = Quarantine(folder, path); }
            list.Add(entry);
            string temp = Path.Combine(folder, FileName + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            File.WriteAllText(temp, new JavaScriptSerializer().Serialize(list), new UTF8Encoding(false));
            if (File.Exists(path)) {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Replace(temp, path, null);
            } else File.Move(temp, path);
            File.SetAttributes(path, FileAttributes.Hidden);
        }

        /// <summary>Append with a few retries (sync clients briefly lock files). Never throws for I/O; false = not written.</summary>
        public static bool TryAppend(string folder, IndexEntry entry, int attempts = 4, int delayMs = 400) {
            for (int i = 0; i < attempts; i++) {
                try { Append(folder, entry); return true; }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (i + 1 < attempts) System.Threading.Thread.Sleep(delayMs);
            }
            foreach (var t in Directory.GetFiles(folder, FileName + ".*.tmp")) { try { File.Delete(t); } catch (Exception) { } }
            return false;
        }

        private static List<IndexEntry> Quarantine(string folder, string path) {
            string broken = Path.Combine(folder, ".jupjup-index.broken-" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ".json");
            File.SetAttributes(path, FileAttributes.Normal);
            File.Move(path, broken);
            return new List<IndexEntry>();
        }
    }
}

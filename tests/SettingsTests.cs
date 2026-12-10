using System;
using System.IO;

namespace JupJup.Tests {
    public static class SettingsTests {
        private static string TempFile() {
            return Path.Combine(Path.GetTempPath(), "jupjup-set-" + Guid.NewGuid().ToString("N"), "settings.json");
        }
        private static void Cleanup(string file) {
            string dir = Path.GetDirectoryName(file);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        public static void Settings_DefaultPath_InAppData() {
            string expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JupJup", "settings.json");
            Check.Equal(expected, Settings.DefaultPath, "path");
        }

        public static void Settings_Missing_NoFolder() {
            var s = Settings.Load(TempFile());
            Check.Equal<string>(null, s.Folder, "no folder until the user picks one");
            Check.Equal("video", s.Mode, "mode");
            Check.Equal("best", s.QualityKey, "quality");
            Check.Equal("mp3", s.AudioFormat, "audio");
            Check.Equal("auto", s.Language, "language");
        }

        public static void Settings_RoundTrip_Json() {
            string f = TempFile();
            try {
                new Settings { Folder = @"D:\b", Mode = "audio", QualityKey = "1440", AudioFormat = "wav", Language = "en" }.Save(f);
                var t = Settings.Load(f);
                Check.Equal(@"D:\b", t.Folder, "folder");
                Check.Equal("audio", t.Mode, "mode");
                Check.Equal("1440", t.QualityKey, "quality");
                Check.Equal("wav", t.AudioFormat, "audio");
                Check.Equal("en", t.Language, "language");
            } finally { Cleanup(f); }
        }

        public static void Settings_Corrupt_Defaults() {
            string f = TempFile();
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, "{not json");
                var s = Settings.Load(f);
                Check.Equal<string>(null, s.Folder, "folder");
                Check.Equal("auto", s.Language, "language");
            } finally { Cleanup(f); }
        }

        public static void Settings_BadValues_Defaults() {
            string f = TempFile();
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, "{\"Folder\":\"\",\"Mode\":\"x\",\"AudioFormat\":\"flac\",\"Language\":\"fr\"}");
                var s = Settings.Load(f);
                Check.Equal<string>(null, s.Folder, "empty folder = not set");
                Check.Equal("video", s.Mode, "mode");
                Check.Equal("mp3", s.AudioFormat, "audio");
                Check.Equal("auto", s.Language, "language");
            } finally { Cleanup(f); }
        }
    }
}

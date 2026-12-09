using System;
using Microsoft.Win32;

namespace JupJup.Tests {
    public static class SettingsTests {
        public static void Settings_DefaultFolder_ByLanguage() {
            Lang.With(true, () => Check.True(Settings.DefaultFolder().EndsWith("\\영상 백업", StringComparison.Ordinal), "ko: " + Settings.DefaultFolder()));
            Lang.With(false, () => Check.True(Settings.DefaultFolder().EndsWith("\\JupJup", StringComparison.Ordinal), "en: " + Settings.DefaultFolder()));
        }

        public static void Load_Missing_Defaults() {
            string sub = @"Software\JupJup-Test-" + Guid.NewGuid().ToString("N");
            var s = Settings.Load(@"HKEY_CURRENT_USER\" + sub);
            Check.Equal(Settings.DefaultFolder(), s.Folder, "default folder");
            Check.Equal("best", s.QualityKey, "default quality");
            Check.Equal("video", s.Mode, "mode");
            Check.Equal("mp3", s.AudioFormat, "audio default");
        }

        public static void SaveLoad_RoundTrip() {
            string sub = @"Software\JupJup-Test-" + Guid.NewGuid().ToString("N");
            string key = @"HKEY_CURRENT_USER\" + sub;
            try {
                var s = new Settings { Folder = @"D:\b", Mode = "audio", QualityKey = "1440", AudioFormat = "wav", CookiesFile = @"D:\c.txt", CookiesFromFirefox = true };
                s.Save(key);
                var t = Settings.Load(key);
                Check.Equal(@"D:\b", t.Folder, "folder");
                Check.Equal("audio", t.Mode, "mode");
                Check.Equal("1440", t.QualityKey, "quality");
                Check.Equal("wav", t.AudioFormat, "audio");
                Check.Equal(@"D:\c.txt", t.CookiesFile, "cookies");
                Check.True(t.CookiesFromFirefox, "firefox");
            } finally { Registry.CurrentUser.DeleteSubKeyTree(sub, false); }
        }

        public static void Cookies_FileWins() {
            var s = new Settings { CookiesFile = @"C:\c.txt", CookiesFromFirefox = true };
            var c = s.Cookies();
            Check.Equal("--cookies", c.YtDlpArgs()[0], "file first");
        }
    }
}

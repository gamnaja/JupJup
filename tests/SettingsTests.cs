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
                var s = new Settings { Folder = @"D:\b", Mode = "audio", QualityKey = "1440", AudioFormat = "wav" };
                s.Save(key);
                var t = Settings.Load(key);
                Check.Equal(@"D:\b", t.Folder, "folder");
                Check.Equal("audio", t.Mode, "mode");
                Check.Equal("1440", t.QualityKey, "quality");
                Check.Equal("wav", t.AudioFormat, "audio");
            } finally { Registry.CurrentUser.DeleteSubKeyTree(sub, false); }
        }
    }
}

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace JupJup {
    /// <summary>User preferences in HKCU\Software\JupJup.</summary>
    internal sealed class Settings {
        public const string KeyPath = @"HKEY_CURRENT_USER\Software\JupJup";

        public string Folder;
        public string Mode = "video";
        public string QualityKey = "best";
        public string AudioFormat = "mp3";
        public string CookiesFile;
        public bool CookiesFromFirefox;

        public CookieOptions Cookies() { return new CookieOptions { CookiesFile = CookiesFile, FromFirefox = CookiesFromFirefox }; }

        public static Settings Load(string keyPath) {
            string folder = Get(keyPath, "Folder");
            if (folder == null) return new Settings { Folder = DefaultFolder() };
            return new Settings {
                Folder = folder,
                Mode = Get(keyPath, "Mode") == "audio" ? "audio" : "video",
                QualityKey = Get(keyPath, "Quality") ?? "best",
                AudioFormat = Get(keyPath, "AudioFormat") ?? "mp3",
                CookiesFile = Get(keyPath, "CookiesFile"),
                CookiesFromFirefox = (Registry.GetValue(keyPath, "CookiesFromFirefox", 0) as int?) == 1
            };
        }

        public void Save(string keyPath) {
            Registry.SetValue(keyPath, "Folder", Folder ?? "");
            Registry.SetValue(keyPath, "Mode", Mode ?? "video");
            Registry.SetValue(keyPath, "Quality", QualityKey ?? "best");
            Registry.SetValue(keyPath, "AudioFormat", AudioFormat ?? "mp3");
            Registry.SetValue(keyPath, "CookiesFile", CookiesFile ?? "");
            Registry.SetValue(keyPath, "CookiesFromFirefox", CookiesFromFirefox ? 1 : 0, RegistryValueKind.DWord);
        }

        private static string Get(string keyPath, string name) {
            try {
                var v = Registry.GetValue(keyPath, name, null) as string;
                return string.IsNullOrEmpty(v) ? null : v;
            } catch (Exception) { return null; }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);
        public static string DefaultFolder() {
            IntPtr value = IntPtr.Zero;
            try {
                string dir = SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out value) == 0
                    ? Marshal.PtrToStringUni(value) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                return Path.Combine(dir, Strings.DefaultFolderName);
            } finally { if (value != IntPtr.Zero) Marshal.FreeCoTaskMem(value); }
        }
    }
}
